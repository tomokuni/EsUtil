using EsUtil.Feature.Loupe;
using EsUtil.Feature.Marquee;
using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.AreaSelector.Tests;

/// <summary><see cref="AreaSelectorChildValues"/> の単体テスト（設定とモードから子の値への解決）。</summary>
/// <remarks>UI 非依存の値の解決のため、UI 初期化なしの <c>[Fact]</c> で並列検証できる。</remarks>
public class AreaSelectorChildValuesTests
{
    /// <summary>検証用の設定を生成する（部分変更の基点）。</summary>
    /// <returns>既定の設定。</returns>
    private static AreaSelectorOptions CreateOptions() => AreaSelectorOptions.Default;

    /// <summary>検証用の外観を生成する（ホストが与えた現在値の想定）。</summary>
    /// <returns>既定の外観。</returns>
    private static MarqueeAppearance CreateAppearance() => MarqueeAppearance.Default;

    /// <summary>選択矩形を使うモードでは全面暗転とハンドルと入力を有効にすることを検証する。</summary>
    [Fact]
    internal void 解決_選択矩形を使うモードでは全面暗転とハンドルと入力を有効にする()
    {
        var values = AreaSelectorCore.ResolveChildValues(CreateOptions(), AreaSelectorMode.Select, CreateAppearance());

        Assert.True(values.MarqueeAppearance.ShowOuterMask);
        Assert.True(values.MarqueeAppearance.ShowHandles);
        Assert.True(values.IsHitTestVisible);
    }

    /// <summary>ハイライト表示のみのモードではハンドルと入力を無効にすることを検証する。</summary>
    [Fact]
    internal void 解決_ハイライト表示のみのモードではハンドルと入力を無効にする()
    {
        var values = AreaSelectorCore.ResolveChildValues(CreateOptions(), AreaSelectorMode.Highlight, CreateAppearance());

        // 暗転マスクの可否はホストの外観が単一所有する（ハイライト表示のみのモードでも暗転色は反映する）
        Assert.True(values.MarqueeAppearance.ShowOuterMask);
        Assert.False(values.MarqueeAppearance.ShowHandles);
        Assert.False(values.IsHitTestVisible);
    }

    /// <summary>未定義のモードが選択矩形を使わない扱いになることを検証する。</summary>
    /// <remarks>モードの解釈はコアが単一所有するため、本テストはその結果が値へ伝わることを確認する。</remarks>
    [Fact]
    internal void 解決_未定義のモードは選択矩形を使わない扱いになる()
    {
        var values = AreaSelectorCore.ResolveChildValues(CreateOptions(), (AreaSelectorMode)999, CreateAppearance());

        Assert.False(values.MarqueeAppearance.ShowHandles);
        Assert.False(values.IsHitTestVisible);
    }

    /// <summary>ホストが与えた外観を保ち、モードから導出する項目だけを上書きすることを検証する。</summary>
    /// <remarks>ハイライト矩形は実行時状態のため本値に含めない（子コントロールが現在値を持ち続ける）。</remarks>
    [Fact]
    internal void 解決_外観は指定した値を保つ()
    {
        var appearance = MarqueeAppearance.Default with { OuterMaskColor = System.Drawing.Color.Red, ShowSizeLabel = false };

        var values = AreaSelectorCore.ResolveChildValues(CreateOptions(), AreaSelectorMode.Select, appearance);

        Assert.Equal(System.Drawing.Color.Red, values.MarqueeAppearance.OuterMaskColor);
        Assert.False(values.MarqueeAppearance.ShowSizeLabel);
    }

    /// <summary>外観が null の場合は例外になることを検証する。</summary>
    [Fact]
    internal void 解決_外観がnullなら例外()
        => Assert.Throws<ArgumentNullException>(
            () => AreaSelectorCore.ResolveChildValues(CreateOptions(), AreaSelectorMode.Select, null!));

    /// <summary>設定の値がそのまま写されることを検証する。</summary>
    /// <remarks>設定の差し替えで実行時状態（外観・ハイライト矩形）を失わないことを確認する。</remarks>
    [Fact]
    internal void 解決_設定の値はそのまま写される()
    {
        var options = CreateOptions() with
        {
            Marquee = MarqueeOptions.Default with { HandleSize = 14.0, MinSelectionSize = 9.0 },
            Loupe = LoupeOptions.Default with { RequestedSize = 240 },
            LoupeOffset = 32.0,
        };

        var values = AreaSelectorCore.ResolveChildValues(options, AreaSelectorMode.Select, CreateAppearance());

        // 寸法は設定の値を保ち、モードから導出する項目（ハンドルの表示可否）だけが上書きされる
        Assert.Equal(14.0, values.Marquee.HandleSize);
        Assert.Equal(9.0, values.Marquee.MinSelectionSize);
        Assert.Equal(240, values.Loupe.RequestedSize);
        Assert.Equal(32.0, values.LoupeOffset);
    }

    [Fact]
    internal void 等価性は値で判定される()
    {
        var a = AreaSelectorCore.ResolveChildValues(CreateOptions(), AreaSelectorMode.Select, CreateAppearance());
        var b = AreaSelectorCore.ResolveChildValues(CreateOptions(), AreaSelectorMode.Select, CreateAppearance());

        Assert.Equal(a, b);
        Assert.NotEqual(a, AreaSelectorCore.ResolveChildValues(CreateOptions(), AreaSelectorMode.Highlight, CreateAppearance()));
    }

    /// <summary>モードから選択矩形・破線・ルーペの表示可否を判定する。</summary>
    [Theory]
    [InlineData(AreaSelectorMode.Select, true)]
    [InlineData(AreaSelectorMode.Highlight, false)]
    [InlineData((AreaSelectorMode)999, false)]
    internal void 公表判定_モードから表示可否を解決する(AreaSelectorMode mode, bool expected)
    {
        var options = CreateOptions();

        Assert.Equal(expected, AreaSelectorCore.ShouldUseSelection(options, mode));
        Assert.Equal(expected, AreaSelectorCore.ShouldDrawSelectionOverlay(options, mode, hasSelection: true));
    }

    /// <summary>モードと矩形の成立可否からプログラム設定の可否を判定する。</summary>
    [Theory]
    [InlineData(AreaSelectorMode.Select, 10.0, 20.0, true)]
    [InlineData(AreaSelectorMode.Select, 0.0, 20.0, false)]
    [InlineData(AreaSelectorMode.Highlight, 10.0, 20.0, false)]
    internal void 公表判定_矩形の設定可否を解決する(
        AreaSelectorMode mode,
        double width,
        double height,
        bool expected)
        => Assert.Equal(
            expected,
            AreaSelectorCore.CanSetSelection(
                CreateOptions(),
                mode,
                new EsRect(0, 0, width, height)));

    /// <summary>ルーペと座標ラベルの表示可否を判定する。</summary>
    [Theory]
    [InlineData(true, true, true, true)]
    [InlineData(true, false, true, false)]
    [InlineData(false, true, true, false)]
    [InlineData(true, true, false, false)]
    internal void 公表判定_ルーペと座標ラベルの表示可否を解決する(
        bool showLoupe,
        bool hasSource,
        bool hasCenter,
        bool loupeExpected)
    {
        var options = CreateOptions() with { ShowLoupe = showLoupe };
        var isLoupeVisible = AreaSelectorCore.IsLoupeVisible(
            options,
            AreaSelectorMode.Select,
            hasSource,
            hasCenter);

        Assert.Equal(loupeExpected, isLoupeVisible);
        Assert.False(AreaSelectorCore.ShouldShowCursorCoordLabel(
            showLabel: true,
            isLoupeVisible: true));
        Assert.True(AreaSelectorCore.ShouldShowCursorCoordLabel(
            showLabel: true,
            isLoupeVisible: false));
    }
}