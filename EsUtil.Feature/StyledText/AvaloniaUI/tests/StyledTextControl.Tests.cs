using Xunit;

namespace EsUtil.Feature.StyledText.AvaloniaUI.Tests;

/// <summary>StyledText の AvaloniaUI 公開入口と編集状態を検証する。</summary>
public sealed class StyledTextControlTests
{
    /// <summary>本文・キャレット・選択・書式バー・編集操作の公開入口を持つことを検証する。</summary>
    [Fact]
    internal void 公開API_本文編集と書式バーの入口を持つ()
    {
        var type = typeof(StyledTextControl);

        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.RichTextValue)));
        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.IsEditing)));
        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.CaretIndex)));
        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.SelectionStart)));
        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.SelectionLength)));
        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.FormatBarItems)));
        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.FormatBarHosting)));
        Assert.NotNull(type.GetMethod(nameof(StyledTextControl.BeginEdit)));
        Assert.NotNull(type.GetMethod(nameof(StyledTextControl.Select)));
        Assert.NotNull(type.GetMethod(
            nameof(StyledTextControl.TryApplyStyle),
            [typeof(TextStyle)]));
    }

    /// <summary>変換中の文字列を本文へ入れず、描画用の本文へだけ反映することを検証する。</summary>
    [Fact]
    internal void TextEditor_変換中は本文を変えずに描画へ反映する()
    {
        var editor = new TextEditor
        {
            Text = RichText.Create("ab", TextDefaults.DefaultStyle),
        };
        editor.BeginEdit();

        editor.PreeditText = "xy";

        Assert.Equal("ab", editor.Text.PlainText);
        Assert.Equal("abxy", editor.DisplayText.PlainText);
        Assert.Equal(4, editor.DisplayCaretIndex);
        Assert.True(editor.DisplayText.StyleAt(3).IsUnderline);
    }
}
