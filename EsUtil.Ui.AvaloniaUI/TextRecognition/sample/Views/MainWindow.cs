using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.AvaloniaUI.Interop.Imaging;

namespace EsUtil.Ui.AvaloniaUI.TextRecognition.Sample.Views;

/// <summary>画像を読み込み、文字認識と重ね表示をコントロールへ任せるサンプル。</summary>
public sealed class MainWindow : Window
{
    private readonly TextRecognitionControl _overlay = new();
    private readonly Image _image = new();
    private readonly TextBlock _status = new() { Text = "画像を引数で指定してください。" };
    private readonly TextBox _text = new() { AcceptsReturn = true, Height = 100, IsReadOnly = true };
    private EsBitmapAdapter? _adapter;
    private EsBitmap? _bitmap;

    /// <summary>サンプルのウィンドウを初期化する。</summary>
    /// <param name="args">起動引数（先頭が画像のパス）。</param>
    public MainWindow(string[] args)
    {
        Title = "TextRecognition サンプル（Avalonia UI）";
        Width = 900;
        Height = 700;

        var recognize = new Button { Content = "文字認識" };
        recognize.Click += async (_, _) => await RecognizeAsync();
        var selectAll = new Button { Content = "全選択" };
        selectAll.Click += (_, _) => { _overlay.SelectAll(); UpdateText(); };
        var clear = new Button { Content = "選択解除" };
        clear.Click += (_, _) => { _overlay.ClearSelection(); UpdateText(); };

        _overlay.Changed += (_, _) => UpdateText();
        _overlay.ImageDisplayRect = default;

        var canvas = new Canvas();
        canvas.Children.Add(_image);
        canvas.Children.Add(_overlay);
        var scroll = new ScrollViewer { Content = canvas, Height = 420 };

        Content = new DockPanel
        {
            Children =
            {
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                    Margin = new Thickness(8),
                    Children = { recognize, selectAll, clear, _status },
                },
                new StackPanel
                {
                    Margin = new Thickness(8),
                    Spacing = 4,
                    Children = { new TextBlock { Text = "取得した文字列" }, _text },
                },
                scroll,
            },
        };

        Load(args);
    }

    /// <summary>起動引数の画像を読み込んで表示する。</summary>
    private void Load(string[] args)
    {
        if (args.Length == 0 || !File.Exists(args[0]))
        {
            return;
        }

        _bitmap = EsBitmap.Load(args[0]);
        using var readOnly = EsReadOnlyBitmap.FromBitmap(_bitmap);
        _overlay.Source = readOnly.Copy();
        _adapter = EsBitmapAdapter.Adopt(_bitmap);
        _image.Source = _adapter;
        _image.Width = _bitmap.Width;
        _image.Height = _bitmap.Height;
        _overlay.Width = _bitmap.Width;
        _overlay.Height = _bitmap.Height;
        _overlay.ImageDisplayRect = new EsRect(0, 0, _bitmap.Width, _bitmap.Height);
        _status.Text = $"エンジン: {_overlay.ActiveEngineName}（{_bitmap.Width}x{_bitmap.Height}）";
    }

    /// <summary>文字認識を実行して結果を表示する。</summary>
    private async Task RecognizeAsync()
    {
        if (!_overlay.IsAvailable)
        {
            _status.Text = "文字認識を利用できません（Windows の OCR 言語が必要です）";
            return;
        }

        _status.Text = "認識しています...";
        try
        {
            var document = await _overlay.RecognizeAsync();
            _status.Text = document is null
                ? "認識できませんでした"
                : $"エンジン: {_overlay.ActiveEngineName} / {document.Lines.Length} 行";
        }
        catch (InvalidOperationException ex)
        {
            // 画像を読み込まずに押した場合（利用者の操作であり障害ではない）
            _status.Text = $"画像が読み込まれていません: {ex.Message}";
        }

        UpdateText();
    }

    /// <summary>取得した文字列を画面へ反映する。</summary>
    private void UpdateText() => _text.Text = _overlay.GetText();

    /// <inheritdoc />
    protected override void OnClosed(EventArgs e)
    {
        _adapter?.Dispose();
        _bitmap?.Dispose();
        base.OnClosed(e);
    }
}
