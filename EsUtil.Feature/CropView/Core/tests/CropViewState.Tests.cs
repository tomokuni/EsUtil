using EsUtil.Feature.CropView.Core.Internal;
using Xunit;

namespace EsUtil.Feature.CropView.Tests;

/// <summary><see cref="CropViewState"/> の単体テスト（設定から導出される状態）。</summary>
public class CropViewStateTests
{
    /// <summary>選択矩形の可否が選択の設定に対応することを検証する。</summary>
    /// <param name="isSelectionEnabled">選択矩形を使う設定かどうか。</param>
    /// <param name="expected">選択矩形を使う場合は true。</param>
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    internal void 解決_選択の設定から選択矩形の可否を決める(bool isSelectionEnabled, bool expected)
    {
        var options = CropViewOptions.Default with { IsSelectionEnabled = isSelectionEnabled };

        var state = CropViewState.Resolve(options);

        Assert.Equal(expected, state.UsesSelection);
        Assert.Equal(expected, state.ShowSelectionOverlay);
    }

    /// <summary>選択矩形を使うときに限りルーペを表示してよいことを検証する。</summary>
    /// <param name="isSelectionEnabled">選択矩形を使う設定かどうか。</param>
    /// <param name="showLoupe">ルーペを表示する設定かどうか。</param>
    /// <param name="expected">ルーペを表示してよい場合は true。</param>
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    internal void 解決_ルーペは選択矩形を使う設定で表示設定が有効なときだけ許可する(
        bool isSelectionEnabled, bool showLoupe, bool expected)
    {
        var options = CropViewOptions.Default with
        {
            IsSelectionEnabled = isSelectionEnabled,
            ShowLoupe = showLoupe,
        };

        var state = CropViewState.Resolve(options);

        Assert.Equal(expected, state.IsLoupeEnabled);
    }

    /// <summary>ルーペ表示の可否が画像と中心の有無に依存することを検証する。</summary>
    /// <param name="hasSource">拡大元画像が設定されているかどうか。</param>
    /// <param name="hasCenter">ルーペ中心が設定されているかどうか。</param>
    /// <param name="expected">表示する場合は true。</param>
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    internal void ルーペ表示_画像と中心の両方があるときだけ表示する(bool hasSource, bool hasCenter, bool expected)
        => Assert.Equal(expected, CropViewState.Resolve(CropViewOptions.Default).IsLoupeVisible(hasSource, hasCenter));

    /// <summary>ルーペを表示しない設定では画像と中心があっても表示しないことを検証する。</summary>
    [Fact]
    internal void ルーペ表示_表示しない設定では表示しない()
        => Assert.False(CropViewState
            .Resolve(CropViewOptions.Default with { ShowLoupe = false })
            .IsLoupeVisible(hasSource: true, hasCenter: true));

    /// <summary>選択矩形を使わない設定では画像と中心があってもルーペを表示しないことを検証する。</summary>
    [Fact]
    internal void ルーペ表示_選択矩形を使わない設定では表示しない()
        => Assert.False(CropViewState
            .Resolve(CropViewOptions.Default with { IsSelectionEnabled = false })
            .IsLoupeVisible(hasSource: true, hasCenter: true));

    /// <summary>破線を描くかの合成判断（選択矩形を使うことと選択の有無の両方が必要）を検証する。</summary>
    /// <param name="isSelectionEnabled">選択矩形を使う設定かどうか。</param>
    /// <param name="hasSelection">選択矩形があるかどうか。</param>
    /// <param name="expected">描く場合は true。</param>
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    internal void 破線描画_選択矩形を使う設定と選択の有無の両方が成立したときだけ描く(
        bool isSelectionEnabled, bool hasSelection, bool expected)
    {
        var options = CropViewOptions.Default with { IsSelectionEnabled = isSelectionEnabled };
        Assert.Equal(expected, CropViewState.Resolve(options).ShouldDrawSelectionOverlay(hasSelection));
    }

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
        => Assert.Throws<ArgumentNullException>(() => CropViewState.Resolve(null!));
}