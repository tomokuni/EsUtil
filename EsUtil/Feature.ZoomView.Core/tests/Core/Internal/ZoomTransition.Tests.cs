using Xunit;
using EsUtil.Feature.ZoomView.Core.Internal;

namespace EsUtil.Feature.ZoomView.Tests.Core.Internal;

/// <summary>ZoomTransition の回帰テスト。</summary>
/// <remarks>
/// ズーム遷移仕様（⊖⊕ 23 段階・Ctrl+ホイール ×1.1・Fit 基準の遷移）を検証する。<br/>
/// バグ修正（ズーム中心維持・Fit 実効倍率の表示状態依存・段階遷移の往復）の回帰防止を目的とする。<br/>
/// UI 初期化を必要としないため、Avalonia ヘッドレスに依存せず並列実行できる。
/// </remarks>
public class ZoomTransitionTests
{
    /// <summary>遷移仕様のテストに使用する既定の設定。</summary>
    private static readonly ZoomOptions s_default = ZoomOptions.Default;

    // ====================================================================
    // レベル集合の完全性（ZoomOptions.Default.ButtonZoomLevels）
    // ====================================================================

    [Fact]
    internal void ButtonZoomLevels_仕様の23段階が昇順で定義されている()
    {
        double[] expected = [10, 12, 15, 20, 25, 33, 40, 50, 62, 75, 80, 90, 100, 110, 125, 150, 200, 250, 300, 350, 400, 450, 500];
        Assert.Equal(expected, s_default.ButtonZoomLevels);
    }

    [Fact]
    internal void ButtonZoomLevels_10から500の範囲で昇順に並んでいる()
    {
        var levels = s_default.ButtonZoomLevels;
        Assert.Equal(s_default.MinZoom, levels[0]);
        Assert.Equal(s_default.MaxZoom, levels[^1]);
        for (int i = 1; i < levels.Count; i++)
        {
            Assert.True(levels[i - 1] < levels[i], $"段階 {i} が昇順でない: {levels[i - 1]} -> {levels[i]}");
        }
    }

    // ====================================================================
    // NextLevel（ズームインの段階遷移）
    // ====================================================================

    [Theory]
    [InlineData(10, 12)]
    [InlineData(25, 33)]
    [InlineData(100, 110)]
    [InlineData(250, 300)]
    [InlineData(450, 500)]
    internal void NextLevel_固定倍率の次の段階へ遷移する(double current, double expected)
    {
        var result = ZoomTransition.NextLevel(current, fitZoom: 33);
        Assert.Equal(expected, result);
    }

    [Fact]
    internal void NextLevel_リスト末尾の500では移動不可()
    {
        var result = ZoomTransition.NextLevel(current: 500, fitZoom: 33);
        Assert.Null(result);
    }

    [Fact]
    internal void NextLevel_リスト外の中間値から次に大きい段階へ遷移する()
    {
        var result = ZoomTransition.NextLevel(current: 30, fitZoom: 33);
        Assert.Equal(33, result);
    }

    [Fact]
    internal void NextLevel_リスト外の500超から移動不可()
    {
        var result = ZoomTransition.NextLevel(current: 600, fitZoom: 33);
        Assert.Null(result);
    }

    [Fact]
    internal void NextLevel_Fit中は実効倍率より大きい最初の段階へ遷移する()
    {
        var result = ZoomTransition.NextLevel(current: 0, fitZoom: 33);
        Assert.Equal(40, result);
    }

    [Fact]
    internal void NextLevel_Fit中の実効倍率が小数でも同じ遷移になる()
    {
        // 実効倍率は小数になり得る（例: ビューポートに応じた Fit 倍率）。
        // 整数レベルとの比較（floor）と等価になることを保証する。
        Assert.Equal(40.0, ZoomTransition.NextLevel(current: 0, fitZoom: 33.5));
        Assert.Equal(40.0, ZoomTransition.NextLevel(current: 0, fitZoom: 39.9));
        Assert.Equal(50.0, ZoomTransition.NextLevel(current: 0, fitZoom: 40.0));
    }

    [Fact]
    internal void NextLevel_Fit中の実効倍率が500以上なら移動不可()
    {
        var result = ZoomTransition.NextLevel(current: 0, fitZoom: 500);
        Assert.Null(result);
    }

    [Fact]
    internal void NextLevel_fitZoomが現在値と次に大きい段階の間にあればfitZoomを挟む()
    {
        // current=100 < fitZoom=102 < next=110 → fitZoom=102 を次の倍率とする（Fit 実効倍率を経由）
        var result = ZoomTransition.NextLevel(current: 100, fitZoom: 102);
        Assert.Equal(102, result);
    }

    [Fact]
    internal void NextLevel_fitZoomが現在値以下なら23段階レベルを優先する()
    {
        // fitZoom=99 <= current=100 のため、fitZoom を挟まず 23 段階レベル（110）を返す
        var result = ZoomTransition.NextLevel(current: 100, fitZoom: 99);
        Assert.Equal(110, result);
    }

    [Fact]
    internal void NextLevel_fitZoomが次に大きい段階以上なら23段階レベルを優先する()
    {
        // fitZoom=115 >= next=110 のため、fitZoom を挟まず 23 段階レベル（110）を返す
        var result = ZoomTransition.NextLevel(current: 100, fitZoom: 115);
        Assert.Equal(110, result);
    }

    [Fact]
    internal void NextLevel_Fit中の実効倍率が範囲外なら下限上限にクランプして遷移する()
    {
        // fitZoom が MinZoom（10）未満 → クランプして 10 （Fit 中）
        var result = ZoomTransition.NextLevel(current: 0, fitZoom: 5);
        Assert.Equal(10, result);
    }

    // ====================================================================
    // PrevLevel（ズームアウトの段階遷移）
    // ====================================================================

    [Theory]
    [InlineData(33, 25)]
    [InlineData(100, 90)]
    [InlineData(250, 200)]
    [InlineData(500, 450)]
    internal void PrevLevel_固定倍率の前の段階へ遷移する(double current, double expected)
    {
        var result = ZoomTransition.PrevLevel(current, fitZoom: 33);
        Assert.Equal(expected, result);
    }

    [Fact]
    internal void PrevLevel_リスト先頭の10では移動不可()
    {
        var result = ZoomTransition.PrevLevel(current: 10, fitZoom: 33);
        Assert.Null(result);
    }

    [Fact]
    internal void PrevLevel_リスト外の中間値から次に小さい段階へ遷移する()
    {
        var result = ZoomTransition.PrevLevel(current: 30, fitZoom: 33);
        Assert.Equal(25, result);
    }

    [Fact]
    internal void PrevLevel_リスト外の10未満から移動不可()
    {
        var result = ZoomTransition.PrevLevel(current: 5, fitZoom: 33);
        Assert.Null(result);
    }

    [Fact]
    internal void PrevLevel_fitZoomが前の段階と現在値の間にあればfitZoomを挟む()
    {
        // prev=10 < fitZoom=11 < current=12 → fitZoom=11 を次の倍率とする（Fit 実効倍率を経由）
        var result = ZoomTransition.PrevLevel(current: 12, fitZoom: 11);
        Assert.Equal(11, result);
    }

    [Fact]
    internal void PrevLevel_fitZoomが前の段階以下なら23段階レベルを優先する()
    {
        // prev=10 >= fitZoom=9 のため、fitZoom を挟まず 23 段階レベル（10）を返す
        var result = ZoomTransition.PrevLevel(current: 12, fitZoom: 9);
        Assert.Equal(10, result);
    }

    [Fact]
    internal void PrevLevel_fitZoomが現在値以上なら23段階レベルを優先する()
    {
        // fitZoom=13 >= current=12 のため、fitZoom を挟まず 23 段階レベル（10）を返す
        var result = ZoomTransition.PrevLevel(current: 12, fitZoom: 13);
        Assert.Equal(10, result);
    }

    [Fact]
    internal void PrevLevel_Fit中は実効倍率より小さい最後の段階へ遷移する()
    {
        var result = ZoomTransition.PrevLevel(current: 0, fitZoom: 33);
        Assert.Equal(25, result);
    }

    [Fact]
    internal void PrevLevel_Fit中の実効倍率が小数でも同じ遷移になる()
    {
        // 整数レベルとの比較（ceil）と等価になることを保証する。
        Assert.Equal(33.0, ZoomTransition.PrevLevel(current: 0, fitZoom: 33.5));
        Assert.Equal(33.0, ZoomTransition.PrevLevel(current: 0, fitZoom: 39.9));
        Assert.Equal(33.0, ZoomTransition.PrevLevel(current: 0, fitZoom: 40.0));
    }

    [Fact]
    internal void PrevLevel_Fit中の実効倍率が10以下なら移動不可()
    {
        var result = ZoomTransition.PrevLevel(current: 0, fitZoom: 10);
        Assert.Null(result);
    }

    // ====================================================================
    // WheelZoomIn（Ctrl+ホイール ズームイン = ×1.1）
    // ====================================================================

    [Fact]
    internal void WheelZoomIn_現在の倍率の110パーセントへ遷移する()
    {
        var result = ZoomTransition.WheelZoomIn(current: 100, fitZoom: 33);
        Assert.Equal(110, result);
    }

    [Fact]
    internal void WheelZoomIn_結果が500にクランプされる()
    {
        var result = ZoomTransition.WheelZoomIn(current: 500, fitZoom: 33);
        Assert.Equal(500, result);
    }

    [Fact]
    internal void WheelZoomIn_10の110パーセントは11に遷移する()
    {
        var result = ZoomTransition.WheelZoomIn(current: 10, fitZoom: 33);
        Assert.Equal(11, result);
    }

    [Fact]
    internal void WheelZoomIn_Fit中は実効倍率の110パーセントへ遷移する()
    {
        var result = ZoomTransition.WheelZoomIn(current: 0, fitZoom: 50);
        Assert.Equal(55, result);
    }

    [Fact]
    internal void WheelZoomIn_Fit中の実効倍率が500以上なら移動不可()
    {
        var result = ZoomTransition.WheelZoomIn(current: 0, fitZoom: 500);
        Assert.Null(result);
    }

    // ====================================================================
    // WheelZoomOut（Ctrl+ホイール ズームアウト = ÷1.1）
    // ====================================================================

    [Fact]
    internal void WheelZoomOut_現在の倍率の110パーセント分の1へ遷移する()
    {
        var result = ZoomTransition.WheelZoomOut(current: 110, fitZoom: 33);
        Assert.Equal(100, result);
    }

    [Fact]
    internal void WheelZoomOut_結果が10にクランプされる()
    {
        var result = ZoomTransition.WheelZoomOut(current: 10, fitZoom: 33);
        Assert.Equal(10, result);
    }

    [Fact]
    internal void WheelZoomOut_Fit中は実効倍率の110パーセント分の1へ遷移する()
    {
        var result = ZoomTransition.WheelZoomOut(current: 0, fitZoom: 50);
        Assert.Equal(45, result);
    }

    [Fact]
    internal void WheelZoomOut_Fit中の実効倍率が10以下なら移動不可()
    {
        var result = ZoomTransition.WheelZoomOut(current: 0, fitZoom: 10);
        Assert.Null(result);
    }

    // ====================================================================
    // CanZoomIn / CanZoomOut
    // ====================================================================

    [Fact]
    internal void CanZoomIn_遷移先があればtrue()
    {
        Assert.True(ZoomTransition.CanZoomIn(current: 25, fitZoom: 33));
        Assert.True(ZoomTransition.CanZoomIn(current: 0, fitZoom: 33));
    }

    [Fact]
    internal void CanZoomIn_遷移先がなければfalse()
    {
        Assert.False(ZoomTransition.CanZoomIn(current: 500, fitZoom: 33));
        Assert.False(ZoomTransition.CanZoomIn(current: 0, fitZoom: 500));
    }

    [Fact]
    internal void CanZoomOut_遷移先があればtrue()
    {
        Assert.True(ZoomTransition.CanZoomOut(current: 25, fitZoom: 33));
        Assert.True(ZoomTransition.CanZoomOut(current: 0, fitZoom: 33));
    }

    [Fact]
    internal void CanZoomOut_遷移先がなければfalse()
    {
        Assert.False(ZoomTransition.CanZoomOut(current: 10, fitZoom: 33));
        Assert.False(ZoomTransition.CanZoomOut(current: 0, fitZoom: 10));
    }

    // ====================================================================
    // BuildAvailability（ズーム可否の導出）
    // ====================================================================

    [Fact]
    internal void BuildAvailability_画像ありで遷移先があれば可になる()
    {
        var (canZoomIn, canZoomOut) = ZoomTransition.BuildAvailability(
            current: 0, fitZoom: 33, ZoomOptions.Default, hasSource: true);

        Assert.True(canZoomIn);
        Assert.True(canZoomOut);
    }

    [Fact]
    internal void BuildAvailability_画像なしなら何れも不可になる()
    {
        var (canZoomIn, canZoomOut) = ZoomTransition.BuildAvailability(
            current: 0, fitZoom: 33, ZoomOptions.Default, hasSource: false);

        Assert.False(canZoomIn);
        Assert.False(canZoomOut);
    }

    [Fact]
    internal void BuildAvailability_画像なしでも固定倍率中は可になる()
    {
        // 固定倍率（current > 0）では画像並びに可否が決まる（ソース未設定でも固定倍率中は遷移可能）
        var (canZoomIn, canZoomOut) = ZoomTransition.BuildAvailability(
            current: 100, fitZoom: 33, ZoomOptions.Default, hasSource: false);

        Assert.True(canZoomIn);
        Assert.True(canZoomOut);
    }
}
