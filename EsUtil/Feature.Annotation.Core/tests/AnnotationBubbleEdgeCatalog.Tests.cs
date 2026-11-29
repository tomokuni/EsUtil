using Xunit;
using EsUtil.Feature.Annotation.Presenter.Editor;

namespace EsUtil.Feature.Annotation.Core.Tests;

/// <summary><see cref="AnnotationBubbleEdgeCatalog"/> の仕様テスト（表示の位置と辺の対応）。</summary>
/// <remarks>
/// <b>表示の位置と <see cref="BubbleEdge"/> の値は対応しない</b>（「自動」は末尾の値だが表示は先頭）。
/// 対応付けを UI が持つと、片方の UI だけ選んだ辺が変わる。
/// </remarks>
public class AnnotationBubbleEdgeCatalogTests
{
    /// <summary>選択肢の先頭が「自動」であることを検証する。</summary>
    [Fact]
    internal void 選択肢の先頭は自動()
    {
        Assert.Equal("自動", AnnotationBubbleEdgeCatalog.Options[0]);
        Assert.Equal(5, AnnotationBubbleEdgeCatalog.Options.Count);
    }

    /// <summary>選択肢の位置が辺へ対応することを検証する。</summary>
    /// <param name="index">選択肢の位置。</param>
    /// <param name="expected">対応する辺。</param>
    [Theory]
    [InlineData(0, BubbleEdge.Auto)]
    [InlineData(1, BubbleEdge.Top)]
    [InlineData(2, BubbleEdge.Right)]
    [InlineData(3, BubbleEdge.Bottom)]
    [InlineData(4, BubbleEdge.Left)]
    internal void 選択肢の位置を辺へ変換する(int index, BubbleEdge expected)
        => Assert.Equal(expected, AnnotationBubbleEdgeCatalog.ToEdge(index));

    /// <summary>範囲外の位置は自動として扱うことを検証する。</summary>
    /// <param name="index">選択肢の位置。</param>
    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    internal void 範囲外の位置は自動にする(int index)
        => Assert.Equal(BubbleEdge.Auto, AnnotationBubbleEdgeCatalog.ToEdge(index));

    /// <summary>辺が選択肢の位置へ対応することを検証する。</summary>
    /// <param name="edge">辺。</param>
    /// <param name="expected">選択肢の位置。</param>
    [Theory]
    [InlineData(BubbleEdge.Auto, 0)]
    [InlineData(BubbleEdge.Top, 1)]
    [InlineData(BubbleEdge.Right, 2)]
    [InlineData(BubbleEdge.Bottom, 3)]
    [InlineData(BubbleEdge.Left, 4)]
    internal void 辺を選択肢の位置へ変換する(BubbleEdge edge, int expected)
        => Assert.Equal(expected, AnnotationBubbleEdgeCatalog.ToIndex(edge));

    /// <summary>往復で元の値へ戻ることを検証する。</summary>
    [Fact]
    internal void 位置と辺の往復で元に戻る()
    {
        for (var index = 0; index < AnnotationBubbleEdgeCatalog.Options.Count; index++)
        {
            Assert.Equal(index, AnnotationBubbleEdgeCatalog.ToIndex(AnnotationBubbleEdgeCatalog.ToEdge(index)));
        }
    }
}
