using System.Text.Json;
using System.Text.Json.Serialization;

namespace VAP.Core.Solution;

/// <summary>统一的 JSON 序列化选项</summary>
public static class SolutionSerializerOptions
{
    public static readonly JsonSerializerOptions Default = new()
    {
        WriteIndented            = true,               // 人类可读
        PropertyNamingPolicy     = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition   = JsonIgnoreCondition.WhenWritingNull,
        Converters               = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        Encoder                  = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
}
