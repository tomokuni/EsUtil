using Xunit;

namespace EsUtil.Feature.StyledText.Core.Tests;

/// <summary><see cref="TextFormatBarPresenter"/> の表示状態と適用を検証する。</summary>
public sealed class TextFormatBarPresenterTests
{
    [Fact]
    internal void Refresh_選択中の書式とフォント位置を返す()
    {
        var context = new FakeContext(new TextStyle("Yu Gothic UI", 20, System.Drawing.Color.Black, IsBold: true));
        var presenter = new TextFormatBarPresenter(context);

        var state = presenter.Refresh(["Segoe UI", "Yu Gothic UI"]);

        Assert.Equal(1, state.FontIndex);
        Assert.True(state.IsBold);
        Assert.False(state.IsItalic);
        Assert.False(state.IsUnderline);
        Assert.False(state.IsStrike);
    }

    [Fact]
    internal void TrySetFontSize_安全域へ補正して適用する()
    {
        var context = new FakeContext(TextStyle.Default);
        var presenter = new TextFormatBarPresenter(context);

        Assert.True(presenter.TrySetFontSize(1000));

        Assert.Equal(TextLimits.FontSizeMax, context.SelectedTextStyle.FontSize);
    }

    [Fact]
    internal void Refresh_範囲外の文字の大きさを安全域へ補正する()
    {
        var context = new FakeContext(TextStyle.Default with { FontSize = 1000 });
        var presenter = new TextFormatBarPresenter(context);

        var state = presenter.Refresh(["Segoe UI"]);

        Assert.Equal(TextLimits.FontSizeMax, state.Style.FontSize);
    }

    [Fact]
    internal void TryToggleBold_太字を切り替える()
    {
        var context = new FakeContext(TextStyle.Default);
        var presenter = new TextFormatBarPresenter(context);

        Assert.True(presenter.TryToggleBold());

        Assert.True(context.SelectedTextStyle.IsBold);
    }

    private sealed class FakeContext(TextStyle style) : ITextFormatBarContext
    {
        public TextStyle SelectedTextStyle { get; private set; } = style;

        public bool HasSelection => true;

        public bool MatchesSelectedText(Func<TextStyle, bool> match)
            => match(SelectedTextStyle);

        public bool TryTransformStyle(Func<TextStyle, TextStyle> transform)
        {
            ArgumentNullException.ThrowIfNull(transform);
            SelectedTextStyle = transform(SelectedTextStyle);
            return true;
        }

        public bool TryApplyStyle(TextStyle style)
        {
            ArgumentNullException.ThrowIfNull(style);
            SelectedTextStyle = style;
            return true;
        }
    }
}
