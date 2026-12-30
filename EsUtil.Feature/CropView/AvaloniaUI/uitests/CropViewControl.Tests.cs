using Avalonia;
using EsUtil.Feature.ZoomView;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.AvaloniaUI.Imaging;
using Xunit;

namespace EsUtil.Feature.CropView.AvaloniaUI.Tests;

/// <summary><see cref="CropViewControl"/>（AvaloniaUI）の配線・状態同期のテスト。</summary>
[Collection("AvaloniaHeadless")]
public class CropViewControlTests
{
    /// <summary>テスト用の画像アダプタを生成する。</summary>
    private static EsReadOnlyBitmap CreateSource(int width = 1000, int height = 500)
        => EsReadOnlyBitmap.Create(width, height, System.Drawing.Color.White);

    /// <summary>テスト用の表示用アダプタを生成する。</summary>
    private static EsBitmapAdapter CreateAdapter(int width = 1000, int height = 500)
        => new EsBitmapAdapter(CreateSource(width, height));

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

    /// <summary>表示用アダプタ付きでレイアウトを確定させたコントロールを生成する。</summary>
    private static CropViewControl CreateLaidOut(EsBitmapAdapter? source, double width = 400, double height = 200)
    {
        var control = new CropViewControl();
        if (source is not null)
        {
            control.Source = source.GetEsBitmap();
            control.DisplaySource = source;
        }

        control.Measure(new Size(width, height));
        control.Arrange(new Rect(0, 0, width, height));
        return control;
    }

    [Fact]
    internal void コンストラクタ_子コントロールが2つ配置される()
    {
        var control = new CropViewControl();

        Assert.Equal(2, control.Children.Count);
        Assert.Same(control.ZoomView, control.Children[0]);
        Assert.Same(control.AreaSelector, control.Children[1]);
        Assert.True(control.IsSelectionEnabled);
        Assert.True(control.ShowLoupe);
        Assert.Equal(CropViewOptions.Default, control.Options);
    }

    [Fact]
    internal void IsSelectionEnabled_falseで画像表示のみになる()
    {
        using var adapter = CreateAdapter();
        var control = CreateLaidOut(adapter);
        control.SetLoupeSource(adapter.GetEsBitmap(), adapter);
        control.SetLoupePosition(new EsPoint(10, 10));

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
        using var adapter = CreateAdapter();
        var control = CreateLaidOut(adapter);
        control.SetLoupeSource(adapter.GetEsBitmap(), adapter);
        control.SetLoupePosition(new EsPoint(10, 10));

        control.ShowLoupe = false;

        Assert.True(control.AreaSelector.IsVisible);
        Assert.True(control.IsSelectionEnabled);
        Assert.False(control.IsLoupeVisible);
    }

    [Fact]
    internal void Sourceと表示用射影でルーペの拡大元を設定する()
    {
        using var source = CreateSource();
        using var adapter = new EsBitmapAdapter(source);
        var control = CreateLaidOut();
        control.SetLoupePosition(new EsPoint(10, 10));

        control.Source = source;
        control.DisplaySource = adapter;

        Assert.Same(source, control.LoupeSource);
        Assert.True(control.IsLoupeVisible);
    }

    /// <summary>連続してルーペ位置を更新すると最後の位置へ追従することを検証する。</summary>
    [Fact]
    internal void ルーペ位置_連続更新で最後の位置へ追従する()
    {
        using var adapter = CreateAdapter();
        var control = CreateLaidOut(adapter);
        control.SetLoupeSource(adapter.GetEsBitmap(), adapter);

        EsPoint? last = null;
        foreach (var position in new[]
        {
            new EsPoint(10, 10),
            new EsPoint(20, 20),
            new EsPoint(30, 30),
        })
        {
            control.SetLoupePosition(position);
            last = position;
        }

        Assert.NotNull(last);
        Assert.Equal(last, control.LoupeCenterPoint);
    }

    [Fact]
    internal void Source_nullで選択とルーペを解除する()
    {
        using var adapter = CreateAdapter();
        var control = CreateLaidOut(adapter);
        control.SetSelection(new EsRect(10, 10, 100, 80));
        control.SetLoupePosition(new EsPoint(20, 20));
        Assert.True(control.IsLoupeVisible);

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

        control.SetSelection(new EsRect(10, 20, 30, 40));
        control.ClearSelection();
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
        var source = control.ClientToSource(new EsPoint(200, 100));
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
        control.LogPrefix = "[CropView]";
        Assert.Equal("[CropView]", control.LogPrefix);
        Assert.Equal("[CropView]", control.AreaSelector.LogPrefix);
        control.LogPrefix = null;
        Assert.Null(control.LogPrefix);
    }
}
