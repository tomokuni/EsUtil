using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.Marquee.WinUI3.Tests;

/// <summary><see cref="MarqueeControl"/> の公開操作と、UI 非依存の選択状態を検証する。</summary>
/// <remarks>実GUIのウィンドウやポインター操作を使わず、公開 API とコアの状態遷移を固定する。</remarks>
public sealed class MarqueeControlTests
{
    /// <summary>選択の設定・確定・キャンセル・ルーペ位置の公開入口を持つことを検証する。</summary>
    [Fact]
    internal void 公開API_選択確定キャンセルの入口を持つ()
    {
        var type = typeof(MarqueeControl);

        Assert.NotNull(type.GetProperty(nameof(MarqueeControl.Options)));
        Assert.NotNull(type.GetProperty(nameof(MarqueeControl.Appearance)));
        Assert.NotNull(type.GetProperty(nameof(MarqueeControl.SelectionSourceRect)));
        Assert.NotNull(type.GetProperty(nameof(MarqueeControl.HasSelection)));
        Assert.NotNull(type.GetProperty(nameof(MarqueeControl.SizeLabelOverrideProvider)));
        Assert.NotNull(type.GetMethod(nameof(MarqueeControl.SetSelection)));
        Assert.NotNull(type.GetMethod(nameof(MarqueeControl.ClearSelection)));
        Assert.NotNull(type.GetMethod(nameof(MarqueeControl.RequestConfirm)));
        Assert.NotNull(type.GetMethod(nameof(MarqueeControl.RequestCancel)));
        Assert.NotNull(type.GetMethod(nameof(MarqueeControl.TryGetCurrentLoupePosition)));
    }

    /// <summary>選択矩形を設定し、確定要求とキャンセル要求を通知することを検証する。</summary>
    [Fact]
    internal void 選択状態_設定確定キャンセルを通知する()
    {
        var core = new MarqueeCore(new TestEffects());
        var confirmCount = 0;
        var cancelCount = 0;
        core.Subscribe(notice =>
        {
            if (notice.Kind == MarqueeNoticeKind.ConfirmRequested)
            {
                confirmCount++;
            }
            else if (notice.Kind == MarqueeNoticeKind.CancelRequested)
            {
                cancelCount++;
            }
        });

        var rect = new EsRect(10, 10, 120, 80);
        core.SetSelection(rect);

        Assert.True(core.HasSelection);
        Assert.Equal(rect, core.SelectionSourceRect);

        core.RequestConfirm();
        core.RequestCancel();
        core.ClearSelection();

        Assert.Equal(1, confirmCount);
        Assert.Equal(1, cancelCount);
        Assert.False(core.HasSelection);
    }

    /// <summary>最小サイズと境界外選択の設定を安全域へ補正することを検証する。</summary>
    [Fact]
    internal void Options_最小サイズと境界外選択を補正する()
    {
        var options = MarqueeOptions.Default with
        {
            MinSelectionSize = 0,
            HandleHitRadius = -1,
            HandleSize = 300,
            HandleBorderThickness = 0,
            ClampToSourceBounds = false,
        };

        Assert.Equal(MarqueeCore.Limits.MinSelectionSizeMin, options.MinSelectionSize);
        Assert.Equal(MarqueeCore.Limits.HandleHitRadiusMin, options.HandleHitRadius);
        Assert.Equal(MarqueeCore.Limits.HandleSizeMax, options.HandleSize);
        Assert.Equal(MarqueeCore.Limits.HandleBorderThicknessMin, options.HandleBorderThickness);
        Assert.False(options.ClampToSourceBounds);
    }

    /// <summary>枠だけの外観は暗転・ラベル・始点マーカーを出さず、枠とハンドルを残すことを検証する。</summary>
    [Fact]
    internal void OutlineOnly_選択枠だけを残す()
    {
        var appearance = MarqueeAppearance.OutlineOnly;

        Assert.False(appearance.ShowOuterMask);
        Assert.True(appearance.ShowHandles);
        Assert.False(appearance.ShowCoordLabel);
        Assert.False(appearance.ShowSizeLabel);
    }

    /// <summary>コアへの効果適用をしないテスト用の実装。</summary>
    private sealed class TestEffects : MarqueeEffectsBase
    {
    }
}
