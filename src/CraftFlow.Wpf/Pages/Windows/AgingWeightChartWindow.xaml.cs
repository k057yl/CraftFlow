using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Windows;

public sealed record WeightChartSample(DateTime RecordedAt, decimal WeightKg);

public partial class AgingWeightChartWindow : Window
{
    private const string KEY_HEADER_FMT = "AGING_CHART_HEADER_FMT";
    private const string KEY_WEIGHT_FMT = "AGING_CHART_WEIGHT_FMT";
    private const string KEY_LOSS_FMT = "AGING_CHART_LOSS_FMT";
    private const string KEY_DAYS_FMT = "AGING_CHART_DAYS_FMT";
    private const string KEY_DAY_LABEL_FMT = "AGING_CHART_DAY_LABEL_FMT";
    private const string KEY_TOOLTIP_DAY_FMT = "AGING_CHART_TOOLTIP_DAY_FMT";
    private const string KEY_TOOLTIP_WEIGHT_FMT = "AGING_CHART_TOOLTIP_WEIGHT_FMT";
    private const string KEY_SUBTITLE_POINTS_FMT = "AGING_CHART_SUBTITLE_POINTS_FMT";
    private const string KEY_SUBTITLE_NO_POINTS = "AGING_CHART_SUBTITLE_NO_POINTS";
    private const string KEY_UNIT_KG = "UI_UNIT_KG";

    private const string RES_ACCENT_BRUSH = "AccentBrush";
    private const string RES_BORDER_BRUSH = "BorderBrush";
    private const string RES_FOREGROUND_BRUSH = "AppForegroundBrush";
    private const string RES_CARD_BG_BRUSH = "CardBackgroundBrush";

    private const double PAD_LEFT = 58.0;
    private const double PAD_RIGHT = 28.0;
    private const double PAD_TOP = 20.0;
    private const double PAD_BOTTOM = 34.0;
    private const int GRID_ROWS = 4;

    private sealed record PlotPoint(int DayIndex, DateTime Date, decimal WeightKg);

    private readonly List<PlotPoint> _points = [];
    private readonly decimal _initialWeightKg;
    private readonly string _kgUnit;

    public AgingWeightChartWindow(
        string batchNumber,
        string chamberName,
        decimal initialWeightKg,
        int daysInChamber,
        IReadOnlyList<WeightChartSample> samples)
    {
        InitializeComponent();

        _initialWeightKg = initialWeightKg;
        _kgUnit = Get(KEY_UNIT_KG);

        HeaderTitleTextBlock.Text = string.Format(CultureInfo.CurrentCulture, Get(KEY_HEADER_FMT), batchNumber, chamberName);

        var orderedSamples = samples
            .Where(s => s.WeightKg > 0)
            .OrderBy(s => s.RecordedAt)
            .ToList();

        var startDate = orderedSamples.Count > 0
            ? orderedSamples[0].RecordedAt.ToLocalTime().Date.AddDays(-Math.Max(0, daysInChamber))
            : DateTime.Today.AddDays(-Math.Max(0, daysInChamber));

        if (orderedSamples.Count > 0 && daysInChamber <= 0)
        {
            startDate = orderedSamples[0].RecordedAt.ToLocalTime().Date;
        }

        _points.Add(new PlotPoint(0, startDate, initialWeightKg));

        foreach (var s in orderedSamples)
        {
            int day = Math.Max(0, (int)(s.RecordedAt.ToLocalTime().Date - startDate).TotalDays);
            if (day == 0 && _points.Count == 1 && orderedSamples.Count == 1 && daysInChamber > 0)
            {
                day = daysInChamber;
            }

            if (_points[^1].DayIndex == day)
            {
                _points[^1] = new PlotPoint(day, s.RecordedAt.ToLocalTime(), s.WeightKg);
            }
            else
            {
                _points.Add(new PlotPoint(day, s.RecordedAt.ToLocalTime(), s.WeightKg));
            }
        }

        decimal currentWeight = _points[^1].WeightKg;
        decimal lossPct = initialWeightKg > 0
            ? Math.Max(0m, ((initialWeightKg - currentWeight) / initialWeightKg) * 100m)
            : 0m;

        var weightFmt = Get(KEY_WEIGHT_FMT);
        InitialWeightTextBlock.Text = string.Format(CultureInfo.CurrentCulture, weightFmt, initialWeightKg, _kgUnit);
        CurrentWeightTextBlock.Text = string.Format(CultureInfo.CurrentCulture, weightFmt, currentWeight, _kgUnit);
        WeightLossTextBlock.Text = string.Format(CultureInfo.CurrentCulture, Get(KEY_LOSS_FMT), lossPct);
        AgingDaysTextBlock.Text = string.Format(CultureInfo.CurrentCulture, Get(KEY_DAYS_FMT), Math.Max(daysInChamber, _points[^1].DayIndex));

        ChartSubtitleTextBlock.Text = orderedSamples.Count > 0
            ? string.Format(CultureInfo.CurrentCulture, Get(KEY_SUBTITLE_POINTS_FMT), orderedSamples.Count)
            : Get(KEY_SUBTITLE_NO_POINTS);
    }

    private void ChartCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RenderChart();
    }

    private void RenderChart()
    {
        ChartCanvas.Children.Clear();

        double width = ChartCanvas.ActualWidth;
        double height = ChartCanvas.ActualHeight;
        if (width <= PAD_LEFT + PAD_RIGHT + 20 || height <= PAD_TOP + PAD_BOTTOM + 20 || _points.Count == 0)
            return;

        double plotWidth = width - PAD_LEFT - PAD_RIGHT;
        double plotHeight = height - PAD_TOP - PAD_BOTTOM;

        var accentBrush = (Brush)FindResource(RES_ACCENT_BRUSH);
        var borderBrush = (Brush)FindResource(RES_BORDER_BRUSH);
        var fgBrush = (Brush)FindResource(RES_FOREGROUND_BRUSH);
        var cardBgBrush = (Brush)FindResource(RES_CARD_BG_BRUSH);

        var weightFmt = Get(KEY_WEIGHT_FMT);
        var dayLabelFmt = Get(KEY_DAY_LABEL_FMT);
        var tooltipDayFmt = Get(KEY_TOOLTIP_DAY_FMT);
        var tooltipWeightFmt = Get(KEY_TOOLTIP_WEIGHT_FMT);

        decimal minW = _points.Min(p => p.WeightKg);
        decimal maxW = _points.Max(p => p.WeightKg);
        decimal spread = maxW - minW;
        decimal paddingW = spread > 0 ? spread * 0.15m : Math.Max(0.2m, maxW * 0.05m);

        decimal yMin = Math.Max(0m, minW - paddingW);
        decimal yMax = maxW + paddingW;
        if (yMax <= yMin) yMax = yMin + 1m;

        int maxDay = Math.Max(1, _points.Max(p => p.DayIndex));

        for (int i = 0; i <= GRID_ROWS; i++)
        {
            double ratio = (double)i / GRID_ROWS;
            double y = PAD_TOP + plotHeight * ratio;
            decimal val = yMax - (yMax - yMin) * (decimal)ratio;

            var gridLine = new Line
            {
                X1 = PAD_LEFT,
                X2 = PAD_LEFT + plotWidth,
                Y1 = y,
                Y2 = y,
                Stroke = borderBrush,
                StrokeThickness = 1,
                StrokeDashArray = [3, 3],
                Opacity = 0.65
            };
            ChartCanvas.Children.Add(gridLine);

            var yLabel = new TextBlock
            {
                Text = string.Format(CultureInfo.CurrentCulture, weightFmt, val, _kgUnit),
                FontSize = 10.5,
                Foreground = fgBrush,
                Opacity = 0.65,
                Width = PAD_LEFT - 10,
                TextAlignment = TextAlignment.Right
            };
            Canvas.SetLeft(yLabel, 0);
            Canvas.SetTop(yLabel, y - 7);
            ChartCanvas.Children.Add(yLabel);
        }

        var coords = new List<(Point Pos, PlotPoint Data)>();
        for (int i = 0; i < _points.Count; i++)
        {
            var pt = _points[i];
            double xRatio = _points.Count == 1 ? 0.0 : (double)pt.DayIndex / maxDay;
            double yRatio = (double)((yMax - pt.WeightKg) / (yMax - yMin));

            double x = PAD_LEFT + xRatio * plotWidth;
            double y = PAD_TOP + yRatio * plotHeight;
            coords.Add((new Point(x, y), pt));
        }

        var hoverLine = new Line
        {
            Y1 = PAD_TOP,
            Y2 = PAD_TOP + plotHeight,
            Stroke = borderBrush,
            StrokeThickness = 1,
            Visibility = Visibility.Collapsed
        };
        ChartCanvas.Children.Add(hoverLine);

        var tooltipTitle = new TextBlock { FontSize = 11, FontWeight = FontWeights.Bold, Foreground = fgBrush };
        var tooltipDetail = new TextBlock { FontSize = 11, Foreground = accentBrush, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 2, 0, 0) };
        var tooltipPanel = new StackPanel();
        tooltipPanel.Children.Add(tooltipTitle);
        tooltipPanel.Children.Add(tooltipDetail);

        var tooltipCard = new Border
        {
            Background = cardBgBrush,
            BorderBrush = borderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 6, 10, 6),
            Child = tooltipPanel,
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false
        };
        Panel.SetZIndex(tooltipCard, 20);

        if (coords.Count > 1)
        {
            var polyline = new Polyline
            {
                Stroke = accentBrush,
                StrokeThickness = 2.2,
                Points = new PointCollection(coords.Select(c => c.Pos))
            };
            ChartCanvas.Children.Add(polyline);
        }

        foreach (var (pos, data) in coords)
        {
            var xLabel = new TextBlock
            {
                Text = string.Format(CultureInfo.CurrentCulture, dayLabelFmt, data.DayIndex),
                FontSize = 10.5,
                Foreground = fgBrush,
                Opacity = 0.65
            };
            Canvas.SetLeft(xLabel, pos.X - 18);
            Canvas.SetTop(xLabel, PAD_TOP + plotHeight + 10);
            ChartCanvas.Children.Add(xLabel);

            var dot = new Ellipse
            {
                Width = 9,
                Height = 9,
                Fill = accentBrush,
                Stroke = cardBgBrush,
                StrokeThickness = 2,
                Cursor = Cursors.Hand
            };
            Canvas.SetLeft(dot, pos.X - 4.5);
            Canvas.SetTop(dot, pos.Y - 4.5);

            dot.MouseEnter += (_, _) =>
            {
                decimal loss = _initialWeightKg > 0
                    ? Math.Max(0m, ((_initialWeightKg - data.WeightKg) / _initialWeightKg) * 100m)
                    : 0m;

                tooltipTitle.Text = string.Format(CultureInfo.CurrentCulture, tooltipDayFmt, data.DayIndex, data.Date);
                tooltipDetail.Text = string.Format(CultureInfo.CurrentCulture, tooltipWeightFmt, data.WeightKg, _kgUnit, loss);

                hoverLine.X1 = pos.X;
                hoverLine.X2 = pos.X;
                hoverLine.Visibility = Visibility.Visible;

                double tipX = pos.X + 12;
                if (tipX + 165 > width) tipX = pos.X - 175;
                double tipY = Math.Max(PAD_TOP, pos.Y - 44);

                Canvas.SetLeft(tooltipCard, tipX);
                Canvas.SetTop(tooltipCard, tipY);
                tooltipCard.Visibility = Visibility.Visible;
            };

            dot.MouseLeave += (_, _) =>
            {
                hoverLine.Visibility = Visibility.Collapsed;
                tooltipCard.Visibility = Visibility.Collapsed;
            };

            ChartCanvas.Children.Add(dot);
        }

        ChartCanvas.Children.Add(tooltipCard);
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}