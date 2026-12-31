using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.ZoomView.Tests;

/// <summary><see cref="ZoomWheelIntent"/> の単体テスト（ホイール入力の解釈）。</summary>
/// <remarks>純粋な分岐のみのため、UI 初期化なしの <c>[Fact]</c> で並列検証できる。</remarks>
public class ZoomWheelIntentTests
{
    /// <summary>Ctrl 併用はズームとして解釈することを検証する。</summary>
    /// <param name="deltaY">縦方向の回転量。</param>
    /// <param name="expectedDirection">期待するズーム方向。</param>
    [Theory]
    [InlineData(1.0, ZoomDirection.In)]
    [InlineData(-1.0, ZoomDirection.Out)]
    [InlineData(0.0, ZoomDirection.Out)]
    internal void 解決_Ctrl併用はズームとして解釈する(double deltaY, ZoomDirection expectedDirection)
    {
        var intent = ZoomWheelIntent.Resolve(ZoomWheelModifiers.Control, deltaY);

        Assert.Equal(ZoomWheelAction.Zoom, intent.Action);
        Assert.Equal(expectedDirection, intent.Direction);
        Assert.Equal(EsAxis.Y, intent.PanAxis);
    }

    /// <summary>Ctrl なしはパンとして解釈し、Shift で横方向になることを検証する。</summary>
    /// <param name="modifiers">併用された修飾キー。</param>
    /// <param name="expectedAxis">期待するパン軸。</param>
    [Theory]
    [InlineData(ZoomWheelModifiers.None, EsAxis.Y)]
    [InlineData(ZoomWheelModifiers.Shift, EsAxis.X)]
    internal void 解決_Ctrlなしはパンとして解釈する(ZoomWheelModifiers modifiers, EsAxis expectedAxis)
    {
        var intent = ZoomWheelIntent.Resolve(modifiers, deltaY: 1.0);

        Assert.Equal(ZoomWheelAction.Pan, intent.Action);
        Assert.Equal(expectedAxis, intent.PanAxis);
    }

    /// <summary>Ctrl と Shift の同時押しではズームを優先することを検証する。</summary>
    [Fact]
    internal void 解決_Ctrlが優先される()
    {
        var intent = ZoomWheelIntent.Resolve(
            ZoomWheelModifiers.Control | ZoomWheelModifiers.Shift,
            deltaY: 1.0);

        Assert.Equal(ZoomWheelAction.Zoom, intent.Action);
    }
}
