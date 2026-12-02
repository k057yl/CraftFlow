using CraftFlow.Api.Core.Constants;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CraftFlow.Api.Core.Infrastructure.Notifications.Email;

public class EmailService : IEmailService
{
    private const string BREVO_API_KEY_MISSING = "BREVO_API_KEY_MISSING";
    private const string BREVO_FROM_EMAIL_MISSING = "BREVO_FROM_EMAIL_MISSING";
    private const string MEDIA_TYPE_JSON = "application/json";

    private readonly HttpClient _httpClient;
    private readonly ILogger<EmailService> _logger;
    private readonly string _fromEmail;
    private readonly string _fromName;

    public EmailService(HttpClient httpClient, IConfiguration config, ILogger<EmailService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;

        var apiKey = config[IntegrationConstants.Brevo.API_KEY_CONFIG_PATH]
            ?? throw new ArgumentNullException(nameof(config), BREVO_API_KEY_MISSING);
        _fromEmail = config[IntegrationConstants.Brevo.FROM_EMAIL_CONFIG_PATH]
            ?? throw new ArgumentNullException(nameof(config), BREVO_FROM_EMAIL_MISSING);
        _fromName = config[IntegrationConstants.Brevo.FROM_NAME_CONFIG_PATH]
            ?? IntegrationConstants.Brevo.DEFAULT_FROM_NAME;

        var maskedKey = apiKey.Length > 10 ? $"{apiKey[..8]}...{apiKey[^4..]}" : "***KEY_TOO_SHORT***";
        _logger.LogInformation("EMAIL_SERVICE_INIT: FromEmail={FromEmail}, FromName={FromName}, ApiKeyMasked={ApiKey}",
            _fromEmail, _fromName, maskedKey);

        _httpClient.BaseAddress = new Uri(IntegrationConstants.Brevo.API_BASE_URL);
        _httpClient.DefaultRequestHeaders.Accept.Clear();
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(MEDIA_TYPE_JSON));

        _httpClient.DefaultRequestHeaders.Remove(IntegrationConstants.Brevo.API_KEY_HEADER);
        _httpClient.DefaultRequestHeaders.Add(IntegrationConstants.Brevo.API_KEY_HEADER, apiKey);
    }

    public async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlContent)
    {
        var payload = new BrevoSendEmailRequest
        {
            Sender = new BrevoEmailEntity { Name = _fromName, Email = _fromEmail },
            To = [new BrevoEmailEntity { Email = toEmail }],
            Subject = subject,
            HtmlContent = htmlContent
        };

        var jsonPayload = JsonSerializer.Serialize(payload);
        _logger.LogInformation("BREVO_SENDING_ATTEMPT: To={ToEmail}, Subject={Subject}, Payload={Payload}",
            toEmail, subject, jsonPayload);

        try
        {
            var response = await _httpClient.PostAsJsonAsync(IntegrationConstants.Brevo.SEND_EMAIL_ENDPOINT, payload);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("EMAIL_SENT_SUCCESSFULLY: To={Email}, Status={Status}, Response={Response}",
                    toEmail, response.StatusCode, responseContent);
                return true;
            }

            _logger.LogError("BREVO_API_ERROR: To={Email}, Status={Status}, Details={Error}",
                toEmail, response.StatusCode, responseContent);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "FAILED_TO_SEND_EMAIL_EXCEPTION: To={Email}", toEmail);
            return false;
        }
    }

    public async Task<bool> SendOtpCodeAsync(string toEmail, string otpCode, string culture = "uk-UA")
    {
        _logger.LogInformation("PREPARING_OTP_EMAIL: To={Email}, Code={Code}, Culture={Culture}", toEmail, otpCode, culture);
        var (subject, htmlContent) = EmailTemplates.GetOtpTemplate(otpCode, culture);
        return await SendEmailAsync(toEmail, subject, htmlContent);
    }

    private sealed class BrevoSendEmailRequest
    {
        [JsonPropertyName("sender")]
        public BrevoEmailEntity Sender { get; init; } = null!;

        [JsonPropertyName("to")]
        public List<BrevoEmailEntity> To { get; init; } = [];

        [JsonPropertyName("subject")]
        public string Subject { get; init; } = null!;

        [JsonPropertyName("htmlContent")]
        public string HtmlContent { get; init; } = null!;
    }

    private sealed class BrevoEmailEntity
    {
        [JsonPropertyName("name")]
        public string? Name { get; init; }

        [JsonPropertyName("email")]
        public string Email { get; init; } = null!;
    }
}