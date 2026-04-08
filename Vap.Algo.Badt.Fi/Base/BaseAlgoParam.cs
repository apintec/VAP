using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Mega.PropertyEditor.Attributes;
using PropertyChanged;

namespace Vap.Algo.Badt.Fi.Base
{
    [AddINotifyPropertyChangedInterface]
    public class BaseAlgoParam
    {
        // 属性：通过反射可读取其 Remark 元数据
        [PropertyEditor(DisplayName = "启用开关", TitleWidth = 120, Description = "是否开启检测", EditorType = EditorType.CheckBox)]
        [CheckBox()]
        public bool EnableDetect { get; set; } = false;

        
        [PropertyEditor(DisplayName = "模型路径", TitleWidth = 120, Description = "检测模型文件的本地路径", EditorType = EditorType.TextBox)]
        [TextBox(Watermark = "请输入模型文件路径")]
        public string ModelPath { get; set; } = string.Empty;

        [PropertyEditor(DisplayName = "图像X分辨率(um/pixel)", TitleWidth = 160, Description = "当前相机X方向分辨率", EditorType = EditorType.NumericUpDown)]
        [NumericUpDown(Minimum = 1, Maximum = 100, Increment = 0.01, Precision = 2)]
        public double ResolutionX { get; set; } = 15;

        [PropertyEditor(DisplayName = "图像Y分辨率(um/pixel)", TitleWidth = 160, Description = "当前相机Y方向分辨率", EditorType = EditorType.NumericUpDown)]
        [NumericUpDown(Minimum = 1, Maximum = 100, Increment = 0.01, Precision = 2)]
        public double ResolutionY { get; set; } = 15;

    }
}