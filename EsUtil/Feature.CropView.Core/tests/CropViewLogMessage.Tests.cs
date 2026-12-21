using EsUtil.Feature.CropView.Logging;
using Xunit;

namespace EsUtil.Feature.CropView.Tests;

/// <summary><see cref="CropViewLogMessage"/> の接頭辞の既定値と設定を検証するテスト。</summary>
public class CropViewLogMessageTests
{
    /// <summary>既定の接頭辞が CropView の接頭辞であることを検証する。</summary>
    [Fact]
    internal void 既定値_接頭辞はCropView()
    {
        try
        {
            CropViewLogMessage.SetPrefix(null);
            Assert.Equal("[CropView]", CropViewLogMessage.DefaultPrefix);
            Assert.Equal(CropViewLogMessage.DefaultPrefix, CropViewLogMessage.Prefix);
        }
        finally
        {
            CropViewLogMessage.SetPrefix(null);
        }
    }

    /// <summary>接頭辞を設定すると出力の先頭が変わり、null または空白で既定値へ戻ることを検証する。</summary>
    [Fact]
    internal void 接頭辞を設定できる()
    {
        try
        {
            CropViewLogMessage.SetPrefix("[Custom]");
            Assert.Equal("[Custom]", CropViewLogMessage.Prefix);

            CropViewLogMessage.SetPrefix("   ");
            Assert.Equal(CropViewLogMessage.DefaultPrefix, CropViewLogMessage.Prefix);
        }
        finally
        {
            CropViewLogMessage.SetPrefix(null);
        }
    }
}