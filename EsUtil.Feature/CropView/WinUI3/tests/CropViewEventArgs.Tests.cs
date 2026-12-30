using EsUtil.Platform.Core.Geometry;
using Microsoft.UI.Xaml.Media.Imaging;
using Xunit;
using EsUtil.Feature.Marquee;

namespace EsUtil.Feature.CropView.WinUI3.Tests;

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

    /// <summary>ズーム、選択、ルーペ、表示スイッチの公開入口を検証する。</summary>
    [Fact]
    internal void 公開API_ズーム選択ルーペ表示スイッチの入口を持つ()
    {
        var type = typeof(CropViewControl);

        Assert.NotNull(type.GetProperty(nameof(CropViewControl.Options)));
        Assert.NotNull(type.GetProperty(nameof(CropViewControl.IsSelectionEnabled)));
        Assert.NotNull(type.GetProperty(nameof(CropViewControl.ShowLoupe)));
        Assert.NotNull(type.GetProperty(nameof(CropViewControl.HasSelection)));
        Assert.NotNull(type.GetProperty(nameof(CropViewControl.SelectionSourceRect)));
        Assert.NotNull(type.GetProperty(nameof(CropViewControl.ZoomPercent)));
        Assert.NotNull(type.GetProperty(nameof(CropViewControl.IsFit)));
        Assert.NotNull(type.GetProperty(nameof(CropViewControl.LoupeCenterPoint)));
        Assert.NotNull(type.GetMethod(nameof(CropViewControl.SetSelection)));
        Assert.NotNull(type.GetMethod(nameof(CropViewControl.ClearSelection)));
        Assert.NotNull(type.GetMethod(nameof(CropViewControl.ZoomIn)));
        Assert.NotNull(type.GetMethod(nameof(CropViewControl.ZoomOut)));
        Assert.NotNull(type.GetMethod(nameof(CropViewControl.ZoomFit)));
        Assert.NotNull(type.GetMethod(nameof(CropViewControl.SetLoupePosition)));
        Assert.NotNull(type.GetMethod(nameof(CropViewControl.ClearLoupe)));
    }

    /// <summary>設定を子コントロールへ配る値を解決し、画像変更で選択とルーペを同期する計画を返す。</summary>
    [Fact]
    internal void Core_設定と画像変更の同期計画を解決する()
    {
        var core = new CropViewCore();
        var childValues = core.SetOptions(
            CropViewOptions.Default with
            {
                IsSelectionEnabled = false,
                ShowLoupe = false,
            },
            MarqueeAppearance.Default);

        Assert.False(childValues.IsAreaSelectorVisible);
        Assert.False(childValues.IsLoupeEnabled);

        var sourceChange = core.SetSource(
            loupeSource: null,
            sourceSize: new EsSize(0, 0));

        Assert.True(sourceChange.ShouldClearSelection);
        Assert.True(sourceChange.ShouldClearLoupeSource);
    }
}
