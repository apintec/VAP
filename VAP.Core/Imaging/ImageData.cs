using System;
using System.Collections.Generic;

namespace VAP.Core.Imaging
{
    /// <summary>
    /// 视觉平台通用图像数据模型。
    /// </summary>
    public class ImageData
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public int Channels { get; set; } = 1;
        public int BitDepth { get; set; } = 8;
        public byte[] PixelData { get; set; } = new byte[0];
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string SourceCameraId { get; set; } = string.Empty;
        public Dictionary<string, object> Metadata { get; set; } = new Dictionary<string, object>();

        public int BytesPerSample => BitDepth > 8 ? 2 : 1;
        public int Stride => Width * Channels * BytesPerSample;
        public int DataSize => Stride * Height;
        public bool IsEmpty => PixelData.Length == 0 || Width == 0 || Height == 0;

        public static ImageData FromBytes(byte[] data, int width, int height, int channels = 1, string cameraId = "")
        {
            return new ImageData
            {
                PixelData = data,
                Width = width,
                Height = height,
                Channels = channels,
                SourceCameraId = cameraId,
                Timestamp = DateTime.Now
            };
        }

        public ImageData CreateSameSize()
        {
            return new ImageData
            {
                Width = Width,
                Height = Height,
                Channels = Channels,
                BitDepth = BitDepth,
                PixelData = new byte[DataSize],
                Timestamp = DateTime.Now
            };
        }

        public byte[] GetPixelData(int x, int y, int length)
        {
            var result = new byte[length];
            var offset = y * Stride + x * Channels * BytesPerSample;
            Array.Copy(PixelData, offset, result, 0, Math.Min(length, PixelData.Length - offset));
            return result;
        }

        public byte[] GetPixel(int x, int y)
        {
            var offset = y * Stride + x * Channels * BytesPerSample;
            var result = new byte[Channels * BytesPerSample];
            Array.Copy(PixelData, offset, result, 0, Math.Min(result.Length, PixelData.Length - offset));
            return result;
        }

        public ImageData Clone()
        {
            var copy = (ImageData)MemberwiseClone();
            copy.PixelData = (byte[])PixelData.Clone();
            copy.Metadata = new Dictionary<string, object>(Metadata);
            return copy;
        }

        public override string ToString()
        {
            return $"ImageData [{Width}x{Height}x{Channels}ch {BitDepth}bit cam={SourceCameraId} {Timestamp:HH:mm:ss.fff}]";
        }
    }
}
