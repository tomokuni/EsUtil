using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EsUtil.Feature.Thumbnail.WinUI3.Sample.Views;

/// <summary>サムネイル一覧の最小動作確認ウィンドウ。</summary>
public sealed class MainWindow : Window
{
    /// <summary>項目数の表示。</summary>
    private readonly TextBlock _status = new()
    {
        Text = "項目数: 0",
        FontSize = 12,
    };

    /// <summary>項目数。</summary>
    private int _count;

    /// <summary>ウィンドウを初期化する。</summary>
    public MainWindow()
    {
        var add = new Button
        {
            Content = "追加",
            Width = 160,
        };
        add.Click += (_, _) =>
        {
            _count++;
            _status.Text = $"項目数: {_count}";
        };

        var panel = new StackPanel
        {
            Spacing = 12,
            Padding = new Thickness(24),
            Children =
            {
                add,
                _status,
            },
        };

        Title = "Thumbnail サンプル (WinUI 3)";
        Content = panel;
    }
}
