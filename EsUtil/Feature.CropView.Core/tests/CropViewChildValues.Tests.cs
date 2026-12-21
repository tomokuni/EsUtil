using EsUtil.Feature.Loupe;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.SelectionOverlay;
using Xunit;

namespace EsUtil.Feature.CropView.Tests;

/// <summary><see cref="CropViewChildValues"/> の単体テスト（設定とモードから子の値への解決）。</summary>
public class CropViewChildValuesTests
{
    /// <summary>選択矩形を使うモードでは選択矩形を表示・入力可能にし、ハンドルを有効にすることを検証する。</summary>
    /// <param name="mode">動作モード。</param>
    [Theory]
    [InlineData(CropViewMode.Crop)]
    [InlineData(CropViewMode.AreaSelect)]
    internal void 解決_選択矩形を使うモードでは表示と入力を有効にする(CropViewMode mode)
    {
        var values = CropViewChildValues.Resolve(CropViewOptions.Default, mode, MarqueeAppearance.Default);

        Assert.True(values.IsMarqueeVisible);
        Assert.True(values.IsMarqueeHitTestVisible);
        Assert.True(values.MarqueeAppearance.ShowHandles);
        Assert.True(values.IsLoupeEnabled);
    }

    /// <summary>選択矩形を使わない場合は選択矩形を非表示・入力不可にし、ルーペを無効にすることを検証する。</summary>
    /// <param name="mode">動作モード。</param>
    /// <param name="isSelectionEnabled">選択矩形を使う設定かどうか。</param>
    [Theory]
    [InlineData(CropViewMode.None, true)]
    [InlineData(CropViewMode.Crop, false)]
    [InlineData(CropViewMode.AreaSelect, false)]
    internal void 解決_選択矩形を使わない場合は表示と入力を無効にする(CropViewMode mode, bool isSelectionEnabled)
    {
        var options = CropViewOptions.Default with { IsSelectionEnabled = isSelectionEnabled };

        var values = CropViewChildValues.Resolve(options, mode, MarqueeAppearance.Default);

        Assert.False(values.IsMarqueeVisible);
        Assert.False(values.IsMarqueeHitTestVisible);
        Assert.False(values.MarqueeAppearance.ShowHandles);
        Assert.False(values.IsLoupeEnabled);
    }

    /// <summary>ルーペの表示を無効にしても選択矩形は使えることを検証する。</summary>
    [Fact]
    internal void 解決_ルーペを表示しない設定でも選択矩形は有効になる()
    {
        var values = CropViewChildValues.Resolve(
            CropViewOptions.Default with { ShowLoupe = false }, CropViewMode.Crop, MarqueeAppearance.Default);

        Assert.True(values.IsMarqueeVisible);
        Assert.True(values.IsMarqueeHitTestVisible);
        Assert.False(values.IsLoupeEnabled);
    }

    /// <summary>ホストが与えた外観を保ち、表示可否だけを上書きすることを検証する。</summary>
    [Fact]
    internal void 解決_外観は指定した値を保つ()
    {
        var appearance = MarqueeAppearance.Default with { OuterMaskColor = System.Drawing.Color.Red, ShowSizeLabel = false };

        var values = CropViewChildValues.Resolve(CropViewOptions.Default, CropViewMode.Crop, appearance);

        Assert.Equal(System.Drawing.Color.Red, values.MarqueeAppearance.OuterMaskColor);
        Assert.False(values.MarqueeAppearance.ShowSizeLabel);
        Assert.True(values.MarqueeAppearance.ShowHandles);
    }

    /// <summary>設定の値がそのまま写され、選択矩形の値は領域選択の解決結果と一致することを検証する。</summary>
    [Fact]
    internal void 解決_設定の値はそのまま写される()
    {
        var options = CropViewOptions.Default with
        {
            Overlay = SelectionOverlayOptions.Default with
            {
                Marquee = MarqueeOptions.Default with { HandleSize = 14.0, MinSelectionSize = 9.0 },
                Loupe = LoupeOptions.Default with { RequestedSize = 240 },
                LoupeOffset = 32.0,
            },
        };

        var values = CropViewChildValues.Resolve(options, CropViewMode.Crop, MarqueeAppearance.Default);

        Assert.Equal(14.0, values.Marquee.HandleSize);
        Assert.Equal(9.0, values.Marquee.MinSelectionSize);
        Assert.Equal(240, values.Loupe.RequestedSize);
        Assert.Equal(32.0, values.LoupeOffset);
    }

    /// <summary>null の引数で例外になることを検証する。</summary>
    [Fact]
    internal void 解決_引数がnullなら例外()
    {
        Assert.Throws<ArgumentNullException>(
            () => CropViewChildValues.Resolve(null!, CropViewMode.Crop, MarqueeAppearance.Default));
        Assert.Throws<ArgumentNullException>(
            () => CropViewChildValues.Resolve(CropViewOptions.Default, CropViewMode.Crop, null!));
    }

    /// <summary>等価性が値で判定されることを検証する。</summary>
    [Fact]
    internal void 等価性は値で判定される()
    {
        var a = CropViewChildValues.Resolve(CropViewOptions.Default, CropViewMode.Crop, MarqueeAppearance.Default);
        var b = CropViewChildValues.Resolve(CropViewOptions.Default, CropViewMode.Crop, MarqueeAppearance.Default);

        Assert.Equal(a, b);
        Assert.NotEqual(a, CropViewChildValues.Resolve(CropViewOptions.Default, CropViewMode.None, MarqueeAppearance.Default));
    }
}
