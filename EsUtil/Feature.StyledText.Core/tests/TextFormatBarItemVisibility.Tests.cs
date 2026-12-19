using EsUtil.Feature.StyledText.Presenter.Formatting;
using Xunit;

namespace EsUtil.Feature.StyledText.Core.Tests;

/// <summary><see cref="TextFormatBarItemVisibility"/> の仕様テスト（ログ用の文字列）。</summary>
public class TextFormatBarItemVisibilityTests
{
    /// <summary>すべて出す場合は全項目の名前を並べることを検証する。</summary>
    [Fact]
    internal void すべて出す場合は全項目の名前を並べる()
        => Assert.Equal("Bold,Italic,Underline,Strike,Color,Size,Font", TextFormatBarItemVisibility.Default.ToLogText());

    /// <summary>すべて出さない場合は「なし」を返すことを検証する。</summary>
    [Fact]
    internal void すべて出さない場合はなしを返す()
    {
        var items = new TextFormatBarItemVisibility
        {
            ShowBold = false,
            ShowItalic = false,
            ShowUnderline = false,
            ShowStrike = false,
            ShowColor = false,
            ShowFontSize = false,
            ShowFont = false,
        };

        Assert.Equal("なし", items.ToLogText());
    }
}
