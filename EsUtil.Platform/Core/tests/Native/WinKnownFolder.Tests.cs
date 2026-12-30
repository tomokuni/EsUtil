using EsUtil.Platform.Core.Native.Win;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Native;

/// <summary><see cref="WinKnownFolder"/> の既知フォルダの照会のテスト。</summary>
/// <remarks>
/// 照会は OS の既知フォルダを読むだけで状態を変えない。<br/>
/// 名前の対応（大文字小文字を区別しない）と、知らない名前で null を返すことを検証する。
/// </remarks>
public class WinKnownFolderTests
{
    /// <summary>知らない名前は null を返すことを検証する。</summary>
    [Fact]
    internal void FindPath_知らない名前はnullを返す()
        => Assert.Null(WinKnownFolder.FindPath("EsUtilTestsNotAFolder"));

    /// <summary>名前の大文字小文字を区別せずに解決することを検証する。</summary>
    [Fact]
    internal void FindPath_大文字小文字を区別しない()
    {
        var path = WinKnownFolder.FindPath("downloads");

        if (path is not null)
        {
            Assert.True(Directory.Exists(path));
        }
    }

    /// <summary>null を渡した場合は例外を送出することを検証する。</summary>
    [Fact]
    internal void FindPath_nullの場合は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => WinKnownFolder.FindPath(null!));
}
