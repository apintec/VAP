using System;

namespace VAP.Core.Attributes
{
    /// <summary>
    /// 算法参数特性 — 标记在算法类的属性或字段上，用于反射提取参数元数据。
    ///
    /// <para><b>使用示例：</b></para>
    /// <code>
    /// public class MyAlgorithm : IAlgorithm
    /// {
    ///     [AlgorithmParam("threshold", "亮度阈值", Min = 0, Max = 255, Default = 128)]
    ///     public double Threshold { get; set; }
    ///
    ///     [AlgorithmParam("mode", "检测模式", Options = new[] { "bright", "dark" })]
    ///     public string Mode { get; set; } = "bright";
    /// }
    /// </code>
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public sealed class AlgorithmParamAttribute : Attribute
    {
        /// <summary>参数 Key（对应字典中的键名）</summary>
        public string Key { get; }

        /// <summary>参数显示名称</summary>
        public string DisplayName { get; }

        /// <summary>参数描述</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>参数类型</summary>
        public ParamType ParamType { get; set; } = ParamType.Auto;

        /// <summary>默认值</summary>
        public object Default { get; set; }

        /// <summary>最小值</summary>
        public double Min { get; set; } = double.MinValue;

        /// <summary>最大值</summary>
        public double Max { get; set; } = double.MaxValue;

        /// <summary>步进</summary>
        public double Step { get; set; } = 1;

        /// <summary>枚举/下拉框可选值</summary>
        public string[] Options { get; set; }

        /// <summary>是否必填</summary>
        public bool Required { get; set; }

        public AlgorithmParamAttribute(string key, string displayName)
        {
            Key = key;
            DisplayName = displayName;
        }
    }

    /// <summary>参数类型枚举</summary>
    public enum ParamType
    {
        /// <summary>自动推断</summary>
        Auto,
        Double,
        Int,
        String,
        Bool,
        Enum,
        FilePath
    }
}
