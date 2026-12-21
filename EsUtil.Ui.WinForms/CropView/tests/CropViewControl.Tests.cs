using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.WinForms.CropView.Tests;

/// <summary><see cref="CropViewControl"/>（WinForms）の状態テスト。</summary>
public sealed class CropViewControlTests
{
    /// <summary>テスト用の画像を生成する。</summary>
    private static EsReadOnlyBitmap CreateSource(int width = 200, int height = 100)
        => TestHelper.CreateBitmap(width, height, DrawingColor.White);

    [Fact]
    internal void 既定値_Cropモードと既定設定で開始する()
    {
        using var control = new CropViewControl();

        Assert.Equal(CropViewMode.Crop, control.Mode);
        Assert.Equal(CropViewOptions.Default, control.Options);
        Assert.True(control.Marquee.Visible);
        Assert.True(control.Marquee.Enabled);
    }

    [Fact]
    internal void Mode_選択矩形とルーペの表示可否を切り替える()
    {
        using var source = CreateSource();
        using var control = new CropViewControl();
        control.Source = source;
        control.SetLoupePosition(new EsPoint(10, 10));
        Assert.True(control.Loupe.Visible);

        control.Mode = CropViewMode.None;

        Assert.False(control.Marquee.Visible);
        Assert.False(control.Marquee.Enabled);
        Assert.False(control.Loupe.Visible);

        control.Mode = CropViewMode.AreaSelect;

        Assert.True(control.Marquee.Visible);
        Assert.True(control.Marquee.Enabled);
        Assert.True(control.Loupe.Visible);
    }

    [Fact]
    internal void IsSelectionEnabled_falseで画像表示のみになる()
    {
        using var source = CreateSource();
        using var control = new CropViewControl();
        control.Source = source;
        control.SetLoupePosition(new EsPoint(10, 10));

        control.IsSelectionEnabled = false;

        Assert.False(control.Marquee.Visible);
        Assert.False(control.Marquee.Enabled);
        Assert.False(control.Loupe.Visible);
    }

    [Fact]
    internal void ShowLoupe_falseでルーペだけ表示しない()
    {
        using var source = CreateSource();
        using var control = new CropViewControl();
        control.Source = source;
        control.SetLoupePosition(new EsPoint(10, 10));

        control.ShowLoupe = false;

        Assert.True(control.Marquee.Visible);
        Assert.False(control.Loupe.Visible);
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
        Assert.False(control.Loupe.Visible);
        Assert.Null(control.Loupe.Source);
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
