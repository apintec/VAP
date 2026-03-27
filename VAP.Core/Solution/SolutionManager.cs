using System.Text.Json;
using VAP.Core.Solution.Models;

namespace VAP.Core.Solution;

/// <summary>
/// 解决方案管理器 — 负责新建、打开、保存 .vap 文件，
/// 并维护当前活动解决方案的状态。
/// </summary>
public sealed class SolutionManager
{
    public const string FileExtension = ".vap";
    public const string FileFilter    = "VAP 解决方案 (*.vap)|*.vap|所有文件 (*.*)|*.*";

    /// <summary>当前活动的解决方案（未打开时为 null）</summary>
    public SolutionFile? Current { get; private set; }

    /// <summary>当前解决方案是否有未保存的修改</summary>
    public bool IsDirty { get; private set; }

    /// <summary>解决方案被加载或切换时触发</summary>
    public event EventHandler<SolutionFile?>? SolutionChanged;

    /// <summary>解决方案被修改（IsDirty 变为 true）时触发</summary>
    public event EventHandler? SolutionModified;

    // ─────────────────────── 新建 ───────────────────────────

    /// <summary>新建一个空解决方案（不写文件，需调用 SaveAs 保存）</summary>
    public SolutionFile New(string name = "新建解决方案")
    {
        Current  = new SolutionFile { Name = name };
        IsDirty  = true;
        SolutionChanged?.Invoke(this, Current);
        return Current;
    }

    // ─────────────────────── 打开 ───────────────────────────

    /// <summary>从磁盘加载 .vap 文件</summary>
    /// <exception cref="SolutionException">文件格式不兼容或解析失败</exception>
    public async Task<SolutionFile> OpenAsync(string filePath)
    {
        if (!File.Exists(filePath))
            throw new SolutionException($"文件不存在: {filePath}");

        SolutionFile solution;
        try
        {
            await using var stream = File.OpenRead(filePath);
            solution = await JsonSerializer.DeserializeAsync<SolutionFile>(
                stream, SolutionSerializerOptions.Default)
                ?? throw new SolutionException("文件内容为空或格式无效");
        }
        catch (JsonException ex)
        {
            throw new SolutionException($"JSON 解析失败: {ex.Message}", ex);
        }

        ValidateVersion(solution.Version);

        solution.FilePath = filePath;
        Current           = solution;
        IsDirty           = false;
        SolutionChanged?.Invoke(this, Current);
        return Current;
    }

    // ─────────────────────── 保存 ───────────────────────────

    /// <summary>保存到原路径（若未设置路径则抛出异常）</summary>
    public async Task SaveAsync()
    {
        if (Current is null)       throw new InvalidOperationException("没有打开的解决方案");
        if (Current.FilePath is null) throw new InvalidOperationException("解决方案尚未保存过，请使用 SaveAs");
        await WriteFileAsync(Current.FilePath);
    }

    /// <summary>另存为指定路径</summary>
    public async Task SaveAsAsync(string filePath)
    {
        if (Current is null) throw new InvalidOperationException("没有打开的解决方案");
        await WriteFileAsync(filePath);
        Current.FilePath = filePath;
    }

    // ─────────────────────── 关闭 ───────────────────────────

    public void Close()
    {
        Current = null;
        IsDirty = false;
        SolutionChanged?.Invoke(this, null);
    }

    // ─────────────────────── 标记修改 ────────────────────────

    /// <summary>任何对 Current 的修改后调用，触发脏标记与事件</summary>
    public void MarkDirty()
    {
        if (IsDirty) return;
        IsDirty = true;
        SolutionModified?.Invoke(this, EventArgs.Empty);
    }

    // ─────────────────────── 内部辅助 ────────────────────────

    private async Task WriteFileAsync(string filePath)
    {
        Current!.LastModified = DateTime.Now;

        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        // 先写临时文件再原子替换，防止写入中断损坏原文件
        var tmp = filePath + ".tmp";
        try
        {
            await using (var stream = File.Create(tmp))
                await JsonSerializer.SerializeAsync(stream, Current, SolutionSerializerOptions.Default);

            File.Move(tmp, filePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }

        IsDirty = false;
    }

    private static void ValidateVersion(string version)
    {
        // 目前只支持 1.x
        if (!version.StartsWith("1.", StringComparison.Ordinal))
            throw new SolutionException($"不支持的文件版本: {version}，当前支持 1.x");
    }
}
