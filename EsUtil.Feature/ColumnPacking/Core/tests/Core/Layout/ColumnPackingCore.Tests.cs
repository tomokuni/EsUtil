using Xunit;
namespace EsUtil.Feature.ColumnPacking.Tests.Core.Layout;

/// <summary><see cref="ColumnPackingCore"/> の仕様テスト（幅の上限の決定と結果の保持）。</summary>
public class ColumnPackingCoreTests
{
    /// <summary>未定義の配置アルゴリズムは幅の上限に関係なく例外になることを検証する。</summary>
    [Fact]
    internal void 未定義のアルゴリズムは例外になる()
    {
        var session = new ColumnPackingCore();
        var items = new (double Width, double Height)[] { (100, 40) };

        var ex = Assert.Throws<ArgumentException>(
            () => session.Solve(
                items,
                double.PositiveInfinity,
                8,
                8,
                10,
                (ColumnPackingAlgorithm)999));

        Assert.Equal("method", ex.ParamName);
    }

    /// <summary>項目の寸法から配置を計算し、結果を取得できることを検証する。</summary>
    [Fact]
    internal void 項目の寸法から配置を計算する()
    {
        var session = new ColumnPackingCore();
        var items = new (double Width, double Height)[]
        {
            (100, 40), (100, 60), (100, 40), (100, 40),
        };

        var result = session.Solve(items, 250, 8, 8, 10, ColumnPackingAlgorithm.BinarySearch);

        Assert.True(result.HasChanged);
        Assert.Equal(2, result.ColumnCount);
        Assert.Equal(4, result.ItemY.Count);
        Assert.Equal(result.UsedWidth, session.GetLastResult()!.Value.UsedWidth);
        Assert.NotNull(session.Layout);
    }

    /// <summary>幅が確定しないパスでは 1 列として計算し、直前の幅を次のパスへ使うことを検証する。</summary>
    [Fact]
    internal void 幅が未確定のパスでは1列として扱う()
    {
        var session = new ColumnPackingCore();
        var items = new (double Width, double Height)[]
        {
            (100, 40), (100, 40), (100, 40), (100, 40),
        };

        var single = session.Solve(items, double.PositiveInfinity, 8, 8, 10, ColumnPackingAlgorithm.BinarySearch);
        Assert.Equal(1, single.ColumnCount);
        Assert.Equal(0, session.ResolveWidthLimit(double.PositiveInfinity));

        session.Solve(items, 250, 8, 8, 10, ColumnPackingAlgorithm.BinarySearch);
        Assert.Equal(250, session.ResolveWidthLimit(double.PositiveInfinity));
        Assert.Equal(250, session.ResolveWidthLimit(0));
    }

    /// <summary>項目が同じでも余白や列数の上限が変わったら配置を作り直すことを検証する。</summary>
    [Fact]
    internal void 余白や列数の上限が変わったら配置を作り直す()
    {
        var session = new ColumnPackingCore();
        var items = new (double Width, double Height)[] { (100, 40), (100, 40), (100, 40), (100, 40) };

        var first = session.Solve(items, 250, 8, 8, 10, ColumnPackingAlgorithm.BinarySearch);
        Assert.Equal(2, first.ColumnCount);

        var limited = session.Solve(items, 250, 8, 8, 1, ColumnPackingAlgorithm.BinarySearch);
        Assert.Equal(1, limited.ColumnCount);
        Assert.True(limited.HasChanged);

        var rowSpaced = session.Solve(items, 250, 32, 8, 10, ColumnPackingAlgorithm.BinarySearch);
        Assert.Equal(2, rowSpaced.ColumnCount);
        Assert.True(rowSpaced.MinHeight > first.MinHeight);

        var columnSpaced = session.Solve(items, 250, 8, 30, 10, ColumnPackingAlgorithm.BinarySearch);
        Assert.Equal(2, columnSpaced.ColumnCount);
        Assert.True(columnSpaced.ItemLayouts.Max(layout => layout.X) > first.ItemLayouts.Max(layout => layout.X));
    }

    /// <summary>同じ結果の繰り返しは変化として返さず、破棄後は結果が無くなることを検証する。</summary>
    [Fact]
    internal void 同じ結果は変化とみなさず破棄すると結果が消える()
    {
        var session = new ColumnPackingCore();
        var items = new (double Width, double Height)[] { (100, 40), (100, 40), (100, 40), (100, 40) };

        var first = session.Solve(items, 250, 8, 8, 10, ColumnPackingAlgorithm.BinarySearch);
        var second = session.Solve(items, 250, 8, 8, 10, ColumnPackingAlgorithm.BinarySearch);

        Assert.True(first.HasChanged);
        Assert.False(second.HasChanged);
        Assert.Same(first.ItemLayouts, second.ItemLayouts);
        Assert.Same(first.ItemY, second.ItemY);

        session.Reset();
        Assert.Null(session.GetLastResult());
        Assert.Null(session.Layout);
    }
}
