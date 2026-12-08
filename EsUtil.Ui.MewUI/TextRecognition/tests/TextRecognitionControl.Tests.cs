using EsUtil.Platform.Core.Geometry;
using Xunit;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.MewUI.TextRecognition.Tests;

/// <summary>文字認識の重ね表示（行の下地と選択）が実際に描かれることを検証する。</summary>
/// <remarks>
/// <b>描画計画の幾何だけでは足りない</b>: 計画が正しくても UI が矩形を描かなければ利用者には見えない。
/// GDI バックエンドのオフスクリーンへ描いて画素を読み、<b>行の位置だけが塗られ、それ以外は覆われない</b>ことを確かめる。
/// </remarks>
public sealed class TextRecognitionControlTests
{
    /// <summary>行の位置だけが下地で塗られ、それ以外は覆われないことを確認する。</summary>
    [Fact]
    internal void 行の位置だけを塗りそれ以外は覆わない()
    {
        const int size = 100;
        var overlay = new TextRecognitionControl
        {
            Appearance = TextRecognitionAppearance.Default with
            {
                HighlightColor = DrawingColor.FromArgb(255, 0, 255, 0),
            },
            Plan = new TextRecognitionDrawPlan(
                [new TextRecognitionDrawLine(new EsRect(0, 30, 100, 20), "", 14, 0, 30)],
                [],
                0),
        };

        var pixels = TestCanvas.Render(size, size, overlay.PaintTo);

        Assert.True(pixels.IsValid, "画素を読み戻せない");
        Assert.Equal(0, pixels.GetAlpha(50, 10));
        Assert.Equal(255, pixels.GetAlpha(50, 40));
        Assert.True(pixels.GetPixel(50, 40).G > 200, "行の下地が緑でない");
    }

    /// <summary>選択の範囲が選択色で塗られることを確認する。</summary>
    [Fact]
    internal void 選択の範囲を選択色で塗る()
    {
        const int width = 100;
        const int height = 40;
        var overlay = new TextRecognitionControl
        {
            Appearance = TextRecognitionAppearance.Default with
            {
                HighlightColor = DrawingColor.FromArgb(255, 255, 255, 255),
            },
            Plan = new TextRecognitionDrawPlan(
                [new TextRecognitionDrawLine(new EsRect(0, 0, width, height), "", 14, 0, 0)],
                [new EsRect(10, 0, 30, height)],
                0),
        };

        var pixels = TestCanvas.Render(width, height, overlay.PaintTo);

        Assert.True(pixels.IsValid, "画素を読み戻せない");
        var selected = pixels.GetPixel(20, 20);
        var plain = pixels.GetPixel(70, 20);
        Assert.NotEqual(plain, selected);
        Assert.True(pixels.IsOpaque(20, 20), "選択の範囲に不透明な色がない");
        Assert.True(plain.R > 200 && plain.G > 200 && plain.B > 200, "選択の外が白でない");
    }

    /// <summary>計画が空の場合は何も描かないことを確認する。</summary>
    [Fact]
    internal void 計画が空なら描かない()
    {
        var overlay = new TextRecognitionControl();

        var pixels = TestCanvas.Render(20, 20, overlay.PaintTo);

        Assert.True(pixels.IsValid, "画素を読み戻せない");
        Assert.Equal(0, pixels.GetAlpha(10, 10));
    }

    /// <summary>行の位置に文字が描かれることを確認する。</summary>
    [Fact]
    internal void 行の位置に文字を描く()
    {
        const int width = 200;
        const int height = 40;
        var overlay = new TextRecognitionControl
        {
            Appearance = TextRecognitionAppearance.Default with
            {
                HighlightColor = DrawingColor.FromArgb(255, 255, 255, 255),
                TextColor = DrawingColor.FromArgb(255, 0, 0, 0),
            },
            Plan = new TextRecognitionDrawPlan(
                // **ASCII にする**: CI のランナーには日本語フォントが無いことがあり、
                // 文字が描かれないと合否が環境で変わる（実測 2026-12-08）。
                [new TextRecognitionDrawLine(new EsRect(0, 0, width, height), "OCR", 24, 0, 0)],
                [],
                0),
        };

        var pixels = TestCanvas.Render(width, height, overlay.PaintTo);

        Assert.True(pixels.IsValid, "画素を読み戻せない");

        // 下地の白とは違う濃い画素が 1 つ以上ある
        var hasInk = false;
        for (var x = 0; x < width && !hasInk; x++)
        {
            for (var y = 0; y < height && !hasInk; y++)
            {
                var pixel = pixels.GetPixel(x, y);
                hasInk = pixel.R < 128 && pixel.G < 128 && pixel.B < 128;
            }
        }

        Assert.True(hasInk, "行の位置に文字が描かれていない");
    }
}
