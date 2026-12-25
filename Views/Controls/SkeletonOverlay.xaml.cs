using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace StockManagement.Desktop.Views.Controls;

public partial class SkeletonOverlay : UserControl
{
    public static readonly DependencyProperty ShimmerOpacityProperty =
        DependencyProperty.Register(
            nameof(ShimmerOpacity),
            typeof(double),
            typeof(SkeletonOverlay),
            new PropertyMetadata(1.0));

    public double ShimmerOpacity
    {
        get => (double)GetValue(ShimmerOpacityProperty);
        set => SetValue(ShimmerOpacityProperty, value);
    }

    public bool ShowKpis
    {
        get => KpiRow.Visibility == Visibility.Visible;
        set => KpiRow.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
    }

    public int RowCount
    {
        get => _rowCount;
        set
        {
            _rowCount = Math.Max(1, value);
            RowsHost.ItemsSource = Enumerable.Range(0, _rowCount).ToList();
        }
    }
    private int _rowCount = 7;

    public SkeletonOverlay()
    {
        InitializeComponent();
        RowsHost.ItemsSource = Enumerable.Range(0, _rowCount).ToList();
        IsVisibleChanged += (_, _) => UpdateShimmerState();
    }

    private void UpdateShimmerState()
    {
        if (IsVisible)
        {
            var anim = new DoubleAnimation(1.0, 0.38, TimeSpan.FromSeconds(0.65))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            BeginAnimation(ShimmerOpacityProperty, anim);
        }
        else
        {
            BeginAnimation(ShimmerOpacityProperty, null);
        }
    }

    public void Show() => Visibility = Visibility.Visible;
    public void Hide() => Visibility = Visibility.Collapsed;
}
