using EsUtil.Platform.Core.Geometry;
using Microsoft.UI.Xaml.Media.Imaging;
using Xunit;

namespace EsUtil.Ui.WinUI3.CropView.Tests;

/// <summary><see cref="SelectionConfirmedEventArgs"/> と <see cref="LoupePositionEventArgs"/> のテスト。</summary>
public class CropViewEventArgsTests
{
    /// <summary>表示用の射影を省略可能な共通 API として公開することを検証する。</summary>
    [Fact]
    internal void DisplaySource_省略可能な表示用射影を公開する()
    {
        Assert.Equal(
            typeof(WriteableBitmap),
            typeof(CropViewControl).GetProperty(nameof(CropViewControl.DisplaySource))?.PropertyType);
    }

    /// <summary>選択確定のイベント引数が選択矩形を保持することを検証する。</summary>
    [Fact]
    internal void 選択確定_選択矩形を保持する()
    {
        var rect = new EsRect(10, 20, 30, 40);
        var args = new SelectionConfirmedEventArgs(rect);

        Assert.Equal(rect, args.SelectionSourceRect);
    }

    /// <summary>ルーペ位置のイベント引数が位置を保持することを検証する。</summary>
    [Fact]
    internal void ルーペ位置_位置を保持する()
    {
        var position = new EsPoint(10, 20);
        var args = new LoupePositionEventArgs(position);

        Assert.Equal(position, args.Position);
    }
}
