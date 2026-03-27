using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace VAP.UI.Dialogs;

public partial class NewSolutionDialog : Window
{
    /// <summary>用户确认后的项目名称</summary>
    public string ProjectName { get; private set; } = string.Empty;

    /// <summary>用户确认后的完整文件路径（含 .vap）</summary>
    public string FilePath { get; private set; } = string.Empty;

    public NewSolutionDialog()
    {
        InitializeComponent();

        // 默认保存目录：文档/VAP
        var docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        PathBox.Text = Path.Combine(docs, "VAP");
        Loaded += (_, _) => { NameBox.Focus(); NameBox.SelectAll(); };
    }

    private void OnBrowse(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Title      = "选择保存位置",
            Filter     = "VAP 解决方案 (*.vap)|*.vap",
            FileName   = NameBox.Text.Trim(),
            InitialDirectory = PathBox.Text
        };
        if (dlg.ShowDialog(this) == true)
            PathBox.Text = Path.GetDirectoryName(dlg.FileName) ?? PathBox.Text;
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        var dir  = PathBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show(this, "请输入项目名称。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            NameBox.Focus();
            return;
        }
        if (string.IsNullOrWhiteSpace(dir))
        {
            MessageBox.Show(this, "请选择保存位置。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        ProjectName = name;
        FilePath    = Path.Combine(dir, name + ".vap");
        DialogResult = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;
}
