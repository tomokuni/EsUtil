using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Native.Win;
using EsUtil.Platform.Core.Window;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Window;

/// <summary><see cref="EsWindowPlacementMath"/> のテスト（DIP ⇔ 画面物理ピクセルの変換）。</summary>
/// <remarks>
/// 設定ファイルは画面物理ピクセル、MewUI のウィンドウは DIP のため、この変換がずれると<br/>
/// ウィンドウが画面外へ復元される。 純粋関数のみのため UI 初期化なしで並列検証できる。
/// </remarks>
public sealed class EsWindowPlacementMathTests
{
    // ====================================================================
    // DIP → 物理ピクセル
    // ====================================================================

    /// <summary>DPI スケールに応じて座標が物理ピクセルへ変換されることを検証する。</summary>
    /// <param name="x">DIP の X 座標。</param>
    /// <param name="y">DIP の Y 座標。</param>
    /// <param name="scale">DPI スケール係数。</param>
    /// <param name="expectedX">期待する物理 X 座標。</param>
    /// <param name="expectedY">期待する物理 Y 座標。</param>
    [Theory]
    [InlineData(100, 200, 1.0, 100, 200)]
    [InlineData(100, 200, 1.25, 125, 250)]
    [InlineData(100, 200, 1.5, 150, 300)]
    [InlineData(100, 200, 2.0, 200, 400)]
    [InlineData(-40, -20, 1.25, -50, -25)]
    internal void ToPhysicalPixelPoint_スケールを掛けて四捨五入する(
        double x, double y, double scale, int expectedX, int expectedY)
    {
        var result = EsWindowPlacementMath.ToPhysicalPixelPoint(new EsPoint(x, y), scale);

        Assert.Equal(expectedX, result.X);
        Assert.Equal(expectedY, result.Y);
    }

    [Fact]
    internal void ToPhysicalPixelPoint_端数は四捨五入する()
    {
        // 101.6 * 1.25 = 127.0 / 100.4 * 1.25 = 125.5 → 126（0 から遠い側へ丸める）
        var result = EsWindowPlacementMath.ToPhysicalPixelPoint(new EsPoint(101.6, 100.4), 1.25);

        Assert.Equal(127, result.X);
        Assert.Equal(126, result.Y);
    }

    [Fact]
    internal void ToPhysicalPixelPoint_中間値は0から遠い側へ丸める()
    {
        var result = EsWindowPlacementMath.ToPhysicalPixelPoint(new EsPoint(80.4, -80.4), 1.25);

        Assert.Equal(101, result.X);
        Assert.Equal(-101, result.Y);
    }

    /// <summary>無効なスケール（0 以下・非数）は 1.0 として扱われることを検証する。</summary>
    /// <param name="scale">DPI スケール係数。</param>
    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    internal void ToPhysicalPixelPoint_無効なスケールは1として扱う(double scale)
    {
        var result = EsWindowPlacementMath.ToPhysicalPixelPoint(new EsPoint(100, 200), scale);

        Assert.Equal(100, result.X);
        Assert.Equal(200, result.Y);
    }

    /// <summary>DPI スケールに応じてサイズが物理ピクセルへ変換されることを検証する。</summary>
    /// <param name="width">DIP の幅。</param>
    /// <param name="height">DIP の高さ。</param>
    /// <param name="scale">DPI スケール係数。</param>
    /// <param name="expectedWidth">期待する物理幅。</param>
    /// <param name="expectedHeight">期待する物理高さ。</param>
    [Theory]
    [InlineData(1200, 800, 1.0, 1200, 800)]
    [InlineData(1200, 800, 1.25, 1500, 1000)]
    [InlineData(1200, 800, 1.5, 1800, 1200)]
    internal void ToPhysicalPixelSize_スケールを掛けて四捨五入する(
        double width, double height, double scale, int expectedWidth, int expectedHeight)
    {
        var result = EsWindowPlacementMath.ToPhysicalPixelSize(new EsSize(width, height), scale);

        Assert.Equal(expectedWidth, result.Width);
        Assert.Equal(expectedHeight, result.Height);
    }
    /// <summary>変換後のサイズが 0 にならないことを検証する（0 サイズのウィンドウで復元不能になるのを防ぐ）。</summary>
    /// <param name="width">DIP の幅。</param>
    /// <param name="height">DIP の高さ。</param>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.1, 0.1)]
    [InlineData(-100, -50)]
    internal void ToPhysicalPixelSize_最小1へクランプする(double width, double height)
    {
        var result = EsWindowPlacementMath.ToPhysicalPixelSize(new EsSize(width, height), 1.0);

        Assert.Equal(1, result.Width);
        Assert.Equal(1, result.Height);
    }

    // ====================================================================
    // 物理ピクセル → DIP
    // ====================================================================

    /// <summary>物理ピクセルの座標が DIP へ戻ることを検証する。</summary>
    /// <param name="x">物理 X 座標。</param>
    /// <param name="y">物理 Y 座標。</param>
    /// <param name="scale">DPI スケール係数。</param>
    /// <param name="expectedX">期待する DIP X 座標。</param>
    /// <param name="expectedY">期待する DIP Y 座標。</param>
    [Theory]
    [InlineData(100, 200, 1.0, 100, 200)]
    [InlineData(125, 250, 1.25, 100, 200)]
    [InlineData(-50, -25, 1.25, -40, -20)]
    internal void ToDipPoint_スケールで割る(
        int x, int y, double scale, double expectedX, double expectedY)
    {
        var result = EsWindowPlacementMath.ToDipPoint(new EsPointInt(x, y), scale);

        Assert.Equal(expectedX, result.X, 6);
        Assert.Equal(expectedY, result.Y, 6);
    }

    [Fact]
    internal void ToDipPoint_無効なスケールは1として扱う()
    {
        var result = EsWindowPlacementMath.ToDipPoint(new EsPointInt(100, 200), 0);

        Assert.Equal(100, result.X);
        Assert.Equal(200, result.Y);
    }

    /// <summary>DIP → 物理 → DIP の往復で値が保たれることを検証する。</summary>
    /// <param name="scale">DPI スケール係数。</param>
    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    internal void 往復_DIPから物理を経て元へ戻る(double scale)
    {
        var original = new EsPoint(1234, 567);

        var physical = EsWindowPlacementMath.ToPhysicalPixelPoint(original, scale);
        var restored = EsWindowPlacementMath.ToDipPoint(physical, scale);

        // 物理ピクセルは整数のため、往復では 1 スケール単位（= 1/scale DIP）以内の誤差を許容する
        Assert.Equal(original.X, restored.X, 1.0 / scale);
        Assert.Equal(original.Y, restored.Y, 1.0 / scale);
    }

    // ====================================================================
    // 復元可否の判定
    // ====================================================================

    [Fact]
    internal void IsUsable_幅と高さが正ならtrueを返す()
    {
        Assert.True(EsWindowPlacementMath.IsUsable(new EsRectInt(10, 20, 1200, 800)));
    }

    /// <summary>幅または高さが 0 以下の場合は復元しないことを検証する。</summary>
    [Fact]
    internal void IsUsable_幅か高さが0以下ならfalseを返す()
    {
        Assert.False(EsWindowPlacementMath.IsUsable(new EsRectInt(10, 20, 0, 800)));
        Assert.False(EsWindowPlacementMath.IsUsable(new EsRectInt(10, 20, 1200, 0)));
        Assert.False(EsWindowPlacementMath.IsUsable(new EsRectInt(10, 20, -100, -50)));
    }

    [Fact]
    internal void IsUsable_nullはfalseを返す()
    {
        Assert.False(EsWindowPlacementMath.IsUsable(null));
    }

    [Fact]
    internal void CanRestore_画面内の配置は復元できる()
    {
        Assert.True(EsWindowPlacementMath.CanRestore(
            new EsRectInt(100, 100, 800, 400), new EsRectInt(0, 0, 1920, 1080)));
    }

    [Fact]
    internal void CanRestore_画面外の配置は復元しない()
    {
        Assert.False(EsWindowPlacementMath.CanRestore(
            new EsRectInt(
                WinVirtualScreen.OffScreenCoord,
                WinVirtualScreen.OffScreenCoord,
                800,
                400),
            new EsRectInt(0, 0, 1920, 1080)));
    }

    [Fact]
    internal void CanRestore_重なりが最小未満なら復元しない()
    {
        // 右端が表示領域から 63 ピクセルだけ内側（64 未満）
        Assert.False(EsWindowPlacementMath.CanRestore(
            new EsRectInt(-800 + 63, 100, 800, 400), new EsRectInt(0, 0, 1920, 1080)));
    }

    [Fact]
    internal void CanRestore_壊れたサイズは復元しない()
    {
        Assert.False(EsWindowPlacementMath.CanRestore(null, new EsRectInt(0, 0, 1920, 1080)));
        Assert.False(EsWindowPlacementMath.CanRestore(new EsRectInt(0, 0, 0, 400), new EsRectInt(0, 0, 1920, 1080)));
    }

    [Fact]
    internal void ToRestorableState_最小化は通常表示にする()
    {
        Assert.Equal(EsWindowState.Normal, EsWindowPlacementMath.ToRestorableState(EsWindowState.Minimized));
        Assert.Equal(EsWindowState.Maximized, EsWindowPlacementMath.ToRestorableState(EsWindowState.Maximized));
        Assert.Equal(EsWindowState.Normal, EsWindowPlacementMath.ToRestorableState(EsWindowState.Normal));
    }

    [Fact]
    internal void ClampToVisibleArea_はみ出した位置だけを内側へ収める()
    {
        var clamped = EsWindowPlacementMath.ClampToVisibleArea(
            new EsRectInt(-500, -200, 800, 400), new EsRectInt(0, 0, 1920, 1080));

        Assert.Equal(0, clamped.X);
        Assert.Equal(0, clamped.Y);
        Assert.Equal(800, clamped.Width);
        Assert.Equal(400, clamped.Height);
    }

    [Fact]
    internal void ClampToVisibleArea_画面より大きい場合は左上を表示領域へ合わせる()
    {
        var clamped = EsWindowPlacementMath.ClampToVisibleArea(
            new EsRectInt(100, 100, 3000, 2000), new EsRectInt(0, 0, 1920, 1080));

        Assert.Equal(0, clamped.X);
        Assert.Equal(0, clamped.Y);
    }

    [Fact]
    internal void ToPhysicalLength_DPI倍率を掛ける()
    {
        Assert.Equal(800, EsWindowPlacementMath.ToPhysicalLength(800, 1.0));
        Assert.Equal(1000, EsWindowPlacementMath.ToPhysicalLength(800, 1.25));
        Assert.Equal(1200, EsWindowPlacementMath.ToPhysicalLength(800, 1.5));
    }

    [Fact]
    internal void ToClientLength_外寸DIPから物理枠を差し引く()
        => Assert.Equal(627.2, EsWindowPlacementMath.ToClientLength(640.0, 16, 1.25), 5);

    [Fact]
    internal void ToOuterPhysicalLength_クライアントDIPへ物理枠を加える()
        => Assert.Equal(800, EsWindowPlacementMath.ToOuterPhysicalLength(627.2, 16, 1.25));

    [Fact]
    internal void ToClientLength_外寸物理ピクセルから物理枠を差し引く()
        => Assert.Equal(627.2, EsWindowPlacementMath.ToClientLength(800, 16, 1.25), 5);

    // ====================================================================
    // 表示領域内への補正（重ならなければ原点へ戻す規則）
    // ====================================================================

    /// <summary>プライマリモニタのみの表示領域（1920x1200）。</summary>
    private static readonly EsRect s_primaryArea = new(0, 0, 1920, 1200);

    /// <summary>全モニタの外接矩形（左側に負座標のモニタがある構成）。</summary>
    private static readonly EsRect s_multiMonitorArea = new(-1920, 0, 3840, 1200);

    /// <summary>補正対象のウィンドウサイズ（800x600）。</summary>
    private static readonly EsSize s_defaultWindowSize = new(800, 600);

    [Fact]
    internal void ClampToVisibleArea_領域内の位置はそのまま返す()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(100, 200), s_defaultWindowSize, s_primaryArea);

        Assert.Equal(new EsPoint(100, 200), result);
    }

    [Fact]
    internal void ClampToVisibleArea_右にはみ出す場合は右端へ詰める()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(1500, 100), s_defaultWindowSize, s_primaryArea);

        Assert.Equal(new EsPoint(1120, 100), result);
    }

    [Fact]
    internal void ClampToVisibleArea_下にはみ出す場合は下端へ詰める()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(100, 900), s_defaultWindowSize, s_primaryArea);

        Assert.Equal(new EsPoint(100, 600), result);
    }

    [Fact]
    internal void ClampToVisibleArea_左にはみ出す場合は左端へ詰める()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(-100, 100), s_defaultWindowSize, s_primaryArea);

        Assert.Equal(new EsPoint(0, 100), result);
    }

    [Fact]
    internal void ClampToVisibleArea_上にはみ出す場合は上端へ詰める()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(100, -50), s_defaultWindowSize, s_primaryArea);

        Assert.Equal(new EsPoint(100, 0), result);
    }

    [Theory]
    [InlineData(2000, 100)]
    [InlineData(100, 1300)]
    [InlineData(-900, 100)]
    [InlineData(100, -700)]
    internal void ClampToVisibleArea_完全に領域外の場合は原点へ移動する(double x, double y)
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(x, y), s_defaultWindowSize, s_primaryArea);

        Assert.Equal(new EsPoint(0, 0), result);
    }

    [Theory]
    [InlineData(1920, 100)]
    [InlineData(100, 1200)]
    [InlineData(-800, 100)]
    internal void ClampToVisibleArea_境界で接する場合は重なりとみなさない(double x, double y)
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(x, y), s_defaultWindowSize, s_primaryArea);

        Assert.Equal(new EsPoint(0, 0), result);
    }

    [Fact]
    internal void ClampToVisibleArea_ウィンドウが領域より大きい場合は先頭へ寄せる()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(100, 100), new EsSize(2400, 1400), s_primaryArea);

        Assert.Equal(new EsPoint(0, 0), result);
    }

    [Fact]
    internal void ClampToVisibleArea_負座標を含む領域内の位置はそのまま返す()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(-1500, 100), s_defaultWindowSize, s_multiMonitorArea);

        Assert.Equal(new EsPoint(-1500, 100), result);
    }

    [Fact]
    internal void ClampToVisibleArea_負座標を含む領域の右端へ詰める()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(1500, 100), s_defaultWindowSize, s_multiMonitorArea);

        Assert.Equal(new EsPoint(1120, 100), result);
    }
}
