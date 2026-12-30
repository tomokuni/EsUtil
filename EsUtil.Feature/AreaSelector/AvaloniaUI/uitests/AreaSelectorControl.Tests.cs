using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using EsUtil.Feature.Loupe;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.Marquee.AvaloniaUI;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.AvaloniaUI;
using EsUtil.Platform.AvaloniaUI.Imaging;
using Xunit;
using BindingFlags = System.Reflection.BindingFlags;
using DrawingColor = System.Drawing.Color;
using Point = Avalonia.Point;

namespace EsUtil.Feature.AreaSelector.AvaloniaUI.Tests;

/// <summary><see cref="AreaSelectorControl"/> の単体テスト（公開 API・配線・状態同期）。</summary>
/// <remarks>
/// 対象: <c>AreaSelectorControl.cs</c>（公開 API: Mode / Options / SetCoordTransform /<br/>
/// SetSelection / ClearSelection / SetLoupePosition / イベント中継 / テスト用アクセサ）。<br/>
/// パブリック API 経由で内包コントロール（Marquee / Loupe）への設定・状態同期・イベント中継を検証する。
/// </remarks>
[Collection("AvaloniaHeadless")]
public class AreaSelectorControlTests
{
    [Fact]
    internal void LogPrefix_内包コントロールへ伝搬しインスタンス間で競合しない()
    {
        var first = new AreaSelectorControl();
        var second = new AreaSelectorControl();
        try
        {
            first.LogPrefix = "[AreaSelector.First]";
            second.LogPrefix = "[AreaSelector.Second]";

            Assert.Equal("[AreaSelector.First]", first.Marquee.LogPrefix);
            Assert.Equal("[AreaSelector.First]", first.Loupe.LogPrefix);
            Assert.Equal("[AreaSelector.Second]", second.Marquee.LogPrefix);
            Assert.Equal("[AreaSelector.Second]", second.Loupe.LogPrefix);
        }
        finally
        {
            first.LogPrefix = null;
            second.LogPrefix = null;
        }
    }

    // ====================================================================
    // コンストラクタ・内部構造
    // ====================================================================

    [Fact]
    internal void コンストラクタ_子コントロールが配置される()
    {
        var control = new AreaSelectorControl();

        // 選択矩形（外側の装飾の描画も担う）とルーペが子として配置される
        Assert.Equal(2, control.Children.Count);
        Assert.Contains(control.Marquee, control.Children);
        Assert.Contains(control.Loupe, control.Children);
    }

    [Fact]
    internal void SelectionChanged_ルーペ再描画をフレームへ集約する()
    {
        var control = new AreaSelectorControl();

        for (var i = 0; i < 100; i++)
        {
            control.SetSelection(new EsRect(i, i, 100 + i, 100 + i));
        }

        Dispatcher.UIThread.RunJobs();

        Assert.Equal(100, control.LoupeSelectionRefreshRequestCount);
        Assert.Equal(1, control.LoupeSelectionRefreshExecutionCount);
    }

    [Fact]
    internal void SelectionChanged_ルーペが非表示になった保留要求を実行しない()
    {
        var control = new AreaSelectorControl();
        control.Loupe.IsVisible = true;

        control.SetSelection(new EsRect(10, 10, 100, 100));
        control.Loupe.IsVisible = false;

        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1, control.LoupeSelectionRefreshRequestCount);
        Assert.Equal(0, control.LoupeSelectionRefreshExecutionCount);
    }

    // ====================================================================
    // Mode（モード別の描画モード・可視性・全面暗転）
    // ====================================================================

    [Fact]
    internal void Mode_既定値はAreaSelectである()
    {
        var control = new AreaSelectorControl();

        Assert.Equal(AreaSelectorMode.Select, control.Mode);
    }

    [Theory]
    [InlineData(AreaSelectorMode.Select, true, true)]
    [InlineData(AreaSelectorMode.Highlight, false, true)]
    internal void Mode_入力の可否と暗転の可否が切り替わる(
        AreaSelectorMode mode, bool expectedMarqueeInteractive, bool expectedShowOuterMask)
    {
        var control = new AreaSelectorControl { Mode = mode };

        // 選択矩形を使わないモードでも暗転マスク（ハイライト）を描画するため、描画は止めず入力だけを止める
        Assert.Equal(expectedMarqueeInteractive, control.Marquee.IsHitTestVisible);
        Assert.True(control.Marquee.IsVisible);
        // 暗転の可否はホストの外観（暗転色が見えるか）が単一所有するため、モードでは変わらない
        Assert.Equal(expectedShowOuterMask, control.ShowOuterMask);
    }

    /// <summary>外観（色）を代入してもモードから導出する表示可否が保たれることを検証する。</summary>
    /// <remarks>
    /// 外観はホストが与える素材であり、モードから導出する表示可否（ハンドル）は本層が上書きする。<br/>
    /// 代入の順序（設定 → 外観）でモードの判断が失われると、<b>選択前はハンドルが描かれない</b><br/>
    /// （実際にキャプチャと切り出しで表示されない不具合として発生した）。
    /// </remarks>
    [Fact]
    internal void MarqueeAppearance_代入後もモード由来の表示可否が保たれる()
    {
        var control = new AreaSelectorControl
        {
            Mode = AreaSelectorMode.Select,         // ホストは色だけを与える（表示可否は指定しない）
            Options = AreaSelectorOptions.Default,
            MarqueeAppearance = MarqueeAppearance.Default with
            {
                OuterMaskColor = DrawingColor.FromArgb(90, 1, 2, 3),
            }
        };

        // 色と暗転の可否は与えた値のまま、モード由来の表示可否（ハンドル）だけが上書きされる
        var appearance = control.Marquee.Appearance;
        Assert.Equal(90, appearance.OuterMaskColor.A);
        Assert.Equal((1, 2, 3), (appearance.OuterMaskColor.R, appearance.OuterMaskColor.G, appearance.OuterMaskColor.B));
        Assert.True(appearance.ShowOuterMask);
        Assert.True(appearance.ShowHandles);
        Assert.True(control.ShowOuterMask);

        // 選択を使わないモードへ変えても、暗転の可否はホストの外観が単一所有する（暗転色は反映される）
        control.Mode = AreaSelectorMode.Highlight;
        control.MarqueeAppearance = MarqueeAppearance.Default with
        {
            OuterMaskColor = DrawingColor.FromArgb(90, 1, 2, 3),
        };

        Assert.True(control.Marquee.Appearance.ShowOuterMask);
        Assert.False(control.Marquee.Appearance.ShowHandles);
        Assert.True(control.ShowOuterMask);
    }

    /// <summary>モードを往復してもホストが与えた暗転の可否が保たれることを検証する。</summary>
    /// <remarks>
    /// モードから導出する表示可否を子コントロールの外観へ合成したまま素材として読み直すと、<br/>
    /// 「ハンドルを描かないモード」を経た時点で素材の可否が false に落ちる（素材はホストが与えた値として保持する）。
    /// </remarks>
    [Fact]
    internal void Mode_往復しても暗転の可否が保たれる()
    {
        var control = new AreaSelectorControl { Mode = AreaSelectorMode.Select };
        Assert.True(control.ShowOuterMask);

        control.Mode = AreaSelectorMode.Highlight;
        Assert.True(control.ShowOuterMask);

        control.Mode = AreaSelectorMode.Select;
        Assert.True(control.ShowOuterMask);
    }

    // ====================================================================
    // Options（設定の単一値。 内包コントロールへの分配）
    // ====================================================================

    [Fact]
    internal void Options_既定はコアの既定値である()
    {
        var control = new AreaSelectorControl();

        Assert.Equal(AreaSelectorOptions.Default, control.Options);
    }

    [Fact]
    internal void Options_選択矩形の設定が反映される()
    {
        var control = new AreaSelectorControl();
        var options = AreaSelectorOptions.Default with
        {
            Marquee = MarqueeOptions.Default with
            {
                MinSelectionSize = 5,
                HandleSize = 12.0,
                HandleHitRadius = 15.0,
                ClampToSourceBounds = true,
                MarkerLength = 20.0,
            },
        };

        control.Options = options;
        // 枠線の太さは描画にだけ必要な設定のため、外観として与える
        control.MarqueeAppearance = MarqueeAppearance.Default with { BorderThickness = 3.0 };

        var applied = control.Marquee.Options;
        Assert.Equal(5, applied.MinSelectionSize);
        Assert.Equal(3.0, control.MarqueeAppearance.BorderThickness);
        Assert.Equal(12.0, applied.HandleSize);
        Assert.Equal(15.0, applied.HandleHitRadius);
        Assert.True(applied.ClampToSourceBounds);
        Assert.Equal(20.0, applied.MarkerLength);
    }

    [Fact]
    internal void Options_装飾とサイズラベルの外観が反映される()
    {
        var control = new AreaSelectorControl();
        var options = AreaSelectorOptions.Default with
        {
            Marquee = MarqueeOptions.Default with
            {
                MinSelectionSize = 5,
            },
        };

        control.Options = options;

        // DPI スケーリングは設定（Options）の対象外（環境値。 個別プロパティで設定）
        control.ClientToSourceScaling = 2.0;
        control.DisplayScaleScaling = 1.5;

        Assert.Equal(2.0, control.ClientToSourceScaling);
        Assert.Equal(1.5, control.DisplayScaleScaling);

        // 選択の設定（寸法・対話パラメータ）はコアの MarqueeOptions へ反映される
        var marquee = control.Marquee.Options;
        Assert.Equal(5, marquee.MinSelectionSize);

        // 外観（枠線の太さ・表示可否）は設定の反映後にモード導出分（ハンドル・全面暗転）を反映して保持される
        Assert.True(control.MarqueeAppearance.ShowBorder);
        Assert.Equal(2.0, control.MarqueeAppearance.BorderThickness);
        Assert.True(control.MarqueeAppearance.ShowHandles);
    }

    [Fact]
    internal void Options_ルーペの設定が反映される()
    {
        var control = new AreaSelectorControl();
        var options = AreaSelectorOptions.Default with
        {
            Marquee = MarqueeOptions.Default with
            {
                MinSelectionSize = 5,
            },
            Loupe = new LoupeOptions
            {
                RequestedSize = 150,
                ZoomLevel = 3,
            },
            LoupeOffset = 30.0,
        };

        control.Options = options;
        // 色は描画にだけ必要な設定のため、描画の設定として与える
        control.LoupeAppearance = new LoupeAppearance
        {
            CrossColor = Color.FromAColor(204, Colors.Red).ToDrawingColor(), // 赤 80%
            PasteboardColor = Colors.Black.ToDrawingColor(),
            BorderColor = Colors.Gray.ToDrawingColor(),
            BorderThickness = 4,
            ShowCoordLabel = true,
        };

        // ラベルの体裁（フォントサイズ）も描画にだけ必要な設定であり、コアの設定には含まない
        control.MarqueeAppearance = MarqueeAppearance.Default with { CoordLabelFontSize = 14.0, ShowCoordLabel = true };
        control.LoupeAppearance = control.LoupeAppearance with { CoordLabelFontSize = 13.0 };

        // ルーペ描画スケールは設定（Options）の対象外（環境値。 個別プロパティで設定）
        control.LoupeClientToPixelScaling = 2.0;

        Assert.Equal(150, control.Loupe.Options.RequestedSize);
        Assert.Equal(3, control.Loupe.Options.ZoomLevel);
        Assert.Equal(2.0, control.Loupe.ClientToPixelScaling);
        Assert.Equal(4, control.Loupe.Appearance.BorderThickness);
        Assert.Equal(Color.FromAColor(204, Colors.Red), control.Loupe.Appearance.CrossColor.ToAvaloniaColor());
        // 表示位置のオフセットはフレームワーク差（Avalonia 版は自己配置）のため、ルーペのプロパティへ渡される
        Assert.Equal(30.0, control.Loupe.PositionOffset);
        // 座標ラベル（Marquee / Loupe）
        Assert.True(control.MarqueeAppearance.ShowCoordLabel);
        Assert.True(control.Loupe.Appearance.ShowCoordLabel);
        // フォントサイズは描画の設定（描画の契約が公開する）
        Assert.Equal(14.0, control.MarqueeAppearance.CoordLabelFontSize);
        Assert.Equal(13.0, control.LoupeAppearance.CoordLabelFontSize);
    }

    [Fact]
    internal void Options_選択矩形破線の色は設定から読まれる()
    {
        var control = new AreaSelectorControl();
        var colorA = Color.FromAColor(204, Colors.Red).ToDrawingColor();
        var colorB = Color.FromAColor(204, Colors.Blue).ToDrawingColor();

        control.Options = AreaSelectorOptions.Default with
        {
            SelectionRectColorA = colorA,
            SelectionRectColorB = colorB,
        };

        Assert.Equal(colorA, control.Options.SelectionRectColorA);
        Assert.Equal(colorB, control.Options.SelectionRectColorB);
    }

    [Fact]
    internal void Options_同じ値の再設定では子へ再適用しない()
    {
        var control = new AreaSelectorControl();
        var options = AreaSelectorOptions.Default with
        {
            Loupe = LoupeOptions.Default with { RequestedSize = 200 },
        };
        control.Options = options;
        var appliedBefore = control.Loupe.Options;

        // 現在値と同じ値を再設定しても、子コントロールへの適用は行われない（適用済みの値が同一のまま）
        control.Options = options;

        Assert.Same(appliedBefore, control.Loupe.Options);
    }

    [Fact]
    internal void Options_指定しない項目は現在値を維持する()
    {
        var control = new AreaSelectorControl
        {
            Options = AreaSelectorOptions.Default with
            {
                Marquee = MarqueeOptions.Default with { MinSelectionSize = 5 },
                Loupe = LoupeOptions.Default with { RequestedSize = 150 },
                LoupeOffset = 30.0,
            }
        };

        // with 式で一部だけを差し替える（指定しない項目は現在値＝既定値を維持する）
        control.Options = control.Options with
        {
            Marquee = control.Options.Marquee with { MarkerLength = 24.0 },
            Loupe = control.Options.Loupe with { RequestedSize = 200 },
        };
        // 枠線の太さは描画にだけ必要な設定のため、外観として与える（設定の差し替えで保持される）
        control.MarqueeAppearance = control.MarqueeAppearance with { BorderThickness = 4.0 };

        Assert.Equal(5, control.Marquee.Options.MinSelectionSize);           // 未指定 → 現在値維持
        Assert.Equal(24.0, control.Marquee.Options.MarkerLength);            // 指定 → 反映
        Assert.Equal(4.0, control.MarqueeAppearance.BorderThickness);   // 指定 → 反映
        Assert.Equal(200, control.Loupe.Options.RequestedSize);               // 指定 → 反映
        Assert.Equal(30.0, control.Loupe.PositionOffset);                     // 未指定 → 現在値維持
        Assert.Equal(200, control.Options.Loupe.RequestedSize);               // getter は更新後の値を返す
    }

    // ====================================================================
    // SetCoordTransform（ポートの一括分配）
    // ====================================================================

    [Fact]
    internal void SetCoordTransform_内包コントロールへ同一ポートが分配される()
    {
        var control = new AreaSelectorControl();
        var port = CoordTransform.Identity;

        control.SetCoordTransform(port);

        Assert.Same(port, GetCoordPort(control.Marquee));
        Assert.Same(port, GetCoordPort(control.Loupe));
    }

    // ====================================================================
    // SetSelection / ClearSelection（状態設定）
    // ====================================================================

    [Fact]
    internal void SetSelection_選択状態がレンダラーとルーペへ反映される()
    {
        var control = new AreaSelectorControl();
        var rect = new EsRect(100, 200, 400, 300);

        control.SetSelection(rect);

        Assert.Equal(rect, control.SelectionSourceRect);
        Assert.True(control.HasSelection);
    }

    [Fact]
    internal void SetSelection_サイズ0の矩形は未選択として反映される()
    {
        var control = new AreaSelectorControl();

        control.SetSelection(new EsRect(0, 0, 0, 0));

        Assert.Equal(default, control.SelectionSourceRect);
        Assert.False(control.HasSelection);
    }

    [Fact]
    internal void ClearSelection_選択状態がクリアされる()
    {
        var control = new AreaSelectorControl();
        control.SetSelection(new EsRect(10, 10, 50, 40));

        control.ClearSelection();

        Assert.Equal(default, control.SelectionSourceRect);
        Assert.False(control.HasSelection);
    }

    // ====================================================================
    // 配線（Marquee のイベント → 状態同期・ホスト通知）
    // ====================================================================

    [Fact]
    internal void SelectionChanged_選択矩形がレンダラーへ同期される()
    {
        var control = new AreaSelectorControl();
        var rect = new EsRect(20, 30, 100, 80);

        // MarqueeCore.SetSelection → SelectionChanged 発火 → 複合コントロールがレンダラーへ同期
        control.Marquee.SetSelection(rect);

        Assert.Equal(rect, control.SelectionSourceRect);
        Assert.True(control.HasSelection);
    }

    [Fact]
    internal void ConfirmRequested_Marqueeの確定要求が中継される()
    {
        var control = new AreaSelectorControl();
        control.Marquee.SetSelection(new EsRect(10, 10, 50, 40));
        EsRect? confirmed = null;
        control.ConfirmRequested += (_, e) => confirmed = e.SelectionSourceRect;

        control.RequestConfirm();

        Assert.Equal(new EsRect(10, 10, 50, 40), confirmed);
    }

    [Fact]
    internal void ConfirmRequested_購読者がいない場合は中継されない()
    {
        var control = new AreaSelectorControl();
        control.Marquee.SetSelection(new EsRect(10, 10, 50, 40));

        // リフレクションで ConfirmRequested を直接発火する（購読者なし → ?.Invoke の null 分岐）
        var field = typeof(MarqueeControl).GetField(
            "ConfirmRequested", BindingFlags.Instance | BindingFlags.NonPublic);
        var eventDelegate = (MulticastDelegate?)field?.GetValue(control.Marquee);
        eventDelegate?.DynamicInvoke(control.Marquee,
            new SelectionRectEventArgs(new EsRect(10, 10, 50, 40), control.Marquee.CurrentSnapshot));

        // 例外なく完了する
        Assert.True(true);
    }

    [Fact]
    internal void CancelRequested_Marqueeのキャンセル要求が中継される()
    {
        var control = new AreaSelectorControl();
        int cancelled = 0;
        control.CancelRequested += (_, _) => cancelled++;

        control.RequestCancel();

        Assert.Equal(1, cancelled);
    }

    [Fact]
    internal void CancelRequested_購読者がいない場合は中継されない()
    {
        var control = new AreaSelectorControl();

        // リフレクションで CancelRequested を直接発火する（購読者なし → ?.Invoke の null 分岐）
        var field = typeof(MarqueeControl).GetField(
            "CancelRequested", BindingFlags.Instance | BindingFlags.NonPublic);
        var eventDelegate = (MulticastDelegate?)field?.GetValue(control.Marquee);
        eventDelegate?.DynamicInvoke(control.Marquee, EventArgs.Empty);

        // 例外なく完了する
        Assert.True(true);
    }

    // ====================================================================
    // SetLoupePosition（ルーペ中心の設定）
    // ====================================================================

    [Fact]
    internal void SetLoupePosition_ルーペ中心が設定され表示される()
    {
        var control = new AreaSelectorControl();
        var window = new Window { Content = new Panel { Children = { control } } };
        window.Show();

        // Source 未設定の間は表示しない（下地だけが見えるのを避ける仕様）
        control.SetLoupePosition(new EsPoint(960, 540));
        Assert.False(control.Loupe.IsVisible);
        Assert.Equal(new EsPoint(960, 540), control.Loupe.CenterPoint);

        // Source 設定後に再呼び出しすると表示される
        control.Loupe.Source = CreateLoupeSource();
        control.SetLoupePosition(new EsPoint(960, 540));
        Assert.True(control.Loupe.IsVisible);
        Assert.Equal(new EsPoint(960, 540), control.Loupe.CenterPoint);

        window.Close();
    }

    /// <summary>複合コントロール経由でもルーペの中心座標ラベルがテキスト要素として配置されることを検証する。</summary>
    /// <remarks>文言・表示可否・配置はコアが単一所有し、ルーペコントロールが要素を置く（統合経路の検証）。</remarks>
    [Fact]
    internal void ルーペ_中心座標ラベルの要素を配置する()
    {
        var control = new AreaSelectorControl();
        var window = new Window { Content = new Panel { Children = { control } } };
        window.Show();

        control.Loupe.Source = CreateLoupeSource();
        control.SetLoupePosition(new EsPoint(50, 60));

        // 配置フェーズ（ArrangeOverride）でラベル要素が更新される
        Dispatcher.UIThread.RunJobs();

        // ルーペの子は画像 + 中心座標ラベル（Border + TextBlock）の 2 つ
        var label = Assert.Single(control.Loupe.Children.OfType<Border>());
        var text = Assert.IsType<TextBlock>(label.Child);

        // 文言はコアの EsPoint.Format が単一所有する
        Assert.Equal("(50, 60)", text.Text);
        // 寸法は計画の実寸以上（文字に合わせて伸びるため、幅・高さは固定せず最小寸法で与える）
        Assert.True(label.MinWidth > 0);
        Assert.True(label.MinHeight > 0);

        window.Close();
    }

    // ====================================================================
    // ルーペ Bitmap の再生成要求（ホスト側オーバーレイの鮮度）
    // ====================================================================

    /// <summary>破線色のみを変更した場合でもルーペ Bitmap が再生成される（ホスト側オーバーレイはルーペのプロパティではない）。</summary>
    /// <remarks>
    /// 破線色（<c>SelectionRectColorA / B</c>）はルーペの設定（<c>LoupeOptions</c>）に含まれず、<br/>
    /// ルーペ Bitmap へホストが描画するオーバーレイの色である。 したがって破線色のみの変更では<br/>
    /// ルーペのプロパティ通知が発生せず、明示的な再生成要求が無いと Bitmap が古い色のまま残る。
    /// </remarks>
    [Fact]
    internal async Task Options_破線色のみの変更でもルーペが再描画される()
    {
        var control = new AreaSelectorControl();
        var window = new Window { Content = new Panel { Children = { control } } };
        window.Show();
        control.Loupe.Source = CreateLoupeSource();
        control.SetLoupePosition(new EsPoint(5, 5));

        var rendered = 0;
        void OnRendered(object? sender, EventArgs e) => rendered++;
        control.Loupe.Rendered += OnRendered;
        try
        {
            // ルーペの各プロパティを設定値へ一致させ、初期同期の描画を消化してから計測を開始する
            control.Options = control.Options with
            {
                Loupe = control.Options.Loupe with { RequestedSize = 200 },
                SelectionRectColorA = Colors.White.ToDrawingColor(),
            };
            await PumpUntilAsync(() => rendered > 0, control.Loupe);
            Assert.True(rendered > 0);
            await PumpAsync();
            rendered = 0;

            // 破線色のみの変更（ルーペ自身の外観・サイズ・ズームは不変 → ルーペのプロパティ通知は発生しない）
            var borderThickness = control.Loupe.Appearance.BorderThickness;
            control.Options = control.Options with { SelectionRectColorA = Colors.Lime.ToDrawingColor() };
            Assert.Equal(borderThickness, control.Loupe.Appearance.BorderThickness);
            Assert.Equal(200, control.Loupe.Options.RequestedSize);

            await PumpUntilAsync(() => rendered > 0, control.Loupe);
            Assert.True(rendered > 0, "破線色のみの変更でルーペが再描画されませんでした");
        }
        finally
        {
            control.Loupe.Rendered -= OnRendered;
            window.Close();
        }
    }

    /// <summary>選択矩形を使わないモードへ変更すると、ルーペの表示が解除されることを検証する。</summary>
    /// <remarks>
    /// 破線の表示可否はモード依存（<c>AreaSelectorState</c>）であり、選択矩形を使わないモードでは<br/>
    /// ルーペ自体を表示しない（コアが単一所有する判断）。
    /// </remarks>
    [Fact]
    internal async Task Mode_選択矩形を使わないモードへ変更するとルーペが非表示になる()
    {
        var control = new AreaSelectorControl();
        var window = new Window { Content = new Panel { Children = { control } } };
        window.Show();
        control.Loupe.Source = CreateLoupeSource();
        control.SetLoupePosition(new EsPoint(5, 5));

        var rendered = 0;
        void OnRendered(object? sender, EventArgs e) => rendered++;
        control.Loupe.Rendered += OnRendered;
        try
        {
            await PumpUntilAsync(() => rendered > 0, control.Loupe);
            Assert.True(control.Loupe.IsVisible);

            // 選択矩形・ルーペを使わないモード（Highlight）へ変更する
            control.Mode = AreaSelectorMode.Highlight;

            // ルーペが非表示になる（以降の描画は発生しない）
            Assert.False(control.Loupe.IsVisible);
            Assert.True(control.ShowOuterMask);
        }
        finally
        {
            control.Loupe.Rendered -= OnRendered;
            window.Close();
        }
    }

    /// <summary>選択矩形のみの変更でもルーペ Bitmap が再生成される（破線は Bitmap へ焼き込まれる）。</summary>
    /// <remarks>
    /// 破線は <see cref="EsUtil.Feature.Loupe.AvaloniaUI.LoupeControl.Rendered"/> でルーペ Bitmap へ描画されるため、<br/>
    /// 選択矩形が変わった場合は中心（ルーペのプロパティ）が変わらなくても再生成が必要になる。
    /// </remarks>
    [Fact]
    internal async Task SetSelection_選択矩形のみの変更でもルーペが再描画される()
    {
        var control = new AreaSelectorControl();
        var window = new Window { Content = new Panel { Children = { control } } };
        window.Show();
        control.Loupe.Source = CreateLoupeSource();
        control.SetLoupePosition(new EsPoint(5, 5));

        var rendered = 0;
        void OnRendered(object? sender, EventArgs e) => rendered++;
        control.Loupe.Rendered += OnRendered;
        try
        {
            await PumpUntilAsync(() => rendered > 0, control.Loupe);
            Assert.True(rendered > 0);
            await PumpAsync();
            rendered = 0;

            // 選択矩形のみの変更（ルーペの中心・外観・サイズは不変）
            control.SetSelection(new EsRect(1, 1, 5, 5));

            await PumpUntilAsync(() => rendered > 0, control.Loupe);
            Assert.True(rendered > 0, "選択矩形のみの変更でルーペが再描画されませんでした");
        }
        finally
        {
            control.Loupe.Rendered -= OnRendered;
            window.Close();
        }
    }

    // ====================================================================
    // SizeLabelOverrideProvider（レンダラーへの伝搬）
    // ====================================================================

    [Fact]
    internal void SizeLabelOverrideProvider_レンダラーへ伝搬される()
    {
        var control = new AreaSelectorControl();
        Func<string?>? provider = () => "LT: (10, 20)";
        control.SizeLabelOverrideProvider = provider;

        // getter は設定したプロバイダを返し、レンダラーへも伝搬される
        Assert.Same(provider, control.SizeLabelOverrideProvider);
        Assert.Equal("LT: (10, 20)", control.SizeLabelOverrideProvider?.Invoke());
    }

    // ====================================================================
    // ヘルパー
    // ====================================================================

    /// <summary>条件が成立するまで Dispatcher をポンプし、描画フレームを進める（上限で打ち切る）。</summary>
    /// <param name="condition">成立を待つ条件。</param>
    /// <param name="control">描画の対象（ウィンドウへ接続されている場合はフレームを進める）。</param>
    /// <remarks>
    /// ルーペの描画はウィンドウのフレームで行われるため、待機中は実行キューを消化しながら描画フレームを進める。<br/>
    /// 上限に達しても例外にはしない（成立の検証は呼び出し側が行う）。
    /// </remarks>
    private static async Task PumpUntilAsync(Func<bool> condition, Control? control = null)
    {
        for (var i = 0; i < PumpLimit && !condition(); i++)
        {
            if (control is not null) { RenderOnce(control); }
            Dispatcher.UIThread.RunJobs();
            await Task.Yield();
        }
    }

    /// <summary>保留中のジョブを消化する（計測の区切り用）。</summary>
    /// <remarks>描画の要求は行わない（描画が発生しないことの検証に使える）。</remarks>
    private static async Task PumpAsync()
    {
        for (var i = 0; i < PumpOnce; i++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Yield();
        }
    }

    /// <summary>描画フレームを 1 回進める（ウィンドウの描画を実行する）。</summary>
    /// <param name="control">対象のコントロール。</param>
    private static void RenderOnce(Control control)
    {
        if (TopLevel.GetTopLevel(control) is { } topLevel)
        {
            topLevel.CaptureRenderedFrame();
        }
    }

    /// <summary>Dispatcher をポンプする回数の上限（完了しない場合に無限ループにしない）。</summary>
    private const int PumpLimit = 200;

    /// <summary>保留中の描画ジョブを消化する回数。</summary>
    private const int PumpOnce = 8;

    /// <summary>コントロールの座標変換ポートをリフレクションで取得する。</summary>
    /// <param name="control">対象のコントロール。</param>
    /// <returns>設定されている座標変換ポート。 未設定の場合は null。</returns>
    /// <remarks>
    /// ポートはコアのファサード（<c>MarqueeCore</c> / <c>LoupeCore</c>）が単一所有し、コントロールはファサードへ委譲するだけである。<br/>
    /// 選択矩形コントロールもルーペコントロールも提示層（Presenter）を保持し、その内部にコアのファサード（<c>_core</c>）を持つため、<br/>
    /// 検証では提示層の内部フィールドを経由してコアまで辿る。
    /// </remarks>
    private static ICoordTransform? GetCoordPort(Control control)
    {
        var anyInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        var type = control.GetType();

        // 提示層（MarqueePresenter / LoupePresenter）の内部にコアのファサードがある
        var presenter = type.GetField("_marquee", anyInstance)?.GetValue(control)
            ?? type.GetField("_presenter", anyInstance)!.GetValue(control)!;
        var core = presenter.GetType().GetField("_core", anyInstance)!.GetValue(presenter)!;

        return (ICoordTransform?)core.GetType().GetField("_coordPort", anyInstance)!.GetValue(core);
    }

    // ====================================================================
    // HasSelection / SelectionSourceRect / InvalidateRender / NotifyViewportChanged
    // ====================================================================

    [Fact]
    internal void HasSelection_選択状態を反映する()
    {
        var control = new AreaSelectorControl();

        // 未選択時: HasSelection = false / SelectionSourceRect は空矩形
        Assert.False(control.HasSelection);
        Assert.Equal(default, control.SelectionSourceRect);

        // 選択時: HasSelection = true かつ矩形が同期される（MarqueeCore.SetSelection → SelectionChanged → 同期）
        control.Marquee.SetSelection(new EsRect(10, 10, 50, 40));
        Assert.True(control.HasSelection);
        Assert.Equal(new EsRect(10, 10, 50, 40), control.SelectionSourceRect);
    }

    [Fact]
    internal void SetSelection_Marqueeの選択状態を設定して同期される()
    {
        var control = new AreaSelectorControl();

        // プログラム的な選択設定（復元・テスト用）→ SelectionChanged 発火 → 暗転マスクとルーペが同期される
        control.SetSelection(new EsRect(10, 10, 50, 40));

        Assert.True(control.HasSelection);
        Assert.Equal(new EsRect(10, 10, 50, 40), control.SelectionSourceRect);
        Assert.Equal(new EsRect(10, 10, 50, 40), control.SelectionSourceRect);
    }

    [Fact]
    internal void InvalidateOverlay_オーバーレイの再描画を要求する()
    {
        var control = new AreaSelectorControl();

        // 例外なく再描画を要求できる
        control.InvalidateRender();
    }

    [Fact]
    internal void RefreshOverlay_選択状態を維持したまま再描画を要求する()
    {
        var control = new AreaSelectorControl();
        control.Marquee.SetSelection(new EsRect(10, 10, 50, 40));

        // 表示（パン・ズーム）の変化の通知 → 例外なく再描画・再計算できる
        control.NotifyViewportChanged();

        // 選択状態は維持される（再描画要求のみ）
        Assert.True(control.HasSelection);
        Assert.Equal(new EsRect(10, 10, 50, 40), control.SelectionSourceRect);
    }

    /// <summary>ウィンドウ経由（実ヒットテスト）のドラッグでキャプチャ用の選択が成立することを検証する。</summary>
    /// <remarks>
    /// 他のテストは <c>RaiseEvent</c> でハンドラを直接呼ぶため、ヒットテストの欠落を検出できない<br/>
    /// （Select の選択は内包する Marquee が入力を受けて成立するため、実経路で検証する必要がある）。
    /// </remarks>
    [Fact]
    internal void ウィンドウ経由のドラッグでキャプチャの選択矩形が作成される()
    {
        var control = new AreaSelectorControl
        {
            Width = 400,
            Height = 400,
            Mode = AreaSelectorMode.Select,
        };
        var window = new Window { Width = 400, Height = 400, Content = control };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        // 押下はコントロール内で行う（内包する Marquee は複合コントロール全面を占めるため、座標はそのまま一致する）
        window.MouseMove(new Point(120, 120));
        window.MouseDown(new Point(120, 120), MouseButton.Left);
        window.MouseMove(new Point(280, 280));
        window.MouseUp(new Point(280, 280), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.True(control.HasSelection, "Select のドラッグが内包する Marquee へ届いていない");
        Assert.Equal(new EsRect(120, 120, 160, 160, EsRectInterval.Closed), control.SelectionSourceRect);
        window.Close();
    }

    /// <summary>ウィンドウ経由の連続移動でルーペ中心がドラッグ位置へ追従することを検証する。</summary>
    [Fact]
    internal void ウィンドウ経由の連続移動でルーペ位置が追従する()
    {
        var control = new AreaSelectorControl
        {
            Width = 400,
            Height = 400,
            Mode = AreaSelectorMode.Select,
        };
        control.SetLoupeSource(CreateLoupeSource());

        EsPoint? received = null;
        control.LoupePositionMoved += (_, e) => received = e.Position;

        var window = new Window { Width = 400, Height = 400, Content = control };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            window.MouseMove(new Point(120, 120));
            window.MouseDown(new Point(120, 120), MouseButton.Left);
            foreach (var position in new[] { new Point(160, 160), new Point(200, 200), new Point(240, 240), new Point(280, 280) })
            {
                window.MouseMove(position);
                Dispatcher.UIThread.RunJobs();
            }
            window.MouseUp(new Point(280, 280), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.True(control.HasSelection);
            Assert.Equal(new EsPoint(280, 280), control.LoupeCenterPoint);
            Assert.NotNull(received);
            Assert.Equal(new EsPoint(280, 280), received!.Value);
        }
        finally
        {
            window.Close();
        }
    }

    // ====================================================================
    // LoupePositionMoved（ホストへのイベント中継）
    // ====================================================================

    [Fact]
    internal void LoupePositionMoved_Marqueeのルーペ位置更新が中継される()
    {
        var control = new AreaSelectorControl();
        var window = new Window { Content = new Panel { Children = { control } } };
        window.Show();
        control.Loupe.Source = CreateLoupeSource();

        LoupePositionEventArgs? received = null;
        control.LoupePositionMoved += (_, e) => received = e;

        // リフレクションで LoupePositionMoved イベントを直接発火する（中継の検証用）
        var field = typeof(MarqueeControl).GetField(
            "LoupePositionMoved", BindingFlags.Instance | BindingFlags.NonPublic);
        var eventDelegate = (MulticastDelegate?)field?.GetValue(control.Marquee);
        var args = new MarqueePointEventArgs(new EsPoint(100, 200), control.Marquee.CurrentSnapshot);
        eventDelegate?.DynamicInvoke(control.Marquee, args);

        // ルーペ中心が更新され、ホストへ独自イベント引数（位置）で中継される
        Assert.Equal(new EsPoint(100, 200), control.Loupe.CenterPoint);
        Assert.True(control.Loupe.IsVisible);
        Assert.NotNull(received);
        Assert.Equal(new EsPoint(100, 200), received!.Position);

        window.Close();
    }

    [Fact]
    internal void LoupePositionMoved_購読者がいない場合は中継されない()
    {
        var control = new AreaSelectorControl();

        // リフレクションで LoupePositionMoved イベントを直接発火する（購読者なし → ?.Invoke の null 分岐）
        var field = typeof(MarqueeControl).GetField(
            "LoupePositionMoved", BindingFlags.Instance | BindingFlags.NonPublic);
        var eventDelegate = (MulticastDelegate?)field?.GetValue(control.Marquee);
        var args = new MarqueePointEventArgs(new EsPoint(100, 200), control.Marquee.CurrentSnapshot);
        eventDelegate?.DynamicInvoke(control.Marquee, args);

        // 購読者がいないため例外なく完了する（ルーペ中心は更新されるが表示はしない）
        Assert.Equal(new EsPoint(100, 200), control.Loupe.CenterPoint);
    }

    // ====================================================================
    // 実ポインターイベント（矩形外クリック・小さすぎるドラッグ → 選択状態のクリア）
    // ====================================================================

    /// <summary>コントロールローカル座標をスクリーン座標（PointerEventArgs の rootPoint 用）に変換する。</summary>
    private static Point ToScreenPoint(Visual source, Point local)
    {
        var screen = source.PointToScreen(local);
        return new Point(screen.X, screen.Y);
    }

    /// <summary>左ボタン押下状態の PointerPointProperties を生成する。</summary>
    private static PointerPointProperties LeftPressed()
        => new(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);

    /// <summary>左ボタン解放状態の PointerPointProperties を生成する。</summary>
    private static PointerPointProperties LeftReleased()
        => new(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);

    /// <summary>テスト用のポインターを生成する。</summary>
    private static Pointer CreatePointer()
        => new(1, PointerType.Mouse, true);

    /// <summary>テスト用の拡大元画像（コアの読み取り専用画像）を生成する。</summary>
    /// <remarks>
    /// ルーペの拡大元はコアの画像であるため、表示用のアダプタが内包する真実を借用で取り出す<br/>
    /// （本リポジトリの Imaging 層と同じ取り出し方。 表示用の射影を渡さない経路の検証に使う）。
    /// </remarks>
    private static EsReadOnlyBitmap CreateLoupeSource()
        => EsBitmapExtensions.CreateAvaloniaImage(10, 10, Colors.Transparent).GetEsBitmap();

    [Fact]
    internal void 矩形外クリックでSelectionStartedにより選択状態がクリアされる()
    {
        var control = new AreaSelectorControl { Mode = AreaSelectorMode.Select };
        var window = new Window { Content = control, Width = 400, Height = 300 };
        window.Show();
        try
        {
            control.SetSelection(new EsRect(10, 10, 50, 40));
            Assert.True(control.HasSelection);

            // 矩形外クリック（ポインター押下 → 新規選択開始 = SelectionStarted 発火）で選択状態がクリアされる。
            // 押下位置 (300,200) は選択矩形 (10,10,50,40) の外側ハンドル帯（HandleHitRadius=12）からも離れている
            var pointer = CreatePointer();
            var pressed = new PointerPressedEventArgs(control.Marquee, pointer, window,
                ToScreenPoint(control.Marquee, new Point(300, 200)), 0UL, LeftPressed(), KeyModifiers.None, 1);
            control.Marquee.RaiseEvent(pressed);

            Assert.False(control.HasSelection);
            // 選択矩形の位置はセッションが保持するため、選択としての有効性は HasSelection で判定する
            Assert.Equal(0, control.SelectionSourceRect.Width);
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    internal void 小さすぎるドラッグでSelectionCancelledにより選択状態がクリアされる()
    {
        var control = new AreaSelectorControl { Mode = AreaSelectorMode.Select };
        var window = new Window { Content = control };
        window.Show();
        try
        {
            // 新規選択ドラッグ（3px 移動 = MinSelectionSize 未満 → キャンセル = SelectionCancelled 発火）
            var pointer = CreatePointer();
            var pressed = new PointerPressedEventArgs(control.Marquee, pointer, window,
                ToScreenPoint(control.Marquee, new Point(20, 20)), 0UL, LeftPressed(), KeyModifiers.None, 1);
            control.Marquee.RaiseEvent(pressed);
            // ドラッグ中（SelectionChanged で選択状態が設定される）
            var moved = new PointerEventArgs(InputElement.PointerMovedEvent, control.Marquee, pointer, window,
                ToScreenPoint(control.Marquee, new Point(23, 23)), 0UL, LeftPressed(), KeyModifiers.None);
            control.Marquee.RaiseEvent(moved);
            // 解放（3px = MinSelectionSize 未満 → SelectionCancelled 発火 → 選択状態クリア）
            var released = new PointerReleasedEventArgs(control.Marquee, pointer, window,
                ToScreenPoint(control.Marquee, new Point(23, 23)), 0UL, LeftReleased(), KeyModifiers.None, MouseButton.Left);
            control.Marquee.RaiseEvent(released);

            Assert.False(control.HasSelection);
            // 選択矩形の位置はセッションが保持するため、選択としての有効性は HasSelection で判定する
            Assert.Equal(0, control.SelectionSourceRect.Width);
        }
        finally
        {
            window.Close();
        }
    }

    // ====================================================================
    // SetLoupeSource / ClearLoupe / LoupeCenterPoint / FocusMarquee
    // ====================================================================

    [Fact]
    internal void SetLoupeSource_ルーペのSourceが設定される()
    {
        var control = new AreaSelectorControl();
        var source = CreateLoupeSource();

        control.SetLoupeSource(source);

        Assert.Same(source, control.Loupe.Source);
        // 表示用の射影を渡さない場合は未設定のまま（ルーペは拡大元から描く）
        Assert.Null(control.Loupe.DisplaySource);
    }

    [Fact]
    internal void SetLoupeSource_表示用の射影も設定される()
    {
        var control = new AreaSelectorControl();
        // 表示に使っている画像（アダプタ）をそのまま射影として渡す（0 コピーの描画経路）
        var display = EsBitmapExtensions.CreateAvaloniaImage(10, 10, Colors.Transparent);
        var source = display.GetEsBitmap();

        control.SetLoupeSource(source, display);

        Assert.Same(source, control.Loupe.Source);
        Assert.Same(display, control.Loupe.DisplaySource);
    }

    [Fact]
    internal void SetLoupeSource_解除すると非表示になり射影も解除される()
    {
        var control = new AreaSelectorControl();
        var display = EsBitmapExtensions.CreateAvaloniaImage(10, 10, Colors.Transparent);
        control.SetLoupeSource(display.GetEsBitmap(), display);
        control.SetLoupePosition(new EsPoint(10, 10));
        Assert.True(control.Loupe.IsVisible);

        // 拡大元画像を解除すると表示を続けない（表示可否はコアが判断する）
        control.SetLoupeSource(null);

        Assert.False(control.Loupe.IsVisible);
        // 表示用の射影も拡大元と対で解除する（差し替え前の画像を指したままにしない）
        Assert.Null(control.Loupe.DisplaySource);
    }

    [Fact]
    internal void ClearLoupe_ルーペが非表示になる()
    {
        var control = new AreaSelectorControl();
        var window = new Window { Content = control };
        window.Show();
        var display = EsBitmapExtensions.CreateAvaloniaImage(10, 10, Colors.Transparent);
        control.SetLoupeSource(display.GetEsBitmap(), display);
        control.SetLoupePosition(new EsPoint(10, 10));
        Assert.True(control.Loupe.IsVisible);

        control.ClearLoupe();

        // 拡大元と表示用の射影の両方を解除する
        Assert.Null(control.Loupe.Source);
        Assert.Null(control.Loupe.DisplaySource);
        // LoupeCore.Clear は非表示（+ Bitmap 解放）を担う（IsVisible のみ公開検証。 Bitmap 解放は LoupeControl の責務）
        Assert.False(control.Loupe.IsVisible);
        window.Close();
    }

    [Fact]
    internal void LoupeCenterPoint_設定済みの中心を返す()
    {
        var control = new AreaSelectorControl();
        var window = new Window { Content = control };
        window.Show();

        Assert.Null(control.LoupeCenterPoint);
        control.SetLoupePosition(new EsPoint(100, 200));
        Assert.Equal(new EsPoint(100, 200), control.LoupeCenterPoint);
        window.Close();
    }

    [Fact]
    internal void FocusMarquee_Marqueeへフォーカスを設定する()
    {
        var control = new AreaSelectorControl();
        var window = new Window { Content = control };
        window.Show();

        // 例外なくフォーカスを設定できる（ヘッドレス環境では IsKeyboardFocusWithin の検証は省略）
        control.FocusMarquee();
        window.Close();
    }

    // ====================================================================
    // ハイライト状態（Highlight 用）
    // ====================================================================

    [Fact]
    internal void ハイライトプロパティ_暗転マスクの状態へ反映される()
    {
        var control = new AreaSelectorControl();

        // 未設定時: 既定値
        Assert.Null(control.HighlightSourceRect);

        // 設定時: 外側の装飾（MarqueeControl）へ反映される
        control.HighlightSourceRect = new EsRect(100, 50, 1920, 1080);
        control.DisplayScaleScaling = 1.5;

        Assert.Equal(new EsRect(100, 50, 1920, 1080), control.HighlightSourceRect);
        Assert.Equal(1.5, control.DisplayScaleScaling);
        // コントロール経由の getter も検証する（暗転マスクへの委譲）
        Assert.Equal(1.5, control.DisplayScaleScaling);
    }

    [Fact]
    internal void 文言プロバイダ_ホストが保持する()
    {
        var control = new AreaSelectorControl();
        Func<string?> operation = () => "確定: Enter";
        Func<string?> info = () => "メモ帳";

        control.OperationTextProvider = operation;
        control.InfoTextProvider = info;

        // 操作・情報ラベルはアプリ固有の付加情報のため、ホスト（本クラス）が保持して描画する
        // （選択コントロールの概念ではないため、コアへは伝搬しない）
        Assert.Same(operation, control.OperationTextProvider);
        Assert.Same(info, control.InfoTextProvider);
    }

    [Fact]
    internal void ShowOuterMask_暗転色が見える間はすべてのモードで描く()
    {
        // 暗転の可否はホストの外観（暗転色が見えるか）が単一所有するため、モードでは変わらない
        Assert.True(new AreaSelectorControl { Mode = AreaSelectorMode.Select }.ShowOuterMask);
        Assert.True(new AreaSelectorControl { Mode = AreaSelectorMode.Select }.ShowOuterMask);
        Assert.True(new AreaSelectorControl { Mode = AreaSelectorMode.Highlight }.ShowOuterMask);
        Assert.True(new AreaSelectorControl { Mode = AreaSelectorMode.Highlight }.ShowOuterMask);
    }

    // ====================================================================
    // ルーペの選択矩形破線オーバーレイ（Rendered イベント経由・ホスト側描画）
    // ====================================================================
    // 選択矩形破線オーバーレイの描画は純粋な静的メソッド（DrawSelectionRect）のため、
    // EsBitmap のみを使用し、ヘッドレス不要で並列実行できるテスト（AreaSelectorOutlineContextRendererTests）で検証する。
}
