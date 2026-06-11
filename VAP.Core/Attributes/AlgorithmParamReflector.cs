using System;
using System.Collections.Generic;
using System.Reflection;
using VAP.Core.Interfaces;

namespace VAP.Core.Attributes
{
    /// <summary>
    /// 算法参数反射器 — 通过反射从算法类中提取参数元数据。
    /// </summary>
    public static class AlgorithmParamReflector
    {
    /// <summary>
    /// 从算法类中提取所有标记了 [AlgorithmParam] 的属性/字段。
    /// </summary>
    public static IReadOnlyList<AlgorithmParamInfo> GetParams<T>() where T : class
        => GetParams(typeof(T));

    /// <summary>
    /// 从算法类型中提取所有标记了 [AlgorithmParam] 的属性/字段。
    /// </summary>
    public static IReadOnlyList<AlgorithmParamInfo> GetParams(Type algorithmType)
        {
            var result = new List<AlgorithmParamInfo>();

            // 获取所有属性
            var properties = algorithmType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var prop in properties)
            {
                var attr = prop.GetCustomAttribute<AlgorithmParamAttribute>();
                if (attr != null)
                    result.Add(CreateInfo(prop.Name, prop.PropertyType, attr));
            }

            // 获取所有字段
            var fields = algorithmType.GetFields(BindingFlags.Public | BindingFlags.Instance);
            foreach (var field in fields)
            {
                var attr = field.GetCustomAttribute<AlgorithmParamAttribute>();
                if (attr != null)
                    result.Add(CreateInfo(field.Name, field.FieldType, attr));
            }

            return result;
        }

        /// <summary>
        /// 从算法实例中提取当前参数值。
        /// </summary>
        public static Dictionary<string, object> GetParamValues(object algorithm)
        {
            var result = new Dictionary<string, object>();
            var type = algorithm.GetType();

            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var prop in properties)
            {
                var attr = prop.GetCustomAttribute<AlgorithmParamAttribute>();
                if (attr != null)
                {
                    var value = prop.GetValue(algorithm);
                    if (value != null)
                        result[attr.Key] = value;
                }
            }

            var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
            foreach (var field in fields)
            {
                var attr = field.GetCustomAttribute<AlgorithmParamAttribute>();
                if (attr != null)
                {
                    var value = field.GetValue(algorithm);
                    if (value != null)
                        result[attr.Key] = value;
                }
            }

            return result;
        }

        /// <summary>
        /// 将参数字典应用到算法实例（通过反射设置属性/字段值）。
        /// </summary>
        public static void ApplyParams(object algorithm, Dictionary<string, object> parameters)
        {
            var type = algorithm.GetType();

            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var prop in properties)
            {
                var attr = prop.GetCustomAttribute<AlgorithmParamAttribute>();
                if (attr != null)
                {
                    object value;
                    if (parameters.TryGetValue(attr.Key, out value))
                    {
                        var converted = ConvertValue(value, prop.PropertyType);
                        if (converted != null)
                            prop.SetValue(algorithm, converted);
                    }
                }
            }

            var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
            foreach (var field in fields)
            {
                var attr = field.GetCustomAttribute<AlgorithmParamAttribute>();
                if (attr != null)
                {
                    object value;
                    if (parameters.TryGetValue(attr.Key, out value))
                    {
                        var converted = ConvertValue(value, field.FieldType);
                        if (converted != null)
                            field.SetValue(algorithm, converted);
                    }
                }
            }
        }

        // ── 辅助方法 ─────────────────────────────────────────────────

        private static AlgorithmParamInfo CreateInfo(string memberName, Type memberType, AlgorithmParamAttribute attr)
        {
            var paramType = attr.ParamType == ParamType.Auto ? InferType(memberType) : attr.ParamType;
            var defaultValue = attr.Default ?? GetDefaultValue(memberType);

            return new AlgorithmParamInfo
            {
                Key = attr.Key,
                DisplayName = attr.DisplayName,
                Description = attr.Description,
                ParamType = paramType,
                Default = defaultValue,
                Min = attr.Min,
                Max = attr.Max,
                Step = attr.Step,
                Options = attr.Options,
                Required = attr.Required,
                MemberName = memberName
            };
        }

        private static ParamType InferType(Type type)
        {
            if (type == typeof(double) || type == typeof(float)) return ParamType.Double;
            if (type == typeof(int) || type == typeof(long)) return ParamType.Int;
            if (type == typeof(bool)) return ParamType.Bool;
            if (type == typeof(string)) return ParamType.String;
            return ParamType.String;
        }

        private static object GetDefaultValue(Type type)
        {
            if (type == typeof(double)) return 0.0;
            if (type == typeof(float)) return 0.0f;
            if (type == typeof(int)) return 0;
            if (type == typeof(long)) return 0L;
            if (type == typeof(bool)) return false;
            if (type == typeof(string)) return string.Empty;
            return null;
        }

        private static object ConvertValue(object value, Type targetType)
        {
            try
            {
                if (targetType == typeof(double))
                    return Convert.ToDouble(value);
                if (targetType == typeof(float))
                    return Convert.ToSingle(value);
                if (targetType == typeof(int))
                    return Convert.ToInt32(value);
                if (targetType == typeof(long))
                    return Convert.ToInt64(value);
                if (targetType == typeof(bool))
                    return Convert.ToBoolean(value);
                if (targetType == typeof(string))
                    return value?.ToString() ?? string.Empty;
                return value;
            }
            catch
            {
                return null;
            }
        }
    }

    /// <summary>算法参数元数据</summary>
    public sealed class AlgorithmParamInfo
    {
        public string Key { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ParamType ParamType { get; set; }
        public object Default { get; set; }
        public double Min { get; set; }
        public double Max { get; set; }
        public double Step { get; set; }
        public string[] Options { get; set; }
        public bool Required { get; set; }
        public string MemberName { get; set; } = string.Empty;
    }
}
