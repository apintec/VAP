using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using VAP.Algorithm;
using VAP.Core.Interfaces;
using VAP.PluginHost;

namespace VAP.UI.Dialogs;

public partial class PluginManagerWindow : Window
{
    private readonly AlgorithmFactory _algoFactory;

    public PluginManagerWindow(AlgorithmFactory algoFactory)
    {
        InitializeComponent();
        _algoFactory = algoFactory;
        LoadPlugins();
    }

    private void LoadPlugins()
    {
        PluginList.Items.Clear();

        try
        {
            var loader = AppHost.Get<PluginLoader>();

            foreach (var plugin in loader.Plugins.Values.OrderBy(p => p.Name))
            {
                var algoPlugin = plugin as IAlgorithmPlugin;
                var algoCount = algoPlugin?.Algorithms?.Count ?? 0;

                PluginList.Items.Add(new PluginInfo
                {
                    Name = plugin.Name,
                    Id = plugin.Id,
                    Version = plugin.Version,
                    PluginType = algoPlugin != null ? "算法插件" : "通用插件",
                    AlgorithmCount = algoCount > 0 ? algoCount.ToString() : "-",
                    Algorithms = algoPlugin?.Algorithms?.ToList()
                });
            }

            StatusText.Text = $"共 {PluginList.Items.Count} 个插件";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"加载插件失败: {ex.Message}", "错误",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnRefresh(object sender, RoutedEventArgs e)
    {
        LoadPlugins();
        AlgoDetailPanel.Children.Clear();
        AlgoDetailTitle.Text = "算法详情（请在上方选择插件）";
    }

    private void OnPluginSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PluginList.SelectedItem is not PluginInfo selected)
        {
            AlgoDetailPanel.Children.Clear();
            AlgoDetailTitle.Text = "算法详情（请在上方选择插件）";
            return;
        }

        AlgoDetailTitle.Text = $"{selected.Name} — 算法列表";
        AlgoDetailPanel.Children.Clear();

        if (selected.Algorithms == null || selected.Algorithms.Count == 0)
        {
            AlgoDetailPanel.Children.Add(new TextBlock
            {
                Text = "该插件未提供算法",
                Foreground = Brushes.Gray,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 20, 0, 20)
            });
            return;
        }

        foreach (var algo in selected.Algorithms)
        {
            // 算法卡片
            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x2D, 0x2D, 0x30)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x3F, 0x3F, 0x46)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Margin = new Thickness(0, 0, 0, 8),
                Padding = new Thickness(10, 8, 10, 8)
            };

            var stack = new StackPanel();

            // 算法名称
            stack.Children.Add(new TextBlock
            {
                Text = algo.Name,
                Foreground = new SolidColorBrush(Color.FromRgb(0x61, 0xAF, 0xEF)),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 2)
            });

            // 算法 ID
            stack.Children.Add(new TextBlock
            {
                Text = $"ID: {algo.Id}",
                Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88)),
                FontSize = 11,
                Margin = new Thickness(0, 0, 0, 4)
            });

            // 算法描述
            if (!string.IsNullOrEmpty(algo.Description))
            {
                stack.Children.Add(new TextBlock
                {
                    Text = algo.Description,
                    Foreground = new SolidColorBrush(Color.FromRgb(0xBB, 0xBB, 0xBB)),
                    FontSize = 11,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 6)
                });
            }

            // 参数列表
            if (algo.Parameters != null && algo.Parameters.Count > 0)
            {
                stack.Children.Add(new TextBlock
                {
                    Text = $"可配置参数 ({algo.Parameters.Count}):",
                    Foreground = new SolidColorBrush(Color.FromRgb(0x98, 0xC3, 0x79)),
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 4, 0, 2)
                });

                foreach (var param in algo.Parameters)
                {
                    var paramText = $"  • {param.DisplayName} ({param.Key})";
                    if (param.DefaultValue != null)
                        paramText += $" = {param.DefaultValue}";
                    if (param.Min.HasValue && param.Max.HasValue)
                        paramText += $"  [{param.Min}~{param.Max}]";

                    stack.Children.Add(new TextBlock
                    {
                        Text = paramText,
                        Foreground = new SolidColorBrush(Color.FromRgb(0xAA, 0xAA, 0xAA)),
                        FontSize = 10,
                        Margin = new Thickness(8, 1, 0, 1)
                    });
                }
            }

            card.Child = stack;
            AlgoDetailPanel.Children.Add(card);
        }
    }

    private void OnClose(object sender, RoutedEventArgs e)
    {
        Close();
    }
}

/// <summary>插件信息视图模型</summary>
internal sealed class PluginInfo
{
    public string Name { get; set; } = string.Empty;
    public string Id { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string PluginType { get; set; } = string.Empty;
    public string AlgorithmCount { get; set; } = "0";
    public IReadOnlyList<AlgorithmInfo>? Algorithms { get; set; }
}
