using EsUtil.Feature.Annotation.Presenter.Selection;
using EsUtil.Feature.StyledText;
using EsUtil.Feature.StyledText.Presenter.Formatting;

namespace EsUtil.Feature.Annotation.Presenter.Editor;

/// <summary>注釈の編集セッションを書式バーの相手にする接続。</summary>
/// <remarks>
/// <b>ホストが接続を書かない</b>: 書式バーは「選択範囲の書式を読み書きする相手」だけを必要とする。
/// 本クラスが <see cref="ITextFormatBarContext"/> を実装し、編集セッション（<see cref="AnnotationEditSession"/>）へ転送する
/// （UI ごとに同じ接続を書き写すと、適用の規則がずれる）。
/// </remarks>
public sealed class AnnotationFormatBarContext : ITextFormatBarContext
{
    /// <summary>注釈の編集セッション。</summary>
    private readonly AnnotationEditSession _session;

    /// <summary>書式を読み書きする相手を初期化する。</summary>
    /// <param name="session">注釈の編集セッション。 null 不可。</param>
    /// <exception cref="ArgumentNullException"><paramref name="session"/> が null の場合。</exception>
    public AnnotationFormatBarContext(AnnotationEditSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        _session = session;
    }

    /// <inheritdoc/>
    public TextStyle SelectedTextStyle => _session.SelectedTextStyle;

    /// <inheritdoc/>
    public bool HasSelection => _session.IsEditing && _session.SelectionLength > 0;

    /// <inheritdoc/>
    public bool SelectedTextMatches(Func<TextStyle, bool> match) => _session.SelectedTextMatches(match);

    /// <inheritdoc/>
    public bool TryTransformStyle(Func<TextStyle, TextStyle> transform) => _session.TryTransformStyle(transform);

    /// <inheritdoc/>
    public bool TryApplyStyle(TextStyle style) => _session.TryApplyStyle(style);
}
