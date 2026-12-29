using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.WinUI3.Interop.Imaging;
using Xunit;

namespace EsUtil.Ui.WinUI3.Interop.Tests;

/// <summary><see cref="EsBitmapExtensions"/> の WinUI 3 画像変換テスト。</summary>
public sealed class EsBitmapExtensionsTests
{
    /// <summary>null の読み取り専用画像を WinUI 3 の表示用画像へ変換したときに例外を送出することを検証する。</summary>
    [Fact]
    internal void ToWinUIWriteableBitmap_nullではArgumentNullExceptionを送出する()
    {
        EsReadOnlyBitmap? read = null;

        Assert.Throws<ArgumentNullException>(() => read!.ToWinUIWriteableBitmap());
    }
}
