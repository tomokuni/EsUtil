using Xunit;
using Microsoft.UI.Xaml.Media.Imaging;

namespace EsUtil.Ui.WinUI3.ZoomView.Tests;

/// <summary><see cref="ZoomChangedEventArgs"/>（ズーム率の変更通知）のテスト。</summary>
public class ZoomChangedEventArgsTests
{
    /// <summary>表示用の射影を省略可能な共通 API として公開することを検証する。</summary>
    [Fact]
    internal void DisplaySource_省略可能な表示用射影を公開する()
    {
        Assert.Equal(
            typeof(WriteableBitmap),
            typeof(ZoomViewControl).GetProperty(nameof(ZoomViewControl.DisplaySource))?.PropertyType);
    }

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