using System.Text.Json;
using VAP.Core.Solution;

namespace VAP.Core.Config;

/// <summary>
/// 应用设置管理器 — 将 <see cref="AppSettings"/> 持久化到
/// %AppData%\VAP\settings.json。
/// 设置文件独立于解决方案文件，保存失败不影响主流程。
/// </summary>
public sealed class AppSettingsManager
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "VAP", "settings.json");

    /// <summary>当前设置（始终非 null）</summary>
    public AppSettings Current { get; private set; } = new();

    // ─────────────────────── 读 ───────────────────────────

    /// <summary>从磁盘加载设置；若文件不存在或解析失败则使用默认值</summary>
    public void Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return;

            var json = File.ReadAllText(SettingsPath);
            Current = JsonSerializer.Deserialize<AppSettings>(
                          json, SolutionSerializerOptions.Default)
                      ?? new AppSettings();
        }
        catch
        {
            Current = new AppSettings();
        }
    }

    // ─────────────────────── 写 ───────────────────────────

    /// <summary>
    /// 将当前设置原子写入磁盘（先写 .tmp，再 Move 覆盖）。
    /// 失败静默忽略，不抛异常。
    /// </summary>
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);

            var json = JsonSerializer.Serialize(Current, SolutionSerializerOptions.Default);
            var tmp  = SettingsPath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, SettingsPath, overwrite: true);
        }
        catch
        {
            // 设置保存失败不影响主程序
        }
    }
}
