using Aprillz.MewUI;
using Aprillz.MewUI.Rendering;
using EsUtil.Feature.ZoomView;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.CropView.MewUI.Tests;

/// <summary><see cref="CropViewControl"/>（MewUI）の配線・状態同期のテスト。</summary>
[Collection("MewUiControl")]
public class CropViewControlTests
{
    /// <summary>表示用の射影を省略可能な共通 API として公開することを検証する。</summary>
    [Fact]
    internal void DisplaySource_省略可能な表示用射影を公開する()
    {
        var control = new CropViewControl();

        Assert.Null(control.DisplaySource);
        Assert.Equal(typeof(IImage), typeof(CropViewControl).GetProperty(nameof(CropViewControl.DisplaySource))?.PropertyType);
    }

    /// <summary>テスト用の画像を生成する。</summary>
    private static EsReadOnlyBitmap CreateSource(int width = 1000, int height = 500)
        => TestHelper.CreateBitmap(width, height, DrawingColor.White);

    /// <summary>レイアウトを確定させたコントロールを生成する。</summary>
    private static CropViewControl CreateLaidOut(EsReadOnlyBitmap? source = null, double width = 400, double height = 200)
    {
        var control = new CropViewControl();
        if (source is not null)
        {
            control.Source = source;
        }

        control.Measure(new Size(width, height));
        control.Arrange(new Rect(0, 0, width, height));
        return control;
    }

    [Fact]
    internal void 既定値_選択とルーペを有効にして開始する()
    {
        var control = new CropViewControl();

        Assert.Equal(CropViewOptions.Default, control.Options);
        Assert.True(control.IsSelectionEnabled);
        Assert.True(control.ShowLoupe);
        Assert.True(control.AreaSelector.IsVisible);
        Assert.True(control.AreaSelector.IsHitTestVisible);
    }

    [Fact]
    internal void IsSelectionEnabled_falseで画像表示のみになる()
    {
        using var source = CreateSource();
        var control = CreateLaidOut(source);
        control.SetLoupeSource(source);
        control.SetLoupePosition(new EsPoint(10, 10));
        Assert.True(control.IsLoupeVisible);

        control.IsSelectionEnabled = false;

        Assert.False(control.AreaSelector.IsVisible);
        Assert.False(control.AreaSelector.IsHitTestVisible);
        Assert.False(control.IsLoupeVisible);

        control.IsSelectionEnabled = true;

        Assert.True(control.AreaSelector.IsVisible);
        Assert.True(control.AreaSelector.IsHitTestVisible);
        Assert.True(control.IsLoupeVisible);
    }

    [Fact]
    internal void ShowLoupe_falseでルーペだけ表示しない()
    {
        using var source = CreateSource();
        var control = CreateLaidOut(source);
        control.SetLoupeSource(source);
        control.SetLoupePosition(new EsPoint(10, 10));

        control.ShowLoupe = false;

        Assert.True(control.AreaSelector.IsVisible);
        Assert.True(control.IsSelectionEnabled);
        Assert.False(control.IsLoupeVisible);
    }

    [Fact]
    internal void Source_nullで選択とルーペを解除する()
    {
        using var source = CreateSource();
        var control = CreateLaidOut(source);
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
        var control = CreateLaidOut();

        control.SetSelection(new EsRect(10, 20, 30, 40));

        Assert.True(control.HasSelection);
        Assert.Equal(new EsRect(10, 20, 30, 40), control.SelectionSourceRect);

        control.SetSelection(new EsRect(10, 20, 0, 40));
        Assert.False(control.HasSelection);
    }

    [Fact]
    internal void RequestConfirm_確定要求を中継する()
    {
        var control = CreateLaidOut();
        control.SetSelection(new EsRect(10, 20, 30, 40));
        SelectionConfirmedEventArgs? received = null;
        control.ConfirmRequested += (_, e) => received = e;

        control.RequestConfirm();

        Assert.NotNull(received);
        Assert.Equal(new EsRect(10, 20, 30, 40), received!.SelectionSourceRect);
    }

    [Fact]
    internal void Zoom_操作とイベントとビューポート通知()
    {
        using var source = CreateSource();
        var control = CreateLaidOut(source);
        var zoomEvents = 0;
        var viewportEvents = 0;
        control.ZoomChanged += (_, _) => zoomEvents++;
        control.ViewportChanged += (_, _) => viewportEvents++;

        Assert.True(control.IsFit);
        control.ZoomIn();
        Assert.False(control.IsFit);
        Assert.True(zoomEvents > 0);
        control.ZoomFit();
        Assert.True(control.IsFit);
        Assert.True(viewportEvents > 0);
    }

    [Fact]
    internal void OptionsとZoom_遷移設定が内包ズームビューへ反映される()
    {
        using var source = CreateSource();
        var control = CreateLaidOut(source);

        control.Options = CropViewOptions.Default with
        {
            Zoom = ZoomOptions.Default.With(maxZoom: 200, buttonZoomLevels: [50, 100, 200]),
        };
        control.ZoomPercent = 500;

        Assert.Equal(200, control.ZoomPercent, 3);
    }

    [Fact]
    internal void 座標変換_ズームビューの表示変換へ委譲する()
    {
        using var source = CreateSource(1000, 500);
        var control = CreateLaidOut(source, 400, 200);

        var content = control.ClientToSource(new EsPoint(200, 100));
        Assert.Equal(500, content.X, 3);
        Assert.Equal(250, content.Y, 3);

        var client = control.SourceToClient(content);
        Assert.Equal(200, client.X, 3);
        Assert.Equal(100, client.Y, 3);
    }
}
