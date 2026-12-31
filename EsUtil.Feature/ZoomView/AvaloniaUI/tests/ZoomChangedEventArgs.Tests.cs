using Xunit;

namespace EsUtil.Feature.ZoomView.AvaloniaUI.Tests;

/// <summary><see cref="ZoomChangedEventArgs"/>（ズーム率の変更通知）のテスト。</summary>
public class ZoomChangedEventArgsTests
{
    /// <summary>保持した状態の 4 値が個別プロパティから取得できることを検証する。</summary>
    [Fact]
    internal void 保持した値を取得できる()
    {
        var state = new ZoomState(ZoomPercent: 125, IsFit: false, CanZoomIn: true, CanZoomOut: false);
        var args = new ZoomChangedEventArgs(state);

        Assert.Equal(state, args.State);
        Assert.Equal(125, args.ZoomPercent);
        Assert.False(args.IsFit);
        Assert.True(args.CanZoomIn);
        Assert.False(args.CanZoomOut);
    }
}