using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.WinForms.TextRecognition.Tests;

/// <summary>文字認識の重ね表示（行の下地と文字）が実際に描かれることを検証する。</summary>
/// <remarks>
/// <b>描画計画の幾何だけでは足りない</b>: 計画が正しくても UI が矩形と文字を描かなければ利用者には見えない。
/// GDI+ のビットマップへ描いて画素を読み、<b>行の位置だけが塗られ、それ以外は背景のまま</b>であることと、
/// 行の位置に文字が描かれることを確かめる。
/// </remarks>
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
            BackgroundColor = s_background,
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
}
