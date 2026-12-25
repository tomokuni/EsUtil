using EsUtil.Platform.Core.Capture;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Native;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Capture;

/// <summary><see cref="CaptureTypeTraits"/> の仕様テスト（UI 非依存・並列実行）。</summary>
public sealed class CaptureTypeTraitsTests
{
    [Theory]
    [InlineData(CaptureType.ScreenSelect, true)]
    [InlineData(CaptureType.WindowSelect, true)]
    [InlineData(CaptureType.AreaSelect, false)]
    internal void IsHighlighted_種別を判定する(CaptureType type, bool expected)
        => Assert.Equal(expected, CaptureTypeTraits.IsHighlighted(type));

    [Fact]
    internal void ResolveInterval_ドラッグ選択だけ閉区間になる()
    {
        Assert.Equal(EsRectInterval.Closed, CaptureTypeTraits.ResolveInterval(CaptureType.AreaSelect));
        Assert.Equal(EsRectInterval.HalfOpen, CaptureTypeTraits.ResolveInterval(CaptureType.ScreenSelect));
        Assert.Equal(EsRectInterval.HalfOpen, CaptureTypeTraits.ResolveInterval(CaptureType.WindowSelect));
    }

    [Fact]
    internal void FindUnderCursor_検出対象を種別で切り替える()
    {
        var finder = new RecordingFinder();
        CaptureTypeTraits.FindUnderCursor(finder, CaptureType.ScreenSelect, new EsPointInt(10, 20));
        Assert.Equal(1, finder.ScreenCount);
        Assert.Equal(0, finder.WindowCount);

        CaptureTypeTraits.FindUnderCursor(finder, CaptureType.WindowSelect, new EsPointInt(10, 20));
        Assert.Equal(1, finder.ScreenCount);
        Assert.Equal(1, finder.WindowCount);
    }

    [Fact]
    internal void ResolveRect_ハイライトかドラッグ選択を確定対象にする()
    {
        var highlight = new EsRect(1, 2, 3, 4);
        var selection = new EsRect(5, 6, 7, 8);

        Assert.Equal(highlight, CaptureTypeTraits.ResolveRect(CaptureType.ScreenSelect, highlight, selection));
        Assert.Equal(selection, CaptureTypeTraits.ResolveRect(CaptureType.AreaSelect, highlight, selection));
    }

    private sealed class RecordingFinder : IElementFinder
    {
        public int ScreenCount { get; private set; }
        public int WindowCount { get; private set; }

        public ElementFinderResults FindWindowUnderCursor(EsPointInt screenPoint)
        {
            WindowCount++;
            return default;
        }

        public ElementFinderResults FindScreenUnderCursor(EsPointInt screenPoint)
        {
            ScreenCount++;
            return default;
        }

        public IReadOnlyList<ElementFinderResults> GetScreens() => [];
        public IReadOnlyList<ElementFinderResults> GetWindows() => [];
    }
}
