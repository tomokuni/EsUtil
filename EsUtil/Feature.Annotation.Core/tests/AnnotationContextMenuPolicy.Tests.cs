using EsUtil.Feature.Annotation.Core.Interaction;
using EsUtil.Feature.Annotation.Presenter.Selection;
using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.Annotation.Core.Tests;

/// <summary><see cref="AnnotationContextMenuPolicy"/> の仕様テスト（右クリックの操作の振り分け）。</summary>
public class AnnotationContextMenuPolicyTests
{
    /// <summary>注釈の上では外観の編集を出し、その注釈を選択することを検証する。</summary>
    [Fact]
    internal void 注釈の上では外観の編集を出す()
    {
        var document = new AnnotationDocument(200, 200);
        var session = new AnnotationEditSession(document);
        var id = session.AddFrame(new EsRect(50, 50, 40, 40));

        var action = AnnotationContextMenuPolicy.Resolve(session.Document, new EsPoint(60, 60), out var hitId);

        Assert.Equal(AnnotationContextAction.ShowStyleEditor, action);
        Assert.Equal(id, hitId);
    }

    /// <summary>注釈の外かつ画像の内側では追加メニューを出すことを検証する。</summary>
    [Fact]
    internal void 注釈の外の画像の内側では追加メニューを出す()
    {
        var document = new AnnotationDocument(200, 200);
        var action = AnnotationContextMenuPolicy.Resolve(document, new EsPoint(10, 10), out var hitId);

        Assert.Equal(AnnotationContextAction.ShowAddMenu, action);
        Assert.Null(hitId);
    }

    /// <summary>画像の外では何も出さないことを検証する。</summary>
    [Fact]
    internal void 画像の外では何も出さない()
    {
        var document = new AnnotationDocument(200, 200);
        var action = AnnotationContextMenuPolicy.Resolve(document, new EsPoint(300, 10), out var hitId);

        Assert.Equal(AnnotationContextAction.None, action);
        Assert.Null(hitId);
    }
}
