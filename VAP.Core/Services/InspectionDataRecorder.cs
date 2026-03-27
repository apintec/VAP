using System.Text;
using VAP.Core.Messaging;
using VAP.Core.Messaging.Messages;
using VAP.Core.Models;
using VAP.Core.Solution;

namespace VAP.Core.Services;

/// <summary>
/// 检测数据记录服务 — 订阅 <see cref="InspectionResultMessage"/>，
/// 按照 <see cref="Solution.Models.GlobalSettings"/> 将结果写入 CSV 文件。
/// <para>
/// 文件路径规则：<c>{ResultSavePath}/{yyyyMMdd}/results_{yyyyMMdd}.csv</c><br/>
/// ResultSavePath 若为相对路径，则相对于当前 .vap 文件所在目录；
/// 若 .vap 文件尚未保存，则相对于程序运行目录。
/// </para>
/// </summary>
public sealed class InspectionDataRecorder
{
    private readonly SolutionManager  _solution;
    private readonly SemaphoreSlim    _writeLock = new(1, 1);

    // ── 构造 ─────────────────────────────────────────────────────

    public InspectionDataRecorder(IMessageBus bus, SolutionManager solution)
    {
        _solution = solution;
        bus.Subscribe<InspectionResultMessage>(OnResult);
    }

    // ── CSV 写入 ──────────────────────────────────────────────────

    private void OnResult(InspectionResultMessage msg)
    {
        var settings = _solution.Current?.GlobalSettings;
        if (settings is null || !settings.SaveResultEnabled) return;

        // 火后不管（fire-and-forget），避免阻塞消息总线线程
        _ = RecordAsync(msg.Result, ResolveBasePath(settings.ResultSavePath));
    }

    /// <summary>
    /// 将单条检测结果追加写入对应日期的 CSV 文件。
    /// </summary>
    public async Task RecordAsync(InspectionResult result, string basePath)
    {
        try
        {
            var date    = result.Timestamp.ToString("yyyyMMdd");
            var dir     = Path.Combine(basePath, date);
            Directory.CreateDirectory(dir);

            var filePath = Path.Combine(dir, $"results_{date}.csv");
            var isNew    = !File.Exists(filePath);

            // 缺陷详情：algo1=OK;algo2=NG(亮度不足)
            var algoDetail = string.Join(";",
                result.AlgorithmResults.Select(a =>
                {
                    var name = a.Data.TryGetValue("algorithmName", out var n) ? n?.ToString() ?? "?" : "?";
                    return a.IsOk
                        ? $"{name}=OK"
                        : $"{name}=NG({a.DefectType ?? "?"})";
                }));

            await _writeLock.WaitAsync();
            try
            {
                await using var writer = new StreamWriter(filePath, append: true, Encoding.UTF8);
                if (isNew)
                    await writer.WriteLineAsync(
                        "Sn,Timestamp,EngineId,ViewName,IsOk,DefectClass,Score,ElapsedMs,AlgoDetail");

                await writer.WriteLineAsync(string.Join(",",
                    result.Sn,
                    result.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff"),
                    Escape(result.EngineId),
                    Escape(result.ViewName),
                    result.IsOk ? "OK" : "NG",
                    Escape(result.DefectClass ?? ""),
                    $"{result.AverageScore:F4}",
                    $"{result.ElapsedMs:F1}",
                    Escape(algoDetail)));
            }
            finally
            {
                _writeLock.Release();
            }
        }
        catch
        {
            // 写文件失败不应影响检测流程，静默忽略
        }
    }

    // ── 辅助 ─────────────────────────────────────────────────────

    private string ResolveBasePath(string configuredPath)
    {
        if (Path.IsPathRooted(configuredPath)) return configuredPath;

        var anchor = _solution.Current?.FilePath is not null
            ? Path.GetDirectoryName(_solution.Current.FilePath)!
            : AppContext.BaseDirectory;

        return Path.Combine(anchor, configuredPath);
    }

    /// <summary>CSV 字段转义：含逗号/引号/换行时加双引号包裹</summary>
    private static string Escape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
