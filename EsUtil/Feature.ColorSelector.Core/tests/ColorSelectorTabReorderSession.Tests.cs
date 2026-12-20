using Xunit;
using EsUtil.Feature.ColorSelector.Core.Tabs;
using EsUtil.Feature.ColorSelector.Core.Layout;

using EsUtil.Platform.Core.Input;

namespace EsUtil.Feature.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorTabReorderSession"/> の単体テスト（押下・しきい値・移動・確定・取消）。</summary>
public class ColorSelectorTabReorderSessionTests
{
    private const double Stride = ColorSelectorMetrics.SettingsRowHeight + ColorSelectorMetrics.SettingsRowSpacing;

    [Fact]
    internal void Move_しきい値未満では移動せず開始もしない()
    {
        var session = new ColorSelectorTabReorderSession(["a", "b", "c"]);

        Assert.True(session.TryBegin("a", 10));
        Assert.True(session.IsActive);
        Assert.False(session.IsDragging);

        var move = session.Move(10 + (DragThreshold.DefaultDistance / 2), Stride);

        Assert.False(move.HasStarted);
        Assert.False(move.HasMoved);
        Assert.Equal(-1, move.FromIndex);
        Assert.Equal(["a", "b", "c"], session.Order);
    }

    [Fact]
    internal void Move_しきい値を超えるとドラッグを開始し移動先へ入れ替える()
    {
        var session = new ColorSelectorTabReorderSession(["a", "b", "c"]);

        Assert.True(session.TryBegin("a", 0));
        var started = session.Move(Stride * 1.1, Stride);

        Assert.True(started.HasStarted);
        Assert.True(started.HasMoved);
        Assert.Equal(0, started.FromIndex);
        Assert.Equal(1, started.ToIndex);
        Assert.Equal(["b", "a", "c"], session.Order);
        Assert.True(session.IsDragging);

        var next = session.Move(Stride * 2.5, Stride);

        Assert.False(next.HasStarted);
        Assert.True(next.HasMoved);
        Assert.Equal(1, next.FromIndex);
        Assert.Equal(2, next.ToIndex);
        Assert.Equal(["b", "c", "a"], session.Order);
    }

    [Fact]
    internal void Move_対象の行が無い場合は何もしない()
    {
        var session = new ColorSelectorTabReorderSession(["a", "b"]);

        Assert.False(session.TryBegin(null, 0));
        Assert.False(session.TryBegin("存在しない", 0));
        Assert.False(session.IsActive);
        Assert.Equal(ColorSelectorTabReorderMove.None, session.Move(100, Stride));
    }

    [Fact]
    internal void Move_同じ位置や範囲外は端へ丸める()
    {
        var session = new ColorSelectorTabReorderSession(["a", "b", "c"]);
        session.TryBegin("b", Stride);

        var same = session.Move(Stride + DragThreshold.DefaultDistance, Stride);

        Assert.True(same.HasStarted);
        Assert.False(same.HasMoved);

        var toTop = session.Move(-100, Stride);

        Assert.True(toTop.HasMoved);
        Assert.Equal(0, toTop.ToIndex);
        Assert.Equal(["b", "a", "c"], session.Order);

        var toBottom = session.Move(Stride * 10, Stride);

        Assert.True(toBottom.HasMoved);
        Assert.Equal(2, toBottom.ToIndex);
        Assert.Equal(["a", "c", "b"], session.Order);
    }

    [Fact]
    internal void TryComplete_ドラッグを開始していれば並び順を返して終了する()
    {
        var session = new ColorSelectorTabReorderSession(["a", "b", "c"]);
        session.TryBegin("a", 0);
        session.Move(Stride * 2.1, Stride);

        Assert.True(session.TryComplete(out var order));

        Assert.Equal(["b", "c", "a"], order);
        Assert.False(session.IsActive);
        Assert.False(session.IsDragging);
        Assert.False(session.TryComplete(out var empty));
        Assert.Empty(empty);
    }

    [Fact]
    internal void Cancel_状態を解除し並び順を開始前へ戻す()
    {
        var session = new ColorSelectorTabReorderSession(["a", "b", "c"]);
        session.TryBegin("a", 0);
        session.Move(Stride * 1.1, Stride);
        Assert.Equal(["b", "a", "c"], session.Order);

        session.Cancel();

        Assert.False(session.IsActive);
        Assert.False(session.IsDragging);
        Assert.Equal(["a", "b", "c"], session.Order);
        Assert.False(session.TryComplete(out _));
    }

    [Fact]
    internal void Move_行の間隔が0以下なら例外を送出する()
    {
        var session = new ColorSelectorTabReorderSession(["a", "b"]);
        session.TryBegin("a", 0);

        Assert.Throws<ArgumentOutOfRangeException>(() => session.Move(10, 0));
    }
}
