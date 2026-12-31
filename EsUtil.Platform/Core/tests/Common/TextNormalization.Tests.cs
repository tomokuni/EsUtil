using EsUtil.Platform.Core.Common;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Common;

/// <summary><see cref="TextNormalization"/> の改行正規化テスト。</summary>
public class TextNormalizationTests
{
    [Fact]
    internal void NormalizeLineEndings_CRLFをLFへ揃える()
        => Assert.Equal("a\nb", TextNormalization.NormalizeLineEndings("a\r\nb"));

    [Fact]
    internal void NormalizeLineEndings_CRをLFへ揃える()
        => Assert.Equal("a\nb", TextNormalization.NormalizeLineEndings("a\rb"));

    [Fact]
    internal void NormalizeLineEndings_LFは変更しない()
        => Assert.Equal("a\nb", TextNormalization.NormalizeLineEndings("a\nb"));

    [Fact]
    internal void NormalizeLineEndings_nullは例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => TextNormalization.NormalizeLineEndings(null!));
}
