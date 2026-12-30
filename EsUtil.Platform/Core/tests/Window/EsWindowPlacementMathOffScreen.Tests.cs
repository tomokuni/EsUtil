using EsUtil.Platform.Core.Window;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Window;

/// <summary><see cref="EsWindowPlacementMath"/> の画面外座標テスト（UI 非依存・並列実行）。</summary>
public sealed class EsWindowPlacementMathOffScreenTests
{
    [Fact]
    internal void OffScreenCoord_画面外座標を定数化する()
        => Assert.Equal(-32000, EsWindowPlacementMath.OffScreenCoord);
}
