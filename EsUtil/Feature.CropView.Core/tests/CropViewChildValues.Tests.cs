using EsUtil.Feature.Loupe;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.AreaSelector;
using Xunit;

namespace EsUtil.Feature.CropView.Tests;

/// <summary><see cref="CropViewChildValues"/> の単体テスト（設定から子の値への解決）。</summary>
public class CropViewChildValuesTests
{
    /// <summary>選択が有効な場合は領域選択を表示・入力可能にし、ルーペを有効にすることを検証する。</summary>
    [Fact]
    internal void 解決_選択が有効な場合は表示と入力を有効にする()
    {
        var values = CropViewChildValues.Resolve(CropViewOptions.Default, MarqueeAppearance.Default);

        Assert.Equal(AreaSelectorMode.Select, values.AreaSelectorMode);
        Assert.True(values.IsAreaSelectorVisible);
        Assert.True(values.IsAreaSelectorHitTestVisible);
        Assert.True(values.AreaSelector.ShowLoupe);
        Assert.True(values.IsLoupeEnabled);
    }

    /// <summary>選択が無効な場合は領域選択を非表示・入力不可にし、ルーペを無効にすることを検証する。</summary>
    [Fact]
    internal void 解決_選択が無効な場合は表示と入力を無効にする()
    {
        var options = CropViewOptions.Default with { IsSelectionEnabled = false };

        var values = CropViewChildValues.Resolve(options, MarqueeAppearance.Default);

        Assert.Equal(AreaSelectorMode.Select, values.AreaSelectorMode);
        Assert.False(values.IsAreaSelectorVisible);
        Assert.False(values.IsAreaSelectorHitTestVisible);
        Assert.False(values.AreaSelector.ShowLoupe);
        Assert.False(values.IsLoupeEnabled);
    }

    /// <summary>ルーペの表示を無効にしても選択矩形は使えることを検証する。</summary>
    [Fact]
    internal void 解決_ルーペを表示しない設定でも選択矩形は有効になる()
    {
        var values = CropViewChildValues.Resolve(
            CropViewOptions.Default with { ShowLoupe = false }, MarqueeAppearance.Default);

        Assert.True(values.IsAreaSelectorVisible);
        Assert.True(values.IsAreaSelectorHitTestVisible);
        Assert.False(values.AreaSelector.ShowLoupe);
        Assert.False(values.IsLoupeEnabled);
    }

    /// <summary>設定の値がそのまま写され、ShowLoupe だけが有効可否へ合わせられることを検証する。</summary>
    [Fact]
    internal void 解決_設定の値はそのまま写される()
    {
        var options = CropViewOptions.Default with
        {
            AreaSelector = AreaSelectorOptions.Default with
            {
                Marquee = MarqueeOptions.Default with { HandleSize = 14.0, MinSelectionSize = 9.0 },
                Loupe = LoupeOptions.Default with { RequestedSize = 240 },
                LoupeOffset = 32.0,
            },
        };

        var values = CropViewChildValues.Resolve(options, MarqueeAppearance.Default);

        Assert.Equal(14.0, values.AreaSelector.Marquee.HandleSize);
        Assert.Equal(9.0, values.AreaSelector.Marquee.MinSelectionSize);
        Assert.Equal(240, values.AreaSelector.Loupe.RequestedSize);
        Assert.Equal(32.0, values.AreaSelector.LoupeOffset);
    }

    /// <summary>null の引数で例外になることを検証する。</summary>
    [Fact]
    internal void 解決_引数がnullなら例外()
    {
        Assert.Throws<ArgumentNullException>(
            () => CropViewChildValues.Resolve(null!, MarqueeAppearance.Default));
        Assert.Throws<ArgumentNullException>(
            () => CropViewChildValues.Resolve(CropViewOptions.Default, null!));
    }

    /// <summary>等価性が値で判定されることを検証する。</summary>
    [Fact]
    internal void 等価性は値で判定される()
    {
        var a = CropViewChildValues.Resolve(CropViewOptions.Default, MarqueeAppearance.Default);
        var b = CropViewChildValues.Resolve(CropViewOptions.Default, MarqueeAppearance.Default);

        Assert.Equal(a, b);
        Assert.NotEqual(a, CropViewChildValues.Resolve(
            CropViewOptions.Default with { IsSelectionEnabled = false }, MarqueeAppearance.Default));
    }
}