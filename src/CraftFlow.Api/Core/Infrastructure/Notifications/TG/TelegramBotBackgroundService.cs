using CraftFlow.Api.Core.Constants;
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
            AllowedUpdates = [UpdateType.Message],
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

        if (command == IntegrationConstants.Telegram.START_COMMAND)
        {
            if (parts.Length < 2)
            {
                await botClient.SendMessage(
                    chatId,
                    TelegramTemplates.GetWelcomeWithoutToken(lang),
                    cancellationToken: ct);
                return;
            }

            var result = await mediator.Send(new ConnectTelegramCommand(chatId, username, lang, parts[1]), ct);

            var reply = result.IsSuccess && result.Value
                ? TelegramTemplates.GetLinkSuccess(lang)
                : TelegramTemplates.GetLinkError(lang);

            await botClient.SendMessage(chatId, reply, cancellationToken: ct);
        }
    }

    private Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken ct)
    {
        _logger.LogWarning(exception, "TELEGRAM_API_POLLING_WARNING");
        return Task.CompletedTask;
    }
}