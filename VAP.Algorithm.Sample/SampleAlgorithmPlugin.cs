using VAP.Core.Attributes;
using VAP.Core.Interfaces;
using VAP.Core.Models;

namespace VAP.Algorithm.Sample;

/// <summary>
/// 示例算法插件 — 演示如何开发 VAP 算法插件。
///
/// <para><b>使用方式：</b></para>
/// <list type="number">
///   <item>编译本项目生成 VAP.Algorithm.Sample.dll</item>
///   <item>将 DLL 复制到 VAP 应用的 Plugins/ 目录</item>
///   <item>启动 VAP，算法会自动加载</item>
/// </list>
///
/// <para><b>算法开发方式：</b></para>
/// <list type="bullet">
///   <item>使用 [AlgorithmParam] 特性标记参数属性</item>
///   <item>框架通过反射自动提取参数元数据</item>
///   <item>UI 自动生成参数调节面板</item>
/// </list>
/// </summary>
public class SampleAlgorithmPlugin : IAlgorithmPlugin
{
    public string Id => "sample-algorithms";
    public string Name => "示例算法插件";
    public string Version => "1.0.0";

    public IReadOnlyList<AlgorithmInfo> Algorithms => new[]
    {
        new AlgorithmInfo
        {
            Id = "brightness_check",
            Name = "亮度阈值检测",
            Description = "检测图像平均亮度是否在指定范围内",
            Parameters = AlgorithmParamReflector.GetParams<BrightnessCheckAlgorithm>()
                .Select(p => new AlgorithmParameter
                {
                    Key = p.Key,
                    DisplayName = p.DisplayName,
                    Description = p.Description,
                    ParamType = p.ParamType switch
                    {
                        ParamType.Double => AlgorithmParamType.Double,
                        ParamType.Int => AlgorithmParamType.Int,
                        ParamType.Bool => AlgorithmParamType.Bool,
                        ParamType.Enum => AlgorithmParamType.Enum,
                        ParamType.FilePath => AlgorithmParamType.FilePath,
                        _ => AlgorithmParamType.String
                    },
                    DefaultValue = p.Default,
                    Min = p.Min,
                    Max = p.Max,
                    Step = p.Step,
                    Options = p.Options,
                    IsRequired = p.Required
                }).ToList()
        },
        new AlgorithmInfo
        {
            Id = "pixel_stat_check",
            Name = "像素统计检测",
            Description = "统计图像中异常像素的比例",
            Parameters = AlgorithmParamReflector.GetParams<PixelStatCheckAlgorithm>()
                .Select(p => new AlgorithmParameter
                {
                    Key = p.Key,
                    DisplayName = p.DisplayName,
                    Description = p.Description,
                    ParamType = p.ParamType switch
                    {
                        ParamType.Double => AlgorithmParamType.Double,
                        ParamType.Int => AlgorithmParamType.Int,
                        _ => AlgorithmParamType.String
                    },
                    DefaultValue = p.Default,
                    Min = p.Min,
                    Max = p.Max,
                    Step = p.Step,
                    Options = p.Options
                }).ToList()
        },
        new AlgorithmInfo
        {
            Id = "uniformity_check",
            Name = "图像均匀性检测",
            Description = "检测图像各区域亮度是否均匀",
            Parameters = AlgorithmParamReflector.GetParams<UniformityCheckAlgorithm>()
                .Select(p => new AlgorithmParameter
                {
                    Key = p.Key,
                    DisplayName = p.DisplayName,
                    Description = p.Description,
                    ParamType = p.ParamType switch
                    {
                        ParamType.Double => AlgorithmParamType.Double,
                        ParamType.Int => AlgorithmParamType.Int,
                        _ => AlgorithmParamType.String
                    },
                    DefaultValue = p.Default,
                    Min = p.Min,
                    Max = p.Max,
                    Step = p.Step,
                    Options = p.Options
                }).ToList()
        }
    };

    public IAlgorithm? CreateAlgorithm(string algorithmId) => algorithmId switch
    {
        "brightness_check" => new BrightnessCheckAlgorithm(),
        "pixel_stat_check" => new PixelStatCheckAlgorithm(),
        "uniformity_check" => new UniformityCheckAlgorithm(),
        _ => null
    };

    public void Initialize() { }
    public void Shutdown() { }
}

// ════════════════════════════════════════════════════════════════
// 算法实现 — 使用 [AlgorithmParam] 特性标记参数
// ════════════════════════════════════════════════════════════════

/// <summary>亮度阈值检测算法</summary>
public sealed class BrightnessCheckAlgorithm : IAlgorithm
{
    public string Name => "亮度阈值检测";

    [AlgorithmParam("threshold", "亮度阈值", Description = "平均亮度低于此值判定为 NG", Min = 0, Max = 255, Step = 1, Default = 128.0, Required = true)]
    public double Threshold { get; set; } = 128.0;

    [AlgorithmParam("mode", "检测模式", Description = "bright_check: 亮度≥阈值为OK; dark_check: 亮度<阈值为OK", Options = new[] { "bright_check", "dark_check" }, Default = "bright_check")]
    public string Mode { get; set; } = "bright_check";

    private bool _initialized;

    public void Initialize(Dictionary<string, object> parameters)
    {
        AlgorithmParamReflector.ApplyParams(this, parameters);
        _initialized = true;
        Console.WriteLine($"[BrightnessCheck] 已初始化: threshold={Threshold}, mode={Mode}");
    }

    public AlgorithmResult Execute(AlgorithmContext context)
    {
        if (context.Image is null || context.Image.IsEmpty)
            return AlgoHelper.Fail("图像为空");

        if (!_initialized)
            Initialize(context.Parameters);

        double mean = AlgoHelper.CalcMean(context.Image.PixelData, context.Image.Channels);
        double score = mean / 255.0;

        bool isOk = Mode == "dark_check" ? mean < Threshold : mean >= Threshold;

        string? defect = isOk ? null : Mode == "dark_check"
            ? $"亮度过高 ({mean:F1} ≥ {Threshold:F1})"
            : $"亮度不足 ({mean:F1} < {Threshold:F1})";

        return new AlgorithmResult
        {
            IsOk = isOk,
            DefectType = defect,
            Score = score,
            Data = { ["meanBrightness"] = mean, ["threshold"] = Threshold, ["mode"] = Mode }
        };
    }

    public void Dispose()
    {
        _initialized = false;
        Console.WriteLine("[BrightnessCheck] 已释放资源");
    }
}

/// <summary>像素统计检测算法</summary>
public sealed class PixelStatCheckAlgorithm : IAlgorithm
{
    public string Name => "像素统计检测";

    [AlgorithmParam("min_threshold", "最小阈值", Description = "低于此值的像素视为异常（暗点）", Min = 0, Max = 255, Default = 50.0)]
    public double MinThreshold { get; set; } = 50.0;

    [AlgorithmParam("max_threshold", "最大阈值", Description = "高于此值的像素视为异常（亮点）", Min = 0, Max = 255, Default = 200.0)]
    public double MaxThreshold { get; set; } = 200.0;

    [AlgorithmParam("max_ratio", "最大异常比例(%)", Description = "异常像素占比超过此值判定为 NG", Min = 0, Max = 100, Default = 5.0)]
    public double MaxRatio { get; set; } = 5.0;

    private bool _initialized;

    public void Initialize(Dictionary<string, object> parameters)
    {
        AlgorithmParamReflector.ApplyParams(this, parameters);
        _initialized = true;
        Console.WriteLine($"[PixelStat] 已初始化: min={MinThreshold}, max={MaxThreshold}, ratio={MaxRatio}%");
    }

    public AlgorithmResult Execute(AlgorithmContext context)
    {
        if (context.Image is null || context.Image.IsEmpty)
            return AlgoHelper.Fail("图像为空");

        if (!_initialized)
            Initialize(context.Parameters);

        var data = context.Image.PixelData;
        int total = data.Length / context.Image.Channels;
        int abnormal = 0;

        for (int i = 0; i < data.Length; i += context.Image.Channels)
        {
            if (data[i] < MinThreshold || data[i] > MaxThreshold) abnormal++;
        }

        double ratio = total > 0 ? (double)abnormal / total * 100 : 0;
        bool isOk = ratio <= MaxRatio;

        return new AlgorithmResult
        {
            IsOk = isOk,
            DefectType = isOk ? null : $"异常像素比例过高 ({ratio:F1}% > {MaxRatio:F1}%)",
            Score = 1.0 - ratio / 100.0,
            Data = { ["abnormalRatio"] = ratio, ["abnormalPixels"] = abnormal, ["totalPixels"] = total }
        };
    }

    public void Dispose()
    {
        _initialized = false;
        Console.WriteLine("[PixelStat] 已释放资源");
    }
}

/// <summary>图像均匀性检测算法</summary>
public sealed class UniformityCheckAlgorithm : IAlgorithm
{
    public string Name => "图像均匀性检测";

    [AlgorithmParam("block_size", "分块大小", Description = "将图像分成 N×N 块进行分析", Min = 2, Max = 16, Default = 4)]
    public int BlockSize { get; set; } = 4;

    [AlgorithmParam("max_deviation", "最大偏差(%)", Description = "各块均值与全局均值的偏差超过此值判定为 NG", Min = 1, Max = 50, Default = 20.0)]
    public double MaxDeviation { get; set; } = 20.0;

    private bool _initialized;

    public void Initialize(Dictionary<string, object> parameters)
    {
        AlgorithmParamReflector.ApplyParams(this, parameters);
        _initialized = true;
        Console.WriteLine($"[Uniformity] 已初始化: blockSize={BlockSize}, maxDev={MaxDeviation}%");
    }

    public AlgorithmResult Execute(AlgorithmContext context)
    {
        if (context.Image is null || context.Image.IsEmpty)
            return AlgoHelper.Fail("图像为空");

        if (!_initialized)
            Initialize(context.Parameters);

        var data = context.Image.PixelData;
        int w = context.Image.Width;
        int h = context.Image.Height;
        int ch = context.Image.Channels;

        double globalMean = AlgoHelper.CalcMean(data, ch);
        int blockW = w / BlockSize;
        int blockH = h / BlockSize;
        double actualMaxDev = 0;

        for (int by = 0; by < BlockSize; by++)
        {
            for (int bx = 0; bx < BlockSize; bx++)
            {
                double blockMean = CalcBlockMean(data, w, ch, bx * blockW, by * blockH, blockW, blockH);
                double dev = globalMean > 0 ? Math.Abs(blockMean - globalMean) / globalMean * 100 : 0;
                actualMaxDev = Math.Max(actualMaxDev, dev);
            }
        }

        bool isOk = actualMaxDev <= MaxDeviation;

        return new AlgorithmResult
        {
            IsOk = isOk,
            DefectType = isOk ? null : $"图像不均匀 (最大偏差 {actualMaxDev:F1}% > {MaxDeviation:F1}%)",
            Score = 1.0 - actualMaxDev / 100.0,
            Data = { ["globalMean"] = globalMean, ["maxDeviation"] = actualMaxDev, ["blockSize"] = BlockSize }
        };
    }

    private static double CalcBlockMean(byte[] data, int imgW, int ch, int sx, int sy, int bw, int bh)
    {
        double sum = 0; int count = 0;
        int imgH = data.Length / (imgW * ch);
        for (int y = sy; y < sy + bh && y < imgH; y++)
            for (int x = sx; x < sx + bw && x < imgW; x++)
            {
                int idx = (y * imgW + x) * ch;
                if (idx < data.Length) { sum += data[idx]; count++; }
            }
        return count > 0 ? sum / count : 0;
    }

    public void Dispose()
    {
        _initialized = false;
        Console.WriteLine("[Uniformity] 已释放资源");
    }
}

// ════════════════════════════════════════════════════════════════
// 辅助方法
// ════════════════════════════════════════════════════════════════

internal static class AlgoHelper
{
    public static double CalcMean(byte[] data, int channels)
    {
        if (data.Length == 0) return 0;
        double sum = 0;
        for (int i = 0; i < data.Length; i += channels) sum += data[i];
        return sum / (data.Length / channels);
    }

    public static AlgorithmResult Fail(string defect)
        => new() { IsOk = false, DefectType = defect, Score = 0 };
}
