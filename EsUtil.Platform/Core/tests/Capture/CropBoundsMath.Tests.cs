using EsUtil.Platform.Core.Capture;
using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Capture;

/// <summary><see cref="CropBoundsMath"/> の切り出し矩形計算テスト（UI 非依存・並列実行）。</summary>
public sealed class CropBoundsMathTests
{
    [Fact]
    internal void ComputeCropBounds_閉区間は終点を含む()
    {
        var result = CropBoundsMath.ComputeCropBounds(
            new EsRect(10, 20, 30, 40, EsRectInterval.Closed),
            new EsSize(200, 150),
            1);

        Assert.Equal(new EsRectInt(10, 20, 31, 41), result);
    }

    [Fact]
    internal void ComputeCropBounds_半開区間は終点を含まない()
    {
        var result = CropBoundsMath.ComputeCropBounds(
            new EsRect(10, 20, 30, 40),
            new EsSize(200, 150),
            1);

        Assert.Equal(new EsRectInt(10, 20, 30, 40), result);
    }

    [Fact]
    internal void ComputeCropBounds_画像外をクランプする()
    {
        var result = CropBoundsMath.ComputeCropBounds(
            new EsRect(-50, -30, 500, 400),
            new EsSize(200, 150),
            1);

        Assert.Equal(new EsRectInt(0, 0, 200, 150), result);
    }

    [Fact]
    internal void ComputeCropBounds_最小サイズ未満は空になる()
        => Assert.True(CropBoundsMath.ComputeCropBounds(
            new EsRect(10, 10, 0.5, 20),
            new EsSize(100, 100),
            1).IsEmpty);

    [Fact]
    internal void RoundToPixel_0_5は切り上げる()
        => Assert.Equal(1, CropBoundsMath.RoundToPixel(0.5));
}
