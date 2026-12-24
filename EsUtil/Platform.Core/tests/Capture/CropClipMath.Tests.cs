using EsUtil.Platform.Core.Capture;
using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Capture;

/// <summary><see cref="CropClipMath"/> の座標変換・切り出しテスト（UI 非依存・並列実行）。</summary>
public sealed class CropClipMathTests
{
    [Fact]
    internal void ToLocalRect_負の原点を減算する()
    {
        var result = CropClipMath.ToLocalRect(
            new EsRectInt(-1800, -100, 40, 30),
            new EsPointInt(-1920, -200));

        Assert.Equal(new EsRectInt(120, 100, 40, 30), result);
    }

    [Theory]
    [InlineData(CaptureType.AreaSelect, EsRectInterval.Closed)]
    [InlineData(CaptureType.ScreenSelect, EsRectInterval.HalfOpen)]
    [InlineData(CaptureType.WindowSelect, EsRectInterval.HalfOpen)]
    internal void ResolveCaptureRect_区間の流儀を種別から付ける(
        CaptureType type,
        EsRectInterval interval)
    {
        var result = CropClipMath.ResolveCaptureRect(
            type,
            new EsRect(100, 100, 40, 30, EsRectInterval.HalfOpen),
            new EsRectInt(0, 0, 200, 150));

        Assert.False(result.IsEmpty);
        Assert.Equal(interval, type == CaptureType.AreaSelect
            ? EsRectInterval.Closed
            : EsRectInterval.HalfOpen);
    }

    [Fact]
    internal void ResolveCaptureRect_画像外をクランプする()
    {
        var result = CropClipMath.ResolveCaptureRect(
            CaptureType.AreaSelect,
            new EsRect(150, 100, 100, 100),
            new EsRectInt(0, 0, 200, 150));

        Assert.Equal(200, result.Right);
        Assert.Equal(150, result.Bottom);
    }
}
