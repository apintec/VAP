using System.Text.Json;

namespace VAP.Solution;

public sealed class RecentProjectEntry
{
    public string Path { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime LastOpened { get; set; } = DateTime.Now;
}

public sealed class RecentProjectsManager
{
    private const int MaxItems = 10;
    private readonly string _configPath;
    private readonly List<RecentProjectEntry> _items = new();

    public IReadOnlyList<RecentProjectEntry> Items => _items;
    public event EventHandler? Changed;

    public RecentProjectsManager()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _configPath = System.IO.Path.Combine(appData, "VAP", "recent.json");
        Load();
    }

    public void Add(string path, string name)
    {
        _items.RemoveAll(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));
        _items.Insert(0, new RecentProjectEntry
        {
            Path = path,
            Name = name,
            LastOpened = DateTime.Now
        });

        if (_items.Count > MaxItems)
            _items.RemoveRange(MaxItems, _items.Count - MaxItems);

        Save();
        Changed?.Invoke(this, EventArgs.Empty);
    }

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

    public void PruneNonExistent()
    {
        var before = _items.Count;
        _items.RemoveAll(x => !File.Exists(x.Path));
        if (_items.Count != before) { Save(); Changed?.Invoke(this, EventArgs.Empty); }
    }

    private void Load()
    {
        if (!File.Exists(_configPath)) return;
        try
        {
            var json = File.ReadAllText(_configPath);
            var entries = JsonSerializer.Deserialize<List<RecentProjectEntry>>(
                json, SolutionSerializerOptions.Default);
            if (entries != null) _items.AddRange(entries);
        }
        catch { }
    }

    private void Save()
    {
        try
        {
            var dir = System.IO.Path.GetDirectoryName(_configPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(_configPath,
                JsonSerializer.Serialize(_items, SolutionSerializerOptions.Default));
        }
        catch { }
    }
}
