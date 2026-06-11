using System.Collections.Generic;
using VAP.Core.Imaging;

namespace VAP.Core.Models
{
    /// <summary>
    /// 算法执行上下文 — 携带待处理图像及运行参数。
    /// </summary>
    public class AlgorithmContext
    {
        /// <summary>待处理图像（核心输入）</summary>
        public ImageData Image { get; set; }

        /// <summary>算法运行参数（阈值、ROI、模式等）</summary>
        public Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();

        /// <summary>像素数据</summary>
        public byte[] PixelData => Image?.PixelData;

        /// <summary>图像宽度</summary>
        public int Width => Image?.Width ?? 0;

        /// <summary>图像高度</summary>
        public int Height => Image?.Height ?? 0;
    }
}
