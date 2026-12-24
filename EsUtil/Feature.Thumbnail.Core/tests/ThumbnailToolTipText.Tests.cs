using Xunit;
using EsUtil.Feature.Thumbnail.Core.Internal;

namespace EsUtil.Feature.Thumbnail.Tests;

/// <summary><see cref="ThumbnailToolTipText"/> の仕様テスト（ツールチップの文言）。</summary>
public class ThumbnailToolTipTextTests
{
    /// <summary>本文が空なら名前だけを返すことを検証する。</summary>
    /// <param name="toolTip">利用者が渡した本文。</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    internal void 本文が空なら名前だけを返す(string? toolTip)
        => Assert.Equal("名前", ThumbnailCore.ResolveToolTipText("名前", toolTip));

    /// <summary>本文があれば名前の下へ改行して並べることを検証する。</summary>
    [Fact]
    internal void 本文があれば名前の下へ並べる()
        => Assert.Equal($"名前{Environment.NewLine}補足", ThumbnailCore.ResolveToolTipText("名前", "補足"));
}
