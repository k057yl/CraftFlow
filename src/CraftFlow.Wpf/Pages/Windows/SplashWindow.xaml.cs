using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using CraftFlow.SharedKernel.Dtos.Analytics.Dashboard;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Services.Startup;

namespace CraftFlow.Wpf.Pages;

public partial class SplashWindow : Window
{
    private const string ORBIT_LOOP_STORYBOARD_KEY = "OrbitLoopStoryboard";
    private const string ORBIT_SLOGAN_PATTERN = "SYSTEM OVER CHAOS • TRUST THE PROCESS • ";
    private const string ORBIT_LETTER_COLOR_HEX = "#789EB5";
    private const string ORBIT_SEPARATOR_COLOR_HEX = "#3B6E8C";
    private const char ORBIT_SEPARATOR_CHAR = '•';

    private const string ERR_LOAD_FAILED = "ERR_LOAD_FAILED";
    private const string ERR_UNEXPECTED = "ERR_UNEXPECTED";
    private const string PERCENT_SUFFIX = "%";
    private const string STATUS_SEPARATOR = ": ";

    private const double ORBIT_CANVAS_SIZE = 138.0;
    private const double ORBIT_TEXT_RADIUS = 59.0;
    private const double ORBIT_CHAR_BOX_SIZE = 12.0;
    private const double ORBIT_CHAR_FONT_SIZE = 7.2;
    private const double FULL_CIRCLE_DEGREES = 360.0;
    private const double TOP_ANGLE_OFFSET_DEGREES = 90.0;

    private const int DELAY_ON_ERROR_MS = 2500;
    private const int DELAY_ON_COMPLETE_MS = 600;
    private const int ANIMATION_DURATION_MS = 400;
    private const int FADE_OUT_DURATION_MS = 250;
    private const int PROGRESS_ANIMATION_STEPS = 15;
    private const double MAX_PERCENT = 100.0;
    private const double PERCENT_EPSILON = 0.5;

    private readonly AppStartupService _startupService = new();
    private CancellationTokenSource? _progressCts;
    private Storyboard? _orbitLoopStoryboard;
    private double _currentPercent;

    public SplashWindow()
    {
        InitializeComponent();
        BuildOrbitSlogan();
        Loaded += OnSplashLoaded;
    }

    private void BuildOrbitSlogan()
    {
        double center = ORBIT_CANVAS_SIZE / 2.0;
        double halfBox = ORBIT_CHAR_BOX_SIZE / 2.0;
        double stepAngle = FULL_CIRCLE_DEGREES / ORBIT_SLOGAN_PATTERN.Length;

        var letterBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ORBIT_LETTER_COLOR_HEX));
        var separatorBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ORBIT_SEPARATOR_COLOR_HEX));

        for (int i = 0; i < ORBIT_SLOGAN_PATTERN.Length; i++)
        {
            char ch = ORBIT_SLOGAN_PATTERN[i];
            double angleDeg = i * stepAngle;
            double angleRad = (angleDeg - TOP_ANGLE_OFFSET_DEGREES) * Math.PI / 180.0;

            var charBlock = new TextBlock
            {
                Text = ch.ToString(),
                FontSize = ORBIT_CHAR_FONT_SIZE,
                FontWeight = FontWeights.Bold,
                Foreground = ch == ORBIT_SEPARATOR_CHAR ? separatorBrush : letterBrush,
                Width = ORBIT_CHAR_BOX_SIZE,
                Height = ORBIT_CHAR_BOX_SIZE,
                TextAlignment = TextAlignment.Center,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform(angleDeg)
            };

            double x = center + ORBIT_TEXT_RADIUS * Math.Cos(angleRad) - halfBox;
            double y = center + ORBIT_TEXT_RADIUS * Math.Sin(angleRad) - halfBox;

            Canvas.SetLeft(charBlock, x);
            Canvas.SetTop(charBlock, y);
            StampOrbitCanvas.Children.Add(charBlock);
        }
    }

    private async void OnSplashLoaded(object sender, RoutedEventArgs e)
    {
        _orbitLoopStoryboard = TryFindResource(ORBIT_LOOP_STORYBOARD_KEY) as Storyboard;
        _orbitLoopStoryboard?.Begin(this, true);

        try
        {
            var progress = new Progress<StartupProgress>(p =>
            {
                AnimateProgress(p.Percent);
                StatusTextBlock.Text = p.Description;
            });

            var result = await _startupService.RunAsync(progress);

            if (result.ResultType == StartupResultType.CriticalError)
            {
                _orbitLoopStoryboard?.Stop(this);
                StatusTextBlock.Text = $"{LocalizationService.Get(ERR_LOAD_FAILED)}{STATUS_SEPARATOR}{result.ErrorMessage}";
                StatusTextBlock.Foreground = Brushes.Red;
                await Task.Delay(DELAY_ON_ERROR_MS);

                Application.Current.Shutdown();
                return;
            }

            AnimateProgress((int)MAX_PERCENT);
            await Task.Delay(DELAY_ON_COMPLETE_MS);

            OpenMainApp(result);
        }
        catch (Exception ex)
        {
            _orbitLoopStoryboard?.Stop(this);
            StatusTextBlock.Text = $"{LocalizationService.Get(ERR_UNEXPECTED)}{STATUS_SEPARATOR}{ex.Message}";
            StatusTextBlock.Foreground = Brushes.Red;
            await Task.Delay(DELAY_ON_ERROR_MS);

            Application.Current.Shutdown();
        }
    }

    private async void AnimateProgress(int targetPercent)
    {
        _progressCts?.Cancel();
        _progressCts = new CancellationTokenSource();
        var token = _progressCts.Token;

        double startPercent = _currentPercent;
        if (Math.Abs(startPercent - targetPercent) < PERCENT_EPSILON) return;

        double trackWidth = ProgressTrackBorder.ActualWidth;
        double targetWidth = trackWidth > 0
            ? trackWidth * (targetPercent / MAX_PERCENT)
            : 0;

        var widthAnimation = new DoubleAnimation
        {
            From = ProgressFillBorder.ActualWidth,
            To = targetWidth,
            Duration = TimeSpan.FromMilliseconds(ANIMATION_DURATION_MS),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };

        ProgressFillBorder.BeginAnimation(WidthProperty, widthAnimation);

        try
        {
            int stepDelay = ANIMATION_DURATION_MS / PROGRESS_ANIMATION_STEPS;

            for (int i = 1; i <= PROGRESS_ANIMATION_STEPS; i++)
            {
                await Task.Delay(stepDelay, token);

                _currentPercent = startPercent + (targetPercent - startPercent) * (i / (double)PROGRESS_ANIMATION_STEPS);
                PercentTextBlock.Text = $"{Math.Round(_currentPercent)}{PERCENT_SUFFIX}";
            }

            _currentPercent = targetPercent;
            PercentTextBlock.Text = $"{targetPercent}{PERCENT_SUFFIX}";
        }
        catch (TaskCanceledException)
        {
        }
    }

    private void OpenMainApp(StartupResult result)
    {
        var summary = result.InitialData as DashboardSummaryDto;

        var mainWindow = new MainWindow(summary);

        if (result.ResultType != StartupResultType.Success)
        {
            mainWindow.NavigateToAuth();
        }

        mainWindow.Loaded += async (s, e) =>
        {
            Application.Current.MainWindow = mainWindow;
            Application.Current.ShutdownMode = ShutdownMode.OnMainWindowClose;

            var fadeOut = new DoubleAnimation
            {
                From = 1.0,
                To = 0.0,
                Duration = TimeSpan.FromMilliseconds(FADE_OUT_DURATION_MS),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };

            RootCard.BeginAnimation(OpacityProperty, fadeOut);
            await Task.Delay(FADE_OUT_DURATION_MS);

            Close();
        };

        mainWindow.Show();
    }
}