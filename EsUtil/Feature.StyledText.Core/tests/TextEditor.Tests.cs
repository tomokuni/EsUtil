using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.StyledText.Core.Tests;

/// <summary><see cref="TextEditor"/> の規則（本文・選択・キーの実行）を検証する。</summary>
/// <remarks>UI を介さずに、4 つの UI 版が共有する本文の操作を固定する。</remarks>
public sealed class TextEditorTests
{
    /// <summary>同じ入力の折り返しを再利用し、本文・領域・係数の変更時だけ解き直すことを確認する。</summary>
    [Fact]
    internal void ResolveLines_同じ入力は再利用し変更時だけ解き直す()
    {
        var editor = CreateEditor("abcd");
        var body = new EsSize(300, 100);
        var first = editor.ResolveLines(body, FixedTextMetrics.Measure, 1);
        var repeated = editor.ResolveLines(body, FixedTextMetrics.Measure, 1);
        var changedBody = editor.ResolveLines(new EsSize(600, 100), FixedTextMetrics.Measure, 1);
        var changedFactor = editor.ResolveLines(body, FixedTextMetrics.Measure, 1.5);

        Assert.Same(first, repeated);
        Assert.NotSame(first, changedBody);
        Assert.NotSame(first, changedFactor);

        editor.Text = RichText.Create("xy", TextDefaults.DefaultStyle);
        var changedText = editor.ResolveLines(body, FixedTextMetrics.Measure, 1);
        Assert.NotSame(changedBody, changedText);
    }

    [Fact]
    internal void ResolveLines_変換中でも同じ入力は再利用する()
    {
        var editor = CreateEditor("abcd");
        editor.BeginEdit();
        editor.PreeditText = "xy";
        var body = new EsSize(300, 100);

        var first = editor.ResolveLines(body, FixedTextMetrics.Measure, 1);
        var repeated = editor.ResolveLines(body, FixedTextMetrics.Measure, 1);
        editor.PreeditText = "xz";
        var changed = editor.ResolveLines(body, FixedTextMetrics.Measure, 1);

        Assert.Same(first, repeated);
        Assert.NotSame(first, changed);
    }

    [Fact]
    internal void DisplayText_変換中でも同じ入力は同じ実体を返す()
    {
        var editor = CreateEditor("abcd");
        editor.BeginEdit();
        editor.PreeditText = "xy";

        var first = editor.DisplayText;
        var repeated = editor.DisplayText;

        Assert.Same(first, repeated);
    }

    [Fact]
    internal void ResolveLineIndex_同じ入力は再利用する()
    {
        var editor = CreateEditor("abcd");
        var body = new EsSize(300, 100);

        var first = editor.ResolveLineIndex(body, FixedTextMetrics.Measure, 1);
        var repeated = editor.ResolveLineIndex(body, FixedTextMetrics.Measure, 1);

        Assert.NotNull(first);
        Assert.Same(first, repeated);
    }

    /// <summary>選択は書記素クラスタの境界へ揃える。</summary>
    [Fact]
    internal void Select_サロゲートペアの内側を選ばない()
    {
        var editor = CreateEditor("a😀b");

        editor.Select(2, 1);

        Assert.Equal("😀", editor.GetSelectedText());
        Assert.Equal(1, editor.SelectionStart);
        Assert.Equal(2, editor.SelectionLength);
    }

    /// <summary>変換中の文字列は本文へ入れず、描画とキャレットだけを進める。</summary>
    [Fact]
    internal void PreeditText_本文を変えずに描画のキャレットを進める()
    {
        var editor = CreateEditor("ab");
        editor.BeginEdit();

        editor.PreeditText = "xy";

        Assert.Equal("ab", editor.Text.PlainText);
        Assert.Equal("abxy", editor.DisplayText.PlainText);
        Assert.Equal(4, editor.DisplayCaretIndex);
        Assert.True(editor.DisplayText.StyleAt(3).IsUnderline);
    }

    /// <summary>キーの割り当てに従って選択範囲の書式を切り替える。</summary>
    [Fact]
    internal void Execute_選択範囲の太字を切り替える()
    {
        var editor = CreateEditor("abcd");
        editor.BeginEdit();
        editor.Select(0, 2);

        var change = editor.Execute(TextEditKeyMap.Resolve(TextEditKey.B, TextEditModifiers.Control));

        Assert.True((change & TextEditChange.Text) != 0);
        Assert.True(editor.Text.MatchesAll(0, 2, static style => style.IsBold));
        Assert.False(editor.Text.StyleAt(2).IsBold);
    }

    /// <summary>本文と選択の両方が変わったことを返す。</summary>
    [Fact]
    internal void DeleteAtCaret_本文と選択の変更を返す()
    {
        var editor = CreateEditor("abcd");
        editor.BeginEdit();
        editor.Select(1, 0);

        var change = editor.DeleteAtCaret(TextDeleteDirection.Forward);

        Assert.Equal(TextEditChange.Text | TextEditChange.Selection, change);
        Assert.Equal("acd", editor.Text.PlainText);
    }

    /// <summary>改行の表し方を本文の規則へ揃える。</summary>
    [Fact]
    internal void Normalize_改行をLFへ揃える()
    {
        Assert.Equal("a\nb\nc", TextInput.Normalize("a\r\nb\rc"));
        Assert.Equal("a\nb", TextInput.Normalize("a\nb"));
    }

    /// <summary>挿入の入口が改行を本文の規則へ揃える（呼び出し側で揃えない）。</summary>
    [Fact]
    internal void ReplaceSelection_改行をLFへ揃えて挿入する()
    {
        var editor = CreateEditor("ab");
        editor.BeginEdit();
        editor.Select(2, 0);

        editor.ReplaceSelection("c\r\nd");

        Assert.Equal("abc\nd", editor.Text.PlainText);
    }

    /// <summary>範囲の置き換えでも改行を本文の規則へ揃える。</summary>
    [Fact]
    internal void ReplaceRange_改行をLFへ揃えて置き換える()
    {
        var editor = CreateEditor("abcd");

        editor.ReplaceRange(1, 2, "x\r\ny");

        Assert.Equal("ax\nycd", editor.Text.PlainText);
    }

    /// <summary>クリップボードへ書けた場合だけコピー成功を返す。</summary>
    [Fact]
    internal async Task TryCopyAsync_書き込み成否を返す()
    {
        var editor = CreateEditor("abcd");
        editor.BeginEdit();
        editor.Select(1, 2);

        Assert.True(await editor.TryCopyAsync(_ => Task.FromResult(true)));
        Assert.False(await editor.TryCopyAsync(_ => Task.FromResult(false)));
    }

    /// <summary>クリップボードへ書けなかった切り取りは本文を変更しない。</summary>
    [Fact]
    internal async Task TryCutAsync_書き込み失敗なら本文を削除しない()
    {
        var editor = CreateEditor("abcd");
        editor.BeginEdit();
        editor.Select(1, 2);

        Assert.False(await editor.TryCutAsync(_ => Task.FromResult(false)));
        Assert.Equal("abcd", editor.Text.PlainText);
        Assert.Equal(1, editor.SelectionStart);
        Assert.Equal(2, editor.SelectionLength);
    }

    /// <summary>切り取り待機中に選択が変わったら開始時の範囲を削除しない。</summary>
    [Fact]
    internal async Task TryCutAsync_待機中に選択が変わったら削除しない()
    {
        var editor = CreateEditor("abcd");
        editor.BeginEdit();
        editor.Select(1, 2);

        var cut = await editor.TryCutAsync(text =>
        {
            Assert.Equal("bc", text);
            editor.Select(3, 1);
            return Task.FromResult(true);
        });

        Assert.False(cut);
        Assert.Equal("abcd", editor.Text.PlainText);
        Assert.Equal(3, editor.SelectionStart);
        Assert.Equal(1, editor.SelectionLength);
    }

    /// <summary>切り取り待機中に選択を変えて元へ戻しても削除しない。</summary>
    [Fact]
    internal async Task TryCutAsync_待機中に変更して元へ戻しても削除しない()
    {
        var editor = CreateEditor("abcd");
        editor.BeginEdit();
        editor.Select(1, 2);

        var cut = await editor.TryCutAsync(text =>
        {
            Assert.Equal("bc", text);
            editor.Select(3, 1);
            editor.Select(1, 2);
            return Task.FromResult(true);
        });

        Assert.False(cut);
        Assert.Equal("abcd", editor.Text.PlainText);
        Assert.Equal(1, editor.SelectionStart);
        Assert.Equal(2, editor.SelectionLength);
    }

    /// <summary>共有の編集状態を直接変更して元へ戻しても切り取りをしない。</summary>
    [Fact]
    internal async Task TryCutAsync_共有状態を直接変更しても削除しない()
    {
        var editor = CreateEditor("abcd");
        editor.BeginEdit();
        editor.Select(1, 2);

        var cut = await editor.TryCutAsync(text =>
        {
            Assert.Equal("bc", text);
            editor.EditState.Select(3, 1, 4);
            editor.EditState.Select(1, 2, 4);
            return Task.FromResult(true);
        });

        Assert.False(cut);
        Assert.Equal("abcd", editor.Text.PlainText);
        Assert.Equal(1, editor.SelectionStart);
        Assert.Equal(2, editor.SelectionLength);
    }

    /// <summary>書き込み成功時だけ開始時の選択範囲を削除する。</summary>
    [Fact]
    internal async Task TryCutAsync_書き込み成功で選択範囲を削除する()
    {
        var editor = CreateEditor("abcd");
        editor.BeginEdit();
        editor.Select(1, 2);

        Assert.True(await editor.TryCutAsync(text =>
        {
            Assert.Equal("bc", text);
            return Task.FromResult(true);
        }));

        Assert.Equal("ad", editor.Text.PlainText);
        Assert.Equal(1, editor.SelectionStart);
        Assert.Equal(0, editor.SelectionLength);
    }

    /// <summary>本文とキャレットを持つエディターを作る。</summary>
    /// <param name="plainText">本文。</param>
    /// <returns>エディター。</returns>
    private static TextEditor CreateEditor(string plainText)
    {
        return new TextEditor { Text = RichText.Create(plainText, TextDefaults.DefaultStyle) };
    }
}
