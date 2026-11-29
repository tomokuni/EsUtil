namespace EsUtil.Feature.Annotation.Presenter.Editor;

/// <summary>吹き出しのしっぽの辺の表示（項目名と選択肢）を単一所有する。</summary>
/// <remarks>
/// <b>選択肢の位置と <see cref="BubbleEdge"/> の値は対応しない</b>: 表示は「自動」を先頭にするが、
/// 値は保存済みファイルの互換のため変えない（<see cref="BubbleEdge.Auto"/> は末尾）。 対応付けは
/// <see cref="ToEdge"/> / <see cref="ToIndex"/> が単一所有する（UI が位置をそのまま値へ写さない）。<br/>
/// 文言も 4 つの UI 版で同じにする。
/// </remarks>
public static class AnnotationBubbleEdgeCatalog
{
    /// <summary>項目名を取得する。</summary>
    public static string Label => AnnotationEditorText.TailEdge;

    /// <summary>選択肢を取得する（表示の順。 先頭が既定の「自動」）。</summary>
    public static IReadOnlyList<string> Options { get; } = ["自動", "上", "右", "下", "左"];

    /// <summary>選択肢の位置を辺へ変換する。</summary>
    /// <param name="index">選択肢の位置（<see cref="Options"/> の添字）。</param>
    /// <returns>辺。 範囲外は <see cref="BubbleEdge.Auto"/>。</returns>
    public static BubbleEdge ToEdge(int index) => index switch
    {
        1 => BubbleEdge.Top,
        2 => BubbleEdge.Right,
        3 => BubbleEdge.Bottom,
        4 => BubbleEdge.Left,
        _ => BubbleEdge.Auto,
    };

    /// <summary>辺を選択肢の位置へ変換する。</summary>
    /// <param name="edge">辺。</param>
    /// <returns>選択肢の位置（<see cref="Options"/> の添字）。 未定義の値は <see cref="BubbleEdge.Auto"/> の位置。</returns>
    public static int ToIndex(BubbleEdge edge) => edge switch
    {
        BubbleEdge.Top => 1,
        BubbleEdge.Right => 2,
        BubbleEdge.Bottom => 3,
        BubbleEdge.Left => 4,
        _ => 0,
    };
}
