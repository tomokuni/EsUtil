using EsUtil.Platform.Core.Capture;
using EsUtil.Platform.Core.Imaging;
using Xunit;

namespace EsUtil.Platform.Core.Tests;

/// <summary>キャプチャの窓口（<see cref="EsCapture"/>）の単体テスト。</summary>
/// <remarks>
/// 窓口は実装を持たず機能の型へ委譲するため、ここでは<b>委譲の結果</b>だけを検証する。<br/>
/// 解釈の規則そのものは `Common.EnumCanonical` のテストが検証する。
/// </remarks>
public class EsCaptureTests
{
    [Theory]
    [InlineData("ScreenSelect", CaptureType.ScreenSelect)]
    [InlineData("windowselect", CaptureType.WindowSelect)]
    [InlineData("AreaSelect", CaptureType.AreaSelect)]
    internal void TryParseType_名前を解釈する(string name, CaptureType expected)
    {
        Assert.True(EsCapture.TryParseType(name, out var captureType));
        Assert.Equal(expected, captureType);
    }

    [Fact]
    internal void TryParseType_数値文字列は受理しない()
    {
        Assert.False(EsCapture.TryParseType("999", out var captureType));
        Assert.Equal(CaptureType.ScreenSelect, captureType);
    }

    [Fact]
    internal void TryParseType_未知の名前は失敗する()
        => Assert.False(EsCapture.TryParseType("WholeScreen", out _));

    [Fact]
    internal async Task AwaitVirtualScreenAsync_取得が先に完了した場合はその結果を返す()
    {
        using var image = EsBitmap.Create(4, 3);
        var captureTask = Task.FromResult<EsBitmap?>(image);

        var result = await EsCapture.AwaitVirtualScreenAsync(
            captureTask, TimeSpan.FromSeconds(5));

        Assert.Same(image, result);
    }

    [Fact]
    internal async Task AwaitVirtualScreenAsync_取得に失敗した場合はnullを返す()
    {
        var captureTask = Task.FromResult<EsBitmap?>(null);

        var result = await EsCapture.AwaitVirtualScreenAsync(
            captureTask, TimeSpan.FromSeconds(5));

        Assert.Null(result);
    }

    [Fact]
    internal async Task AwaitVirtualScreenAsync_タイムアウトした場合はnullを返す()
    {
        var pending = new TaskCompletionSource<EsBitmap?>();

        var result = await EsCapture.AwaitVirtualScreenAsync(
            pending.Task, TimeSpan.FromMilliseconds(20));

        Assert.Null(result);
        pending.SetResult(null);
    }

    [Fact]
    internal async Task AwaitVirtualScreenAsync_タイムアウト後に完了した結果は破棄する()
    {
        var pending = new TaskCompletionSource<EsBitmap?>();
        var image = EsBitmap.Create(8, 6);

        var result = await EsCapture.AwaitVirtualScreenAsync(
            pending.Task, TimeSpan.FromMilliseconds(20));
        Assert.Null(result);

        pending.SetResult(image);
        await Task.Delay(100, TestContext.Current.CancellationToken);

        Assert.True(image.IsDisposed);
    }

    [Fact]
    internal async Task AwaitVirtualScreenAsync_タスクがnullの場合は例外を投げる()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => EsCapture.AwaitVirtualScreenAsync(null!, TimeSpan.FromSeconds(5)));
    }
}