using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.TextRecognition.Core.Tests;

/// <summary><see cref="TextRecognitionDrawPlan"/> の描画項目の並びと順序を検証します。</summary>
public sealed class TextRecognitionDrawPlanTests
{
    [Fact]
    internal void ResolveDrawItems_下地と選択と枠線と文字の順に並ぶ()
    {
        var plan = new TextRecognitionDrawPlan(
            [new TextRecognitionDrawLine(new EsRect(0, 0, 100, 20), "文字", 14, 0, 0)],
            [new EsRect(10, 0, 30, 20)],
            1);

        TextRecognitionDrawItemKind[] expected =
        [
            TextRecognitionDrawItemKind.LineBackground,
            TextRecognitionDrawItemKind.Selection,
            TextRecognitionDrawItemKind.Border,
            TextRecognitionDrawItemKind.Text,
        ];
        TextRecognitionDrawItemKind[] actual = [.. plan.ResolveDrawItems().Select(static item => item.Kind)];

        Assert.Equal(expected, actual);
    }

    [Fact]
    internal void ResolveDrawItems_枠線の太さが0なら枠線を作らない()
    {
        var plan = new TextRecognitionDrawPlan(
            [new TextRecognitionDrawLine(new EsRect(0, 0, 100, 20), "文字", 14, 0, 0)],
            [],
            0);

        Assert.DoesNotContain(
            plan.ResolveDrawItems(),
            static item => item.Kind == TextRecognitionDrawItemKind.Border);
    }

    [Fact]
    internal void ResolveDrawItems_空の文字は文字項目を作らない()
    {
        var plan = new TextRecognitionDrawPlan(
            [new TextRecognitionDrawLine(new EsRect(0, 0, 100, 20), "", 14, 0, 0)],
            [],
            0);

        var items = plan.ResolveDrawItems();

        Assert.DoesNotContain(items, static item => item.Kind == TextRecognitionDrawItemKind.Text);
        Assert.Single(items, static item => item.Kind == TextRecognitionDrawItemKind.LineBackground);
    }

    [Fact]
    internal void ResolveDrawItems_計画が空なら項目を作らない()
    {
        Assert.Empty(TextRecognitionDrawPlan.Empty.ResolveDrawItems());
    }

    [Fact]
    internal void ResolveDrawItems_文字項目は行の位置と大きさをそのまま持つ()
    {
        var bounds = new EsRect(10, 20, 120, 18);
        var plan = new TextRecognitionDrawPlan(
            [new TextRecognitionDrawLine(bounds, "文字", 13, 10, 22)],
            [],
            0);

        var text = Assert.Single(
            plan.ResolveDrawItems(),
            static item => item.Kind == TextRecognitionDrawItemKind.Text);

        Assert.Equal(bounds, text.Bounds);
        Assert.Equal("文字", text.Text);
        Assert.Equal(13, text.FontSize, 3);
        Assert.Equal(10, text.TextX, 3);
        Assert.Equal(22, text.TextY, 3);
    }
}
