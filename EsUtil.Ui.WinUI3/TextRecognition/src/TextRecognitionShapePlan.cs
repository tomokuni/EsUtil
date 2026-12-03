using System.Collections.Immutable;

namespace EsUtil.Ui.WinUI3.TextRecognition;

/// <summary>描画計画から XAML の要素の並びを解決する（純粋関数）。</summary>
/// <remarks>
/// <b>並べる順序を 1 か所で決める</b>: 行の下地 → 選択 → 枠線 → 文字（文字は最後に載せる）。 順序を
/// コントロールの中へ直接書くと、4 つの UI 版で重なり方が変わる。<br/>
/// <b>空の文字は要素を作らない</b>（位置だけの行が文字の上へ載り、下の要素を覆うため）。
/// </remarks>
internal static class TextRecognitionShapePlan
{
    /// <summary>計画から要素の並びを解決する。</summary>
    /// <param name="plan">描画する計画。</param>
    /// <returns>並べる順の要素（計画が空の場合は空）。</returns>
    internal static ImmutableArray<TextRecognitionShape> Resolve(TextRecognitionDrawPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        if (plan.Lines.IsDefaultOrEmpty)
        {
            return [];
        }

        var shapes = ImmutableArray.CreateBuilder<TextRecognitionShape>();
        foreach (var line in plan.Lines)
        {
            shapes.Add(new TextRecognitionShape(TextRecognitionShapeKind.LineBackground, line.Bounds, string.Empty, 0, 0, 0));
        }

        foreach (var selection in plan.SelectionRects)
        {
            shapes.Add(new TextRecognitionShape(TextRecognitionShapeKind.Selection, selection, string.Empty, 0, 0, 0));
        }

        if (plan.BorderThickness > 0)
        {
            foreach (var line in plan.Lines)
            {
                shapes.Add(new TextRecognitionShape(TextRecognitionShapeKind.Border, line.Bounds, string.Empty, 0, 0, 0));
            }
        }

        foreach (var line in plan.Lines)
        {
            if (string.IsNullOrEmpty(line.Text))
            {
                continue;
            }

            shapes.Add(new TextRecognitionShape(TextRecognitionShapeKind.Text, line.Bounds, line.Text, line.FontSize, line.TextX, line.TextY));
        }

        return shapes.ToImmutable();
    }
}
