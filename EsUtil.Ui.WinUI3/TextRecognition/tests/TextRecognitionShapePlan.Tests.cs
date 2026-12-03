using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Ui.WinUI3.TextRecognition.Tests;

/// <summary><see cref="TextRecognitionShapePlan"/> の検証（要素の並びと順序）。</summary>
/// <remarks>
/// <b>重なり順は見た目そのもの</b>である（文字が下地に隠れると読めない）。 4 つの UI 版で同じ順序になるよう、
/// 並びの解決は純粋関数へ切り出して固定する。
/// </remarks>
public sealed class TextRecognitionShapePlanTests
{
    /// <summary>行の下地 → 選択 → 枠線 → 文字の順に並ぶことを確認する。</summary>
    [Fact]
    internal void 下地と選択と枠線と文字の順に並ぶ()
    {
        var plan = new TextRecognitionDrawPlan(
            [new TextRecognitionDrawLine(new EsRect(0, 0, 100, 20), "文字", 14, 0, 0)],
            [new EsRect(10, 0, 30, 20)],
            1);

        var shapes = TextRecognitionShapePlan.Resolve(plan);

        // 型を明示する（WinRT の AOT 解析は具体型を要求するため、コレクション式で書かない）
        TextRecognitionShapeKind[] expected =
        [
            TextRecognitionShapeKind.LineBackground,
            TextRecognitionShapeKind.Selection,
            TextRecognitionShapeKind.Border,
            TextRecognitionShapeKind.Text,
        ];
        List<TextRecognitionShapeKind> actual = [.. shapes.Select(shape => shape.Kind)];
        Assert.Equal(expected, actual);
    }

    /// <summary>枠線の太さが 0 の場合は枠線を作らないことを確認する。</summary>
    [Fact]
    internal void 枠線の太さが0なら枠線を作らない()
    {
        var plan = new TextRecognitionDrawPlan(
            [new TextRecognitionDrawLine(new EsRect(0, 0, 100, 20), "文字", 14, 0, 0)],
            [],
            0);

        var shapes = TextRecognitionShapePlan.Resolve(plan);

        Assert.DoesNotContain(shapes, shape => shape.Kind == TextRecognitionShapeKind.Border);
    }

    /// <summary>文字が空の行は文字の要素を作らないことを確認する。</summary>
    [Fact]
    internal void 空の文字は要素を作らない()
    {
        var plan = new TextRecognitionDrawPlan(
            [new TextRecognitionDrawLine(new EsRect(0, 0, 100, 20), "", 14, 0, 0)],
            [],
            0);

        var shapes = TextRecognitionShapePlan.Resolve(plan);

        Assert.DoesNotContain(shapes, shape => shape.Kind == TextRecognitionShapeKind.Text);
        Assert.Single(shapes, shape => shape.Kind == TextRecognitionShapeKind.LineBackground);
    }

    /// <summary>計画が空の場合は要素を作らないことを確認する。</summary>
    [Fact]
    internal void 計画が空なら要素を作らない()
    {
        Assert.Empty(TextRecognitionShapePlan.Resolve(TextRecognitionDrawPlan.Empty));
    }

    /// <summary>文字の要素は行の位置・大きさ・描き始めの位置をそのまま持つことを確認する。</summary>
    [Fact]
    internal void 文字の要素は行の位置と大きさを持つ()
    {
        var bounds = new EsRect(10, 20, 120, 18);
        var plan = new TextRecognitionDrawPlan([new TextRecognitionDrawLine(bounds, "文字", 13, 10, 22)], [], 0);

        var text = Assert.Single(TextRecognitionShapePlan.Resolve(plan), shape => shape.Kind == TextRecognitionShapeKind.Text);

        Assert.Equal(bounds, text.Bounds);
        Assert.Equal("文字", text.Text);
        Assert.Equal(13, text.FontSize);
        Assert.Equal(10, text.TextX, 3);
        Assert.Equal(22, text.TextY, 3);
    }
}
