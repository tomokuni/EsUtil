using Avalonia.Media;
using EsUtil.Feature.Loupe.AvaloniaUI;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.Marquee.AvaloniaUI;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.AvaloniaUI.Imaging;
using Xunit;

namespace EsUtil.Feature.AreaSelector.AvaloniaUI.Tests;

/// <summary><see cref="AreaSelectorControl"/> の単体テスト（生成・モードから導出される状態・設定の初期適用）。</summary>
/// <remarks>
/// <see cref="AreaSelectorControl"/> は LoupeControl（SolidColorBrush 等のスレッドアフィニティ）を内包するため、
/// Avalonia ヘッドレス実行（Dispatcher）を必要とする。<c>[Fact]</c> で直列コレクションに属して実行する。<br/>
/// 設定値そのもの（既定値・部分変更・枠線の導出）の検証はコアの <c>AreaSelectorOptionsTests</c> が担う。
/// </remarks>
[Collection("AvaloniaHeadless")]
public class AreaSelectorControlStateTests
{
    /// <summary>テスト用の拡大元画像（コアの読み取り専用画像）を生成する（ルーペの表示可否の検証に使う）。</summary>
    /// <returns>生成した画像（表示用のアダプタが内包する真実を借用で取り出す）。</returns>
    private static EsReadOnlyBitmap CreateSource()
        => EsBitmapExtensions.CreateAvaloniaImage(10, 10, Colors.Transparent).GetEsBitmap();

    [Fact]
    internal void コンストラクタ_内包コントロールが2つ配置される()
    {
        var control = new AreaSelectorControl();

        // 選択矩形の外側の装飾（暗転マスク・枠・ラベル）は選択矩形コントロール自身が描画する
        Assert.Equal(2, control.Children.Count);
        Assert.IsType<MarqueeControl>(control.Children[0]);
        Assert.IsType<LoupeControl>(control.Children[1]);
    }

    // ====================================================================
    // モードから導出される状態（コアの判断が子コントロールへ適用される）
    // ====================================================================

    /// <summary>拡大元画像があるとき、選択矩形を使うモードでのみルーペを表示することを検証する。</summary>
    /// <param name="mode">動作モード。</param>
    /// <param name="expected">ルーペを表示する場合は true。</param>
    [Theory]
    [InlineData(AreaSelectorMode.Select, true)]
    [InlineData(AreaSelectorMode.Highlight, false)]
    internal void モード_ルーペの表示可否を切り替える(AreaSelectorMode mode, bool expected)
    {
        var control = new AreaSelectorControl();
        control.SetLoupeSource(CreateSource());
        // 表示開始は SetLoupePosition が担う（中心が未設定の間は表示しない）
        control.SetLoupePosition(new EsPoint(5, 6));

        control.Mode = mode;

        Assert.Equal(expected, control.Loupe.IsVisible);
    }

    /// <summary>ハイライト モードへ切り替えると既存の選択矩形をクリアすることを検証する。</summary>
    [Fact]
    internal void モード_Highlightへ切り替えると選択をクリアする()
    {
        var control = new AreaSelectorControl();
        control.SetSelection(new EsRect(10, 20, 30, 40));

        control.Mode = AreaSelectorMode.Highlight;

        Assert.False(control.HasSelection);
        Assert.Equal(default, control.SelectionSourceRect);
    }

    /// <summary>ハイライト モードでは選択矩形を設定しないことを検証する。</summary>
    [Fact]
    internal void SetSelection_Highlightモードでは選択を設定しない()
    {
        var control = new AreaSelectorControl
        {
            Mode = AreaSelectorMode.Highlight
        };

        control.SetSelection(new EsRect(10, 20, 30, 40));

        Assert.False(control.HasSelection);
        Assert.Equal(default, control.SelectionSourceRect);
    }

    /// <summary>拡大元画像が未設定の場合はルーペを表示しないことを検証する。</summary>
    /// <param name="mode">動作モード。</param>
    [Theory]
    [InlineData(AreaSelectorMode.Select)]
    internal void モード_画像未設定ではルーペを表示しない(AreaSelectorMode mode)
    {
        var control = new AreaSelectorControl
        {
            Mode = mode
        };

        Assert.False(control.Loupe.IsVisible);
    }

    /// <summary>モードを切り替えてもルーペ中心は維持されることを検証する（再表示で同じ位置を使える）。</summary>
    [Fact]
    internal void モード_切り替えてもルーペ中心は維持される()
    {
        var control = new AreaSelectorControl();
        control.SetLoupeSource(CreateSource());
        control.SetLoupePosition(new EsPoint(5, 6));

        control.Mode = AreaSelectorMode.Highlight;
        control.Mode = AreaSelectorMode.Select;

        Assert.Equal(new EsPoint(5, 6), control.LoupeCenterPoint);
        Assert.True(control.Loupe.IsVisible);
    }

    /// <summary>ShowLoupe が false の場合は選択矩形を使うモードでもルーペを表示しないことを検証する。</summary>
    [Fact]
    internal void 設定_ShowLoupeがfalseならルーペを表示しない()
    {
        var control = new AreaSelectorControl();
        control.SetLoupeSource(CreateSource());
        control.SetLoupePosition(new EsPoint(5, 6));
        Assert.True(control.Loupe.IsVisible);

        control.Options = AreaSelectorOptions.Default with { ShowLoupe = false };

        Assert.False(control.Loupe.IsVisible);
        Assert.True(control.Marquee.IsHitTestVisible);
    }

    // ====================================================================
    // 設定の初期適用（既定値が子コントロールへ分配される）
    // ====================================================================

    [Fact]
    internal void 設定_既定値が暗転マスクと選択矩形へ分配される()
    {
        var control = new AreaSelectorControl();

        // 既定の設定（コアの既定値）がそのまま子コントロールへ渡される
        Assert.Equal(MarqueeAppearance.Default.BorderThickness, control.MarqueeAppearance.BorderThickness);
        // モードと設定から導出される描画状態（既定は Select = 選択有効・全面暗転）だけが外観の既定と異なる
        Assert.True(control.MarqueeAppearance.ShowOuterMask);
        Assert.True(control.MarqueeAppearance.ShowHandles);
        Assert.Equal(AreaSelectorOptions.Default.Loupe, control.Loupe.Options);
        Assert.Equal(AreaSelectorOptions.Default.LoupeOffset, control.Loupe.PositionOffset);
    }

    [Fact]
    internal void 設定_枠線はハンドル枠と暗転マスクで共用される()
    {
        var control = new AreaSelectorControl
        {
            Options = AreaSelectorOptions.Default
        };
        // 選択枠線（装飾の外枠）とハンドルの枠線は同じ矩形に重なるため、ホストが同じ色・太さを与える
        control.MarqueeAppearance = control.MarqueeAppearance with
        {
            BorderColor = System.Drawing.Color.Red,
            HandleBorderColor = System.Drawing.Color.Red,
            BorderThickness = 1.0,
        };

        Assert.Equal(System.Drawing.Color.Red, control.MarqueeAppearance.BorderColor);
        Assert.Equal(control.MarqueeAppearance.HandleBorderColor, control.MarqueeAppearance.BorderColor);
        Assert.Equal(1.0, control.MarqueeAppearance.BorderThickness);
    }
}
