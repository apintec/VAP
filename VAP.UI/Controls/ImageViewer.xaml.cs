using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using VAP.Core.Imaging;

namespace VAP.UI.Controls;

/// <summary>
/// 图像显示控件：支持 8/16-bit 灰度、RGB 彩色；缩放/平移/十字线/ROI 绘制/检测叠加。
/// </summary>
public partial class ImageViewer : UserControl
{
    // ── 状态字段 ──────────────────────────────────────────────────

    private ImageData? _imageData;
    private bool       _isPanning;
    private bool       _isRoiDragging;
    private Point      _dragStart;       // 视口坐标
    private double     _panStartX, _panStartY;

    // ROI 绘制橡皮筋（视口坐标）
    private Point  _roiDragStart;

    // ── 公开属性 ──────────────────────────────────────────────────

    /// <summary>启用 ROI 绘制模式（左键拖拽 = 划 ROI；否则 = 平移）</summary>
    public bool IsRoiEnabled { get; set; } = false;

    /// <summary>ROI 区域变化时触发（图像像素坐标）</summary>
    public event EventHandler<RoiChangedEventArgs>? RoiChanged;

    // ── 构造 ──────────────────────────────────────────────────────

    public ImageViewer()
    {
        InitializeComponent();
        Loaded += (_, _) => FitToWindow();
    }

    // ── 公开 API ─────────────────────────────────────────────────

    /// <summary>设置并渲染新图像</summary>
    public void SetImage(ImageData img)
    {
        bool firstOrResized = _imageData == null
            || _imageData.Width  != img.Width
            || _imageData.Height != img.Height;

        _imageData       = img;
        MainImage.Source = CreateBitmapSource(img);

        SizeText.Text = $"{img.Width}×{img.Height}  {img.Channels}ch {img.BitDepth}bit";

        if (firstOrResized)
            FitToWindow();   // 首次或尺寸变化时自动适应窗口
        else
            UpdateOverlayStrokeThickness();
    }

    /// <summary>适合窗口（Fit-to-Window）</summary>
    public void FitToWindow()
    {
        if (_imageData == null || _imageData.IsEmpty) return;
        var vpW = ViewportGrid.ActualWidth;
        var vpH = ViewportGrid.ActualHeight;
        if (vpW <= 0 || vpH <= 0) return;

        double scaleX = vpW / _imageData.Width;
        double scaleY = vpH / _imageData.Height;
        double scale  = Math.Min(scaleX, scaleY);

        ScaleT.ScaleX = scale;
        ScaleT.ScaleY = scale;
        TransT.X = (vpW - _imageData.Width  * scale) / 2.0;
        TransT.Y = (vpH - _imageData.Height * scale) / 2.0;

        UpdateZoomText();
        UpdateOverlayStrokeThickness();
    }

    /// <summary>1:1 实际尺寸</summary>
    public void ZoomToActual()
    {
        if (_imageData == null || _imageData.IsEmpty) return;
        ApplyZoom(1.0,
            new Point(ViewportGrid.ActualWidth  / 2,
                      ViewportGrid.ActualHeight / 2));
    }

    /// <summary>设置叠加项列表</summary>
    public void SetOverlays(IEnumerable<OverlayItem> items)
    {
        OverlayCanvas.Children.Clear();
        foreach (var item in items)
            DrawOverlayItem(item);
    }

    /// <summary>清空叠加层</summary>
    public void ClearOverlays() => OverlayCanvas.Children.Clear();

    // ── 缩放 ─────────────────────────────────────────────────────

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        double factor = e.Delta > 0 ? 1.15 : 1.0 / 1.15;
        var mousePos  = e.GetPosition(ViewportGrid);
        ApplyZoom(ScaleT.ScaleX * factor, mousePos);
        e.Handled = true;
    }

    private void ApplyZoom(double newScale, Point viewportAnchor)
    {
        newScale = Math.Clamp(newScale, 0.02, 64.0);

        // 以 viewportAnchor 为中心缩放：保持该点下的图像像素不动
        double imgX = (viewportAnchor.X - TransT.X) / ScaleT.ScaleX;
        double imgY = (viewportAnchor.Y - TransT.Y) / ScaleT.ScaleY;

        ScaleT.ScaleX = newScale;
        ScaleT.ScaleY = newScale;
        TransT.X = viewportAnchor.X - imgX * newScale;
        TransT.Y = viewportAnchor.Y - imgY * newScale;

        UpdateZoomText();
        UpdateOverlayStrokeThickness();
    }

    // ── 平移 & ROI 拖拽 ──────────────────────────────────────────

    private void OnMouseLeftDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(ViewportGrid);
        ViewportGrid.CaptureMouse();

        if (IsRoiEnabled)
        {
            _isRoiDragging = true;
            _roiDragStart  = _dragStart;
            RoiRubber.Visibility = Visibility.Visible;
            UpdateRoiRubber(_dragStart, _dragStart);
        }
        else
        {
            _isPanning  = true;
            _panStartX  = TransT.X;
            _panStartY  = TransT.Y;
        }
        e.Handled = true;
    }

    private void OnMouseLeftUp(object sender, MouseButtonEventArgs e)
    {
        ViewportGrid.ReleaseMouseCapture();

        if (_isRoiDragging)
        {
            _isRoiDragging = false;
            RoiRubber.Visibility = Visibility.Collapsed;
            var roi = RubberToImageRect(_roiDragStart, e.GetPosition(ViewportGrid));
            if (roi.Width > 1 && roi.Height > 1)
                RoiChanged?.Invoke(this, new RoiChangedEventArgs(roi));
        }
        _isPanning = false;
        e.Handled  = true;
    }

    private void OnMouseRightDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(ViewportGrid);
        _panStartX = TransT.X;
        _panStartY = TransT.Y;
        _isPanning = true;
        ViewportGrid.CaptureMouse();
        e.Handled = true;
    }

    private void OnMouseRightUp(object sender, MouseButtonEventArgs e)
    {
        _isPanning = false;
        ViewportGrid.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        var pos = e.GetPosition(ViewportGrid);

        // 十字线
        UpdateCrosshair(pos);

        // 坐标信息
        UpdateCoordText(pos);

        // 平移
        if (_isPanning)
        {
            TransT.X = _panStartX + (pos.X - _dragStart.X);
            TransT.Y = _panStartY + (pos.Y - _dragStart.Y);
        }

        // ROI 橡皮筋
        if (_isRoiDragging)
            UpdateRoiRubber(_roiDragStart, pos);
    }

    private void OnMouseLeave(object sender, MouseEventArgs e)
    {
        CrossH.Visibility = Visibility.Collapsed;
        CrossV.Visibility = Visibility.Collapsed;
        CoordText.Text    = "X:— Y:—  Val:—";
    }

    // ── 十字线 ───────────────────────────────────────────────────

    private void UpdateCrosshair(Point viewportPos)
    {
        var vpW = ViewportGrid.ActualWidth;
        var vpH = ViewportGrid.ActualHeight;

        CrossH.X1 = 0;   CrossH.X2 = vpW;
        CrossH.Y1 = viewportPos.Y; CrossH.Y2 = viewportPos.Y;

        CrossV.X1 = viewportPos.X; CrossV.X2 = viewportPos.X;
        CrossV.Y1 = 0;   CrossV.Y2 = vpH;

        CrossH.Visibility = Visibility.Visible;
        CrossV.Visibility = Visibility.Visible;
    }

    // ── 坐标 / 像素值 ────────────────────────────────────────────

    private void UpdateCoordText(Point viewportPos)
    {
        if (_imageData == null || _imageData.IsEmpty)
        {
            CoordText.Text = "X:— Y:—  Val:—";
            return;
        }

        int ix = (int)((viewportPos.X - TransT.X) / ScaleT.ScaleX);
        int iy = (int)((viewportPos.Y - TransT.Y) / ScaleT.ScaleY);

        if (ix < 0 || iy < 0 || ix >= _imageData.Width || iy >= _imageData.Height)
        {
            CoordText.Text = "X:— Y:—  Val:—";
            return;
        }

        var span   = _imageData.GetPixel(ix, iy);
        string val = _imageData.Channels == 1
            ? $"{ReadSample(span, 0, _imageData.BitDepth)}"
            : $"R{ReadSample(span, 0, _imageData.BitDepth)} G{ReadSample(span, 1, _imageData.BitDepth)} B{ReadSample(span, 2, _imageData.BitDepth)}";

        CoordText.Text = $"X:{ix,5} Y:{iy,5}  Val:{val}";
    }

    private static int ReadSample(ReadOnlySpan<byte> span, int channel, int bitDepth)
    {
        int off = channel * (bitDepth > 8 ? 2 : 1);
        if (bitDepth > 8) return span[off] | (span[off + 1] << 8);
        return span[off];
    }

    // ── ROI 橡皮筋 ───────────────────────────────────────────────

    private void UpdateRoiRubber(Point start, Point end)
    {
        double left   = Math.Min(start.X, end.X);
        double top    = Math.Min(start.Y, end.Y);
        double width  = Math.Abs(end.X - start.X);
        double height = Math.Abs(end.Y - start.Y);

        Canvas.SetLeft(RoiRubber, left);
        Canvas.SetTop (RoiRubber, top);
        RoiRubber.Width  = width;
        RoiRubber.Height = height;
    }

    private Rect RubberToImageRect(Point vpStart, Point vpEnd)
    {
        double x1 = (Math.Min(vpStart.X, vpEnd.X) - TransT.X) / ScaleT.ScaleX;
        double y1 = (Math.Min(vpStart.Y, vpEnd.Y) - TransT.Y) / ScaleT.ScaleY;
        double x2 = (Math.Max(vpStart.X, vpEnd.X) - TransT.X) / ScaleT.ScaleX;
        double y2 = (Math.Max(vpStart.Y, vpEnd.Y) - TransT.Y) / ScaleT.ScaleY;
        return new Rect(new Point(x1, y1), new Point(x2, y2));
    }

    // ── 叠加层绘制 ───────────────────────────────────────────────

    private void DrawOverlayItem(OverlayItem item)
    {
        var brush = new SolidColorBrush(item.EffectiveColor);
        double thick = item.StrokeThickness / ScaleT.ScaleX;   // 屏幕 1px ~ thick 图像单位

        switch (item.Shape)
        {
            case OverlayShape.Rectangle:
            {
                var rect = new Rectangle
                {
                    Width           = item.Bounds.Width,
                    Height          = item.Bounds.Height,
                    Stroke          = brush,
                    StrokeThickness = thick,
                    Fill            = Brushes.Transparent
                };
                Canvas.SetLeft(rect, item.Bounds.Left);
                Canvas.SetTop (rect, item.Bounds.Top);
                OverlayCanvas.Children.Add(rect);
                break;
            }
            case OverlayShape.Ellipse:
            {
                var ellipse = new Ellipse
                {
                    Width           = item.Bounds.Width,
                    Height          = item.Bounds.Height,
                    Stroke          = brush,
                    StrokeThickness = thick,
                    Fill            = Brushes.Transparent
                };
                Canvas.SetLeft(ellipse, item.Bounds.Left);
                Canvas.SetTop (ellipse, item.Bounds.Top);
                OverlayCanvas.Children.Add(ellipse);
                break;
            }
            case OverlayShape.Cross:
            {
                double cx = item.Bounds.X + item.Bounds.Width  / 2;
                double cy = item.Bounds.Y + item.Bounds.Height / 2;
                double r  = Math.Min(item.Bounds.Width, item.Bounds.Height) / 2;

                AddLine(cx - r, cy, cx + r, cy, brush, thick);
                AddLine(cx, cy - r, cx, cy + r, brush, thick);
                break;
            }
            case OverlayShape.Line:
            {
                AddLine(item.Bounds.Left,  item.Bounds.Top,
                        item.Bounds.Right, item.Bounds.Bottom, brush, thick);
                break;
            }
        }

        // 标签文字
        if (!string.IsNullOrEmpty(item.Label))
        {
            string text = item.Score >= 0
                ? $"{item.Label} {item.Score:P0}"
                : item.Label;

            var tb = new TextBlock
            {
                Text       = text,
                Foreground = brush,
                FontSize   = 12.0 / ScaleT.ScaleX,   // 屏幕约 12px
                Background = new SolidColorBrush(Color.FromArgb(140, 0, 0, 0))
            };
            Canvas.SetLeft(tb, item.Bounds.Left);
            Canvas.SetTop (tb, item.Bounds.Top - 14.0 / ScaleT.ScaleX);
            OverlayCanvas.Children.Add(tb);
        }
    }

    private void AddLine(double x1, double y1, double x2, double y2,
                         Brush stroke, double thickness)
    {
        var line = new Line
        {
            X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
            Stroke          = stroke,
            StrokeThickness = thickness
        };
        OverlayCanvas.Children.Add(line);
    }

    /// <summary>缩放改变后更新已绘叠加层的线宽（保持屏幕 1px 粗细）</summary>
    private void UpdateOverlayStrokeThickness()
    {
        double invScale = 1.0 / ScaleT.ScaleX;
        foreach (UIElement child in OverlayCanvas.Children)
        {
            switch (child)
            {
                case Shape s:        s.StrokeThickness = invScale * 1.5; break;
                case TextBlock tb:   tb.FontSize        = invScale * 12;  break;
            }
        }
    }

    // ── 缩放文字 ─────────────────────────────────────────────────

    private void UpdateZoomText()
        => ZoomText.Text = $"{ScaleT.ScaleX * 100:F0}%";

    // ── BitmapSource 创建 ─────────────────────────────────────────

    private static BitmapSource CreateBitmapSource(ImageData img)
    {
        PixelFormat fmt;
        int         stride;

        if (img.Channels == 3)
        {
            fmt    = PixelFormats.Rgb24;
            stride = img.Width * 3;
        }
        else if (img.BitDepth > 8)
        {
            fmt    = PixelFormats.Gray16;
            stride = img.Width * 2;
        }
        else
        {
            fmt    = PixelFormats.Gray8;
            stride = img.Width;
        }

        var bmp = BitmapSource.Create(
            img.Width, img.Height,
            96, 96,
            fmt, null,
            img.PixelData, stride);
        bmp.Freeze();
        return bmp;
    }
}
