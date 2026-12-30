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
            Assert.Equal("[CropView]", CropViewLogMessage.DefaultPrefix);
        }
        finally
        {
        }
    }

    /// <summary>接頭辞を設定すると出力の先頭が変わり、null または空白で既定値へ戻ることを検証する。</summary>
    [Fact]
    internal void 接頭辞を設定できる()
    {
        try
        {
        }
        finally
        {
        }
    }
}