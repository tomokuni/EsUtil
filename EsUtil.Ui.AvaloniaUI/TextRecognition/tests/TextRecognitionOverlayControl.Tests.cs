using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using EsUtil.Platform.Core.Geometry;
using Xunit;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.AvaloniaUI.TextRecognition.Tests;

/// <summary>文字認識の重ね表示（行の下地と文字）が実際に描かれることを検証する。</summary>
/// <remarks>
/// <b>描画計画の幾何だけでは足りない</b>: 計画が正しくても UI が矩形と文字を描かなければ利用者には見えない。
/// Skia のヘッドレス描画で画素を読み、<b>行の位置だけが塗られ、それ以外は覆われない</b>ことと、
/// 行の位置に文字が描かれることを確かめる。
/// </remarks>
[Collection("AvaloniaHeadless")]
public sealed class TextRecognitionOverlayControlTests
{
    /// <summary>行の位置だけが下地で塗られ、それ以外は覆われないことを確認する。</summary>
    [AvaloniaFact]
    internal void 行の位置だけを塗りそれ以外は覆わない()
    {
        const int size = 100;
        const int stride = size * 4;
        var overlay = new TextRecognitionOverlayControl
        {
            Width = size,
            Height = size,
            Appearance = TextRecognitionAppearance.Default with
            {
                LineBackgroundColor = DrawingColor.FromArgb(255, 0, 255, 0),
            },
            Plan = new TextRecognitionDrawPlan(
                [new TextRecognitionDrawLine(new EsRect(0, 30, 100, 20), "", 14, 0, 30)],
                [],
                0),
        };

        overlay.Measure(new Size(size, size));
        overlay.Arrange(new Rect(0, 0, size, size));

        using var target = new RenderTargetBitmap(new PixelSize(size, size), new Vector(96, 96));
        target.Render(overlay);

        var buffer = Marshal.AllocHGlobal(stride * size);
        try
        {
            target.CopyPixels(new PixelRect(0, 0, size, size), buffer, stride * size, stride);

            // 行の外は透明のまま（画像を灰色にしない）
            Assert.Equal(0, ReadPixel(buffer, stride, x: 50, y: 10).Alpha);

            // 行の下地は不透明の緑
            var line = ReadPixel(buffer, stride, x: 50, y: 40);
            Assert.Equal(255, line.Alpha);
            Assert.True(line.Green > 200, $"line pixel green={line.Green}");
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>行の位置に認識した文字が描かれることを確認する。</summary>
    [AvaloniaFact]
    internal void 行の位置に文字を描く()
    {
        const int imageWidth = 400;
        const int imageHeight = 300;
        const int displayWidth = imageWidth * 2;
        const int displayHeight = imageHeight * 2;
        const int stride = displayWidth * 4;

        // 元画像 400x300 を 800x600（2 倍）で表示した想定。 行は 3 行
        var document = new TextRecognitionDocument(
            imageWidth,
            imageHeight,
            "ja",
            "test",
            [
                Line("1 行目", 20, 30, 200, 30),
                Line("2 行目", 20, 100, 120, 24),
                Line("3 行目", 20, 200, 300, 30),
            ]);

        var presenter = new TextRecognitionPresenter();
        var measurer = new TextRecognitionOverlayControl();
        var plan = presenter.ResolveDrawPlan(document, new EsRect(0, 0, displayWidth, displayHeight), null, measurer);
        var overlay = new TextRecognitionOverlayControl
        {
            Width = displayWidth,
            Height = displayHeight,
            Appearance = presenter.Appearance,
            Plan = plan,
        };

        overlay.Measure(new Size(displayWidth, displayHeight));
        overlay.Arrange(new Rect(0, 0, displayWidth, displayHeight));

        using var target = new RenderTargetBitmap(new PixelSize(displayWidth, displayHeight), new Vector(96, 96));
        target.Render(overlay);
        var buffer = Marshal.AllocHGlobal(stride * displayHeight);
        try
        {
            target.CopyPixels(new PixelRect(0, 0, displayWidth, displayHeight), buffer, stride * displayHeight, stride);

            // 行の無い場所（余白）は覆わない（透明のまま）
            Assert.Equal(0, ReadPixel(buffer, stride, 600, 20).Alpha);
            Assert.Equal(0, ReadPixel(buffer, stride, 20, 500).Alpha);

            // 行の位置には文字が描かれる（下地の白とは違う濃い画素が 1 つ以上ある）
            var hasInk = false;
            for (var x = 40; x < 440 && !hasInk; x++)
            {
                for (var y = 60; y < 120 && !hasInk; y++)
                {
                    var pixel = ReadPixel(buffer, stride, x, y);
                    if (pixel.Red < 128 && pixel.Green < 128 && pixel.Blue < 128)
                    {
                        hasInk = true;
                    }
                }
            }

            Assert.True(hasInk, "行の位置に文字が描かれていない");
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }

        static TextRecognitionDocumentLine Line(string text, int x, int y, int width, int height)
        {
            var bounds = new EsRectInt(x, y, width, height);
            return new TextRecognitionDocumentLine(
                text,
                bounds,
                [new EsUtil.Platform.Core.Ocr.TextRecognitionWord(text, bounds)]);
        }
    }

    /// <summary>選択した文字の範囲が選択色で覆われることを確認する（文字の下へ描く）。</summary>
    [AvaloniaFact]
    internal void 選択の範囲を選択色で塗る()
    {
        const int width = 100;
        const int height = 40;
        const int stride = width * 4;
        var overlay = new TextRecognitionOverlayControl
        {
            Width = width,
            Height = height,
            Appearance = TextRecognitionAppearance.Default with
            {
                LineBackgroundColor = DrawingColor.FromArgb(255, 255, 255, 255),
                SelectionColor = DrawingColor.FromArgb(255, 0, 255, 0),
            },
            Plan = new TextRecognitionDrawPlan(
                [new TextRecognitionDrawLine(new EsRect(0, 0, width, height), "", 14, 0, 0)],
                [new EsRect(10, 0, 30, height)],
                0),
        };

        overlay.Measure(new Size(width, height));
        overlay.Arrange(new Rect(0, 0, width, height));

        using var target = new RenderTargetBitmap(new PixelSize(width, height), new Vector(96, 96));
        target.Render(overlay);
        var buffer = Marshal.AllocHGlobal(stride * height);
        try
        {
            target.CopyPixels(new PixelRect(0, 0, width, height), buffer, stride * height, stride);

            // 選択の範囲は緑、外は白（行の下地）
            var selected = ReadPixel(buffer, stride, 20, 20);
            Assert.True(selected.Green > 200, $"selected pixel green={selected.Green}");
            var plain = ReadPixel(buffer, stride, 70, 20);
            Assert.True(plain.Red > 200 && plain.Green > 200, $"plain pixel={plain}");
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>選択の範囲（幅）が、実際に描いた文字の幅と一致することを確認する。</summary>
    /// <remarks>
    /// 文字の字幅は UI のフォントで決まるため、認識した矩形のまま選択を描くと文字と枠がずれる（実測 2026-12-03）。
    /// 描いた文字の画素と選択の範囲が重なることで、実測から解決していることを確かめる。
    /// </remarks>
    [AvaloniaFact]
    internal void 選択の範囲が描いた文字の幅と一致する()
    {
        const int width = 200;
        const int height = 60;
        const int stride = width * 4;

        // 行の矩形（84 幅）より文字列（"abc"）の実寸が狭い状況を作る
        var line = new TextRecognitionDocumentLine(
            "abc",
            new EsRectInt(10, 10, 80, 20),
            [new EsUtil.Platform.Core.Ocr.TextRecognitionWord("abc", new EsRectInt(10, 10, 80, 20))]);
        var document = new TextRecognitionDocument(width, height, "ja", "test", [line]);

        var presenter = new TextRecognitionPresenter();
        var measurer = new TextRecognitionOverlayControl
        {
            Appearance = presenter.Appearance with
            {
                LineBackgroundColor = DrawingColor.FromArgb(255, 255, 255, 255),
                TextColor = DrawingColor.FromArgb(255, 0, 0, 0),
            },
        };

        var empty = presenter.ResolveDrawPlan(document, new EsRect(0, 0, width, height), null, measurer);
        var range = new TextRecognitionTextRange(
            new TextRecognitionTextPosition(0, 0),
            new TextRecognitionTextPosition(0, 3));
        var selectedPlan = presenter.ResolveDrawPlan(document, new EsRect(0, 0, width, height), range, measurer);

        var drawn = Assert.Single(empty.Lines);
        var selection = Assert.Single(selectedPlan.SelectionRects);

        // 選択は文字列の実寸の幅（行の矩形の幅 84 ではない）
        Assert.True(selection.Width < 40, $"selection width={selection.Width}");
        Assert.True(selection.Width > 5, $"selection width={selection.Width}");

        // 文字を描いて、選択の範囲の中に文字の画素があることを確かめる
        measurer.Width = width;
        measurer.Height = height;
        measurer.Plan = selectedPlan;
        measurer.Measure(new Size(width, height));
        measurer.Arrange(new Rect(0, 0, width, height));

        using var target = new RenderTargetBitmap(new PixelSize(width, height), new Vector(96, 96));
        target.Render(measurer);
        var buffer = Marshal.AllocHGlobal(stride * height);
        try
        {
            target.CopyPixels(new PixelRect(0, 0, width, height), buffer, stride * height, stride);

            var ink = 0;
            var inkLeft = int.MaxValue;
            var inkRight = int.MinValue;
            for (var x = 0; x < width; x++)
            {
                for (var y = 0; y < height; y++)
                {
                    var pixel = ReadPixel(buffer, stride, x, y);
                    if (pixel.Alpha > 0 && pixel.Red < 128 && pixel.Green < 128 && pixel.Blue < 128)
                    {
                        ink++;
                        inkLeft = Math.Min(inkLeft, x);
                        inkRight = Math.Max(inkRight, x);
                    }
                }
            }

            Assert.True(ink > 0, $"selection={selection} drawnTextX={drawn.TextX}");

            // 選択の範囲が文字の描いた範囲と一致する（文字の外へ広がらない・文字を覆う）
            Assert.True(Math.Abs(selection.X - inkLeft) <= 4, $"selection.X={selection.X} inkLeft={inkLeft}");
            Assert.True(Math.Abs(selection.Right - (inkRight + 1)) <= 4, $"selection.Right={selection.Right} inkRight={inkRight}");
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>計画が空の場合は何も描かないことを確認する。</summary>
    [AvaloniaFact]
    internal void 計画が空なら描かない()
    {
        const int size = 20;
        const int stride = size * 4;
        var overlay = new TextRecognitionOverlayControl { Width = size, Height = size };

        overlay.Measure(new Size(size, size));
        overlay.Arrange(new Rect(0, 0, size, size));

        using var target = new RenderTargetBitmap(new PixelSize(size, size), new Vector(96, 96));
        target.Render(overlay);
        var buffer = Marshal.AllocHGlobal(stride * size);
        try
        {
            target.CopyPixels(new PixelRect(0, 0, size, size), buffer, stride * size, stride);
            Assert.Equal(0, ReadPixel(buffer, stride, 10, 10).Alpha);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>画素を 1 つ読む（BGRA の並び）。</summary>
    /// <param name="buffer">画素の先頭。</param>
    /// <param name="stride">1 行のバイト数。</param>
    /// <param name="x">X 座標。</param>
    /// <param name="y">Y 座標。</param>
    /// <returns>読み取った画素。</returns>
    private static (byte Blue, byte Green, byte Red, byte Alpha) ReadPixel(IntPtr buffer, int stride, int x, int y)
    {
        var offset = (y * stride) + (x * 4);
        return (
            Marshal.ReadByte(buffer, offset),
            Marshal.ReadByte(buffer, offset + 1),
            Marshal.ReadByte(buffer, offset + 2),
            Marshal.ReadByte(buffer, offset + 3));
    }
}
