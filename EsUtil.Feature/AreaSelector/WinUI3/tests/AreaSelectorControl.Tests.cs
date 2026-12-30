using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.AreaSelector.WinUI3.Tests;

/// <summary><see cref="AreaSelectorControl"/> の公開 API と選択・ルーペの状態の入口を検証する。</summary>
public sealed class AreaSelectorControlTests
{
    /// <summary>選択、ルーペ、モード、ラベルの公開入口を持つことを検証する。</summary>
    [Fact]
    internal void 公開API_選択ルーペモードラベルの入口を持つ()
    {
        var type = typeof(AreaSelectorControl);

        Assert.NotNull(type.GetProperty(nameof(AreaSelectorControl.Options)));
        Assert.NotNull(type.GetProperty(nameof(AreaSelectorControl.Mode)));
        Assert.NotNull(type.GetProperty(nameof(AreaSelectorControl.HasSelection)));
        Assert.NotNull(type.GetProperty(nameof(AreaSelectorControl.SelectionSourceRect)));
        Assert.NotNull(type.GetProperty(nameof(AreaSelectorControl.LoupeCenterPoint)));
        Assert.NotNull(type.GetProperty(nameof(AreaSelectorControl.LoupeSource)));
        Assert.NotNull(type.GetProperty(nameof(AreaSelectorControl.IsLoupeVisible)));
        Assert.NotNull(type.GetProperty(nameof(AreaSelectorControl.OperationTextProvider)));
        Assert.NotNull(type.GetProperty(nameof(AreaSelectorControl.InfoTextProvider)));
        Assert.NotNull(type.GetMethod(nameof(AreaSelectorControl.SetSelection)));
        Assert.NotNull(type.GetMethod(nameof(AreaSelectorControl.ClearSelection)));
        Assert.NotNull(type.GetMethod(nameof(AreaSelectorControl.RequestConfirm)));
        Assert.NotNull(type.GetMethod(nameof(AreaSelectorControl.RequestCancel)));
        Assert.NotNull(type.GetMethod(nameof(AreaSelectorControl.SetLoupePosition)));
        Assert.NotNull(type.GetMethod(nameof(AreaSelectorControl.SetLoupeSource)));
        Assert.NotNull(type.GetMethod(nameof(AreaSelectorControl.ClearLoupe)));
    }

    /// <summary>既定の設定は選択矩形とルーペを使い、ルーペのオフセットを持つことを検証する。</summary>
    [Fact]
    internal void Options_既定は選択とルーペを有効にする()
    {
        var options = AreaSelectorOptions.Default;

        Assert.True(options.ShowLoupe);
        Assert.True(options.Loupe.ZoomLevel > 0);
        Assert.True(options.LoupeOffset > 0);
    }

    /// <summary>選択確定とルーペ位置のイベント引数が矩形と位置を保持することを検証する。</summary>
    [Fact]
    internal void イベント引数_選択矩形とルーペ位置を保持する()
    {
        var rect = new EsRect(10, 20, 30, 40);
        var confirmed = new SelectionConfirmedEventArgs(rect);
        var loupe = new LoupePositionEventArgs(new EsPoint(15, 25));

        Assert.Equal(rect, confirmed.SelectionSourceRect);
        Assert.Equal(new EsPoint(15, 25), loupe.Position);
    }
}
