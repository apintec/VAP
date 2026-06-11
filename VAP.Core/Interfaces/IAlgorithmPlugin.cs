using System;
using System.Collections.Generic;

namespace VAP.Core.Interfaces
{
    /// <summary>
    /// 算法插件接口。
    /// 实现此接口的插件可将算法 DLL 注册到算法工厂中。
    /// </summary>
    public interface IAlgorithmPlugin : IPlugin
    {
        /// <summary>本插件提供的算法列表</summary>
        IReadOnlyList<AlgorithmInfo> Algorithms { get; }

        /// <summary>根据算法 ID 创建算法实例</summary>
        IAlgorithm CreateAlgorithm(string algorithmId);
    }

    /// <summary>
    /// 算法元数据信息，用于 UI 展示和参数渲染。
    /// </summary>
    public class AlgorithmInfo
    {
        /// <summary>算法唯一标识（注册到工厂的 Key）</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>算法显示名称</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>算法功能描述</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>算法参数定义列表（供 UI 自动生成参数面板）</summary>
        public IReadOnlyList<AlgorithmParameter> Parameters { get; set; } = Array.Empty<AlgorithmParameter>();
    }

    /// <summary>
    /// 算法参数元数据定义。
    /// </summary>
    public class AlgorithmParameter
    {
        /// <summary>参数 Key</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>参数显示名称</summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>参数描述</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>参数类型</summary>
        public AlgorithmParamType ParamType { get; set; } = AlgorithmParamType.Double;

        /// <summary>默认值</summary>
        public object DefaultValue { get; set; }

        /// <summary>最小值</summary>
        public double? Min { get; set; }

        /// <summary>最大值</summary>
        public double? Max { get; set; }

        /// <summary>步进</summary>
        public double? Step { get; set; }

        /// <summary>枚举可选值列表</summary>
        public IReadOnlyList<string> Options { get; set; }

        /// <summary>是否必填</summary>
        public bool IsRequired { get; set; }
    }

    /// <summary>算法参数类型枚举</summary>
    public enum AlgorithmParamType
    {
        Double,
        Int,
        String,
        Bool,
        Enum,
        FilePath
    }
}
