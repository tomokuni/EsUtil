using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.WinForms.SampleKit;
using Microsoft.Extensions.Logging;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.WinForms.TextRecognition.Sample.Views;

/// <summary>文字認識コントロールの動作確認フォーム（サンプル共通の <see cref="SampleShell"/> を使う）。</summary>
/// <remarks>
/// <b>確認できること</b>: エンジンの選択とフォールバック・画像への重ね表示・ドラッグでの文字選択・
/// ダブルクリックでの語の選択・全選択・文字列の取得・結果の保存と読み込み。<br/>
/// <b>画像</b>: 同封の <c>sample-text.png</c> を読み込む（起動引数で別の画像も指定できる）。
/// </remarks>
public sealed class MainForm : Form
{
    private static readonly (string Name, DrawingColor? Color)[] s_colorChoices =
    [
        ("なし", null),
        ("透明", DrawingColor.Transparent),
        ("赤", DrawingColor.FromArgb(255, 255, 0, 0)),
        ("黄", DrawingColor.FromArgb(255, 255, 196, 0)),
        ("緑", DrawingColor.FromArgb(255, 0, 200, 83)),
        ("白", DrawingColor.White),
        ("薄灰", DrawingColor.FromArgb(255, 0xD3, 0xD3, 0xD3)),
        ("濃灰", DrawingColor.FromArgb(255, 0x1F, 0x1F, 0x1F)),
        ("半透明の赤", DrawingColor.FromArgb(102, 255, 0, 0)),
        ("黒 50%", DrawingColor.FromArgb(128, 0, 0, 0)),
        ("黒", DrawingColor.Black),
        ("既定の青", DrawingColor.FromArgb(255, 0x0F, 0x6C, 0xBD)),
    ];

    private readonly SampleLogging _logging = new();
    private readonly TextRecognitionControl _control = new(new TextRecognizerFactory()) { Dock = DockStyle.Fill };
    private readonly Label _status = new() { Text = "文字認識を押してください。", AutoSize = true };
    private readonly TextBox _text = new() { Multiline = true, ReadOnly = true, Height = 110, Dock = DockStyle.Bottom };
    private EsReadOnlyBitmap? _source;

    /// <summary>フォームを初期化する。</summary>
    /// <param name="imagePath">読み込む画像のパス（無い場合は null）。</param>
    private MainForm(string? imagePath)
    {
        var logger = _logging.Logger;
        _control.Logger = logger;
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
        var properties = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true };
        properties.Controls.Add(SampleSettings.Choice(
            "エンジン",
            ["自動", "OneOCR", "RapidOCR", "Windows の OCR"],
            (int)_control.Engine,
            index => _control.Engine = (EsUtil.Feature.TextRecognition.TextRecognitionEngine)index));
        properties.Controls.Add(ColorChoice("認識ハイライト色", 5, index => Apply(appearance with
        {
            HighlightColor = ResolveColor(index, appearance.HighlightColor),
        })));
        properties.Controls.Add(ColorChoice("認識テキスト色", 7, index => Apply(appearance with
        {
            TextColor = ResolveColor(index, appearance.TextColor),
        })));
        properties.Controls.Add(ColorChoice("枠線色", 11, index => Apply(appearance with
        {
            BorderColor = ResolveColor(index, appearance.BorderColor),
        })));
        properties.Controls.Add(SampleSettings.Slider("ハイライト余白", (int)appearance.HighlightPadding, 0, 24, 1, true,
            value => Apply(appearance with { HighlightPadding = value })));
        properties.Controls.Add(SampleSettings.Slider("ハイライト角丸", (int)appearance.HighlightCornerRadius, 0, 32, 1, true,
            value => Apply(appearance with { HighlightCornerRadius = value })));
        properties.Controls.Add(SampleSettings.Slider("枠線の太さ", (int)(appearance.BorderThickness * 2), 0, 16, 1, true,
            value => Apply(appearance with { BorderThickness = value / 2.0 })));

        // ── API 操作 ──
        var methods = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true };
        methods.Controls.Add(SampleSettings.Buttons(("文字認識", () => { _ = RecognizeAsync(); }), ("全選択", _control.SelectAll)));
        methods.Controls.Add(SampleSettings.Buttons(
            ("選択解除", _control.ClearSelection),
            ("最初の語を選択", SelectFirstWord),
            ("選択文字をコピー", () => _ = CopySelectionAsync()),
            ("1 行で取得", () => _text.Text = _control.GetText(EsUtil.Feature.TextRecognition.TextRecognitionMode.SingleLine)),
            ("表で取得", () => _text.Text = _control.GetText(EsUtil.Feature.TextRecognition.TextRecognitionMode.Table))));
        methods.Controls.Add(SampleSettings.Buttons(
            ("結果を保存", SaveResult),
            ("結果を読み込む", LoadResult),
            ("エンジンを測り直す", ShowAvailability)));

        // ── サンプル設定 ──
        var samples = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true };
        samples.Controls.Add(SampleSettings.LogLevel(_logging));
        samples.Controls.Add(_status);
        samples.Controls.Add(SampleSettings.Buttons(("テスト ログを出力", () => logger.LogInformation("テスト ログ"))));

        // ── 画像と重ね表示 ──
        var canvas = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        _control.Visible = true;
        canvas.Controls.Add(_control);

        var log = new SampleLogPanel(_logging.Buffer);
        var form = SampleShell.Create("TextRecognition サンプル (WinForms)", properties, methods, samples, canvas, log);
        Text = form.Text;
        Size = form.Size;
        MinimumSize = form.MinimumSize;
        Controls.AddRange([.. form.Controls.Cast<Control>()]);
        form.Dispose();

        FormClosed += (_, _) =>
        {
            _logging.Dispose();
            _source?.Dispose();
        };

        LoadImage(imagePath ?? Path.Combine(AppContext.BaseDirectory, "sample-text.png"));

        // 外観を更新してコントロールへ反映する
        void Apply(EsUtil.Feature.TextRecognition.TextRecognitionAppearance value)
        {
            appearance = value;
            _control.Appearance = value;
        }
    }

    /// <summary>選択した文字をクリップボードへコピーする。</summary>
    private async Task CopySelectionAsync()
    {
        if (await _control.TryCopySelectedTextAsync())
        {
            _status.Text = "選択した文字をクリップボードへコピーしました。";
        }
        else
        {
            _status.Text = "選択した文字がありません。";
        }
    }

    /// <summary>色の選択肢の行を作る。</summary>
    private static Control ColorChoice(string label, int selectedIndex, Action<int> apply)
        => SampleSettings.Choice(label, [.. s_colorChoices.Select(static choice => choice.Name)], selectedIndex, apply);

    /// <summary>選択インデックスから色を解決する。</summary>
    private static DrawingColor ResolveColor(int index, DrawingColor fallback)
        => (uint)index < (uint)s_colorChoices.Length
            ? s_colorChoices[index].Color ?? fallback
            : fallback;

    /// <summary>フォームを作る。</summary>
    /// <param name="args">起動引数（先頭が画像のパス）。</param>
    /// <returns>フォーム。</returns>
    public static MainForm Create(string[] args)
        => new(args.Length > 0 && File.Exists(args[0]) ? args[0] : null);

    /// <summary>画像を読み込んでコントロールへ渡す。</summary>
    /// <param name="path">画像のパス。</param>
    private void LoadImage(string path)
    {
        if (!File.Exists(path))
        {
            _status.Text = $"画像がありません: {path}";
            return;
        }

        _source?.Dispose();
        _source = EsReadOnlyBitmap.Load(path);
        _control.Source = _source;
        _control.ImageDisplayRect = new EsRect(0, 0, _source.Width, _source.Height);
        _control.Width = _source.Width;
        _control.Height = _source.Height;
        _status.Text = $"画像: {Path.GetFileName(path)}（{_source.Width}x{_source.Height}） / 実際のエンジン: {_control.ActiveEngineName}";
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

            _logging.Logger.LogInformation("文字認識を実行しました。");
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
        _control.TrySelectWordAt(new EsPoint(bounds.X + 4, bounds.Y + (bounds.Height / 2)));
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

    /// <summary>実際に使うエンジンと可用性を表示する。</summary>
    private void ShowAvailability()
    {
        var availability = _control.RefreshAvailability();
        _status.Text = availability.IsAvailable
            ? $"利用できます（実際: {_control.ActiveEngineName}）"
            : $"利用できません: {availability.UnavailableReason}";
    }
}