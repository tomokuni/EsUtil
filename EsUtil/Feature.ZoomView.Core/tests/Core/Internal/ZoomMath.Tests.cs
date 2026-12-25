using EsUtil.Platform.Core.Geometry;
using EsUtil.Feature.ZoomView.Core.Internal;
using Xunit;

namespace EsUtil.Feature.ZoomView.Tests.Core.Internal;

/// <summary>ZoomMath（ズーム表示の幾何計算・純粋関数）の回帰テスト。</summary>
/// <remarks>
/// ズーム中心維持の計算仕様（ズーム率変更時のオフセット算出・クランプ・Fit 実効倍率・座標変換）を検証する。<br/>
/// UI 初期化を必要としないため、Avalonia ヘッドレスに依存せず並列実行できる。
/// </remarks>
public class ZoomMathTests
{
    // ====================================================================
    // FitScale / FitZoomPercent（Fit 実効スケール・倍率）
    // ====================================================================

    [Fact]
    internal void FitScaleとFitZoomPercent_基準軸と未確定寸法を解決する()
    {
        Assert.Equal(0.2, ZoomMath.FitScale(new EsSize(1000, 2000), new EsSize(500, 400)));
        Assert.Equal(0.25, ZoomMath.FitScale(new EsSize(2000, 1000), new EsSize(500, 400)));
        Assert.Equal(1.0, ZoomMath.FitScale(new EsSize(0, 100), new EsSize(500, 400)));
        Assert.Equal(1.0, ZoomMath.FitScale(new EsSize(100, 0), new EsSize(500, 400)));
        Assert.Equal(1.0, ZoomMath.FitScale(new EsSize(1000, 500), new EsSize(0, 0)));

        var percent = ZoomMath.FitZoomPercent(new EsSize(1000, 2000), new EsSize(500, 400));
        var scale = ZoomMath.FitScale(new EsSize(1000, 2000), new EsSize(500, 400));
        Assert.Equal(20.0, percent);
        Assert.Equal(scale * 100.0, percent);
        Assert.Equal(25.0, ZoomMath.FitZoomPercent(new EsSize(2000, 1000), new EsSize(500, 400)));
        Assert.Equal(100.0, ZoomMath.FitZoomPercent(new EsSize(0, 100), new EsSize(500, 400)));
        Assert.Equal(100.0, ZoomMath.FitZoomPercent(new EsSize(100, 0), new EsSize(500, 400)));
    }

    // ====================================================================
    // ComputeOffsetAfterScaleChange（ズーム率変更時のオフセット。 コンテンツ座標不変）
    // ====================================================================

    [Fact]
    internal void ComputeOffsetAfterScaleChange_ズーム方向クランプとゼロ除算を解決する()
    {
        var atCenter = ZoomMath.ComputeOffsetAfterScaleChange(
            new EsVector(0, 0), new EsPoint(400, 300), 1.0, 2.0,
            new EsSize(2000, 1000), new EsSize(800, 600));
        Assert.Equal(new EsVector(200, 150), atCenter);

        var scrolled = ZoomMath.ComputeOffsetAfterScaleChange(
            new EsVector(500, 300), new EsPoint(400, 300), 1.0, 2.0,
            new EsSize(2000, 1000), new EsSize(800, 600));
        Assert.Equal(new EsVector(700, 450), scrolled);

        var zoomOut = ZoomMath.ComputeOffsetAfterScaleChange(
            new EsVector(700, 450), new EsPoint(400, 300), 2.0, 1.0,
            new EsSize(2000, 1000), new EsSize(800, 600));
        Assert.Equal(new EsVector(500, 300), zoomOut);

        var clamped = ZoomMath.ComputeOffsetAfterScaleChange(
            new EsVector(1590, 690), new EsPoint(400, 300), 1.0, 2.0,
            new EsSize(2000, 1000), new EsSize(800, 600));
        Assert.Equal(1600.0, clamped.X);
        Assert.Equal(700.0, clamped.Y);

        var zeroScale = ZoomMath.ComputeOffsetAfterScaleChange(
            new EsVector(0, 0), new EsPoint(400, 300), 0.0, 1.0,
            new EsSize(2000, 1000), new EsSize(800, 600));
        Assert.Equal(0.0, zeroScale.X);
        Assert.Equal(0.0, zeroScale.Y);
    }

    // ====================================================================
    // ClampOffset（スクロール範囲クランプ）
    // ====================================================================

    [Fact]
    internal void ClampOffset_範囲内外負値と小さいコンテンツを解決する()
    {
        Assert.Equal(
            new EsVector(500, 300),
            ZoomMath.ClampOffset(new EsVector(500, 300), 1.0,
                new EsSize(2000, 1000), new EsSize(800, 600)));
        Assert.Equal(
            new EsVector(1200, 400),
            ZoomMath.ClampOffset(new EsVector(2000, 500), 1.0,
                new EsSize(2000, 1000), new EsSize(800, 600)));
        Assert.Equal(
            new EsVector(0, 0),
            ZoomMath.ClampOffset(new EsVector(-100, -50), 1.0,
                new EsSize(2000, 1000), new EsSize(800, 600)));
        Assert.Equal(
            new EsVector(0, 0),
            ZoomMath.ClampOffset(new EsVector(100, 50), 1.0,
                new EsSize(500, 300), new EsSize(800, 600)));
    }

    // ====================================================================
    // ClientToSource（ビューポート → コンテンツ座標変換）
    // ====================================================================

    [Fact]
    internal void ClientToSource_固定倍率でオフセットを加算して変換する()
    {
        // オフセット (100,50)・スケール 2.0 → (100 + 10/2, 50 + 20/2) = (105, 60)
        var result = ZoomMath.ClientToSource(new EsPoint(10, 20), new EsVector(100, 50), 2.0);

        Assert.Equal(new EsPoint(105, 60), result);
    }

    [Fact]
    internal void ClientToSource_スケール0以下は1として扱う()
    {
        var result = ZoomMath.ClientToSource(new EsPoint(10, 20), new EsVector(100, 50), 0);

        Assert.Equal(new EsPoint(110, 70), result);
    }

    // ====================================================================
    // ClientToDisplayedSource / DisplayedSourceToClient（画像表示矩形原点基準の変換）
    // ====================================================================

    [Fact]
    internal void ClientToDisplayedSource_画像原点とスケールを解決する()
    {
        Assert.Equal(
            new EsPoint(-45, -15),
            ZoomMath.ClientToDisplayedSource(new EsPoint(10, 20), new EsPoint(100, 50), 2.0));
        Assert.Equal(
            new EsPoint(10, 20),
            ZoomMath.ClientToDisplayedSource(new EsPoint(110, 70), new EsPoint(100, 50), 0));
    }

    [Fact]
    internal void DisplayedSourceToClient_画像原点とスケールを解決する()
    {
        Assert.Equal(
            new EsPoint(10, 20),
            ZoomMath.DisplayedSourceToClient(new EsPoint(-45, -15), new EsPoint(100, 50), 2.0));
        Assert.Equal(
            new EsPoint(110, 70),
            ZoomMath.DisplayedSourceToClient(new EsPoint(10, 20), new EsPoint(100, 50), 0));
    }

    [Fact]
    internal void 画像基準の往復変換で元のビューポート座標に戻る()
    {
        var viewportPos = new EsPoint(150, 260);
        var imageOrigin = new EsPoint(60, 80);
        var scale = 1.75;

        var content = ZoomMath.ClientToDisplayedSource(viewportPos, imageOrigin, scale);
        var back = ZoomMath.DisplayedSourceToClient(content, imageOrigin, scale);

        Assert.Equal(viewportPos.X, back.X, 6);
        Assert.Equal(viewportPos.Y, back.Y, 6);
    }

    // ====================================================================
    // ComputeEffectiveScale（実効スケール）
    // ====================================================================

    [Fact]
    internal void ComputeEffectiveScale_固定Fitと未確定画像を解決する()
    {
        Assert.Equal(2.0, ZoomMath.ComputeEffectiveScale(
            200, new EsSize(1000, 500), new EsSize(400, 200)), 6);
        Assert.Equal(0.4, ZoomMath.ComputeEffectiveScale(
            0, new EsSize(1000, 500), new EsSize(400, 200)), 6);
        Assert.Equal(1.0, ZoomMath.ComputeEffectiveScale(
            0, new EsSize(0, 0), new EsSize(400, 200)), 6);
    }

    // ====================================================================
    // MaxCentered（中央寄せ原点補正）
    // ====================================================================

    [Fact]
    internal void MaxCentered_中央寄せとスクロール可能軸を解決する()
    {
        Assert.Equal(150.0, ZoomMath.MaxCentered(100, 400, centerAlign: true), 6);
        Assert.Equal(0.0, ZoomMath.MaxCentered(100, 400, centerAlign: false), 6);
        Assert.Equal(0.0, ZoomMath.MaxCentered(500, 400, centerAlign: true), 6);
    }

    // ====================================================================
    // ComputeImageOrigin（画像原点のビューポート座標）
    // ====================================================================

    [Fact]
    internal void ComputeImageOrigin_Fit固定倍率と中央寄せを解決する()
    {
        Assert.Equal(
            new EsPoint(150, 100),
            ZoomMath.ComputeImageOrigin(
                new EsSize(100, 100), new EsSize(400, 300), zoomPercent: 0,
                offset: default, scale: 0, centerAlign: true));
        Assert.Equal(
            new EsPoint(0, 0),
            ZoomMath.ComputeImageOrigin(
                new EsSize(100, 100), new EsSize(400, 300), zoomPercent: 0,
                offset: default, scale: 0, centerAlign: false));
        Assert.Equal(
            new EsPoint(-200, -100),
            ZoomMath.ComputeImageOrigin(
                new EsSize(600, 500), new EsSize(400, 300), zoomPercent: 200,
                offset: new EsVector(100, 50), scale: 2, centerAlign: true));
        Assert.Equal(
            new EsPoint(150, 110),
            ZoomMath.ComputeImageOrigin(
            new EsSize(100, 80), new EsSize(400, 300), zoomPercent: 200,
                offset: default, scale: 2, centerAlign: true));
    }
}
