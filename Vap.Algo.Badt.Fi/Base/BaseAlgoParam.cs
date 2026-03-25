using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Vap.Algo.Badt.Fi.Attributes;

namespace Vap.Algo.Badt.Fi.Base
{
    public class BaseAlgoParam
    {
        // 属性：通过反射可读取其 Remark 元数据
        [Remark("启用开关", true, "是否开启检测")]
        public bool EnableDetect { get; set; } = false;

        [Remark("模型路径", true, "检测模型文件的本地路径")]
        public string ModelPath { get; set; } = string.Empty;

        [DoubleNumeric("图像X分辨率(um/pixel)", true, 1, 100, 0.01, "当前相机X方向分辨率")]
        public double ResolutionX { get; set; } = 15;

        [DoubleNumeric("图像Y分辨率(um/pixel)", true, 1, 100, 0.01, "当前相机Y方向分辨率")]
        public double ResolutionY { get; set; } = 15;

    }
}