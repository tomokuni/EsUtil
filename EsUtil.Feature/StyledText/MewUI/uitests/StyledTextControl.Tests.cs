using Xunit;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.StyledText.MewUI.Tests;

/// <summary>本文の編集 API の仕様テスト（表示と編集の状態の連携）。</summary>
/// <remarks>
/// 状態と規則は <c>TextEditState</c>（EsUtil.Feature.StyledText.Core）が単一所有するため、ここでは
/// 「コントロールの API がその規則へ正しくつながっているか」と「本文の書き戻しと通知」を検証する。
/// </remarks>
[Collection("MewUI")]
public class StyledTextControlTests
{
    /// <summary>編集を始めるとキャレットが本文の末尾へ置かれることを検証する。</summary>
    [Fact]
    internal void BeginEditing_キャレットを末尾へ置く()
    {
        var editor = CreateEditor("あいう");

        editor.BeginEdit();

        Assert.True(editor.IsEditing);
        Assert.Equal(3, editor.CaretIndex);
        Assert.False(editor.HasSelection);
    }

    /// <summary>文字を入力すると本文が変わり、キャレットが入力した文字の末尾へ移ることを検証する。</summary>
    [Fact]
    internal void ReplaceSelection_本文が変わってキャレットが末尾へ移る()
    {
        var editor = CreateEditor("あいう");
        var changed = 0;
        editor.RichTextChanged += (_, _) => changed++;
        editor.BeginEdit();
        editor.Select(1, 0);

        var updated = editor.TryReplaceSelection("X");

        Assert.True(updated);
        Assert.Equal("あXいう", editor.RichTextValue.PlainText);
        Assert.Equal(2, editor.CaretIndex);
        Assert.Equal(1, changed);
    }

    /// <summary>削除の単位が書記素クラスタであることを検証する（絵文字を半分に割らない）。</summary>
    [Fact]
    internal void DeleteAtCaret_絵文字を1クラスタとして削除する()
    {
        var editor = CreateEditor("a😀b");
        editor.BeginEdit();
        editor.Select(3, 0);

        editor.TryDeleteAtCaret(TextDeleteDirection.Backward);

        Assert.Equal("ab", editor.RichTextValue.PlainText);
    }

    /// <summary>選択範囲の書式が適用され、選択が無ければ以降の入力へ回ることを検証する。</summary>
    [Fact]
    internal void ApplyTextStyle_選択範囲と以降の入力へ適用する()
    {
        var editor = CreateEditor("あいう");
        var bold = TextDefaults.DefaultStyle with { IsBold = true };
        editor.BeginEdit();
        editor.Select(1, 1);

        Assert.True(editor.TryApplyStyle(bold));
        Assert.True(editor.RichTextValue.StyleAt(1).IsBold);
        Assert.False(editor.RichTextValue.StyleAt(0).IsBold);

        var italic = TextDefaults.DefaultStyle with { IsItalic = true };
        editor.Select(0, 0);
        Assert.False(editor.TryApplyStyle(italic));
        Assert.Equal(italic, editor.SelectedTextStyle);
    }

    /// <summary>キャレットの左右移動が書記素クラスタの境界へ揃うことを検証する。</summary>
    [Fact]
    internal void MoveCaretByCluster_クラスタの境界へ移る()
    {
        var editor = CreateEditor("a😀b");
        editor.BeginEdit();
        editor.Select(3, 0);

        editor.MoveCaretByCluster(-1, TextSelectionMode.Move);
        Assert.Equal(1, editor.CaretIndex);

        editor.MoveCaretByCluster(-1, TextSelectionMode.Move);
        Assert.Equal(0, editor.CaretIndex);
    }

    /// <summary>選択があるときの左右移動が選択の端へ畳まれることを検証する。</summary>
    [Fact]
    internal void MoveCaretByCluster_選択は端へ畳まれる()
    {
        var editor = CreateEditor("あいうえお");
        editor.BeginEdit();
        editor.Select(1, 3);

        editor.MoveCaretByCluster(-1, TextSelectionMode.Move);

        Assert.Equal(1, editor.CaretIndex);
        Assert.False(editor.HasSelection);
    }

    /// <summary>本文を差し替えるとキャレットが本文の範囲へ収まることを検証する。</summary>
    [Fact]
    internal void Text_差し替えでキャレットが範囲へ収まる()
    {
        var editor = CreateEditor("あいうえお");
        editor.BeginEdit();
        editor.Select(5, 0);

        editor.RichTextValue = RichText.Create("あ", TextDefaults.DefaultStyle);

        Assert.Equal(1, editor.CaretIndex);
        Assert.False(editor.HasSelection);
    }

    /// <summary>指定範囲の書式が適用されることを検証する（ホストが範囲を指定する場合）。</summary>
    [Fact]
    internal void ApplyTextStyle_範囲を指定して適用する()
    {
        var editor = CreateEditor("あいうえお");
        var bold = TextDefaults.DefaultStyle with { IsBold = true };

        Assert.True(editor.TryApplyStyle(1, 2, bold));
        Assert.False(editor.RichTextValue.StyleAt(0).IsBold);
        Assert.True(editor.RichTextValue.StyleAt(1).IsBold);
        Assert.True(editor.RichTextValue.StyleAt(2).IsBold);
        Assert.False(editor.RichTextValue.StyleAt(3).IsBold);
    }

    /// <summary>書式バーは 1 文字以上を選ぶまで表示せず、自動表示を切ると選んでも表示しないことを検証する。</summary>
    [Fact]
    internal void ShouldShowFormatBar_1文字以上を選んだときだけ表示する()
    {
        var editor = CreateEditor("あいう");
        editor.BeginEdit();

        Assert.False(editor.ShouldShowFormatBar);

        editor.Select(0, 1);
        Assert.True(editor.ShouldShowFormatBar);

        editor.Select(0, 0);
        Assert.False(editor.ShouldShowFormatBar);

        editor.Select(0, 1);
        editor.ShowFormatBarWhileEditing = false;
        Assert.False(editor.ShouldShowFormatBar);
    }
    /// <summary>書式バーの項目をすべて出さない場合は、選んでいても表示しないことを検証する。</summary>
    [Fact]
    internal void ShouldShowFormatBar_項目をすべて出さない場合は表示しない()
    {
        var editor = CreateEditor("あいう");
        editor.BeginEdit();
        editor.Select(0, 1);

        Assert.True(editor.ShouldShowFormatBar);

        editor.FormatBarItems = new TextFormatBarItemVisibility
        {
            ShowBold = false,
            ShowItalic = false,
            ShowUnderline = false,
            ShowStrike = false,
            ShowColor = false,
            ShowFontSize = false,
            ShowFont = false,
        };

        Assert.False(editor.ShouldShowFormatBar);
    }

    /// <summary>共有した編集器の本文と状態がそのままコントロールの値になることを検証する。</summary>
    /// <remarks>
    /// ホスト（注釈の編集セッションなど）が本文と状態を持つ場合、同じ実体を渡して 1 つにする
    /// （別の実体を持つとキャレットと本文が食い違う）。
    /// </remarks>
    [Fact]
    internal void Editor_共有した実体の本文を使う()
    {
        var shared = new EsUtil.Feature.StyledText.TextEditor
        {
            Text = RichText.Create("共有", TextDefaults.DefaultStyle),
        };
        var editor = new StyledTextControl
        {
            Editor = shared,
            TextMeasurer = FixedTextMetrics.Measure,
        };

        editor.BeginEdit();

        Assert.Same(shared, editor.Editor);
        Assert.Equal("共有", editor.RichTextValue.PlainText);
        Assert.Equal(2, editor.CaretIndex);
    }

    /// <summary>貼り付ける文字列の改行を LF へ揃えて本文へ挿入することを検証する。</summary>
    [Fact]
    internal void TryReplaceSelection_改行をLFへ揃えて挿入する()
    {
        var editor = CreateEditor("ab");
        editor.BeginEdit();
        editor.Select(2, 0);

        Assert.True(editor.TryReplaceSelection("c\r\nd"));

        Assert.Equal("abc\nd", editor.RichTextValue.PlainText);
    }

    /// <summary>斜体を適用しても行の高さ係数を変えないことを検証する。</summary>
    [Fact]
    internal void ApplyTextStyle_斜体でも行の高さ係数は変えない()
    {
        var editor = CreateEditor("abc");
        editor.BeginEdit();
        editor.LineHeightFactor = 1.5;
        editor.Select(0, 3);

        Assert.True(editor.TryApplyStyle(TextDefaults.DefaultStyle with { IsItalic = true }));

        Assert.Equal(1.5, editor.LineHeightFactor);
        Assert.All(editor.RichTextValue.Runs, run => Assert.True(run.Style.IsItalic));
    }

    /// <summary>本文と大きさを持つコントロールを作る。</summary>
    /// <param name="text">本文。</param>
    /// <returns>コントロール。</returns>
    private static StyledTextControl CreateEditor(string text)
        => new()
        {
            RichTextValue = RichText.Create(text, TextDefaults.DefaultStyle),
            Width = 300,
            Height = 100,
            TextMeasurer = FixedTextMetrics.Measure,
        };
}

/// <summary>テスト用の文字の実寸（1 文字 = 文字サイズの半分の幅、行の高さ = 文字サイズ）。</summary>
internal static class FixedTextMetrics
{
    /// <summary>文字列と書式から実寸を測る。</summary>
    /// <param name="text">文字列。</param>
    /// <param name="style">書式。</param>
    /// <returns>実寸（元画像ピクセル）。</returns>
    internal static EsSize Measure(string text, TextStyle style)
        => new(text.Length * style.FontSize * 0.5, style.FontSize);
}