using EsUtil.Feature.Annotation.Core.Interaction;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.Annotation.Presenter.Selection;

/// <summary>注釈の編集セッションと選択枠（Marquee）の選択状態を同期する。</summary>
/// <remarks>
/// <b>同期の規則を UI ごとに書き写さない</b>: 編集セッションの変更（選択・編集の開始と終了）に合わせて選択枠を
/// 出し入れし、選択枠の操作の結果（選択矩形の変更）を選択中の注釈の矩形へ反映する。<br/>
/// <b>再入を防ぐ</b>: 選択枠の結果を文書へ反映すると、その通知で選択枠を作り直す。 作り直しの通知が
/// さらに文書を書き換えないよう、反映中は選択枠からの反映を受け付けない。<br/>
/// <b>選択枠の型は参照しない</b>: 操作は <see cref="IAnnotationMarqueePort"/> 越しに行う。
/// </remarks>
public sealed class AnnotationMarqueeSelection
{
    /// <summary>文書・選択を所有する編集セッション。</summary>
    private readonly AnnotationEditSession _session;

    /// <summary>選択枠を操作する窓口。</summary>
    private readonly IAnnotationMarqueePort _marquee;

    /// <summary>選択枠の結果を文書へ反映している最中かどうか（再入防止）。</summary>
    private bool _isApplying;

    /// <summary>編集セッションと選択枠の同期を初期化する。</summary>
    /// <param name="session">注釈の編集セッション。 null 不可。</param>
    /// <param name="marquee">選択枠を操作する窓口。 null 不可。</param>
    /// <exception cref="ArgumentNullException"><paramref name="session"/> または <paramref name="marquee"/> が null の場合。</exception>
    public AnnotationMarqueeSelection(AnnotationEditSession session, IAnnotationMarqueePort marquee)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(marquee);
        _session = session;
        _marquee = marquee;
    }

    /// <summary>編集セッションの変更に合わせて選択枠の選択状態を合わせる。</summary>
    /// <param name="change">変わった内容。</param>
    /// <remarks>
    /// <b>編集中は選択枠を出さない</b>: 本文の見た目を優先する（枠線は破線を描く）。
    /// 選択が変わったときは、編集中なら解除し、選択中の注釈があればその矩形を選び、無ければ解除する。
    /// </remarks>
    public void ApplyChange(AnnotationEditChange change)
    {
        if ((change & AnnotationEditChange.Editing) != 0 && _session.IsEditing)
        {
            _marquee.ClearSelection();
        }

        if ((change & AnnotationEditChange.Selection) != 0)
        {
            if (_session.IsEditing)
            {
                _marquee.ClearSelection();
            }
            else if (_session.Selected is { } item)
            {
                _marquee.SetSelection(item.Bounds);
            }
            else
            {
                _marquee.ClearSelection();
            }
        }
    }

    /// <summary>選択枠の操作の結果を、選択中の注釈の矩形へ反映する。</summary>
    /// <param name="selectionSourceRect">選択枠の選択矩形（元画像ピクセル）。</param>
    /// <returns>文書を変えた場合は <see langword="true"/>。</returns>
    /// <remarks>
    /// <b>選択中の注釈が無い・選択が空の間は反映しない</b>: 選択枠が消える途中の値で注釈を動かさない。
    /// 画像の外へは出さない（収める規則は文書の操作が単一所有する）。
    /// </remarks>
    public bool TryApplyBounds(EsRect selectionSourceRect)
    {
        if (_isApplying || _session.SelectedId is null || selectionSourceRect.IsEmpty)
        {
            return false;
        }

        _isApplying = true;
        try
        {
            return _session.TrySetBounds(selectionSourceRect);
        }
        finally
        {
            _isApplying = false;
        }
    }
}
