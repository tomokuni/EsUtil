using Xunit;
using EsUtil.Feature.ColumnPacking.Core.Internal;

namespace EsUtil.Feature.ColumnPacking.Tests;

/// <summary>ColumnPackingAlgorithm の単体テスト</summary>
public class ColumnPackingAlgorithmTests
{

    /// <summary>値のテスト</summary>
    [Fact]
    internal void 値のテスト()
    {
        // Assert
        Assert.Equal(0, (int)ColumnPackingAlgorithm.DynamicProgramming);
        Assert.Equal(1, (int)ColumnPackingAlgorithm.Greedy);
        Assert.Equal(2, (int)ColumnPackingAlgorithm.BinarySearch);
    }

    /// <summary>名前のテスト</summary>
    [Fact]
    internal void 名前のテスト()
    {
        // Assert
        Assert.Equal("DynamicProgramming", ColumnPackingAlgorithm.DynamicProgramming.ToString());
        Assert.Equal("Greedy", ColumnPackingAlgorithm.Greedy.ToString());
        Assert.Equal("BinarySearch", ColumnPackingAlgorithm.BinarySearch.ToString());
    }

    /// <summary>全列挙値のテスト</summary>
    [Theory]
    [InlineData(ColumnPackingAlgorithm.DynamicProgramming)]
    [InlineData(ColumnPackingAlgorithm.Greedy)]
    [InlineData(ColumnPackingAlgorithm.BinarySearch)]
    internal void 全列挙値のテスト(ColumnPackingAlgorithm method)
    {
        // Arrange
        var items = TestHelper.GetSingleItem();
        var layout = new ColumnPacker(items, (0.0, 0.0), columnLimit: 10)
        {
            CurrentMethod = method
        };

        // Act
        var (usedWidth, minHeight) = layout.Solve(100.0);
        var segments = layout.GetLastColumnSegments();

        // Assert
        Assert.NotEmpty(segments);
        Assert.True(usedWidth > 0.0);
        Assert.True(minHeight > 0.0);
    }

}
