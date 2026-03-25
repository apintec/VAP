namespace Vap.Algo.Badt.Fi.Common
{
    /// <summary>像素坐标矩形（整数）</summary>
    public class NRect
    {
        public int LeftTopX     { get; set; } = -1;
        public int LeftTopY     { get; set; } = -1;
        public int RightBottomX { get; set; } = -1;
        public int RightBottomY { get; set; } = -1;

        public int Width  => RightBottomX - LeftTopX;
        public int Height => RightBottomY - LeftTopY;

        public bool IsEmpty =>
            !(LeftTopX >= 0 && LeftTopY >= 0 &&
              RightBottomX > LeftTopX &&
              RightBottomY > LeftTopY);
    }

    /// <summary>ROI 矩形（浮点，支持亚像素/物理坐标）</summary>
    public class ROIRect
    {
        public double LeftTopX     { get; set; } = -1;
        public double LeftTopY     { get; set; } = -1;
        public double RightBottomX { get; set; } = -1;
        public double RightBottomY { get; set; } = -1;

        public double Width   => RightBottomX - LeftTopX;
        public double Height  => RightBottomY - LeftTopY;
        public double Area    => Width * Height;
        public double CenterX => 0.5 * (LeftTopX + RightBottomX);
        public double CenterY => 0.5 * (LeftTopY + RightBottomY);

        public bool IsEmpty =>
            !(LeftTopX >= 0 && LeftTopY >= 0 &&
              RightBottomX > LeftTopX &&
              RightBottomY > LeftTopY);

        public bool IsValid => RightBottomX > LeftTopX && RightBottomY > LeftTopY;
    }
}
