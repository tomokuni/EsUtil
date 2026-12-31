using Xunit;

namespace EsUtil.Feature.ZenHan.Tests;

/// <summary><see cref="ZenHanReplacementRule"/> の検証ルールを検証します。</summary>
public sealed class ZenHanReplacementRuleTests
{
    [Fact]
    internal void DefaultRegexMatchTimeout_既定値は1秒()
    {
        Assert.Equal(TimeSpan.FromSeconds(1), ZenHanReplacementRule.DefaultRegexMatchTimeout);
    }

    [Fact]
    internal void TryValidate_通常の置換ルールは有効()
    {
        Assert.True(ZenHanReplacementRule.TryValidate("abc", "xyz", false, out var error));
        Assert.Null(error);
    }

    [Fact]
    internal void TryValidate_有効な正規表現は有効()
    {
        Assert.True(ZenHanReplacementRule.TryValidate(@"\d+", "NUM", true, out var error));
        Assert.Null(error);
    }

    [Fact]
    internal void TryValidate_不正な正規表現は無効()
    {
        Assert.False(ZenHanReplacementRule.TryValidate("[invalid", "NUM", true, out var error));
        Assert.Equal("正規表現の形式が正しくありません", error);
    }

    [Theory]
    [InlineData("", "置換")]
    [InlineData(null, "置換")]
    internal void TryValidate_検索文字列が空なら無効(string? search, string replace)
    {
        Assert.False(ZenHanReplacementRule.TryValidate(search, replace, false, out var error));
        Assert.Equal("検索文字列が空です", error);
    }

    [Fact]
    internal void TryValidate_置換文字列が空なら無効()
    {
        Assert.False(ZenHanReplacementRule.TryValidate("検索", "", false, out var error));
        Assert.Equal("置換文字列が空です", error);
    }

    [Fact]
    internal void TryValidate_正規表現のみの入口でフラグを検証する()
    {
        Assert.False(ZenHanReplacementRule.TryValidate("[invalid", true, out var error));
        Assert.NotNull(error);
        Assert.True(ZenHanReplacementRule.TryValidate("[invalid", false, out var ignoredError));
        Assert.Null(ignoredError);
    }

    [Fact]
    internal void ValidateRegexMatchTimeout_正の値でなければ例外を送出する()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ZenHanReplacementRule.ValidateRegexMatchTimeout(TimeSpan.Zero));
    }

    [Fact]
    internal void InstanceTryValidate_ルールの値を検証する()
    {
        var rule = new ZenHanReplacementRule(@"\d+", "NUM", true);

        Assert.True(rule.TryValidate(out var error));
        Assert.Null(error);
    }

    [Fact]
    internal void InstanceTryValidate_指定タイムアウトでルールの値を検証する()
    {
        var rule = new ZenHanReplacementRule(@"\d+", "NUM", true);

        Assert.True(rule.TryValidate(TimeSpan.FromMilliseconds(100), out var error));
        Assert.Null(error);
    }
}
