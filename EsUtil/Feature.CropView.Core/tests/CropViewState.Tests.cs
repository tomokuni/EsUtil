using EsUtil.Feature.CropView.Core.Internal;
using Xunit;

namespace EsUtil.Feature.CropView.Tests;

/// <summary><see cref="CropViewState"/> の単体テスト（モードと設定から導出される状態）。</summary>
public class CropViewStateTests
{
    /// <summary>選択矩形の可否がモードと設定に対応することを検証する。</summary>
    /// <param name="mode">動作モード。</param>
    /// <param name="isSelectionEnabled">選択矩形を使う設定かどうか。</param>
    /// <param name="expected">選択矩形を使う場合は true。</param>
    [Theory]
    [InlineData(CropViewMode.Crop, true, true)]
    [InlineData(CropViewMode.AreaSelect, true, true)]
    [InlineData(CropViewMode.None, true, false)]
    [InlineData(CropViewMode.Crop, false, false)]
    [InlineData(CropViewMode.AreaSelect, false, false)]
    [InlineData(CropViewMode.None, false, false)]
    internal void 解決_モードと選択の設定から選択矩形の可否を決める(CropViewMode mode, bool isSelectionEnabled, bool expected)
    {
        var options = CropViewOptions.Default with { IsSelectionEnabled = isSelectionEnabled };

        var state = CropViewState.Resolve(mode, options);

        Assert.Equal(expected, state.UsesSelection);
        Assert.Equal(expected, state.ShowSelectionOverlay);
    }

    /// <summary>選択矩形を使うときに限りルーペを表示してよいことを検証する。</summary>
    /// <param name="mode">動作モード。</param>
    /// <param name="showLoupe">ルーペを表示する設定かどうか。</param>
    /// <param name="expected">ルーペを表示してよい場合は true。</param>
    [Theory]
    [InlineData(CropViewMode.Crop, true, true)]
    [InlineData(CropViewMode.AreaSelect, true, true)]
    [InlineData(CropViewMode.Crop, false, false)]
    [InlineData(CropViewMode.AreaSelect, false, false)]
    [InlineData(CropViewMode.None, true, false)]
    [InlineData(CropViewMode.None, false, false)]
    internal void 解決_ルーペは選択矩形を使うモードで表示設定が有効なときだけ許可する(
        CropViewMode mode, bool showLoupe, bool expected)
    {
        var options = CropViewOptions.Default with { ShowLoupe = showLoupe };

        var state = CropViewState.Resolve(mode, options);

        Assert.Equal(expected, state.IsLoupeEnabled);
    }

    /// <summary>選択の設定が無効なら Crop / AreaSelect でも選択矩形を使わないことを検証する。</summary>
    [Theory]
    [InlineData(CropViewMode.Crop)]
    [InlineData(CropViewMode.AreaSelect)]
    internal void 解決_選択の設定が無効なら選択矩形を使わない(CropViewMode mode)
    {
        var state = CropViewState.Resolve(mode, CropViewOptions.Default with { IsSelectionEnabled = false });

        Assert.False(state.UsesSelection);
        Assert.False(state.IsLoupeEnabled);
    }

    /// <summary>ルーペ表示の可否が画像と中心の有無に依存することを検証する。</summary>
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    internal void ルーペ表示_画像と中心の両方があるときだけ表示する(bool hasSource, bool hasCenter, bool expected)
        => Assert.Equal(expected, CropViewState.Resolve(CropViewMode.Crop, CropViewOptions.Default).IsLoupeVisible(hasSource, hasCenter));

    /// <summary>ルーペを表示しない設定では画像と中心があっても表示しないことを検証する。</summary>
    [Fact]
    internal void ルーペ表示_表示しない設定では表示しない()
        => Assert.False(CropViewState
            .Resolve(CropViewMode.Crop, CropViewOptions.Default with { ShowLoupe = false })
            .IsLoupeVisible(hasSource: true, hasCenter: true));

    /// <summary>破線を描くかの合成判断（選択矩形を使うことと選択の有無の両方が必要）を検証する。</summary>
    /// <param name="mode">動作モード。</param>
    /// <param name="hasSelection">選択矩形があるかどうか。</param>
    /// <param name="expected">描く場合は true。</param>
    [Theory]
    [InlineData(CropViewMode.Crop, true, true)]
    [InlineData(CropViewMode.Crop, false, false)]
    [InlineData(CropViewMode.AreaSelect, true, true)]
    [InlineData(CropViewMode.None, true, false)]
    internal void 破線描画_選択矩形を使うモードと選択の有無の両方が成立したときだけ描く(
        CropViewMode mode, bool hasSelection, bool expected)
        => Assert.Equal(expected, CropViewState.Resolve(mode, CropViewOptions.Default).ShouldDrawSelectionOverlay(hasSelection));

    /// <summary>カーソル座標ラベルはルーペ非表示のときだけ出すことを検証する。</summary>
    /// <param name="showLabel">設定で表示が有効かどうか。</param>
    /// <param name="isLoupeVisible">ルーペを表示しているかどうか。</param>
    /// <param name="expected">表示する場合は true。</param>
    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    internal void 座標ラベル_ルーペを表示中は出さない(bool showLabel, bool isLoupeVisible, bool expected)
        => Assert.Equal(expected, CropViewState.ShouldShowCursorCoordLabel(showLabel, isLoupeVisible));

    /// <summary>設定が null の場合に例外になることを検証する。</summary>
    [Fact]
    internal void 解決_設定がnullなら例外()
        => Assert.Throws<ArgumentNullException>(() => CropViewState.Resolve(CropViewMode.Crop, null!));
}
