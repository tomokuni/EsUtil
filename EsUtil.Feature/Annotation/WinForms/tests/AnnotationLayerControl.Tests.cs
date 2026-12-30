using EsUtil.Platform.Core.Geometry;
using EsUtil.Feature.StyledText.WinForms;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingColor = System.Drawing.Color;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.StyledText;

namespace EsUtil.Feature.Annotation.WinForms.Tests;

/// <summary><see cref="AnnotationLayerControl"/> のテスト（WinForms 版）。</summary>
/// <remarks>
/// 追加・削除・元に戻すの規則はコアが単一所有するため、ここでは<b>コントロールがコアへ正しく繋いでいること</b>と、
/// <b>合成画像が元画像と同じ寸法で注釈を含むこと</b>を確かめる。
/// </remarks>
public class AnnotationLayerControlTests
{
    /// <summary>枠線の色（合成画像の画素で識別するための目印）。</summary>
    private static readonly DrawingColor s_borderColor = DrawingColor.FromArgb(255, 220, 20, 60);

    /// <summary>枠線を追加すると文書へ入り、選択される。</summary>
    [Fact]
    internal void 枠線を追加すると文書へ入り選択される()
    {
        using var layer = CreateLayer(200, 120);

        var id = layer.AddFrame(new EsRect(20, 10, 80, 60));

        Assert.Single(layer.Document.Items);
        Assert.Equal(id, layer.SelectedId);
        Assert.IsType<FrameAnnotation>(layer.Selected);
    }

    /// <summary>選択枠の外観を設定すると、装飾を出さない枠だけの外観になることを検証する。</summary>
    [Fact]
    internal void 選択枠の外観は枠だけに補正される()
    {
        using var layer = CreateLayer(200, 120);

        // 既定は枠とハンドルだけを描く外観
        Assert.Equal(MarqueeAppearance.OutlineOnly, layer.SelectionAppearance);

        layer.SelectionAppearance = MarqueeAppearance.Default with
        {
            HandleColor = DrawingColor.Red,
            BorderColor = DrawingColor.Blue,
            ShowOuterMask = true,
        };

        // 色は指定値を保ち、暗転などの装飾は出さない
        Assert.Equal(DrawingColor.Red, layer.SelectionAppearance.HandleColor);
        Assert.Equal(DrawingColor.Blue, layer.SelectionAppearance.BorderColor);
        Assert.False(layer.SelectionAppearance.ShowOuterMask);
        Assert.False(layer.SelectionAppearance.ShowCoordLabel);
    }

    /// <summary>ハンドルの枠線の太さの設定が描画の設定へ届くことを検証する。</summary>
    [Fact]
    internal void ハンドルの枠線の太さを設定できる()
    {
        using var layer = CreateLayer(200, 120);

        layer.HandleBorderThickness = 3;

        Assert.Equal(3, layer.HandleBorderThickness);
    }

    /// <summary>追加した枠線を元に戻すと消え、やり直すと戻る。</summary>
    [Fact]
    internal void 元に戻すとやり直しで文書が復元される()
    {
        using var layer = CreateLayer(200, 120);
        layer.AddFrame(new EsRect(20, 10, 80, 60));

        Assert.True(layer.TryUndo());
        Assert.Empty(layer.Document.Items);
        Assert.True(layer.TryRedo());
        Assert.Single(layer.Document.Items);
    }

    /// <summary>選択中の本文の矩形は、枠線と余白を除いた本文の範囲を DIP で返す。</summary>
    /// <remarks>本文編集コントロールと書式バーはこの矩形へ置く（枠線を含む矩形と取り違えると本文の上に重なる）。</remarks>
    [Fact]
    internal void 選択中の本文の矩形は本文の範囲をDIPで返す()
    {
        using var layer = CreateLayer(200, 120);
        layer.AddBubble(new EsRect(10, 20, 100, 60), "本文");
        var bubble = Assert.IsType<BubbleAnnotation>(layer.Selected);

        var bounds = layer.GetSelectedBoundsRect();
        var body = layer.GetSelectedBodyRect();
        var expected = bubble.ResolveBodyRect();

        Assert.Equal((float)expected.X, body.X, 3);
        Assert.Equal((float)expected.Y, body.Y, 3);
        Assert.Equal((float)expected.Width, body.Width, 3);
        Assert.Equal((float)expected.Height, body.Height, 3);
        Assert.True(body.Width < bounds.Width, $"body={body} bounds={bounds}");
    }

    /// <summary>吹き出しを追加すると本文が入る。</summary>
    [Fact]
    internal void 吹き出しを追加すると本文が入る()
    {
        using var layer = CreateLayer(200, 120);

        layer.AddBubble(new EsRect(10, 10, 100, 60), "本文");

        var bubble = Assert.IsType<BubbleAnnotation>(Assert.Single(layer.Document.Items));
        Assert.Equal("本文", bubble.Text.PlainText);
    }

    /// <summary>合成画像は元画像と同じ寸法で、枠線の色を含む。</summary>
    [Fact]
    internal void 合成画像は元画像と同じ寸法で枠線を含む()
    {
        using var layer = CreateLayer(200, 120);
        layer.AddFrame(new EsRect(20, 10, 80, 60));

        using var composed = layer.RenderComposedImage();
        Assert.Equal(200, composed.Width);
        Assert.Equal(120, composed.Height);
        Assert.True(CountPixels(composed, s_borderColor) > 100, "枠線の画素が見つかりません。");
    }

    /// <summary>本文の実寸は文字数と文字サイズに比例する。</summary>
    [Fact]
    internal void 本文の実寸は文字数に比例する()
    {
        var style = TextDefaults.DefaultStyle with { FontSize = 20 };

        var shortSize = RichTextPainter.Measure("あ", style);
        var longSize = RichTextPainter.Measure("ああああ", style);

        Assert.True(longSize.Width > shortSize.Width);
        Assert.True(shortSize.Height >= style.FontSize);
    }

    /// <summary>選択中の注釈を削除でき、元に戻すと復元される。</summary>
    [Fact]
    internal void 選択中の注釈を削除できる()
    {
        using var layer = CreateLayer(200, 120);
        layer.AddFrame(new EsRect(20, 10, 80, 60));

        Assert.True(layer.TryDeleteSelected());
        Assert.Empty(layer.Document.Items);
        Assert.Null(layer.SelectedId);

        Assert.True(layer.TryUndo());
        Assert.Single(layer.Document.Items);
    }

    /// <summary>本文の余白は安全域へ補正される。</summary>
    [Fact]
    internal void 本文の余白は安全域へ補正される()
    {
        using var layer = CreateLayer(200, 120);
        layer.AddBubble(new EsRect(10, 10, 100, 60), "本文");

        Assert.True(layer.TrySetSelectedBodyPadding(AnnotationLimits.BodyPaddingMax + 1000));

        Assert.Equal(
            AnnotationLimits.BodyPaddingMax,
            Assert.IsType<BubbleAnnotation>(layer.Selected).BodyPadding);
    }

    /// <summary>外観は安全域へ補正される（外枠と角丸）。</summary>
    [Fact]
    internal void 外観は安全域へ補正される()
    {
        using var layer = CreateLayer(200, 120);
        layer.AddFrame(new EsRect(20, 10, 80, 60));

        Assert.True(layer.TryTransformSelectedAppearance(
            appearance => appearance with { BorderThickness = 0, CornerRadius = double.NaN }));

        var item = layer.Selected;
        Assert.NotNull(item);
        Assert.Equal(AnnotationLimits.BorderThicknessMin, item.Appearance.BorderThickness);
        Assert.Equal(0, item.Appearance.CornerRadius);
    }

    /// <summary>しっぽの先端だけが動き、幅は安全域へ補正される。</summary>
    [Fact]
    internal void しっぽの先端だけが動く()
    {
        using var layer = CreateLayer(200, 120);
        layer.AddBubble(new EsRect(10, 10, 100, 60), "本文");
        var before = Assert.IsType<BubbleAnnotation>(layer.Selected).Bounds;

        Assert.True(layer.TryTransformSelectedTail(tail => tail with { Tip = new EsPoint(90, 20), Width = 0 }));

        var after = Assert.IsType<BubbleAnnotation>(layer.Selected);
        Assert.Equal(before, after.Bounds);
        Assert.Equal(new EsPoint(90, 20), after.Tail.Tip);
        Assert.Equal(AnnotationLimits.TailWidthMin, after.Tail.Width);
    }

    /// <summary>書式は選択した範囲だけに効く（キャレットだけの状態では変えない）。</summary>
    [Fact]
    internal void 書式は選択した範囲だけに効く()
    {
        using var layer = CreateLayer(200, 120);
        layer.AddBubble(new EsRect(10, 10, 200, 80), "abcd");

        layer.Select(1, 2);
        Assert.True(layer.TryApplyStyle(TextDefaults.DefaultStyle with { IsBold = true }));

        var text = Assert.IsType<BubbleAnnotation>(layer.Selected).Text;
        Assert.False(text.StyleAt(0).IsBold);
        Assert.True(text.StyleAt(1).IsBold);
        Assert.True(text.StyleAt(2).IsBold);
        Assert.False(text.StyleAt(3).IsBold);
    }

    /// <summary>本文の編集中も本文を合成画像へ描く（文字が消えない）。</summary>
    /// <remarks>
    /// 本 UI は本文を別の入力欄で表示しない。 編集中に本文の描画を止めると、文字が消えて入力内容を
    /// 確認できなくなる。
    /// </remarks>
    [Fact]
    internal void 本文の編集中も本文を合成画像へ描く()
    {
        var textColor = DrawingColor.FromArgb(255, 0, 0, 255);
        using var layer = CreateLayer(200, 120);
        layer.DraftDefaults = layer.DraftDefaults with
        {
            TextStyle = layer.DraftDefaults.TextStyle with { Color = textColor },
        };
        layer.AddBubble(new EsRect(10, 10, 160, 90), "本文");

        Assert.True(layer.TryBeginEdit());
        using var composed = layer.RenderComposedImage();
        Assert.True(CountPixels(composed, textColor) > 0, "編集中に本文が描かれていません。");
    }

    /// <summary>代表色は 112 色ある。</summary>
    [Fact]
    internal void 代表色は112色ある()
    {
        Assert.Equal(112, AnnotationPalette.RepresentativeColors.Count);
    }

    /// <summary>クライアント座標（物理ピクセル）とローカル DIP の変換が DPI の倍率に従う。</summary>
    /// <remarks>
    /// <b>座標は DIP、GDI+ は物理ピクセル</b>である: 換算を忘れると高 DPI で当たり判定が押した位置からずれる。
    /// </remarks>
    [Fact]
    internal void クライアント座標とDIPの変換はDPIの倍率に従う()
    {
        using var layer = CreateLayer(200, 120);
        layer.ClientToPixelScaling = 1.5;

        var dip = layer.FromClientPixels(new System.Drawing.Point(150, 96));
        Assert.Equal(100, dip.X, 3);
        Assert.Equal(64, dip.Y, 3);

        var pixels = layer.ToClientPixels(dip);
        Assert.Equal(150, pixels.X);
        Assert.Equal(96, pixels.Y);
    }

    /// <summary>本文の矩形を物理ピクセルの矩形へ換算する（高 DPI では 1.5 倍になる）。</summary>
    /// <remarks>本文編集コントロールを重ねる位置に使う（換算しないと本文と重ならない）。</remarks>
    [Fact]
    internal void 本文の矩形はDPIの倍率で物理ピクセルへ換算される()
    {
        using var layer = CreateLayer(200, 120);
        layer.ClientToPixelScaling = 1.5;
        layer.AddBubble(new EsRect(10, 20, 100, 60), "本文");

        var body = layer.GetSelectedBodyRect();
        var pixels = layer.ToClientPixels(body);

        Assert.Equal(1.5, pixels.Width / body.Width, 1);
        Assert.Equal(1.5, pixels.Height / body.Height, 1);
        Assert.InRange(pixels.Width, (int)Math.Round(body.Width * 1.5) - 1, (int)Math.Round(body.Width * 1.5) + 1);
    }

    /// <summary>座標を指定して枠線を追加すると既定サイズで選択されることを検証する。</summary>
    [Fact]
    internal void AddFrameAt_押した座標を左上にして既定サイズで追加する()
    {
        using var layer = CreateLayer(800, 600);
        layer.Size = new System.Drawing.Size(800, 600);
        layer.PreviewImageRect = new EsRect(0, 0, 800, 600);

        var id = layer.AddFrameAt(new EsPoint(30, 40));

        Assert.Equal(id, layer.SelectedId);
        var frame = Assert.IsType<FrameAnnotation>(layer.Selected);
        Assert.InRange(frame.Bounds.X, 29, 31);
        Assert.InRange(frame.Bounds.Y, 39, 41);
        Assert.True(frame.Bounds.Width > 0);
        Assert.True(frame.Bounds.Height > 0);
    }

    /// <summary>選択の解除で選択枠とハンドルを消し、選択通知を残さないことを検証する。</summary>
    [Fact]
    internal void SelectedId_nullで選択を解除する()
    {
        using var layer = CreateLayer(200, 120);
        var id = layer.AddFrame(new EsRect(20, 10, 80, 60));
        var changes = 0;
        layer.SelectionChanged += (_, _) => changes++;

        layer.SelectedId = null;

        Assert.Null(layer.SelectedId);
        Assert.Null(layer.Selected);
        Assert.True(changes >= 1);
    }

    /// <summary>選択中の注釈を最前面へ移すと重なり順が変わることを検証する。</summary>
    [Fact]
    internal void TryBringSelectedToFront_選択中の注釈を末尾へ移す()
    {
        using var layer = CreateLayer(200, 120);
        var back = layer.AddFrame(new EsRect(20, 10, 80, 60));
        var front = layer.AddFrame(new EsRect(30, 20, 80, 60));
        layer.SelectedId = back;

        Assert.True(layer.TryBringSelectedToFront());

        Assert.Equal(front, layer.Document.Items[0].Id);
        Assert.Equal(back, layer.Document.Items[^1].Id);
    }

    /// <summary>しっぽの基準辺を下へ変えると付け根の線を本体の内側へ隠せることを検証する。</summary>
    [Fact]
    internal void TryTransformSelectedTail_下辺で付け根を本体へ隠す()
    {
        using var layer = CreateLayer(200, 120);
        layer.AddBubble(new EsRect(10, 10, 100, 60), "本文");

        Assert.True(layer.TryTransformSelectedTail(
            static tail => tail with
            {
                BaseEdge = BubbleEdge.Bottom,
                Tip = new EsPoint(60, 90),
            }));

        var bubble = Assert.IsType<BubbleAnnotation>(layer.Selected);
        Assert.Equal(BubbleEdge.Bottom, bubble.Tail.BaseEdge);
        Assert.Equal(new EsPoint(60, 90), bubble.Tail.Tip);
    }

    /// <summary>しっぽを自動へ変えると先端のある方向へ辺を選ぶことを検証する。</summary>
    [Fact]
    internal void TryTransformSelectedTail_自動で先端の方向へ辺を選ぶ()
    {
        using var layer = CreateLayer(200, 120);
        layer.AddBubble(new EsRect(40, 40, 100, 60), "本文");

        Assert.True(layer.TryTransformSelectedTail(
            static tail => tail with
            {
                BaseEdge = BubbleEdge.Auto,
                Tip = new EsPoint(150, 130),
            }));

        var bubble = Assert.IsType<BubbleAnnotation>(layer.Selected);
        Assert.Equal(BubbleEdge.Auto, bubble.Tail.BaseEdge);
        Assert.Equal(new EsPoint(150, 120), bubble.Tail.Tip);
    }

    /// <summary>破棄済みの画像を設定しても例外を出さず、注釈だけを使えることを検証する。</summary>
    [Fact]
    internal void Source_破棄済み画像を設定しても例外にしない()
    {
        using var layer = CreateLayer(200, 120);
        var disposed = EsReadOnlyBitmap.Create(20, 20);
        disposed.Dispose();

        var error = Record.Exception(() => layer.Source = disposed);

        Assert.Null(error);
        Assert.Null(layer.Source);
    }

    /// <summary>指定サイズの画像を持つレイヤーを作る。</summary>
    /// <param name="width">幅（ピクセル）。</param>
    /// <param name="height">高さ（ピクセル）。</param>
    /// <returns>生成したレイヤー。 破棄は呼び出し側。</returns>
    private static AnnotationLayerControl CreateLayer(int width, int height)
    {
        using var bitmap = EsBitmap.Create(width, height, DrawingColor.White);
        bitmap.SetReadOnly();

        var layer = new AnnotationLayerControl
        {
            Source = EsReadOnlyBitmap.FromBitmap(bitmap),
            SourcePixelWidth = width,
            SourcePixelHeight = height,
            Document = new AnnotationDocument(width, height, "shot.png"),
        };

        layer.DraftDefaults = layer.DraftDefaults with
        {
            FrameAppearance = new AnnotationAppearance(s_borderColor, 6, DrawingColor.Transparent, 0),
        };

        return layer;
    }

    /// <summary>画像の中の指定色の画素数を数える。</summary>
    /// <param name="bitmap">対象の画像。</param>
    /// <param name="color">数える色。</param>
    /// <returns>一致する画素数。</returns>
    private static int CountPixels(EsBitmap bitmap, DrawingColor color)
    {
        var count = 0;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                var pixel = bitmap.GetPixel(x, y);
                if (pixel.R == color.R && pixel.G == color.G && pixel.B == color.B)
                {
                    count++;
                }
            }
        }

        return count;
    }
}
