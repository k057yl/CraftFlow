using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Identity;
using CraftFlow.Wpf.Pages.Dashboard;
using CraftFlow.Wpf.Services;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace CraftFlow.Wpf.Pages.Auth;

public partial class AuthPage : Page
{
    private const int RESEND_COOLDOWN_SECONDS = 60;
    private const int OTP_CODE_LENGTH = 6;

    private const string JSON_PROP_ERRORS = "errors";
    private const string JSON_PROP_DETAIL = "detail";
    private const string JSON_PROP_TITLE = "title";

    private readonly DispatcherTimer _resendTimer;
    private int _resendSecondsRemaining;

    public AuthPage()
    {
        InitializeComponent();

        _resendTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _resendTimer.Tick += OnResendTimerTick;
        Unloaded += OnPageUnloaded;
    }

    private void OnPageUnloaded(object sender, RoutedEventArgs e)
    {
        _resendTimer.Stop();
        _resendTimer.Tick -= OnResendTimerTick;
    }

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        await ExecuteWithLockAsync(async () =>
        {
            bool rememberMe = RememberMeCheckBox.IsChecked ?? false;
            var email = LoginEmailTextBox.Text.Trim();

            var response = await ApiService.Instance.PostAsync(IdentityConstants.LOGIN, new
            {
                Email = email,
                Password = LoginPasswordBox.Password,
                RememberMe = rememberMe
            });

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
                if (result != null && !string.IsNullOrEmpty(result.Token))
                {
                    await ProcessSuccessfulAuthAsync(result, rememberMe);
                }
                else
                {
                    SetStatusKey("AUTH_EMPTY_TOKEN_ERROR", Brushes.Red);
                }
            }
            else
            {
                var rawError = await response.Content.ReadAsStringAsync();
                var errorCode = ExtractErrorCode(rawError);
                SetStatusKey(errorCode, Brushes.Red);
            }
        });
    }

    private async void Register_Click(object sender, RoutedEventArgs e)
    {
        await ExecuteWithLockAsync(async () =>
        {
            var selectedItem = DirectionComboBox.SelectedItem as ComboBoxItem;
            string? selectedPlanCode = selectedItem?.Tag?.ToString();

            if (string.IsNullOrWhiteSpace(selectedPlanCode))
            {
                SetStatusKey("AUTH_SELECT_DIRECTION_ERROR", Brushes.Red);
                return;
            }

            var email = RegisterEmailTextBox.Text.Trim();

            var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(IdentityConstants.REGISTER, new
            {
                CompanyName = RegisterCompanyNameTextBox.Text.Trim(),
                OwnerEmail = email,
                OwnerPassword = RegisterPasswordBox.Password,
                OwnerFullName = RegisterNameTextBox.Text.Trim(),
                PlanCode = selectedPlanCode
            });

            if (isSuccess)
            {
                OtpEmailTextBox.Text = email;
                OtpCodeTextBox.Text = string.Empty;
                SwitchToPanel(OtpPanel);
                StartResendCooldown();
                SetStatusKey("AUTH_REGISTER_OTP_SENT", Brushes.Green);
            }
            else
            {
                var errorCode = ExtractErrorCode(contentOrError);
                SetStatusKey(errorCode, Brushes.Red);
            }
        });
    }

    private async void VerifyOtp_Click(object sender, RoutedEventArgs e)
    {
        await ExecuteWithLockAsync(async () =>
        {
            var code = OtpCodeTextBox.Text.Trim();
            if (code.Length != OTP_CODE_LENGTH)
            {
                SetStatusKey("AUTH_INVALID_OTP_LENGTH_ERROR", Brushes.Red);
                return;
            }

            var response = await ApiService.Instance.PostAsync(IdentityConstants.VERIFY_OTP, new
            {
                Email = OtpEmailTextBox.Text.Trim(),
                OtpCode = code
            });

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
                if (result != null && !string.IsNullOrEmpty(result.Token))
                {
                    _resendTimer.Stop();
                    await ProcessSuccessfulAuthAsync(result, true);
                }
                else
                {
                    SetStatusKey("AUTH_EMPTY_TOKEN_ERROR", Brushes.Red);
                }
            }
            else
            {
                var rawError = await response.Content.ReadAsStringAsync();
                var errorCode = ExtractErrorCode(rawError);
                OtpCodeTextBox.Clear();
                OtpCodeTextBox.Focus();
                SetStatusKey(errorCode, Brushes.Red);
            }
        });
    }

    private async void ResendOtp_Click(object sender, RoutedEventArgs e)
    {
        if (_resendSecondsRemaining > 0) return;

        await ExecuteWithLockAsync(async () =>
        {
            var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(IdentityConstants.RESEND_OTP, new
            {
                Email = OtpEmailTextBox.Text.Trim()
            });

            if (isSuccess)
            {
                OtpCodeTextBox.Clear();
                StartResendCooldown();
                SetStatusKey("AUTH_OTP_RESENT", Brushes.Green);
            }
            else
            {
                var errorCode = ExtractErrorCode(contentOrError);
                SetStatusKey(errorCode, Brushes.Red);
            }
        });
    }

    private void StartResendCooldown()
    {
        _resendSecondsRemaining = RESEND_COOLDOWN_SECONDS;
        ResendOtpLink.IsEnabled = false;
        UpdateResendLinkText();
        _resendTimer.Start();
    }

    private void OnResendTimerTick(object? sender, EventArgs e)
    {
        _resendSecondsRemaining--;

        if (_resendSecondsRemaining <= 0)
        {
            _resendTimer.Stop();
            ResendOtpLink.IsEnabled = true;
            ResendOtpRun.Text = LocalizationService.Get("AUTH_LINK_RESEND_CODE");
        }
        else
        {
            UpdateResendLinkText();
        }
    }

    private void UpdateResendLinkText()
    {
        var template = LocalizationService.Get("AUTH_LINK_RESEND_CODE_COOLDOWN");
        ResendOtpRun.Text = string.Format(template, _resendSecondsRemaining);
    }

    private void ShowRegister_Click(object sender, RoutedEventArgs e) => SwitchToPanel(RegisterPanel);
    private void ShowLogin_Click(object sender, RoutedEventArgs e) => SwitchToPanel(LoginPanel);

    private void SwitchToPanel(StackPanel targetPanel)
    {
        LoginPanel.Visibility = Visibility.Collapsed;
        RegisterPanel.Visibility = Visibility.Collapsed;
        OtpPanel.Visibility = Visibility.Collapsed;

        targetPanel.Visibility = Visibility.Visible;
        StatusTextBlock.Text = string.Empty;
    }

    private async Task ProcessSuccessfulAuthAsync(LoginResponseDto result, bool rememberMe)
    {
        ApiService.Instance.SetTenantHeader(result.TenantId);
        ApiService.Instance.SetAuthToken(result.Token, rememberMe);

        if (Application.Current.MainWindow is MainWindow mainWindow)
        {
            await mainWindow.LoadSidebarSubscriptionAsync();
            mainWindow.NavigateToDefaultAvailablePage();
        }
        else
        {
            NavigationService?.Navigate(new DashboardPage());
        }
    }

    private void SetStatusKey(string keyOrMessage, Brush color)
    {
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = LocalizationService.Get(keyOrMessage);
    }

    private static string ExtractErrorCode(string rawContent)
    {
        if (string.IsNullOrWhiteSpace(rawContent))
            return "AUTH_FALLBACK_SERVER_ERROR";

        var trimmed = rawContent.Trim().Trim('"');

        if (!trimmed.StartsWith('{'))
            return trimmed;

        try
        {
            using var doc = JsonDocument.Parse(trimmed);
            var root = doc.RootElement;

            if (root.TryGetProperty(JSON_PROP_ERRORS, out var errorsElement) && errorsElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in errorsElement.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.Array && prop.Value.GetArrayLength() > 0)
                    {
                        var firstErr = prop.Value[0].GetString();
                        if (!string.IsNullOrWhiteSpace(firstErr))
                            return firstErr;
                    }
                }
            }

            if (root.TryGetProperty(JSON_PROP_DETAIL, out var detailEl) && detailEl.ValueKind == JsonValueKind.String)
            {
                var detail = detailEl.GetString();
                if (!string.IsNullOrWhiteSpace(detail))
                    return detail;
            }

            if (root.TryGetProperty(JSON_PROP_TITLE, out var titleEl) && titleEl.ValueKind == JsonValueKind.String)
            {
                var title = titleEl.GetString();
                if (!string.IsNullOrWhiteSpace(title))
                    return title;
            }
        }
        catch
        {
        }

        return trimmed;
    }

    private async Task ExecuteWithLockAsync(Func<Task> action)
    {
        try
        {
            IsEnabled = false;
            await action();
        }
        finally
        {
            IsEnabled = true;
        }
    }
}