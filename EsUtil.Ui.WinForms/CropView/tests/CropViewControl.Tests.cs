using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.WinForms.CropView.Tests;

/// <summary><see cref="CropViewControl"/>（WinForms）の状態テスト。</summary>
public sealed class CropViewControlTests
{
    /// <summary>表示用の射影を省略可能な共通 API として公開することを検証する。</summary>
    [Fact]
    internal void DisplaySource_省略可能な表示用射影を公開する()
    {
        using var control = new CropViewControl();

        Assert.Null(control.DisplaySource);
        Assert.Equal(typeof(System.Drawing.Image), typeof(CropViewControl).GetProperty(nameof(CropViewControl.DisplaySource))?.PropertyType);
    }

    /// <summary>テスト用の画像を生成する。</summary>
    private static EsReadOnlyBitmap CreateSource(int width = 200, int height = 100)
        => TestHelper.CreateBitmap(width, height, DrawingColor.White);

    [Fact]
    internal void 既定値_選択とルーペを有効にして開始する()
    {
        using var control = new CropViewControl();

        Assert.Equal(CropViewOptions.Default, control.Options);
        Assert.True(control.IsSelectionEnabled);
        Assert.True(control.ShowLoupe);
        Assert.True(control.AreaSelector.Visible);
        Assert.True(control.AreaSelector.Enabled);
    }

    [Fact]
    internal void IsSelectionEnabled_falseで画像表示のみになる()
    {
        using var source = CreateSource();
        using var control = new CropViewControl();
        control.Source = source;
        control.SetLoupePosition(new EsPoint(10, 10));
        Assert.True(control.IsLoupeVisible);

        control.IsSelectionEnabled = false;

        Assert.False(control.AreaSelector.Visible);
        Assert.False(control.AreaSelector.Enabled);
        Assert.False(control.IsLoupeVisible);

        control.IsSelectionEnabled = true;

        Assert.True(control.AreaSelector.Visible);
        Assert.True(control.AreaSelector.Enabled);
        Assert.True(control.IsLoupeVisible);
    }

    [Fact]
    internal void ShowLoupe_falseでルーペだけ表示しない()
    {
        using var source = CreateSource();
        using var control = new CropViewControl();
        control.Source = source;
        control.SetLoupePosition(new EsPoint(10, 10));

        control.ShowLoupe = false;

        Assert.True(control.AreaSelector.Visible);
        Assert.True(control.IsSelectionEnabled);
        Assert.False(control.IsLoupeVisible);
    }

    [Fact]
    internal void Source_nullで選択とルーペを解除する()
    {
        using var source = CreateSource();
        using var control = new CropViewControl();
        control.Source = source;
        control.SetSelection(new EsRect(10, 10, 100, 80));
        control.SetLoupePosition(new EsPoint(20, 20));

        control.Source = null;

        Assert.False(control.HasSelection);
        Assert.Null(control.LoupeCenterPoint);
        Assert.False(control.IsLoupeVisible);
        Assert.Null(control.LoupeSource);
    }

    [Fact]
    internal void 選択_設定とクリアと成立しない矩形()
    {
        using var control = new CropViewControl();

        control.SetSelection(new EsRect(10, 20, 30, 40));

        Assert.True(control.HasSelection);
        Assert.Equal(new EsRect(10, 20, 30, 40), control.SelectionSourceRect);

        control.SetSelection(new EsRect(10, 20, 0, 40));
        Assert.False(control.HasSelection);

        control.SetSelection(new EsRect(10, 20, 30, 40));
        control.ClearSelection();
        Assert.False(control.HasSelection);
    }

    [Fact]
    internal void RequestConfirm_確定要求を中継する()
    {
        using var control = new CropViewControl();
        control.SetSelection(new EsRect(10, 20, 30, 40));
        SelectionConfirmedEventArgs? received = null;
        control.ConfirmRequested += (_, e) => received = e;

        control.RequestConfirm();

        Assert.NotNull(received);
        Assert.Equal(new EsRect(10, 20, 30, 40), received!.SelectionSourceRect);
    }
}
