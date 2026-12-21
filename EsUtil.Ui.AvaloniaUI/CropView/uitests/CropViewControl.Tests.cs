using Avalonia;
using Avalonia.Media;
using EsUtil.Feature.ZoomView;
using EsUtil.Ui.AvaloniaUI.Interop.Imaging;
using Xunit;

namespace EsUtil.Ui.AvaloniaUI.CropView.Tests;

/// <summary><see cref="CropViewControl"/>（AvaloniaUI）の配線・状態同期のテスト。</summary>
[Collection("AvaloniaHeadless")]
public class CropViewControlTests
{
    /// <summary>テスト用の画像アダプタを生成する。</summary>
    private static EsBitmapAdapter CreateAdapter(int width = 1000, int height = 500)
        => EsBitmapExtensions.CreateAvaloniaImage(width, height, Colors.White);

    /// <summary>レイアウトを確定させたコントロールを生成する。</summary>
    private static CropViewControl CreateLaidOut(EsBitmapAdapter? source = null, double width = 400, double height = 200)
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
    internal void コンストラクタ_子コントロールが3つ配置される()
    {
        var control = new CropViewControl();

        Assert.Equal(3, control.Children.Count);
        Assert.Same(control.ZoomView, control.Children[0]);
        Assert.Same(control.Marquee, control.Children[1]);
        Assert.Same(control.Loupe, control.Children[2]);
        Assert.Equal(CropViewMode.Crop, control.Mode);
        Assert.Equal(CropViewOptions.Default, control.Options);
    }

    [Theory]
    [InlineData(CropViewMode.Crop, true, true)]
    [InlineData(CropViewMode.AreaSelect, true, true)]
    [InlineData(CropViewMode.None, false, false)]
    internal void モード_選択矩形とルーペの表示可否を切り替える(CropViewMode mode, bool expectedSelection, bool expectedLoupe)
    {
        using var adapter = CreateAdapter();
        var control = CreateLaidOut(adapter);
        control.SetLoupeSource(adapter.GetEsBitmap(), adapter);
        control.SetLoupePosition(new Point(10, 10));

        control.Mode = mode;

        Assert.Equal(expectedSelection, control.Marquee.IsVisible);
        Assert.Equal(expectedSelection, control.Marquee.IsHitTestVisible);
        Assert.Equal(expectedLoupe, control.Loupe.IsVisible);
    }

    [Fact]
    internal void IsSelectionEnabled_falseで画像表示のみになる()
    {
        using var adapter = CreateAdapter();
        var control = CreateLaidOut(adapter);
        control.SetLoupeSource(adapter.GetEsBitmap(), adapter);
        control.SetLoupePosition(new Point(10, 10));

        control.IsSelectionEnabled = false;

        Assert.False(control.Marquee.IsVisible);
        Assert.False(control.Marquee.IsHitTestVisible);
        Assert.False(control.Loupe.IsVisible);

        control.IsSelectionEnabled = true;

        Assert.True(control.Marquee.IsVisible);
        Assert.True(control.Loupe.IsVisible);
    }

    [Fact]
    internal void ShowLoupe_falseでルーペだけ表示しない()
    {
        using var adapter = CreateAdapter();
        var control = CreateLaidOut(adapter);
        control.SetLoupeSource(adapter.GetEsBitmap(), adapter);
        control.SetLoupePosition(new Point(10, 10));

        control.ShowLoupe = false;

        Assert.True(control.Marquee.IsVisible);
        Assert.False(control.Loupe.IsVisible);
    }

    [Fact]
    internal void Source_EsBitmapAdapterでルーペの拡大元を自動設定する()
    {
        using var adapter = CreateAdapter();
        var control = CreateLaidOut();
        control.SetLoupePosition(new Point(10, 10));

        control.Source = adapter;

        Assert.Same(adapter.GetEsBitmap(), control.Loupe.Source);
        Assert.True(control.Loupe.IsVisible);
    }

    [Fact]
    internal void Source_nullで選択とルーペを解除する()
    {
        using var adapter = CreateAdapter();
        var control = CreateLaidOut(adapter);
        control.SetSelection(new Rect(10, 10, 100, 80));
        control.SetLoupePosition(new Point(20, 20));
        Assert.True(control.Loupe.IsVisible);

        control.Source = null;

        Assert.False(control.HasSelection);
        Assert.Null(control.LoupeCenterPoint);
        Assert.False(control.Loupe.IsVisible);
        Assert.Null(control.Loupe.Source);
    }

    [Fact]
    internal void 選択_設定とクリアと成立しない矩形()
    {
        var control = CreateLaidOut();

        control.SetSelection(new Rect(10, 20, 30, 40));

        Assert.True(control.HasSelection);
        Assert.Equal(new Rect(10, 20, 30, 40), control.SelectionSourceRect);

        control.SetSelection(new Rect(10, 20, 0, 40));
        Assert.False(control.HasSelection);

        control.SetSelection(new Rect(10, 20, 30, 40));
        control.ClearSelection();
        Assert.False(control.HasSelection);
    }

    [Fact]
    internal void RequestConfirm_確定要求を中継する()
    {
        var control = CreateLaidOut();
        control.SetSelection(new Rect(10, 20, 30, 40));
        SelectionConfirmedEventArgs? received = null;
        control.ConfirmRequested += (_, e) => received = e;

        control.RequestConfirm();

        Assert.NotNull(received);
        Assert.Equal(new Rect(10, 20, 30, 40), received!.SelectionSourceRect);
    }

    [Fact]
    internal void Zoom_操作とイベントとビューポート通知()
    {
        using var adapter = CreateAdapter(1000, 500);
        var control = CreateLaidOut(adapter);
        var zoomEvents = 0;
        var viewportEvents = 0;
        control.ZoomChanged += (_, _) => zoomEvents++;
        control.ViewportChanged += (_, _) => viewportEvents++;

        Assert.True(control.IsFit);
        control.ZoomIn();
        Assert.False(control.IsFit);
        Assert.True(zoomEvents > 0);

        control.ZoomOut();
        control.ZoomFit();
        Assert.True(control.IsFit);
        Assert.True(viewportEvents > 0);
    }

    [Fact]
    internal void OptionsとZoom_遷移設定が内包ズームビューへ反映される()
    {
        using var adapter = CreateAdapter(1000, 500);
        var control = CreateLaidOut(adapter);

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
        using var adapter = CreateAdapter(1000, 500);
        var control = CreateLaidOut(adapter, 400, 200);

        // Fit 表示（40%）ではビューポート (200,100) はコンテンツ (500,250) に対応する
        var source = control.ClientToSource(new Point(200, 100));
        Assert.Equal(500, source.X, 3);
        Assert.Equal(250, source.Y, 3);

        var client = control.SourceToClient(source);
        Assert.Equal(200, client.X, 3);
        Assert.Equal(100, client.Y, 3);
    }

    [Fact]
    internal void ログ接頭辞を設定できる()
    {
        var control = CreateLaidOut();
        control.LogPrefix = "[Custom]";
        Assert.Equal("[Custom]", control.LogPrefix);
        control.LogPrefix = null;
        Assert.Null(control.LogPrefix);
    }
}
