using System.Windows.Input;

namespace VAP.UI;

/// <summary>应用级 RoutedUICommand 定义</summary>
public static class AppCommands
{
    public static readonly RoutedUICommand NewSolution  = new("新建解决方案", nameof(NewSolution),  typeof(AppCommands), new InputGestureCollection { new KeyGesture(Key.N, ModifierKeys.Control) });
    public static readonly RoutedUICommand OpenSolution = new("打开解决方案", nameof(OpenSolution), typeof(AppCommands), new InputGestureCollection { new KeyGesture(Key.O, ModifierKeys.Control) });
    public static readonly RoutedUICommand NewEngine     = new("新建引擎",     nameof(NewEngine),     typeof(AppCommands));
    public static readonly RoutedUICommand SaveSolution  = new("保存",         nameof(SaveSolution),  typeof(AppCommands), new InputGestureCollection { new KeyGesture(Key.S, ModifierKeys.Control) });
    public static readonly RoutedUICommand SaveSolutionAs= new("另存为",       nameof(SaveSolutionAs),typeof(AppCommands));
    public static readonly RoutedUICommand AutoRun       = new("自动运行",     nameof(AutoRun),      typeof(AppCommands), new InputGestureCollection { new KeyGesture(Key.F5) });
    public static readonly RoutedUICommand SingleRun    = new("单次执行",     nameof(SingleRun),    typeof(AppCommands), new InputGestureCollection { new KeyGesture(Key.F4) });
    public static readonly RoutedUICommand DebugMode    = new("调试模式",     nameof(DebugMode),    typeof(AppCommands), new InputGestureCollection { new KeyGesture(Key.F6) });
    public static readonly RoutedUICommand StepForward  = new("单步执行",     nameof(StepForward),  typeof(AppCommands), new InputGestureCollection { new KeyGesture(Key.F10) });
    public static readonly RoutedUICommand Pause        = new("暂停",         nameof(Pause),        typeof(AppCommands), new InputGestureCollection { new KeyGesture(Key.F7) });
    public static readonly RoutedUICommand Stop         = new("停止",         nameof(Stop),         typeof(AppCommands), new InputGestureCollection { new KeyGesture(Key.F8) });
    public static readonly RoutedUICommand About        = new("关于",         nameof(About),        typeof(AppCommands));
}
