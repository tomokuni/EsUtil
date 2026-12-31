using Xunit;

namespace EsUtil.Feature.StyledText.WinUI3.Tests;

/// <summary>書式付き文字列の WinUI 3 公開 API と変換中の本文・書式バーの純粋な規則を検証する。</summary>
public sealed class StyledTextControlTests
{
    /// <summary>フォント一覧を managed collection の ItemsSourceへ渡さないことを検証する。</summary>
    [Fact]
    internal void StyledTextFormatBar_フォント一覧はItemsへ直接追加する()
    {
        var source = ReadSource(
            "EsUtil.Feature",
            "StyledText",
            "WinUI3",
            "src",
            "Internal",
            "StyledTextFormatBar.cs");

        Assert.False(source.Contains("ItemsSource =", StringComparison.Ordinal));
        Assert.Contains("foreach (var font in _fonts)", source, StringComparison.Ordinal);
        Assert.True(
            source.IndexOf("foreach (var font in _fonts)", StringComparison.Ordinal)
                < source.IndexOf("_font.SelectedIndex = 0", StringComparison.Ordinal));
    }

    private static string ReadSource(params string[] segments)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null
            && !File.Exists(Path.Combine(dir.FullName, "Directory.Build.props")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var path = dir.FullName;
        foreach (var segment in segments)
        {
            path = Path.Combine(path, segment);
        }
        return File.ReadAllText(path);
    }

    /// <summary>本文・変換中文字列・キャレット・書式バーの公開入口を持つことを検証する。</summary>
    [Fact]
    internal void 公開API_本文編集と書式バーの入口を持つ()
    {
        var type = typeof(StyledTextControl);

        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.IsEditing)));
        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.CaretIndex)));
        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.SelectionStart)));
        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.SelectionLength)));
        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.IsInputEnabled)));
        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.PreeditText)));
        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.FormatBarItems)));
        Assert.NotNull(type.GetProperty(nameof(StyledTextControl.FormatBarHosting)));
        Assert.NotNull(type.GetMethod(nameof(StyledTextControl.BeginEdit)));
        Assert.NotNull(type.GetMethod(nameof(StyledTextControl.Select)));
        Assert.NotNull(type.GetMethod(
            nameof(StyledTextControl.TryApplyStyle),
            [typeof(TextStyle)]));
    }

    /// <summary>変換中の文字列は本文へ入れず、描画用の本文とキャレットだけを進めることを検証する。</summary>
    [Fact]
    internal void TextEditor_変換中は本文を変えずに描画キャレットを進める()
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

    /// <summary>選択範囲だけが太字になることを検証する。</summary>
    [Fact]
    internal void TextEditor_選択範囲だけ太字へ変える()
    {
        var editor = new TextEditor
        {
            Text = RichText.Create("abcd", TextDefaults.DefaultStyle),
        };
        editor.BeginEdit();
        editor.Select(1, 2);

        editor.ApplyStyle(TextDefaults.DefaultStyle with { IsBold = true });

        Assert.False(editor.Text.StyleAt(0).IsBold);
        Assert.True(editor.Text.StyleAt(1).IsBold);
        Assert.True(editor.Text.StyleAt(2).IsBold);
        Assert.False(editor.Text.StyleAt(3).IsBold);
    }

    /// <summary>キャレットは点灯と消灯を同じ間隔で繰り返すことを検証する。</summary>
    [Fact]
    internal void TextCaretBlink_530msごとに点灯を切り替える()
    {
        Assert.Equal(530, TextCaretBlink.IntervalMilliseconds);
        Assert.True(TextCaretBlink.IsVisible(TimeSpan.Zero));
        Assert.False(TextCaretBlink.IsVisible(TimeSpan.FromMilliseconds(530)));
        Assert.True(TextCaretBlink.IsVisible(TimeSpan.FromMilliseconds(1060)));
    }

    /// <summary>出さない書式バー項目を並びから除き、項目が無ければ幅を0にすることを検証する。</summary>
    [Fact]
    internal void TextFormatBarLayout_出さない項目の幅を足さない()
    {
        var none = new TextFormatBarItemVisibility
        {
            ShowBold = false,
            ShowItalic = false,
            ShowUnderline = false,
            ShowStrike = false,
            ShowColor = false,
            ShowFontSize = false,
            ShowFont = false,
        };

        Assert.False(none.HasAny);
        Assert.Empty(none.VisibleItems);
        Assert.Equal(0, TextFormatBarLayout.ResolveWidth(none, 100));

        var boldOnly = new TextFormatBarItemVisibility
        {
            ShowBold = true,
            ShowItalic = false,
            ShowUnderline = false,
            ShowStrike = false,
            ShowColor = false,
            ShowFontSize = false,
            ShowFont = false,
        };

        Assert.Single(boldOnly.VisibleItems);
        Assert.True(boldOnly.VisibleItems[0] == TextFormatBarItem.Bold);
    }
}
