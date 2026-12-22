using EsUtil.Platform.Core.Ocr;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Ocr;

/// <summary><see cref="OcrAvailabilityCache"/> の検証（判定の回数と測り直し）。</summary>
/// <remarks>
/// <b>判定は重い</b>（OS の照会・ファイルの確認）ため、保持した値を返し、<see cref="OcrAvailabilityCache.Refresh"/>
/// が呼ばれたときだけ測り直すことを固定する。
/// </remarks>
public sealed class OcrAvailabilityCacheTests
{
    /// <summary>初回だけ測り、2 回目以降は保持した値を返すことを確認する。</summary>
    [Fact]
    internal void Current_measures_only_once()
    {
        var calls = 0;
        var cache = new OcrAvailabilityCache(() =>
        {
            calls++;
            return Available();
        });

        _ = cache.Current;
        _ = cache.Current;

        Assert.Equal(1, calls);
    }

    /// <summary>測り直すと再び判定することを確認する。</summary>
    [Fact]
    internal void Refresh_measures_again()
    {
        var calls = 0;
        var cache = new OcrAvailabilityCache(() =>
        {
            calls++;
            return Available();
        });

        _ = cache.Current;
        var refreshed = cache.Refresh();

        Assert.Equal(2, calls);
        Assert.True(refreshed.IsAvailable);
        Assert.True(cache.Current.IsAvailable);
    }

    /// <summary>判定が例外を投げても「利用できない」として扱うことを確認する。</summary>
    /// <remarks>OS の機能が無い環境は正常な状態である（利用者の操作を失敗させない）。</remarks>
    [Fact]
    internal void Current_treats_failure_as_unavailable()
    {
        var cache = new OcrAvailabilityCache(() => throw new InvalidOperationException("取得できない"));

        Assert.False(cache.Current.IsAvailable);
        Assert.Empty(cache.Current.Languages);
        Assert.Contains("InvalidOperationException", cache.Current.UnavailableReason, StringComparison.Ordinal);
    }

    /// <summary>同時に呼ばれても判定は 1 回だけであることを確認する。</summary>
    [Fact]
    internal async Task Current_measures_once_under_concurrency()
    {
        var calls = 0;
        var cache = new OcrAvailabilityCache(() =>
        {
            Interlocked.Increment(ref calls);
            Thread.Sleep(20);
            return Available();
        });

        await Task.WhenAll(Enumerable.Range(0, 8).Select(index => Task.Run(() => { _ = index; _ = cache.Current; })));

        Assert.Equal(1, calls);
    }

    /// <summary>使える言語を持つ状態を作る。</summary>
    /// <returns>利用できる可用性。</returns>
    private static TextRecognitionAvailability Available()
        => new(true, [new TextRecognitionLanguage("ja", "日本語")], 10000);
}
