using EsUtil.Feature.AreaSelector.Core.Internal;
using Xunit;

namespace EsUtil.Feature.AreaSelector.Tests;

/// <summary><see cref="AreaSelectorState"/> の単体テスト（モードと設定から導出される状態）。</summary>
/// <remarks>純粋な分岐のみのため、UI 初期化なしの <c>[Fact]</c> で並列検証できる。</remarks>
public class AreaSelectorStateTests
{
    /// <summary>選択矩形と破線の可否がモードに対応することを検証する。</summary>
    /// <param name="mode">動作モード。</param>
    /// <param name="expected">選択矩形を使用する場合は true。</param>
    [Theory]
    [InlineData(AreaSelectorMode.Select, true)]
    [InlineData(AreaSelectorMode.Highlight, false)]
    internal void 解決_選択矩形を使うモードでは選択矩形と破線が有効になる(AreaSelectorMode mode, bool expected)
    {
        var state = AreaSelectorState.Resolve(mode, AreaSelectorOptions.Default);

        Assert.Equal(expected, state.UsesSelection);
        Assert.Equal(expected, state.ShowSelectionOverlay);
    }

    /// <summary>選択矩形を使うモードでのみルーペを表示することを検証する。</summary>
    /// <param name="mode">動作モード。</param>
    /// <param name="expected">ルーペを表示する場合は true。</param>
    [Theory]
    [InlineData(AreaSelectorMode.Select, true)]
    [InlineData(AreaSelectorMode.Highlight, false)]
    internal void ルーペ表示_選択矩形を使うモードでは画像と中心の有無に応じて可否が決まる(AreaSelectorMode mode, bool expected)
        => Assert.Equal(expected, AreaSelectorState
            .Resolve(mode, AreaSelectorOptions.Default)
            .IsLoupeVisible(hasSource: true, hasCenter: true));

    /// <summary>ShowLoupe が false の場合、選択矩形を使うモードでもルーペを表示しないことを検証する。</summary>
    [Fact]
    internal void ルーペ表示_ShowLoupeがfalseなら表示しない()
    {
        var state = AreaSelectorState.Resolve(
            AreaSelectorMode.Select, AreaSelectorOptions.Default with { ShowLoupe = false });

        Assert.True(state.UsesSelection);
        Assert.False(state.IsLoupeEnabled);
        Assert.False(state.IsLoupeVisible(hasSource: true, hasCenter: true));
    }

    /// <summary>拡大元画像または中心が未設定の場合はルーペを表示しないことを検証する。</summary>
    /// <param name="hasSource">拡大元画像が設定されているかどうか。</param>
    /// <param name="hasCenter">ルーペ中心が設定されているかどうか。</param>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    internal void ルーペ表示_画像または中心が未設定では選択矩形を使うモードでも表示しない(bool hasSource, bool hasCenter)
        => Assert.False(AreaSelectorState
            .Resolve(AreaSelectorMode.Select, AreaSelectorOptions.Default)
            .IsLoupeVisible(hasSource, hasCenter));

    /// <summary>未定義の値でも例外にならず選択矩形を使わない扱いになることを検証する。</summary>
    [Fact]
    internal void 解決_未定義の値は選択矩形を使わない扱いになる()
    {
        var state = AreaSelectorState.Resolve((AreaSelectorMode)999, AreaSelectorOptions.Default);

        Assert.False(state.UsesSelection);
        Assert.False(state.ShowSelectionOverlay);
    }

    /// <summary>設定が null の場合は例外になることを検証する。</summary>
    [Fact]
    internal void 解決_設定がnullなら例外()
        => Assert.Throws<ArgumentNullException>(
            () => AreaSelectorState.Resolve(AreaSelectorMode.Select, null!));

    /// <summary>破線を描くかの合成判断（モードと選択の有無の両方が必要）を検証する。</summary>
    /// <param name="mode">動作モード。</param>
    /// <param name="hasSelection">選択矩形があるかどうか。</param>
    /// <param name="expected">描く場合は true。</param>
    [Theory]
    [InlineData(AreaSelectorMode.Select, true, true)]
    [InlineData(AreaSelectorMode.Select, false, false)]
    [InlineData(AreaSelectorMode.Highlight, true, false)]
    [InlineData(AreaSelectorMode.Highlight, false, false)]
    internal void 破線描画_モードと選択の有無の両方が成立したときだけ描く(AreaSelectorMode mode, bool hasSelection, bool expected)
        => Assert.Equal(expected, AreaSelectorState
            .Resolve(mode, AreaSelectorOptions.Default)
            .ShouldDrawSelectionOverlay(hasSelection));
}