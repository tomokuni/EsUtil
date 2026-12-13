using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.Marquee.Tests;

/// <summary><see cref="MarqueePresenter.ResolveCoordLabelText"/> の単体テスト（カーソル座標ラベルの文言と基準点）。</summary>
/// <remarks>
/// 文言（対象座標の文字列化）と基準点（DIP 座標 + オフセット）の出所が異なることを検証する。<br/>
/// 座標変換はコア（<see cref="MarqueeGeometry"/> の解決）が済ませているため、本層は座標変換ポートを受け取らない。<br/>
/// UI フレームワークに依存しないため、UI 初期化なしの <c>[Fact]</c> で並列検証できる。
/// </remarks>
public class MarqueePresenterLabelTextsTests
{
    /// <summary>検証に使う幾何を生成する（マウス位置の 2 表現だけを指定する）。</summary>
    /// <param name="mouseSource">マウス位置（対象座標）。</param>
    /// <param name="mouseDip">マウス位置（DIP。 座標変換後）。</param>
    /// <param name="isPointerOver">ポインターが描画領域の上にあるかどうか（省略時は true）。</param>
    /// <returns>カーソル座標ラベルの検証に必要な値だけを持つ幾何。</returns>
    private static MarqueeGeometry CreateGeometry(EsPoint mouseSource, EsPoint mouseDip, bool isPointerOver = true)
        => new(new EsSize(200, 100), null, null, null, null, mouseSource, mouseDip, isPointerOver);

    /// <summary>ポインターが描画領域の外にあるときは座標ラベルを解決しないことを検証する。</summary>
    /// <remarks>
    /// 最後に居た位置へ貼り付いたままにすると、カーソルの無い場所へ座標が出る。
    /// </remarks>
    [Fact]
    internal void ResolveCoordLabelText_ポインターが領域の外なら解決しない()
    {
        var geometry = CreateGeometry(new EsPoint(30, 40), new EsPoint(15, 20), isPointerOver: false);

        var result = MarqueePresenter.ResolveCoordLabelText(geometry, MarqueeAppearance.Default);

        Assert.Null(result);
    }

    /// <summary>表示しない設定でも文言（値）を解決することを検証する。</summary>
    /// <remarks>
    /// 計画は表示可否で値を消さない（表示可否は配置指示が持ち、描くかどうかは描画側が決める）。<br/>
    /// したがって本メソッドは表示可否の門を持たない。
    /// </remarks>
    [Fact]
    internal void ResolveCoordLabelText_表示しない設定でも文言を解決する()
    {
        var appearance = MarqueeAppearance.Default with { ShowCoordLabel = false };

        var result = MarqueePresenter.ResolveCoordLabelText(
            CreateGeometry(new EsPoint(10, 20), new EsPoint(10, 20)), appearance);

        Assert.Equal(new EsPoint(10, 20).Format(), result!.Value.Text);
    }

    /// <summary>文言が対象座標から作られることを検証する（DIP ではない）。</summary>
    [Fact]
    internal void ResolveCoordLabelText_文言は対象座標から作る()
    {
        // 表示スケール 2 のポートを模した幾何（対象 (30,40) は DIP (15,20)）
        var geometry = CreateGeometry(new EsPoint(30, 40), new EsPoint(15, 20));

        var result = MarqueePresenter.ResolveCoordLabelText(geometry, MarqueeAppearance.Default);

        Assert.Equal(new EsPoint(30, 40).Format(), result!.Value.Text);
    }

    /// <summary>基準点が DIP 座標とオフセットから求められることを検証する。</summary>
    [Fact]
    internal void ResolveCoordLabelText_基準点はDIPとオフセットから求める()
    {
        var appearance = MarqueeAppearance.Default with { CoordLabelOffset = 8.0 };
        var geometry = CreateGeometry(new EsPoint(30, 40), new EsPoint(15, 20));

        var result = MarqueePresenter.ResolveCoordLabelText(geometry, appearance);

        Assert.Equal(new EsPoint(23, 28), result!.Value.Point);
    }

    /// <summary>クランプ領域が描画領域のサイズになることを検証する。</summary>
    [Fact]
    internal void ResolveCoordLabelText_クランプ領域は描画領域のサイズになる()
    {
        var geometry = CreateGeometry(new EsPoint(30, 40), new EsPoint(30, 40));

        var result = MarqueePresenter.ResolveCoordLabelText(geometry, MarqueeAppearance.Default);

        Assert.Equal(new EsSize(200, 100), result!.Value.ClampArea);
    }

    /// <summary>サイズラベルのクランプ領域が描画領域のサイズになることを検証する。</summary>
    /// <remarks>選択を右端・下端へ寄せたときにラベルが領域の外へ出て切れないことを保証する。</remarks>
    [Fact]
    internal void ResolveSizeLabelText_クランプ領域は描画領域のサイズになる()
    {
        // 右端に寄せた選択（ラベルは幅が広いので右へはみ出す）
        var geometry = CreateGeometry(new EsPoint(30, 40), new EsPoint(30, 40)) with
        {
            FocusDipRect = new EsRect(180, 70, 15, 20),
        };

        var result = MarqueePresenter.ResolveSizeLabelText(
            geometry, MarqueeAppearance.Default, displayScaleScaling: 1.0, overrideProvider: null, displayScalingProvider: null);

        Assert.Equal(new EsSize(200, 100), result!.Value.ClampArea);
    }
}
