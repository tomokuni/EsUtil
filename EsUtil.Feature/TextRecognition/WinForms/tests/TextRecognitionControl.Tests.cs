using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingColor = System.Drawing.Color;
using EsUtil.Platform.Core.Ocr;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EsUtil.Feature.TextRecognition.WinForms.Tests;

/// <summary>文字認識の重ね表示（行の下地と文字）が実際に描かれることを検証する。</summary>
/// <remarks>
/// <b>描画計画の幾何だけでは足りない</b>: 計画が正しくても UI が矩形と文字を描かなければ利用者には見えない。
/// GDI+ のビットマップへ描いて画素を読み、<b>行の位置だけが塗られ、それ以外は背景のまま</b>であることと、
/// 行の位置に文字が描かれることを確かめる。
/// </remarks>
[Collection("TextRecognitionGdi")]
public sealed class TextRecognitionControlTests
{
    /// <summary>テストで使う背景色（既定のコントロール色に依存しない）。</summary>
    private static readonly DrawingColor s_background = DrawingColor.FromArgb(255, 10, 20, 30);

    /// <summary>行の位置だけが下地で塗られ、それ以外は背景のままであることを確認する。</summary>
    [Fact]
    internal void 行の位置だけを塗りそれ以外は覆わない()
    {
        using var overlay = CreateOverlay(
            new TextRecognitionDrawPlan(
                [new TextRecognitionDrawLine(new EsRect(0, 30, 100, 20), "", 14, 0, 30)],
                [],
                0));

        using var bitmap = Paint(overlay);

        // 行の外は背景のまま（灰色の覆いを描かない）
        Assert.Equal(s_background.ToArgb(), bitmap.GetPixel(50, 10).ToArgb());

        // 行の下地は不透明の緑
        var line = bitmap.GetPixel(50, 40);
        Assert.Equal(255, line.A);
        Assert.Equal(255, line.G);
        Assert.Equal(0, line.R);
    }

    /// <summary>行の位置に認識した文字が描かれることを確認する。</summary>
    [Fact]
    internal void 行の位置に文字を描く()
    {
        using var overlay = CreateOverlay(
            new TextRecognitionDrawPlan(
                [new TextRecognitionDrawLine(new EsRect(0, 30, 200, 40), "文字認識", 24, 0, 30)],
                [],
                0));

        using var bitmap = Paint(overlay);

        // 行の下地（白）とは違う濃い画素が 1 つ以上ある
        var hasInk = false;
        for (var x = 0; x < 200 && !hasInk; x++)
        {
            for (var y = 30; y < 70 && !hasInk; y++)
            {
                var pixel = bitmap.GetPixel(x, y);
                hasInk = pixel.R < 128 && pixel.G < 128 && pixel.B < 128;
            }
        }

        Assert.True(hasInk, "行の位置に文字が描かれていない");
    }

    /// <summary>計画が空の場合は背景だけを描くことを確認する。</summary>
    [Fact]
    internal void 計画が空なら背景だけを描く()
    {
        using var overlay = CreateOverlay(TextRecognitionDrawPlan.Empty);

        using var bitmap = Paint(overlay);

        Assert.Equal(s_background.ToArgb(), bitmap.GetPixel(100, 100).ToArgb());
    }

    /// <summary>画像を表示矩形へ描くことを確認する。</summary>
    [Fact]
    internal void 画像を表示矩形へ描く()
    {
        using var source = EsBitmap.Create(1, 1, DrawingColor.FromArgb(255, 255, 0, 0));
        source.SetReadOnly();
        using var image = EsReadOnlyBitmap.FromBitmap(source);

        using var overlay = CreateOverlay(TextRecognitionDrawPlan.Empty);
        overlay.Source = image;
        overlay.ImageDisplayRect = new EsRect(0, 0, 200, 200);

        using var bitmap = Paint(overlay);

        Assert.Equal(DrawingColor.FromArgb(255, 255, 0, 0).ToArgb(), bitmap.GetPixel(100, 100).ToArgb());
    }

    /// <summary>テスト用の重ね表示を作る（行の下地を緑・背景を暗い色にする）。</summary>
    /// <param name="plan">描画する計画。</param>
    /// <returns>重ね表示。 破棄は呼び出し側。</returns>
    private static TextRecognitionControl CreateOverlay(TextRecognitionDrawPlan plan)
    {
        var overlay = new TextRecognitionControl
        {
            Appearance = TextRecognitionAppearance.Default with
            {
                HighlightColor = DrawingColor.FromArgb(255, 0, 255, 0),
                TextColor = DrawingColor.FromArgb(255, 0, 0, 0),
            },
            BackColor = s_background,
            Plan = plan,
        };

        return overlay;
    }

    /// <summary>重ね表示をビットマップへ描く。</summary>
    /// <param name="overlay">描く重ね表示。</param>
    /// <returns>描いたビットマップ。 破棄は呼び出し側。</returns>
    private static Bitmap Paint(TextRecognitionControl overlay)
    {
        const int size = 200;

        // 透明で初期化する（背景の塗りを確かめられるようにする）
        var bitmap = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(DrawingColor.Transparent);
            overlay.PaintTo(graphics, new Size(size, size), 1);
        }

        return bitmap;
    }

    /// <summary>全文選択、選択解除、1 行取り出しを本文に反映せず文字列へ変換できることを検証する。</summary>
    [Fact]
    internal void SelectAllとClearとGetText_選択と1行を文字列へ変換する()
    {
        var line = new TextRecognitionDocumentLine(
            "文字認識",
            new EsRectInt(10, 10, 80, 20),
            [new TextRecognitionWord("文字認識", new EsRectInt(10, 10, 80, 20))]);
        var document = new TextRecognitionDocument(200, 80, "ja", "test", [line]);
        using var control = new TextRecognitionControl();
        control.Document = document;

        control.SelectAll();

        Assert.True(control.HasSelection);
        Assert.Equal("文字認識", control.GetText());
        Assert.Equal("文字認識", control.GetText(TextRecognitionMode.SingleLine));

        control.ClearSelection();
        Assert.False(control.HasSelection);
        Assert.Equal("文字認識", control.GetText());
    }

    /// <summary>ドラッグとダブルクリック相当で行・語の選択範囲を指定できることを検証する。</summary>
    [Fact]
    internal void TryBeginSelectionとTrySelectWordAt_行と語を選ぶ()
    {
        var line = new TextRecognitionDocumentLine(
            "文字 認識",
            new EsRectInt(10, 10, 100, 20),
            [
                new TextRecognitionWord("文字", new EsRectInt(10, 10, 40, 20)),
                new TextRecognitionWord("認識", new EsRectInt(60, 10, 50, 20)),
            ]);
        var document = new TextRecognitionDocument(200, 80, "ja", "test", [line]);
        using var control = new TextRecognitionControl
        {
            Document = document,
            ImageDisplayRect = new EsRect(0, 0, 200, 80),
        };

        Assert.True(control.TryBeginSelection(new EsPoint(20, 20)));
        control.ExtendSelection(new EsPoint(90, 20));
        Assert.True(control.HasSelection);

        Assert.True(control.TrySelectWordAt(new EsPoint(70, 20)));
        Assert.Equal("認識", control.GetText());
    }

    /// <summary>エンジンを切り替えると指定値と実際のエンジン名へ反映されることを検証する。</summary>
    [Fact]
    internal void Engine_指定を切り替えて実際のエンジンへ反映する()
    {
        var factory = new FakeFactory();
        using var control = new TextRecognitionControl(factory);

        control.Engine = TextRecognitionEngine.RapidOcr;

        Assert.Equal(TextRecognitionEngine.RapidOcr, control.Engine);
        Assert.Equal(TextRecognitionEngine.RapidOcr, control.ActiveEngine);
        Assert.Equal(TextRecognitionEngines.GetDisplayName(TextRecognitionEngine.RapidOcr), control.ActiveEngineName);
    }

    /// <summary>可用性を測り直して結果を取得できることを検証する。</summary>
    [Fact]
    internal void RefreshAvailability_利用できない状態を返す()
    {
        var factory = new FakeFactory();
        using var control = new TextRecognitionControl(factory);

        var availability = control.RefreshAvailability();

        Assert.False(availability.IsAvailable);
        Assert.False(control.IsAvailable);
    }

    /// <summary>テスト用のエンジン選択ファクトリ。</summary>
    private sealed class FakeFactory : ITextRecognizerFactory
    {
        /// <inheritdoc />
        public TextRecognitionEngine Engine
        {
            get => ActiveEngine;
            set
            {
                ActiveEngine = value;
            }
        }

        /// <inheritdoc />
        public TextRecognitionEngine ActiveEngine { get; private set; } = TextRecognitionEngine.Auto;

        /// <inheritdoc />
        public string ActiveEngineName
            => TextRecognitionEngines.GetDisplayName(ActiveEngine);

        /// <inheritdoc />
        public ILogger Logger { get; set; } = NullLogger.Instance;

        /// <inheritdoc />
        public TextRecognitionAvailability RefreshAvailability()
            => TextRecognitionAvailability.CreateUnavailable();

        /// <inheritdoc />
        public IOcrEngine Create() => new FakeRecognizer();
    }

    /// <summary>可用性だけを返すテスト用の認識エンジン。</summary>
    private sealed class FakeRecognizer : IOcrEngine
    {
        /// <inheritdoc />
        public string EngineName => "test";

        /// <inheritdoc />
        public string EngineId => "test";

        /// <inheritdoc />
        public string DisplayName => "テスト用 OCR";

        /// <inheritdoc />
        public int MaxImageDimension => 10000;

        /// <inheritdoc />
        public TextRecognitionAvailability GetAvailability()
            => TextRecognitionAvailability.CreateUnavailable();

        /// <inheritdoc />
        public TextRecognitionAvailability RefreshAvailability()
            => TextRecognitionAvailability.CreateUnavailable();

        /// <inheritdoc />
        public Task<TextRecognitionResult?> RecognizeAsync(
            EsReadOnlyBitmap image,
            TextRecognitionLanguage language,
            CancellationToken cancellationToken = default)
            => Task.FromResult<TextRecognitionResult?>(null);
    }
}
