using Xunit;
using EsUtil.Feature.ColorSelector.Core.Internal;

namespace EsUtil.Feature.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorPickerLogSession"/> の単体テスト（抑止の入れ子と変更前後の取り出し）。</summary>
public class ColorSelectorPickerLogSessionTests
{
    [Fact]
    internal void TryComplete_開始していなければfalseを返す()
    {
        var session = new ColorSelectorPickerLogSession();

        Assert.False(session.IsActive);
        Assert.False(session.TryComplete("#FF0000", out var start, out var end));
        Assert.Null(start);
        Assert.Null(end);
    }

    [Fact]
    internal void Begin_TryCompleteで開いた時点と閉じた時点の色を1回だけ返す()
    {
        var session = new ColorSelectorPickerLogSession();
        session.Begin("#FFFFFFFF");

        Assert.True(session.IsActive);
        Assert.True(session.TryComplete("#FF0000FF", out var start, out var end));
        Assert.Equal("#FFFFFFFF", start);
        Assert.Equal("#FF0000FF", end);
        Assert.False(session.IsActive);
        Assert.False(session.TryComplete("#FF0000FF", out _, out _));
    }

    [Fact]
    internal void RunSuppressed_処理中だけ抑止し例外でも元へ戻す()
    {
        var session = new ColorSelectorPickerLogSession();

        session.RunSuppressed(() =>
        {
            Assert.True(session.IsLogSuppressed);
            session.RunSuppressed(() => Assert.True(session.IsLogSuppressed));
            Assert.True(session.IsLogSuppressed);
        });

        Assert.False(session.IsLogSuppressed);
        Assert.Throws<InvalidOperationException>(() => session.RunSuppressed(() => throw new InvalidOperationException()));
        Assert.False(session.IsLogSuppressed);
        Assert.Throws<ArgumentNullException>(() => session.RunSuppressed(null!));
    }

    [Fact]
    internal void Reset_記録待ちを解除する()
    {
        var session = new ColorSelectorPickerLogSession();
        session.Begin("#FF0000");

        session.Reset();

        Assert.False(session.IsActive);
    }
}
