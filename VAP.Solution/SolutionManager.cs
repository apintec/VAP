using System.Text.Json;
using VAP.Solution.Models;

namespace VAP.Solution;

public sealed class SolutionManager
{
    public const string FileExtension = ".vap";
    public const string FileFilter = "VAP 解决方案 (*.vap)|*.vap|所有文件 (*.*)|*.*";

    public SolutionFile? Current { get; private set; }
    public bool IsDirty { get; private set; }

    public event EventHandler<SolutionFile?>? SolutionChanged;
    public event EventHandler? SolutionModified;

    public SolutionFile New(string name = "新建解决方案")
    {
        Current = new SolutionFile { Name = name };
        IsDirty = true;
        SolutionChanged?.Invoke(this, Current);
        return Current;
    }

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
        Current = solution;
        IsDirty = false;
        SolutionChanged?.Invoke(this, Current);
        return Current;
    }

    public async Task SaveAsync()
    {
        if (Current is null) throw new InvalidOperationException("没有打开的解决方案");
        if (Current.FilePath is null) throw new InvalidOperationException("解决方案尚未保存过");
        await WriteFileAsync(Current.FilePath);
    }

    public async Task SaveAsAsync(string filePath)
    {
        if (Current is null) throw new InvalidOperationException("没有打开的解决方案");
        await WriteFileAsync(filePath);
        Current.FilePath = filePath;
    }

    public void Close()
    {
        Current = null;
        IsDirty = false;
        SolutionChanged?.Invoke(this, null);
    }

    public void MarkDirty()
    {
        if (IsDirty) return;
        IsDirty = true;
        SolutionModified?.Invoke(this, EventArgs.Empty);
    }

    private async Task WriteFileAsync(string filePath)
    {
        Current!.LastModified = DateTime.Now;

        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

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
        if (!version.StartsWith("1.", StringComparison.Ordinal))
            throw new SolutionException($"不支持的文件版本: {version}");
    }
}
