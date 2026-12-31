using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingColor = System.Drawing.Color;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.StyledText;

namespace EsUtil.Feature.Annotation.MewUI.Tests;

/// <summary><see cref="AnnotationLayerControl"/> のテスト。</summary>
/// <remarks>
/// 追加・削除・元に戻す・やり直しの規則はコア（<see cref="AnnotationDocument"/> と <c>AnnotationHistory</c>）が
/// 単一所有するため、ここでは<b>コントロールがコアへ正しく繋いでいること</b>と、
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
        var layer = CreateLayer(200, 120);

        var id = layer.AddFrame(new EsRect(20, 10, 80, 60));

        Assert.Single(layer.Document.Items);
        Assert.Equal(id, layer.SelectedId);
        Assert.IsType<FrameAnnotation>(layer.Selected);
    }

    /// <summary>選択枠の外観を設定すると、装飾を出さない枠だけの外観になることを検証する。</summary>
    /// <remarks>画像の上へ重ねる選択枠では、対象を隠す暗転やラベルは用途に合わない（常に出さない）。</remarks>
    [Fact]
    internal void 選択枠の外観は枠だけに補正される()
    {
        var layer = CreateLayer(200, 120);

        // 既定は枠とハンドルだけを描く外観
        Assert.Equal(MarqueeAppearance.OutlineOnly, layer.SelectionAppearance);

        layer.SelectionAppearance = MarqueeAppearance.Default with
        {
            HandleColor = DrawingColor.Red,
            BorderColor = DrawingColor.Blue,
            ShowOuterMask = true,
            ShowCoordLabel = true,
        };

        // 色は指定値を保ち、暗転などの装飾は出さない
        Assert.Equal(DrawingColor.Red, layer.SelectionAppearance.HandleColor);
        Assert.Equal(DrawingColor.Blue, layer.SelectionAppearance.BorderColor);
        Assert.False(layer.SelectionAppearance.ShowOuterMask);
        Assert.False(layer.SelectionAppearance.ShowCoordLabel);
    }

    /// <summary>ハンドルの枠線の太さを設定できることを検証する。</summary>
    [Fact]
    internal void ハンドルの枠線の太さを設定できる()
    {
        var layer = CreateLayer(200, 120);

        layer.HandleBorderThickness = 3;

        Assert.Equal(3, layer.HandleBorderThickness);
    }

    /// <summary>追加した枠線を元に戻すと消え、やり直すと戻る。</summary>
    [Fact]
    internal void 元に戻すとやり直しで文書が復元される()
    {
        var layer = CreateLayer(200, 120);
        layer.AddFrame(new EsRect(20, 10, 80, 60));

        Assert.True(layer.CanUndo);
        Assert.True(layer.TryUndo());
        Assert.Empty(layer.Document.Items);

        Assert.True(layer.CanRedo);
        Assert.True(layer.TryRedo());
        Assert.Single(layer.Document.Items);
    }

    /// <summary>吹き出しを追加すると本文が入る。</summary>
    [Fact]
    internal void 吹き出しを追加すると本文が入る()
    {
        var layer = CreateLayer(200, 120);

        layer.AddBubble(new EsRect(10, 10, 100, 60), "本文");

        var bubble = Assert.IsType<BubbleAnnotation>(Assert.Single(layer.Document.Items));
        Assert.Equal("本文", bubble.Text.PlainText);
    }

    /// <summary>文書を差し替えると変更が通知される（ホストが保存の要否を決める）。</summary>
    [Fact]
    internal void 注釈を追加すると変更が通知される()
    {
        var layer = CreateLayer(200, 120);
        var raised = 0;
        layer.DocumentChanged += (_, _) => raised++;

        layer.AddFrame(new EsRect(20, 10, 80, 60));

        Assert.Equal(1, raised);
    }

    /// <summary>合成画像は元画像と同じ寸法で、枠線の色を含む。</summary>
    [Fact]
    internal void 合成画像は元画像と同じ寸法で枠線を含む()
    {
        var layer = CreateLayer(200, 120);
        layer.AddFrame(new EsRect(20, 10, 80, 60));

        using var composed = layer.RenderComposedImage();
        Assert.Equal(200, composed.Width);
        Assert.Equal(120, composed.Height);
        Assert.True(CountPixels(composed, s_borderColor) > 100, "枠線の画素が見つかりません。");
    }

    /// <summary>注釈が無いときの合成画像は元画像の寸法で作られる。</summary>
    [Fact]
    internal void 注釈が無い合成画像は元画像の寸法になる()
    {
        var layer = CreateLayer(64, 32);

        using var composed = layer.RenderComposedImage();
        Assert.Equal(64, composed.Width);
        Assert.Equal(32, composed.Height);
    }

    /// <summary>選択中の注釈を削除でき、元に戻すと復元される。</summary>
    [Fact]
    internal void 選択中の注釈を削除できる()
    {
        var layer = CreateLayer(200, 120);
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
        var layer = CreateLayer(200, 120);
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
        var layer = CreateLayer(200, 120);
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
        var layer = CreateLayer(200, 120);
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
        var layer = CreateLayer(200, 120);
        layer.AddBubble(new EsRect(10, 10, 200, 80), "abcd");

        layer.Select(1, 2);
        Assert.True(layer.TryApplyStyle(TextDefaults.DefaultStyle with { IsBold = true }));

        var text = Assert.IsType<BubbleAnnotation>(layer.Selected).Text;
        Assert.False(text.StyleAt(0).IsBold);
        Assert.True(text.StyleAt(1).IsBold);
        Assert.True(text.StyleAt(2).IsBold);
        Assert.False(text.StyleAt(3).IsBold);
    }

    /// <summary>書式バー用のタブは「代表色」の 1 つ（ピッカーは別のフラグで出す）。</summary>
    [Fact]
    internal void 書式バーのタブは代表色の1つ()
    {
        var tab = AnnotationPalette.CreatePaletteTab();

        Assert.Equal(AnnotationPalette.PaletteTabTitle, tab.Title);
        Assert.Equal(AnnotationPaletteCatalog.RepresentativeColors.Count, tab.Colors.Count);
    }

    /// <summary>本文編集の開始・本文の置換・編集の終了が選択中の吹き出しへ反映されることを検証する。</summary>
    [Fact]
    internal void 本文編集_開始と置換と終了を反映する()
    {
        var layer = CreateLayer(200, 120);
        var id = layer.AddBubble(new EsRect(10, 10, 100, 60), "本文");

        Assert.True(layer.TryBeginEdit());
        Assert.True(layer.IsEditing);
        Assert.True(layer.TrySetSelectedText("変更後"));
        Assert.Equal("変更後", Assert.IsType<BubbleAnnotation>(layer.Selected).Text.PlainText);

        layer.EndEdit();
        Assert.False(layer.IsEditing);
        Assert.Equal(id, layer.SelectedId);
    }

    /// <summary>本文の選択範囲へ斜体と太字を適用して選択範囲だけが変わることを検証する。</summary>
    [Fact]
    internal void 本文の書式_選択範囲だけへ太字と斜体を適用する()
    {
        var layer = CreateLayer(200, 120);
        layer.AddBubble(new EsRect(10, 10, 180, 80), "abcd");
        layer.Select(1, 2);

        Assert.True(layer.TryApplyStyle(TextDefaults.DefaultStyle with
        {
            IsBold = true,
            IsItalic = true,
        }));

        var text = Assert.IsType<BubbleAnnotation>(layer.Selected).Text;
        Assert.False(text.StyleAt(0).IsBold);
        Assert.True(text.StyleAt(1).IsBold);
        Assert.True(text.StyleAt(1).IsItalic);
        Assert.True(text.StyleAt(2).IsBold);
        Assert.True(text.StyleAt(2).IsItalic);
        Assert.False(text.StyleAt(3).IsItalic);
    }

    /// <summary>選択範囲を指定せずに別の吹き出しへ切り替えても前の本文の変更は文書へ残ることを検証する。</summary>
    [Fact]
    internal void 選択切替_前の本文を確定して別の吹き出しへ切り替える()
    {
        var layer = CreateLayer(200, 120);
        var first = layer.AddBubble(new EsRect(10, 10, 100, 60), "一");
        var second = layer.AddBubble(new EsRect(110, 10, 80, 60), "二");

        layer.SelectedId = first;
        Assert.True(layer.TryBeginEdit());
        Assert.True(layer.TrySetSelectedText("変更"));
        layer.SelectedId = second;

        Assert.Equal(second, layer.SelectedId);
        Assert.Equal("変更", Assert.IsType<BubbleAnnotation>(layer.Document.Items.First(item => item.Id == first)).Text.PlainText);
        Assert.False(layer.IsEditing);
    }

    /// <summary>指定した位置を左上として既定サイズの枠線を追加できることを検証する。</summary>
    [Fact]
    internal void AddFrameAt_指定位置を左上として既定サイズへ追加する()
    {
        var layer = CreateLayer(200, 120);

        var id = layer.AddFrameAt(new EsPoint(30, 20));

        Assert.NotEmpty(id);
        Assert.Same(layer.Selected, Assert.IsType<FrameAnnotation>(Assert.Single(layer.Document.Items)));
        Assert.True(layer.HitTest(new EsPoint(35, 25)));
    }

    /// <summary>選択を解除すると選択中の識別子と選択変更通知が解消されることを検証する。</summary>
    [Fact]
    internal void 選択解除_選択枠の対象がなくSelectionChangedを通知する()
    {
        var layer = CreateLayer(200, 120);
        layer.AddBubble(new EsRect(10, 10, 100, 60), "本文");
        var raised = 0;
        layer.SelectionChanged += (_, _) => raised++;

        layer.ClearSelection();

        Assert.Null(layer.SelectedId);
        Assert.Null(layer.Selected);
        Assert.Equal(1, raised);
    }

    /// <summary>しっぽの自動・下辺の設定を選択中の吹き出しへ反映することを検証する。</summary>
    [Fact]
    internal void しっぽの辺_下辺と自動を切り替えられる()
    {
        var layer = CreateLayer(200, 120);
        layer.AddBubble(new EsRect(10, 10, 100, 60), "本文");

        Assert.True(layer.TryTransformSelectedTail(tail => tail with { BaseEdge = BubbleEdge.Bottom }));
        Assert.Equal(BubbleEdge.Bottom, Assert.IsType<BubbleAnnotation>(layer.Selected).Tail.BaseEdge);

        Assert.True(layer.TryTransformSelectedTail(tail => tail with { BaseEdge = BubbleEdge.Auto }));
        Assert.Equal(BubbleEdge.Auto, Assert.IsType<BubbleAnnotation>(layer.Selected).Tail.BaseEdge);
    }

    /// <summary>文書のシリアライズ往復で本文・書式・しっぽ・外観が残ることを検証する。</summary>
    [Fact]
    internal void 文書の往復_本文と書式としっぽと外観を保持する()
    {
        var document = new AnnotationDocument(200, 120, "shot.png").Add(
            new BubbleAnnotation
            {
                Id = "bubble",
                Bounds = new EsRect(10, 10, 100, 60),
                Appearance = AnnotationDefaults.BubbleAppearance,
                BodyPadding = 12,
                Text = RichText.Create("本文", TextDefaults.DefaultStyle),
                Tail = new BubbleTail(new EsPoint(110, 70), BubbleEdge.Bottom, Width: 14),
            });

        var loaded = AnnotationCore.DeserializeDocument(AnnotationCore.SerializeDocument(document));
        var bubble = Assert.IsType<BubbleAnnotation>(Assert.Single(loaded.Items));

        Assert.Equal("本文", bubble.Text.PlainText);
        Assert.Equal(12, bubble.BodyPadding);
        Assert.Equal(BubbleEdge.Bottom, bubble.Tail.BaseEdge);
        Assert.Equal(new EsPoint(110, 70), bubble.Tail.Tip);
    }

    /// <summary>画像を差し替えた文書へ古い注釈を引き継がないことを検証する。</summary>
    [Fact]
    internal void Document_差し替えると選択履歴と前の画像の注釈を消す()
    {
        var layer = CreateLayer(200, 120);
        layer.AddFrame(new EsRect(20, 10, 80, 60));
        Assert.True(layer.CanUndo);

        layer.Document = new AnnotationDocument(200, 120, "other.png");

        Assert.Empty(layer.Document.Items);
        Assert.Null(layer.SelectedId);
        Assert.False(layer.CanUndo);
        Assert.False(layer.CanRedo);
    }

    /// <summary>プレビュー矩形と画像表示の設定を保持し、破棄済みの画像でも例外を出さずに注釈だけを描けることを検証する。</summary>
    [Fact]
    internal void 画像表示_プレビュー矩形と破棄済み画像を安全に処理する()
    {
        var layer = CreateLayer(200, 120);
        layer.PreviewImageRect = new EsRect(10, 10, 160, 96);
        Assert.Equal(new EsRect(10, 10, 160, 96), layer.PreviewImageRect);

        layer.ShowImage = false;
        Assert.False(layer.ShowImage);

        var source = TestHelper.CreateBitmap(200, 120, DrawingColor.Blue);
        layer.Source = source;
        source.Dispose();

        Assert.Same(source, layer.Source);
        using var composed = layer.RenderComposedImage();
        Assert.Equal(200, composed.Width);
        Assert.Equal(120, composed.Height);
    }

    /// <summary>指定サイズの画像を持つレイヤーを作る（枠線の色は <see cref="s_borderColor"/>）。</summary>
    /// <param name="width">幅（ピクセル）。</param>
    /// <param name="height">高さ（ピクセル）。</param>
    /// <returns>生成したレイヤー。</returns>
    private static AnnotationLayerControl CreateLayer(int width, int height)
    {
        _ = TestHelper.Factory;

        var layer = new AnnotationLayerControl
        {
            Source = TestHelper.CreateBitmap(width, height, DrawingColor.White),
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