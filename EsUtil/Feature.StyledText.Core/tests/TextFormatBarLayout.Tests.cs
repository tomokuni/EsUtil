using Xunit;

namespace EsUtil.Feature.StyledText.Core.Tests;

/// <summary><see cref="TextFormatBarLayout"/> の仕様テスト。</summary>
public sealed class TextFormatBarLayoutTests
{
    [Fact]
    internal void ResolveColorFieldWidth_色名とカラーコードの広いほうへ装飾分を加える()
    {
        var width = TextFormatBarLayout.ResolveColorFieldWidth(
            text => text == "最も長い色名+100%" ? 100.0 : 50.0,
            "最も長い色名+100%",
            "#FFFFFFFF");

        Assert.Equal(172, width);
    }

    [Fact]
    internal void ResolveColorFieldWidth_measureTextがnullなら例外を送出する()
    {
        Assert.Throws<ArgumentNullException>(() =>
            TextFormatBarLayout.ResolveColorFieldWidth(
                null!,
                "色名",
                "#FFFFFFFF"));
    }
}
