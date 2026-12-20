using EsUtil.Feature.Annotation.Core.Interaction;
using EsUtil.Feature.Annotation.Presenter.Selection;
using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.Annotation.Core.Tests;

/// <summary><see cref="AnnotationMarqueeSelection"/> の仕様テスト（選択枠との同期と矩形の反映）。</summary>
public class AnnotationMarqueeSelectionTests
{
    /// <summary>選択が変わると選択枠へ矩形を設定し、選択解除で解除することを検証する。</summary>
    [Fact]
    internal void 選択に合わせて選択枠を出し入れする()
    {
        var session = new AnnotationEditSession(new AnnotationDocument(200, 200));
        var id = session.AddFrame(new EsRect(50, 50, 40, 40));
        var marquee = new FakeMarquee();
        var selection = new AnnotationMarqueeSelection(session, marquee);

        session.SelectItem(id);
        selection.ApplyChange(AnnotationEditChange.Selection);
        Assert.Equal(new EsRect(50, 50, 40, 40), marquee.Selection);

        session.SelectItem(null);
        selection.ApplyChange(AnnotationEditChange.Selection);
        Assert.Null(marquee.Selection);
    }

    /// <summary>選択枠の矩形を選択中の注釈へ反映し、選択が無い間は反映しないことを検証する。</summary>
    [Fact]
    internal void 選択中の注釈へ矩形を反映する()
    {
        var session = new AnnotationEditSession(new AnnotationDocument(200, 200));
        var marquee = new FakeMarquee();
        var selection = new AnnotationMarqueeSelection(session, marquee);

        Assert.False(selection.TryApplyBounds(new EsRect(10, 10, 40, 40)));

        var id = session.AddFrame(new EsRect(50, 50, 40, 40));
        session.SelectItem(id);
        Assert.True(selection.TryApplyBounds(new EsRect(10, 10, 40, 40)));
        Assert.Equal(new EsRect(10, 10, 40, 40), session.Selected!.Bounds);
        Assert.False(selection.TryApplyBounds(EsRect.Empty));
    }

    /// <summary>選択枠の選択状態を記録するだけの窓口。</summary>
    private sealed class FakeMarquee : IAnnotationMarqueePort
    {
        /// <summary>設定された選択矩形（解除は null）。</summary>
        public EsRect? Selection { get; private set; }

        /// <inheritdoc/>
        public void ClearSelection() => Selection = null;

        /// <inheritdoc/>
        public void SetSelection(EsRect rect) => Selection = rect;
    }
}
