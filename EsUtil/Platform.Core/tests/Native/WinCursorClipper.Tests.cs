using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Native.Win;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Native;

/// <summary><see cref="WinCursorClipper"/> の検証。</summary>
/// <remarks>
/// <b>閉じ込めの効果そのものは検証しない</b>: ポインターの位置はプロセスをまたぐ共有状態であり、並列実行の
/// ほかのテストへ影響する。 ここでは「破棄で解除できる」「空の範囲では何もしない」という契約だけを確かめる。
/// </remarks>
public class WinCursorClipperTests
{
    /// <summary>範囲を指定するとスコープが返り、破棄しても例外にならないことを検証する。</summary>
    [Fact]
    public void 範囲を指定するとスコープが返る()
    {
        var clipper = new WinCursorClipper();

        using (clipper.Clip(new EsRectInt(0, 0, 100, 100)))
        {
        }

        // 2 回破棄しても安全（例外にしない）
        var scope = clipper.Clip(new EsRectInt(0, 0, 100, 100));
        scope.Dispose();
        scope.Dispose();
    }

    /// <summary>大きさの無い範囲では何もしないことを検証する（例外にならない）。</summary>
    [Fact]
    public void 大きさの無い範囲では何もしない()
    {
        var clipper = new WinCursorClipper();

        using var scope = clipper.Clip(new EsRectInt(10, 10, 0, 0));

        Assert.NotNull(scope);
    }
}