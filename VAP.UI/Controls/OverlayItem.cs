using System.Windows;
using System.Windows.Media;

namespace VAP.UI.Controls;

/// <summary>叠加层图形形状</summary>
public enum OverlayShape { Rectangle, Ellipse, Line, Cross }

/// <summary>
/// 单个叠加项：检测框、标注文字、ROI 轮廓等。
/// 坐标均为图像像素坐标系。
/// </summary>
public sealed class OverlayItem
{
    /// <summary>包围矩形（像素坐标）</summary>
    public Rect   Bounds { get; init; }

    /// <summary>显示标签（可为空）</summary>
    public string Label  { get; init; } = string.Empty;

    /// <summary>绘制颜色（默认绿色）</summary>
    public Color  Color  { get; init; } = Colors.LimeGreen;

    /// <summary>置信度分数（0–1），&lt;0 表示不显示</summary>
    public double Score  { get; init; } = -1;

    /// <summary>是否为合格结果（影响颜色覆盖；IsOk=false 时用红色）</summary>
    public bool   IsOk   { get; init; } = true;

    /// <summary>图形形状</summary>
    public OverlayShape Shape { get; init; } = OverlayShape.Rectangle;

    /// <summary>线宽（像素，屏幕空间，不随缩放变化）</summary>
    public double StrokeThickness { get; init; } = 1.5;

    /// <summary>实际绘制颜色（IsOk=false 时强制红色）</summary>
    public Color EffectiveColor => IsOk ? Color : Colors.Red;
}

/// <summary>ROI 区域变化事件参数（图像像素坐标）</summary>
public sealed class RoiChangedEventArgs : EventArgs
{
    public Rect Roi { get; }
    public RoiChangedEventArgs(Rect roi) => Roi = roi;
}
