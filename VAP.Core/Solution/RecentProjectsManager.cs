using System.Text.Json;

namespace VAP.Core.Solution;

/// <summary>最近打开的项目记录</summary>
public sealed class RecentProjectEntry
{
    public string   Path       { get; set; } = string.Empty;
    public string   Name       { get; set; } = string.Empty;
    public DateTime LastOpened { get; set; } = DateTime.Now;
}

/// <summary>
/// 最近项目列表管理 — 持久化到 %AppData%\VAP\recent.json
/// </summary>
public sealed class RecentProjectsManager
{
    private const int MaxItems = 10;

    private readonly string _configPath;
    private readonly List<RecentProjectEntry> _items = new();

    public IReadOnlyList<RecentProjectEntry> Items => _items;

    /// <summary>列表变更时触发（新增 / 删除 / 清空）</summary>
    public event EventHandler? Changed;

    public RecentProjectsManager()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _configPath = System.IO.Path.Combine(appData, "VAP", "recent.json");
        Load();
    }

    // ─────────────────────── 增 ───────────────────────────────────

    /// <summary>添加或置顶一条记录</summary>
    public void Add(string path, string name)
    {
        // 移除同路径旧记录
        _items.RemoveAll(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));

        _items.Insert(0, new RecentProjectEntry
        {
            Path       = path,
            Name       = name,
            LastOpened = DateTime.Now
        });

        // 超出上限截断
        if (_items.Count > MaxItems)
            _items.RemoveRange(MaxItems, _items.Count - MaxItems);

        Save();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // ─────────────────────── 删 ───────────────────────────────────

    public void Remove(string path)
    {
        var removed = _items.RemoveAll(x =>
            string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));
        if (removed > 0) { Save(); Changed?.Invoke(this, EventArgs.Empty); }
    }

    public void Clear()
    {
        if (_items.Count == 0) return;
        _items.Clear();
        Save();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>清理已不存在的文件记录</summary>
    public void PruneNonExistent()
    {
        var before = _items.Count;
        _items.RemoveAll(x => !File.Exists(x.Path));
        if (_items.Count != before) { Save(); Changed?.Invoke(this, EventArgs.Empty); }
    }

    // ─────────────────────── 持久化 ──────────────────────────────

    private void Load()
    {
        if (!File.Exists(_configPath)) return;
        try
        {
            var json    = File.ReadAllText(_configPath);
            var entries = JsonSerializer.Deserialize<List<RecentProjectEntry>>(
                json, SolutionSerializerOptions.Default);
            if (entries != null) _items.AddRange(entries);
        }
        catch { /* 损坏时静默忽略 */ }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_configPath)!);
            File.WriteAllText(_configPath,
                JsonSerializer.Serialize(_items, SolutionSerializerOptions.Default));
        }
        catch { /* 写失败不影响主流程 */ }
    }
}
