using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Core.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CraftFlow.Api.Core.Infrastructure.Notifications.TG;

public class TelegramNotificationService : ITelegramNotificationService
{
    private const string MEDIA_TYPE_JSON = "application/json";
    private const int BUTTONS_PER_ROW = 2;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TelegramNotificationService> _logger;

    public TelegramNotificationService(
        HttpClient httpClient,
        IConfiguration configuration,
        IServiceScopeFactory scopeFactory,
        ILogger<TelegramNotificationService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task SendAdminNotificationAsync(string message, CancellationToken cancellationToken = default)
    {
        var chatIdRaw = _configuration[IntegrationConstants.Telegram.ADMIN_CHAT_ID_CONFIG_PATH];
        if (!long.TryParse(chatIdRaw, out var chatId))
        {
            _logger.LogWarning("TELEGRAM_ADMIN_CHAT_ID_INVALID: AdminChatId is not configured or invalid.");
            return;
        }

        await SendMessageAsync(chatId, message, null, cancellationToken);
    }

    public async Task<bool> SendUserNotificationAsync(
        Guid userId,
        string message,
        IReadOnlyList<NotificationButton>? buttons = null,
        CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = await dbContext.Users
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(u => u.Id == userId)
            .Select(u => new { u.TelegramChatId, u.IsTelegramNotificationsEnabled })
            .FirstOrDefaultAsync(cancellationToken);

        if (user?.TelegramChatId == null || !user.IsTelegramNotificationsEnabled)
        {
            return false;
        }

        return await SendMessageAsync(user.TelegramChatId.Value, message, buttons, cancellationToken);
    }

    public async Task<bool> SendMessageAsync(
        long chatId,
        string message,
        IReadOnlyList<NotificationButton>? buttons = null,
        CancellationToken cancellationToken = default)
    {
        var botToken = _configuration[IntegrationConstants.Telegram.BOT_TOKEN_CONFIG_PATH];
        if (string.IsNullOrWhiteSpace(botToken))
        {
            _logger.LogWarning("TELEGRAM_BOT_TOKEN_MISSING: BotToken is not configured.");
            return false;
        }

        var url = string.Format(IntegrationConstants.Telegram.SEND_MESSAGE_URL_FORMAT, botToken);

        object? replyMarkup = null;
        if (buttons is { Count: > 0 })
        {
            var rows = buttons
                .Select(b => new { text = b.Text, callback_data = b.CallbackData })
                .Chunk(BUTTONS_PER_ROW)
                .ToArray();

            replyMarkup = new { inline_keyboard = rows };
        }

        var payload = new
        {
            chat_id = chatId,
            text = message,
            parse_mode = IntegrationConstants.Telegram.PARSE_MODE_HTML,
            reply_markup = replyMarkup
        };

        var json = JsonSerializer.Serialize(payload, JsonOptions);
        using var content = new StringContent(json, Encoding.UTF8, MEDIA_TYPE_JSON);

        try
        {
            var response = await _httpClient.PostAsync(url, content, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var errorResponse = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("TELEGRAM_SEND_ERROR: ChatId={ChatId}, Status={Status}, Error={Error}", chatId, response.StatusCode, errorResponse);

                if (response.StatusCode == HttpStatusCode.Forbidden)
                {
                    await DisableNotificationsForChatAsync(chatId, cancellationToken);
                }

                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "TELEGRAM_SEND_EXCEPTION: ChatId={ChatId}", chatId);
            return false;
        }
    }

    private async Task DisableNotificationsForChatAsync(long chatId, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await dbContext.Users
            .IgnoreQueryFilters()
            .Where(u => u.TelegramChatId == chatId && u.IsTelegramNotificationsEnabled)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsTelegramNotificationsEnabled, false), cancellationToken);
    }
}