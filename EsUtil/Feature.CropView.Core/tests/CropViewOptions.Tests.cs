using EsUtil.Feature.AreaSelector;
using EsUtil.Feature.ZoomView;
using Xunit;

namespace EsUtil.Feature.CropView.Tests;

/// <summary><see cref="CropViewOptions"/> の単体テスト（既定値・部分変更）。</summary>
public class CropViewOptionsTests
{
    /// <summary>既定値が内包コントロールの既定値と表示スイッチの既定値を持つことを検証する。</summary>
    [Fact]
    internal void 既定値_内包コントロールの既定値と表示スイッチを使う()
    {
        var options = CropViewOptions.Default;

        Assert.Equal(AreaSelectorOptions.Default, options.AreaSelector);
        Assert.Equal(ZoomOptions.Default, options.Zoom);
        Assert.True(options.IsSelectionEnabled);
        Assert.True(options.ShowLoupe);
    }

    /// <summary>新しいインスタンスも既定値に一致することを検証する。</summary>
    [Fact]
    internal void 既定値_新規生成はDefaultと等しい()
        => Assert.Equal(CropViewOptions.Default, new CropViewOptions());

    /// <summary>部分変更が指定した項目だけを差し替えることを検証する。</summary>
    [Fact]
    internal void 部分変更_with式は指定した項目だけを差し替える()
    {
        var areaSelector = AreaSelectorOptions.Default with { LoupeOffset = 32.0 };
        var zoom = ZoomOptions.Default.With(maxZoom: 800);

        var changed = CropViewOptions.Default with
        {
            AreaSelector = areaSelector,
            Zoom = zoom,
            IsSelectionEnabled = false,
            ShowLoupe = false,
        };

        Assert.Equal(areaSelector, changed.AreaSelector);
        Assert.Same(zoom, changed.Zoom);
        Assert.False(changed.IsSelectionEnabled);
        Assert.False(changed.ShowLoupe);
    }

    /// <summary>等価性が値で判定されることを検証する。</summary>
    [Fact]
    internal void 等価性_同じ値の設定は等しい()
    {
        var a = CropViewOptions.Default with { ShowLoupe = false };
        var b = CropViewOptions.Default with { ShowLoupe = false };

        Assert.Equal(a, b);
        Assert.NotEqual(a, CropViewOptions.Default);
    }
}