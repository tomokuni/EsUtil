using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;
using Xunit;

namespace EsUtil.Feature.TextRecognition.WinUI3.Tests;

/// <summary><see cref="TextRecognitionControl"/> の公開入口と、文字認識の選択・描画計画を検証する。</summary>
public sealed class TextRecognitionControlTests
{
    /// <summary>認識、選択、保存読み込み、描画計画の公開入口を持つことを検証する。</summary>
    [Fact]
    internal void 公開API_認識選択保存描画の入口を持つ()
    {
        var type = typeof(TextRecognitionControl);

        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.Source)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.ImageDisplayRect)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.Engine)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.ActiveEngine)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.ActiveEngineName)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.Document)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.Selection)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.RectangleSelection)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.SelectionMode)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.HasSelection)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.Appearance)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.Plan)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.IsAvailable)));
        Assert.NotNull(type.GetMethod(nameof(TextRecognitionControl.RecognizeAsync)));
        Assert.NotNull(type.GetMethod(nameof(TextRecognitionControl.TryLoadForImage)));
        Assert.NotNull(type.GetMethod(nameof(TextRecognitionControl.SaveForImage)));
        Assert.NotNull(type.GetMethod(nameof(TextRecognitionControl.GetText), Type.EmptyTypes));
        Assert.NotNull(type.GetMethod(nameof(TextRecognitionControl.SelectAll)));
        Assert.NotNull(type.GetMethod(nameof(TextRecognitionControl.ClearSelection)));
        Assert.NotNull(type.GetMethod(nameof(TextRecognitionControl.TryBeginSelection)));
        Assert.NotNull(type.GetMethod(nameof(TextRecognitionControl.ExtendSelection)));
        Assert.NotNull(type.GetMethod(nameof(TextRecognitionControl.TrySelectWordAt)));
        Assert.NotNull(type.GetMethod(nameof(TextRecognitionControl.TryCopyAsync)));
        Assert.NotNull(type.GetMethod(nameof(TextRecognitionControl.RefreshAvailability)));
    }

    /// <summary>認識結果を表示矩形へ写し、選択矩形と文字項目を描画計画へ入れることを検証する。</summary>
    [Fact]
    internal void Presenter_表示矩形と選択矩形を描画計画へ解決する()
    {
        var bounds = new EsRectInt(10, 20, 30, 10);
        var word = new TextRecognitionWord("文字", bounds);
        var line = new TextRecognitionDocumentLine("文字", bounds, ImmutableArray.Create(word));
        var document = new TextRecognitionDocument(100, 100, "ja", "test", ImmutableArray.Create(line));
        var presenter = new TextRecognitionPresenter();

        presenter.SetDocument(document);
        presenter.ImageDisplayRect = new EsRect(0, 0, 200, 200);
        var plan = presenter.ResolveDrawPlan();

        var item = Assert.Single(plan.Lines);
        Assert.Equal("文字", item.Text);
        Assert.True(item.Bounds.Width > 0);
        Assert.True(item.Bounds.Height > 0);

        presenter.Selection = new TextRecognitionTextRange(
            new TextRecognitionTextPosition(0, 0),
            new TextRecognitionTextPosition(0, 2));
        var selected = presenter.ResolveDrawPlan();
        Assert.Single(selected.SelectionRects);
    }

    /// <summary>選択ハイライトの内側だけを右クリックの対象にすることを検証する。</summary>
    [Fact]
    internal void SelectionPoint_選択矩形の内側だけを選ぶ()
    {
        var bounds = new EsRectInt(10, 20, 30, 10);
        var line = new TextRecognitionDocumentLine(
            "文字",
            bounds,
            ImmutableArray.Create(new TextRecognitionWord("文字", bounds)));
        var document = new TextRecognitionDocument(100, 100, "ja", "test", ImmutableArray.Create(line));
        var presenter = new TextRecognitionPresenter();
        presenter.SetDocument(document);
        presenter.ImageDisplayRect = new EsRect(0, 0, 200, 200);
        presenter.Selection = new TextRecognitionTextRange(
            new TextRecognitionTextPosition(0, 0),
            new TextRecognitionTextPosition(0, 2));

        var plan = presenter.ResolveDrawPlan();
        var selection = Assert.Single(plan.SelectionRects);
        var inside = new EsPoint(selection.Center.X, selection.Center.Y);

        Assert.True(presenter.ContainsSelectionPoint(inside));
        Assert.False(presenter.ContainsSelectionPoint(new EsPoint(selection.Right + 100, selection.Bottom + 100)));
    }
}
