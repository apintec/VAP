namespace VAP.Core.Config;

/// <summary>应用级偏好设置（独立于解决方案文件）</summary>
public sealed class AppSettings
{
    public WindowPlacement Window { get; set; } = new();
    public PanelLayout     Layout { get; set; } = new();

    /// <summary>文件对话框上次使用的目录</summary>
    public string LastDirectory { get; set; } = string.Empty;
}

/// <summary>主窗口位置与尺寸</summary>
public sealed class WindowPlacement
{
    /// <summary>-1 表示使用默认值（首次启动）</summary>
    public double Left   { get; set; } = -1;
    public double Top    { get; set; } = -1;
    public double Width  { get; set; } = -1;
    public double Height { get; set; } = -1;
}

/// <summary>面板布局</summary>
public sealed class PanelLayout
{
    public double LeftColumnWidth  { get; set; } = 260;
    public double RightColumnWidth { get; set; } = 310;
    public bool   ShowSolutionPanel  { get; set; } = true;
    public bool   ShowDevicePanel    { get; set; } = true;
    public bool   ShowAlgorithmPanel { get; set; } = true;
    public bool   ShowControlPanel   { get; set; } = true;
}
