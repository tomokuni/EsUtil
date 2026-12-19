using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.MewUI.Interop.Imaging;
using EsUtil.Ui.MewUI.SampleKit;
using Microsoft.Extensions.Logging;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.MewUI.TextRecognition.Sample.Views;

/// <summary>文字認識コントロールの動作確認ウィンドウ（サンプル共通の <see cref="SampleShell"/> を使う）。</summary>
/// <remarks>
/// <b>確認できること</b>: エンジンの選択とフォールバック・画像への重ね表示・ドラッグでの文字選択・
/// ダブルクリックでの語の選択・全選択・文字列の取得・結果の保存と読み込み。<br/>
/// <b>画像</b>: 同封の <c>sample-text.png</c> を読み込む（起動引数で別の画像も指定できる）。
/// </remarks>
internal static class MainWindow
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

    /// <summary>ウィンドウを組み立てる。</summary>
    /// <param name="args">起動引数（先頭が画像のパス）。</param>
    /// <returns>生成したウィンドウ。</returns>
    public static Window Create(string[] args)
    {
        // ── ログ（Serilog。 非同期に表示する） ──
        var logging = new SampleLogging();
        var log = new SampleLogPanel(logging.Buffer);
        var logger = logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        var status = new TextBlock().Text("文字認識を押してください。").FontSize(11);
        var text = new TextBox { IsReadOnly = true, Height = 110 };
        var control = new TextRecognitionControl(new TextRecognizerFactory())
        {
            Logger = logger,
        };
        var image = new Backdrop();
        var appearance = control.Appearance;

        control.Changed += (_, _) =>
        {
            text.Text = control.GetText();
            status.Text = control.HasDocument
                ? $"エンジン: {control.ActiveEngineName} / {control.Document!.Lines.Length} 行"
                : "結果はありません。";
        };

        // ── プロパティ設定 ──
        var properties = new StackPanel().Vertical().Spacing(6).Children();
        properties.Add(SampleSettings.Choice(
            "エンジン",
            ["自動", "OneOCR", "RapidOCR", "Windows の OCR"],
            (int)control.Engine,
            index => control.Engine = (TextRecognitionEngine)index));
        properties.Add(ColorChoice("認識ハイライト色", ResolveColor(5, appearance.HighlightColor), color => Apply(appearance with
        {
            HighlightColor = color,
        })));
        properties.Add(ColorChoice("認識テキスト色", ResolveColor(7, appearance.TextColor), color => Apply(appearance with
        {
            TextColor = color,
        })));
        properties.Add(ColorChoice("枠線色", ResolveColor(11, appearance.BorderColor), color => Apply(appearance with
        {
            BorderColor = color,
        })));
        properties.Add(SampleSettings.Slider("ハイライト余白", (int)appearance.HighlightPadding, 0, 24, 1, true,
            value => Apply(appearance with { HighlightPadding = value })));
        properties.Add(SampleSettings.Slider("ハイライト角丸", (int)appearance.HighlightCornerRadius, 0, 32, 1, true,
            value => Apply(appearance with { HighlightCornerRadius = value })));
        properties.Add(SampleSettings.Slider("枠線の太さ", (int)(appearance.BorderThickness * 2), 0, 16, 1, true,
            value => Apply(appearance with { BorderThickness = value / 2.0 })));

        // ── API操作 ──
        var methods = new StackPanel().Vertical().Spacing(6).Children();
        methods.Add(SampleSettings.Buttons(
            ("文字認識", StartRecognize),
            ("全選択", () => control.SelectAll())));
        methods.Add(SampleSettings.Buttons(
            ("選択解除", () => control.ClearSelection()),
            ("最初の語を選択", () => SelectFirstWord()),
            ("選択文字をコピー", () => _ = CopySelectionAsync()),
            ("1 行で取得", () => text.Text = control.GetText(TextRecognitionMode.SingleLine)),
            ("表で取得", () => text.Text = control.GetText(TextRecognitionMode.Table))));
        methods.Add(SampleSettings.Buttons(
            ("結果を保存", () => SaveResult()),
            ("結果を読み込む", () => LoadResult()),
            ("エンジンを測り直す", () => ShowAvailability())));

        // ── サンプル設定 ──
        var samples = new StackPanel().Vertical().Spacing(6).Children(
            SampleSettings.LogLevel(logging),
            status,
            SampleSettings.Buttons(("テスト ログを出力（非同期）", () => logger.LogInformation("テスト ログ（非同期）"))));

        // ── 画像と重ね表示（キャンバスへ重ねる） ──
        var canvas = new Canvas();
        canvas.Children(image, control);
        control.IsHitTestVisible = true;
        var area = new StackPanel().Vertical().Spacing(6).Children(canvas, text);

        var window = SampleShell.Create(
            "TextRecognition サンプル (MewUI)",
            properties,
            methods,
            samples,
            area,
            log);
        window.Closed += () => logging.Dispose();

        LoadImage(args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "sample-text.png"));
        return window;

        // 外観を更新してコントロールへ反映する
        void Apply(TextRecognitionAppearance value)
        {
            appearance = value;
            control.Appearance = value;
        }

        FrameworkElement ColorChoice(string label, DrawingColor initial, Action<DrawingColor> apply)
            => SampleSettings.ColorChoice(label, initial, apply);

        DrawingColor ResolveColor(int index, DrawingColor fallback)
            => (uint)index < (uint)s_colorChoices.Length
                ? s_colorChoices[index].Color ?? fallback
                : fallback;

        async Task CopySelectionAsync()
        {
            if (await control.TryCopySelectedTextAsync())
            {
                status.Text = "選択した文字をクリップボードへコピーしました。";
            }
            else
            {
                status.Text = "選択した文字がありません。";
            }
        }

        // 画像を読み込んでコントロールへ渡す
        void LoadImage(string path)
        {
            if (!File.Exists(path))
            {
                status.Text = $"画像がありません: {path}";
                return;
            }

            var bitmap = EsBitmap.Load(path);
            using var readOnly = EsReadOnlyBitmap.FromBitmap(bitmap);
            control.Source = readOnly.Copy();
            image.Source = control.Source;
            image.Width = bitmap.Width;
            image.Height = bitmap.Height;
            control.Width = bitmap.Width;
            control.Height = bitmap.Height;
            Canvas.SetLeft(image, 0);
            Canvas.SetTop(image, 0);
            Canvas.SetLeft(control, 0);
            Canvas.SetTop(control, 0);
            canvas.Width = bitmap.Width;
            canvas.Height = bitmap.Height;
            control.ImageDisplayRect = new EsRect(0, 0, bitmap.Width, bitmap.Height);
            status.Text = $"画像: {Path.GetFileName(path)}（{bitmap.Width}x{bitmap.Height}） / 実際のエンジン: {control.ActiveEngineName}";
        }

        // 文字認識を開始する（待たない）
        void StartRecognize() => _ = RecognizeAsync();

        // 文字認識を実行する
        async Task RecognizeAsync()
        {
            if (!control.IsAvailable)
            {
                status.Text = "文字認識を利用できません（Windows の OCR 言語が必要です）";
                return;
            }

            status.Text = "認識しています...";
            try
            {
                var document = await control.RecognizeAsync();
                if (document is null)
                {
                    status.Text = "認識できませんでした。";
                }

                logger.LogInformation("文字認識を実行しました。");
            }
            catch (InvalidOperationException ex)
            {
                // 画像を読み込めていない場合（利用者の操作であり障害ではない）
                status.Text = $"画像がありません: {ex.Message}";
            }
        }

        // 先頭の語を選ぶ（語の選択と取得の確認）
        void SelectFirstWord()
        {
            if (control.Document is not { } document || document.Lines.IsDefaultOrEmpty)
            {
                status.Text = "先に文字認識を実行してください。";
                return;
            }

            var bounds = document.Lines[0].Bounds;
            control.TrySelectWordAt(new EsPoint(bounds.X + 4, bounds.Y + (bounds.Height / 2)));
            status.Text = $"語を選択しました: {control.GetText()}";
        }

        // 結果を保存する（<画像名>.ocr.json）
        void SaveResult()
        {
            var path = Path.Combine(Path.GetTempPath(), "textrecognition-sample.png");
            try
            {
                control.SaveForImage(path);
                status.Text = $"保存しました: {path}";
            }
            catch (IOException ex)
            {
                // 保存できない場合（利用者へ理由を出す）
                status.Text = $"保存できません: {ex.Message}";
            }
        }

        // 保存した結果を読み込む
        void LoadResult()
        {
            var path = Path.Combine(Path.GetTempPath(), "textrecognition-sample.png");
            status.Text = control.TryLoadForImage(path)
                ? "保存した結果を読み込みました。"
                : "保存した結果がありません。";
        }

        // 実際に使うエンジンと可用性を表示する
        void ShowAvailability()
        {
            var availability = control.RefreshAvailability();
            status.Text = availability.IsAvailable
                ? $"利用できます（実際: {control.ActiveEngineName}）"
                : $"利用できません: {availability.UnavailableReason}";
        }
    }
    /// <summary>画像を自領域の位置へ描く（MewUI の ImageView はウィンドウ座標で描くため、位置を移してから描く）。</summary>
    private sealed class Backdrop : ImageView
    {
        /// <inheritdoc />
        protected override void OnRender(IGraphicsContext context)
        {
            context.Save();
            // 描画コンテキストはウィンドウ絶対座標であるため、自領域の左上へ原点を移す
            context.Translate(Bounds.X, Bounds.Y);
            try
            {
                base.OnRender(context);
            }
            finally
            {
                context.Restore();
            }
        }
    }
}
