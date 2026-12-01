using System.Windows;
using System.Windows.Controls;

namespace SkillFinder.Controls;

/// <summary>
/// 按可用宽度自动计算列数的网格面板：列宽均分铺满容器，避免右侧留白。
/// </summary>
public sealed class ResponsiveGrid : Panel
{
    public static readonly DependencyProperty MinItemWidthProperty =
        DependencyProperty.Register(nameof(MinItemWidth), typeof(double), typeof(ResponsiveGrid),
            new FrameworkPropertyMetadata(280.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty ItemHeightProperty =
        DependencyProperty.Register(nameof(ItemHeight), typeof(double), typeof(ResponsiveGrid),
            new FrameworkPropertyMetadata(160.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty GapProperty =
        DependencyProperty.Register(nameof(Gap), typeof(double), typeof(ResponsiveGrid),
            new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public double MinItemWidth
    {
        get => (double)GetValue(MinItemWidthProperty);
        set => SetValue(MinItemWidthProperty, value);
    }

    public double ItemHeight
    {
        get => (double)GetValue(ItemHeightProperty);
        set => SetValue(ItemHeightProperty, value);
    }

    public double Gap
    {
        get => (double)GetValue(GapProperty);
        set => SetValue(GapProperty, value);
    }

    private (int Cols, double ItemWidth) Calc(double width)
    {
        if (double.IsNaN(width) || double.IsInfinity(width) || width <= 0) width = MinItemWidth;
        var cols = Math.Max(1, (int)Math.Floor((width + Gap) / (MinItemWidth + Gap)));
        var itemWidth = Math.Max(1, (width - Gap * (cols - 1)) / cols);
        return (cols, itemWidth);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var (cols, itemWidth) = Calc(availableSize.Width);
        var rows = (int)Math.Ceiling(InternalChildren.Count / (double)cols);
        var h = rows * ItemHeight + Math.Max(0, rows - 1) * Gap;

        foreach (UIElement child in InternalChildren)
            child.Measure(new Size(itemWidth, ItemHeight));

        var w = double.IsInfinity(availableSize.Width) ? itemWidth : availableSize.Width;
        return new Size(w, h);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (cols, itemWidth) = Calc(finalSize.Width);
        for (var i = 0; i < InternalChildren.Count; i++)
        {
            var r = i / cols;
            var c = i % cols;
            InternalChildren[i].Arrange(new Rect(c * (itemWidth + Gap), r * (ItemHeight + Gap), itemWidth, ItemHeight));
        }
        return finalSize;
    }
}
