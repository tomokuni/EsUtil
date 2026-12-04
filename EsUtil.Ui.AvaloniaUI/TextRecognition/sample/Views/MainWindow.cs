using Avalonia.Controls;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.AvaloniaUI.Interop.Imaging;
using EsUtil.Ui.AvaloniaUI.SampleKit;
using Microsoft.Extensions.Logging;

namespace EsUtil.Ui.AvaloniaUI.TextRecognition.Sample.Views;

/// <summary>文字認識コントロールの動作確認ウィンドウ（サンプル共通の <see cref="SampleShell"/> を使う）。</summary>
/// <remarks>
/// <b>確認できること</b>: エンジンの選択とフォールバック・画像への重ね表示・ドラッグでの文字選択・
/// ダブルクリックでの語の選択・全選択・文字列の取得・結果の保存と読み込み。<br/>
/// <b>画像</b>: 同封の <c>sample-text.png</c> を読み込む（起動引数で別の画像も指定できる）。
/// </remarks>
public sealed class MainWindow : Window
{
    private readonly SampleLogging _logging = new();
    private readonly TextRecognitionControl _control = new(new TextRecognizerFactory());
    private readonly Image _image = new();
    private readonly TextBlock _status = new() { Text = "文字認識を押してください。" };
    private readonly TextBox _text = new() { AcceptsReturn = true, Height = 110, IsReadOnly = true };
    private EsBitmap? _bitmap;
    private EsBitmapAdapter? _adapter;

    /// <summary>ウィンドウを初期化する。</summary>
    /// <param name="args">起動引数（先頭が画像のパス。 無い場合は同封の画像を使う）。</param>
    public MainWindow(string[] args)
    {
        Title = "TextRecognition サンプル (AvaloniaUI)";

        var logger = _logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        _control.Changed += (_, _) =>
        {
            _text.Text = _control.GetText();
            _status.Text = _control.HasDocument
                ? $"エンジン: {_control.ActiveEngineName} / {_control.Document!.Lines.Length} 行"
                : "結果はありません。";
        };

        // ── プロパティ設定 ──
        var appearance = _control.Appearance;
        var properties = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.Choice(
                    "エンジン",
                    ["自動", "OneOCR", "RapidOCR", "Windows の OCR"],
                    (int)_control.Engine,
                    index =>
                    {
                        _control.Engine = (EsUtil.Feature.TextRecognition.TextRecognitionEngine)index;
                        logger.LogInformation("エンジンを変更しました。");
                    }),
                SampleSettings.Slider("行の余白", appearance.LinePadding, 0, 24, 1, true,
                    value => Apply(appearance with { LinePadding = value })),
                SampleSettings.Slider("文字の比", appearance.FontScale, 0.3, 1.2, 0.02, true,
                    value => Apply(appearance with { FontScale = value })),
                SampleSettings.Slider("枠線の太さ", appearance.BorderThickness, 0, 8, 0.5, true,
                    value => Apply(appearance with { BorderThickness = value })),
            },
        };

        // ── API 操作 ──
        var methods = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.Buttons(("文字認識", () => { _ = RecognizeAsync(); }), ("全選択", () => _control.SelectAll())),
                SampleSettings.Buttons(
                    ("選択解除", () => _control.ClearSelection()),
                    ("最初の語を選択", SelectFirstWord),
                    ("1 行で取得", () => { _text.Text = _control.GetText(TextRecognitionMode.SingleLine); }),
                    ("表で取得", () => { _text.Text = _control.GetText(TextRecognitionMode.Table); })),
                SampleSettings.Buttons(
                    ("結果を保存", SaveResult),
                    ("結果を読み込む", LoadResult),
                    ("エンジンを測り直す", () =>
                    {
                        var availability = _control.RefreshAvailability();
                        _status.Text = availability.IsAvailable
                            ? $"利用できます（実際: {_control.ActiveEngineName}）"
                            : $"利用できません: {availability.UnavailableReason}";
                    })),
            },
        };

        // ── サンプル設定 ──
        var samples = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.LogLevel(_logging),
                _status,
                SampleSettings.Buttons(("テスト ログを出力", () => logger.LogInformation("テスト ログ"))),
            },
        };

        // ── 画像と重ね表示 ──
        var canvas = new Canvas();
        canvas.Children.Add(_image);
        canvas.Children.Add(_control);
        var scroll = new ScrollViewer { Content = canvas, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
        var area = new DockPanel();
        DockPanel.SetDock(_text, Dock.Bottom);
        area.Children.Add(_text);
        area.Children.Add(new TextBlock
        {
            Text = "取得した文字列",
            Margin = new Avalonia.Thickness(0, 4, 0, 0),
        });
        DockPanel.SetDock(area.Children[1], Dock.Bottom);
        area.Children.Add(scroll);
        var content = area;

        var log = new SampleLogPanel(_logging.Buffer);
        var window = SampleShell.Create("TextRecognition サンプル (AvaloniaUI)", properties, methods, samples, content, log);
        Content = window.Content;
        MinWidth = window.MinWidth;
        MinHeight = window.MinHeight;
        Width = window.Width;
        Height = window.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        Closed += (_, _) =>
        {
            _logging.Dispose();
            _adapter?.Dispose();
            _bitmap?.Dispose();
        };

        LoadImage(args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "sample-text.png"));

        // 外観を更新してコントロールへ反映する
        void Apply(EsUtil.Feature.TextRecognition.TextRecognitionAppearance value)
        {
            appearance = value;
            _control.Appearance = value;
        }
    }

    /// <summary>画像を読み込んでコントロールへ渡す。</summary>
    /// <param name="path">画像のパス。</param>
    private void LoadImage(string path)
    {
        if (!File.Exists(path))
        {
            _status.Text = $"画像がありません: {path}";
            return;
        }

        _adapter?.Dispose();
        _bitmap?.Dispose();

        _bitmap = EsBitmap.Load(path);
        using var readOnly = EsReadOnlyBitmap.FromBitmap(_bitmap);
        _control.Source = readOnly.Copy();
        _adapter = EsBitmapAdapter.Adopt(_bitmap);
        _image.Source = _adapter;
        _image.Width = _bitmap.Width;
        _image.Height = _bitmap.Height;
        _control.Width = _bitmap.Width;
        _control.Height = _bitmap.Height;
        _control.ImageDisplayRect = new EsRect(0, 0, _bitmap.Width, _bitmap.Height);
        _status.Text = $"画像: {Path.GetFileName(path)}（{_bitmap.Width}x{_bitmap.Height}） / 実際のエンジン: {_control.ActiveEngineName}";
    }

    /// <summary>文字認識を実行する。</summary>
    private async Task RecognizeAsync()
    {
        if (!_control.IsAvailable)
        {
            _status.Text = "文字認識を利用できません（Windows の OCR 言語が必要です）";
            return;
        }

        _status.Text = "認識しています...";
        try
        {
            var document = await _control.RecognizeAsync();
            if (document is null)
            {
                _status.Text = "認識できませんでした。";
            }
        }
        catch (InvalidOperationException ex)
        {
            // 画像を読み込めていない場合（利用者の操作であり障害ではない）
            _status.Text = $"画像がありません: {ex.Message}";
        }
    }

    /// <summary>先頭の語を選ぶ（語の選択と取得の確認）。</summary>
    private void SelectFirstWord()
    {
        if (_control.Document is not { } document || document.Lines.IsDefaultOrEmpty)
        {
            _status.Text = "先に文字認識を実行してください。";
            return;
        }

        var bounds = document.Lines[0].Bounds;
        _control.SelectWordAt(new EsPoint(bounds.X + 4, bounds.Y + (bounds.Height / 2)));
        _status.Text = $"語を選択しました: {_control.GetText()}";
    }

    /// <summary>結果を保存する（<c>&lt;画像名&gt;.ocr.json</c>）。</summary>
    private void SaveResult()
    {
        var path = Path.Combine(Path.GetTempPath(), "textrecognition-sample.png");
        try
        {
            _control.SaveForImage(path);
            _status.Text = $"保存しました: {path}";
        }
        catch (IOException ex)
        {
            // 保存できない場合（利用者へ理由を出す）
            _status.Text = $"保存できません: {ex.Message}";
        }
    }

    /// <summary>保存した結果を読み込む。</summary>
    private void LoadResult()
    {
        var path = Path.Combine(Path.GetTempPath(), "textrecognition-sample.png");
        _status.Text = _control.TryLoadForImage(path)
            ? "保存した結果を読み込みました。"
            : "保存した結果がありません。";
    }
}
