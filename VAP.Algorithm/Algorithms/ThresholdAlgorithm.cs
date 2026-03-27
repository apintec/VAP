using VAP.Core.Interfaces;
using VAP.Core.Models;

namespace VAP.Algorithm.Algorithms;

/// <summary>
/// 全局亮度阈值检测算法。
/// 计算图像的平均灰度值，并与参数中的阈值比较。
///
/// <para><b>注册 ID:</b> <c>threshold</c></para>
///
/// <para><b>参数（AlgorithmEntry.Params）:</b></para>
/// <list type="table">
///   <item><term>threshold</term><description>亮度阈值 [0–255]，默认 128</description></item>
///   <item><term>mode</term>
///     <description>
///       <c>bright_check</c>（默认）: 均值 ≥ threshold → OK，用于"检测是否有亮目标" <br/>
///       <c>dark_check</c>: 均值 &lt; threshold → OK，用于"检测是否有暗目标" <br/>
///       <c>range_check</c>: min ≤ 均值 ≤ max → OK，需同时指定 min / max 参数
///     </description>
///   </item>
///   <item><term>min</term><description>range_check 下限，默认 50</description></item>
///   <item><term>max</term><description>range_check 上限，默认 200</description></item>
/// </list>
/// </summary>
public sealed class ThresholdAlgorithm : IAlgorithm
{
    public string Name => "亮度阈值检测";

    public AlgorithmResult Execute(AlgorithmContext context)
    {
        if (context.Image is null || context.Image.IsEmpty)
            return Fail("图像为空", 0);

        double threshold = GetDouble(context.Parameters, "threshold", 128.0);
        string mode      = GetString(context.Parameters, "mode", "bright_check");
        double mean      = CalcMean(context.Image.PixelData, context.Image.Channels);
        double score     = mean / 255.0;

        bool isOk = mode switch
        {
            "dark_check"  => mean < threshold,
            "range_check" => mean >= GetDouble(context.Parameters, "min",  50.0)
                          && mean <= GetDouble(context.Parameters, "max", 200.0),
            _             => mean >= threshold   // bright_check (default)
        };

        string? defect = isOk ? null : mode switch
        {
            "dark_check"  => $"亮度过高 ({mean:F1} ≥ {threshold:F1})",
            "range_check" => $"亮度超范围 ({mean:F1})",
            _             => $"亮度不足 ({mean:F1} < {threshold:F1})",
        };

        return new AlgorithmResult
        {
            IsOk       = isOk,
            DefectType = defect,
            Score      = score,
            Data       =
            {
                ["meanBrightness"] = mean,
                ["threshold"]      = threshold,
                ["mode"]           = mode
            }
        };
    }

    // ── 辅助 ─────────────────────────────────────────────────────

    private static double CalcMean(byte[] data, int channels)
    {
        if (data.Length == 0) return 0;

        double sum = 0;
        if (channels == 3)
        {
            // RGB → 亮度
            for (int i = 0; i < data.Length - 2; i += 3)
                sum += 0.299 * data[i] + 0.587 * data[i + 1] + 0.114 * data[i + 2];
            return sum / (data.Length / 3);
        }
        else
        {
            for (int i = 0; i < data.Length; i += channels)
                sum += data[i];
            return sum / (data.Length / channels);
        }
    }

    private static AlgorithmResult Fail(string defect, double score)
        => new() { IsOk = false, DefectType = defect, Score = score };

    private static double GetDouble(Dictionary<string, object> p, string key, double def)
    {
        if (!p.TryGetValue(key, out var v)) return def;
        return v switch
        {
            double d  => d,
            float f   => f,
            int i     => i,
            long l    => l,
            string s when double.TryParse(s, out var d2) => d2,
            _         => def
        };
    }

    private static string GetString(Dictionary<string, object> p, string key, string def)
        => p.TryGetValue(key, out var v) ? v?.ToString() ?? def : def;
}
