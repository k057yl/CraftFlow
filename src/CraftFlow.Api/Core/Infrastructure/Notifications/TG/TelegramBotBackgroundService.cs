using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.BotActions;
using CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.ConnectTelegram;
using CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.SyncTelegramUsername;
using MediatR;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace CraftFlow.Api.Core.Infrastructure.Notifications.TG;

public sealed class TelegramBotBackgroundService : BackgroundService
{
    private const string GUID_FORMAT_NO_HYPHENS = "N";
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<TelegramBotBackgroundService> _logger;
    private readonly TelegramBotClient? _botClient;

    public TelegramBotBackgroundService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<TelegramBotBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;

        var token = configuration[IntegrationConstants.Telegram.BOT_TOKEN_CONFIG_PATH];
        if (!string.IsNullOrWhiteSpace(token))
        {
            _botClient = new TelegramBotClient(token);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_botClient == null)
        {
            _logger.LogInformation("TELEGRAM_BOT_SKIPPED: BotToken is not configured.");
            return;
        }

        var receiverOptions = new ReceiverOptions
        {
            AllowedUpdates = [UpdateType.Message, UpdateType.CallbackQuery],
            DropPendingUpdates = true
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_configuration[IntegrationConstants.Telegram.BOT_USERNAME_CONFIG_PATH]))
                {
                    var me = await _botClient.GetMe(stoppingToken);
                    if (!string.IsNullOrWhiteSpace(me.Username))
                    {
                        _configuration[IntegrationConstants.Telegram.BOT_USERNAME_CONFIG_PATH] = me.Username;
                    }
                }

                await _botClient.ReceiveAsync(
                    updateHandler: HandleUpdateAsync,
                    errorHandler: HandlePollingErrorAsync,
                    receiverOptions: receiverOptions,
                    cancellationToken: stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "TELEGRAM_POLLING_ERROR: Restarting in {Delay}s.", IntegrationConstants.Telegram.POLLING_RESTART_DELAY_SECONDS);
                await Task.Delay(TimeSpan.FromSeconds(IntegrationConstants.Telegram.POLLING_RESTART_DELAY_SECONDS), stoppingToken);
            }
        }
    }

    private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken ct)
    {
        if (update.CallbackQuery is { } callbackQuery)
        {
            await HandleCallbackQueryAsync(botClient, callbackQuery, ct);
            return;
        }

        if (update.Message is not { Text: { } messageText } message || message.Chat.Type != ChatType.Private)
        {
            return;
        }

        var chatId = message.Chat.Id;
        var username = message.From?.Username;
        var lang = message.From?.LanguageCode;

        using var scope = _scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<ISender>();

        await mediator.Send(new SyncTelegramUsernameCommand(chatId, username, lang), ct);

        var parts = messageText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var command = parts[0].ToLowerInvariant();

        switch (command)
        {
            case TelegramBotConstants.CMD_START:
                if (parts.Length < 2)
                {
                    var unmuteReply = await mediator.Send(new ToggleTelegramMuteCommand(chatId, Mute: false, lang), ct);
                    await botClient.SendMessage(chatId, unmuteReply, cancellationToken: ct);
                    return;
                }

                var result = await mediator.Send(new ConnectTelegramCommand(chatId, username, lang, parts[1]), ct);
                var reply = result.IsSuccess && result.Value
                    ? TelegramTemplates.GetLinkSuccess(lang)
                    : TelegramTemplates.GetLinkError(lang);

                await botClient.SendMessage(chatId, reply, cancellationToken: ct);
                break;

            case TelegramBotConstants.CMD_STOP:
            case TelegramBotConstants.CMD_MUTE:
                var muteReply = await mediator.Send(new ToggleTelegramMuteCommand(chatId, Mute: true, lang), ct);
                await botClient.SendMessage(chatId, muteReply, cancellationToken: ct);
                break;

            case TelegramBotConstants.CMD_STATUS:
                var statusReply = await mediator.Send(new GetTelegramStatusQuery(chatId, lang), ct);
                await botClient.SendMessage(chatId, statusReply, parseMode: ParseMode.Html, cancellationToken: ct);
                break;
        }
    }

    private async Task HandleCallbackQueryAsync(ITelegramBotClient botClient, CallbackQuery callbackQuery, CancellationToken ct)
    {
        if (callbackQuery.Message is not { } message || string.IsNullOrWhiteSpace(callbackQuery.Data))
        {
            await botClient.AnswerCallbackQuery(callbackQuery.Id, cancellationToken: ct);
            return;
        }

        var chatId = message.Chat.Id;
        var lang = callbackQuery.From.LanguageCode;
        var parts = callbackQuery.Data.Split(TelegramBotConstants.CB_DELIMITER);

        using var scope = _scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<ISender>();

        string? resultText = null;

        if (parts.Length >= 2 && Guid.TryParseExact(parts[1], GUID_FORMAT_NO_HYPHENS, out var batchId))
        {
            var parsedMinutes = 0;
            var hasMinutes = parts.Length == 3 && int.TryParse(parts[2], out parsedMinutes);

            IRequest<string>? command = (parts[0], hasMinutes) switch
            {
                (TelegramBotConstants.CB_ACTION_CHEESE_COMPLETE, false) => new CompleteBatchFromTelegramCommand(chatId, batchId, lang),
                (TelegramBotConstants.CB_ACTION_CHEESE_EXTEND, true) => new ExtendBatchFromTelegramCommand(chatId, batchId, parsedMinutes, lang),
                (TelegramBotConstants.CB_ACTION_FERM_COMPLETE, false) => new CompleteFermentationFromTelegramCommand(chatId, batchId, lang),
                (TelegramBotConstants.CB_ACTION_FERM_COLD, false) => new MoveFermentationToColdFromTelegramCommand(chatId, batchId, lang),
                (TelegramBotConstants.CB_ACTION_FERM_EXTEND, true) => new ExtendFermentationFromTelegramCommand(chatId, batchId, parsedMinutes, lang),
                _ => null
            };

            if (command is not null)
            {
                resultText = await mediator.Send(command, ct);
            }
        }

        await botClient.AnswerCallbackQuery(callbackQuery.Id, cancellationToken: ct);

        if (!string.IsNullOrWhiteSpace(resultText))
        {
            await botClient.EditMessageReplyMarkup(chatId, message.MessageId, replyMarkup: null, cancellationToken: ct);
            await botClient.SendMessage(chatId, resultText, parseMode: ParseMode.Html, cancellationToken: ct);
        }
    }

    private Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken ct)
    {
        _logger.LogWarning(exception, "TELEGRAM_API_POLLING_WARNING");
        return Task.CompletedTask;
    }
}