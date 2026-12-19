using Xunit;
using EsUtil.Feature.ColorSelector.Core.Tabs;

namespace EsUtil.Feature.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorTabSettingsSession"/> の単体テスト（ローカル設定・共有設定の購読・変更の適用）。</summary>
[Collection("ColorSelectorTabSettingsStore")]
public class ColorSelectorTabSettingsSessionTests
{
    private static ColorSelectorTabSpec[] Tabs() =>
    [
        new("代表", "representative", 0, []),
        new("色名", "named", 0, []),
        new("テーマ", "theme", 0, []),
        new("Picker", "picker", 0, [], IsPicker: true),
    ];

    [Fact]
    internal void Normalize_Tagが無ければインスタンス固有の設定を使う()
    {
        using var session = new ColorSelectorTabSettingsSession(static () => { });
        var tabs = Tabs();

        Assert.Equal("representative=表示, named=表示, theme=表示, picker=表示", session.Normalize(null, tabs, []).ToString());

        var change = session.SetVisibility(null, "named", false, tabs, []);

        Assert.NotNull(change);
        Assert.True(change.Value.ShouldLog);
        Assert.Equal("representative=表示, named=表示, theme=表示, picker=表示", change.Value.BeforeText);
        Assert.Equal("representative=表示, named=非表示, theme=表示, picker=表示", change.Value.AfterText);
        Assert.Equal("representative=表示, named=非表示, theme=表示, picker=表示", session.Normalize(null, tabs, []).ToString());
    }

    [Fact]
    internal void SetVisibility_変わらない変更はnullを返す()
    {
        using var session = new ColorSelectorTabSettingsSession(static () => { });
        var tabs = Tabs();

        Assert.Null(session.SetVisibility(null, "named", true, tabs, []));
        Assert.Null(session.SetVisibility(null, "存在しない", false, tabs, []));
    }

    [Fact]
    internal void SetOrder_並びを変えて変更前後を返す()
    {
        using var session = new ColorSelectorTabSettingsSession(static () => { });
        var tabs = Tabs();

        var change = session.SetOrder(null, ["picker", "named", "representative", "theme"], tabs, []);

        Assert.NotNull(change);
        Assert.True(change.Value.ShouldLog);
        Assert.Equal("representative=表示, named=表示, theme=表示, picker=表示", change.Value.BeforeText);
        Assert.Equal("picker=表示, named=表示, representative=表示, theme=表示", change.Value.AfterText);
        Assert.Equal("picker=表示, named=表示, representative=表示, theme=表示", session.Normalize(null, tabs, []).ToString());
        Assert.Null(session.SetOrder(null, ["picker", "named", "representative", "theme"], tabs, []));
    }

    [Fact]
    internal void SetSettings_表示と並びを一括で適用し変更前後を返す()
    {
        using var session = new ColorSelectorTabSettingsSession(static () => { });
        var tabs = Tabs();
        var settings = new ColorSelectorTabSettings([new("picker", true), new("named", false)]);

        var change = session.SetSettings(null, settings, tabs, []);

        Assert.NotNull(change);
        Assert.True(change.Value.ShouldLog);
        Assert.Equal("representative=表示, named=表示, theme=表示, picker=表示", change.Value.BeforeText);
        Assert.Equal("picker=表示, named=非表示, representative=表示, theme=表示", change.Value.AfterText);
        Assert.Equal("picker=表示, named=非表示, representative=表示, theme=表示", session.Normalize(null, tabs, []).ToString());
        Assert.Null(session.SetSettings(null, settings, tabs, []));
    }

    [Fact]
    internal void SetSettings_実効値が変わらない指定はログしない()
    {
        using var session = new ColorSelectorTabSettingsSession(static () => { });
        var tabs = Tabs();

        var change = session.SetSettings(null, ColorSelectorTabSettings.Empty, tabs, []);

        Assert.NotNull(change);
        Assert.False(change.Value.ShouldLog);
        Assert.Equal("representative=表示, named=表示, theme=表示, picker=表示", session.Normalize(null, tabs, []).ToString());
    }

    [Fact]
    internal void SetSettings_共有Tagでは他のコントロールのタブ設定を残す()
    {
        var tag = "ColorSelectorSession.一括.共有." + Guid.NewGuid();
        using var first = new ColorSelectorTabSettingsSession(static () => { });
        using var second = new ColorSelectorTabSettingsSession(static () => { });
        var firstTabs = Tabs();
        var secondTabs = new ColorSelectorTabSpec[]
        {
            new("枠線", "custom:枠線", 0, []),
            new("テーマ", "theme", 0, []),
        };
        try
        {
            second.Normalize(tag, secondTabs, []);
            ColorSelectorTabSettingsStore.Set(
                tag,
                ColorSelectorTabSettingsStore.Get(tag).WithVisibility("custom:枠線", false, secondTabs));

            var change = first.SetSettings(tag, new ColorSelectorTabSettings([new("picker", true), new("named", false)]), firstTabs, []);

            Assert.NotNull(change);
            var secondSettings = second.Normalize(tag, secondTabs, []);
            Assert.False(secondSettings.Entries.Single(entry => entry.Key == "custom:枠線").IsVisible);
        }
        finally
        {
            ColorSelectorTabSettingsStore.Set(tag, ColorSelectorTabSettings.Empty);
        }
    }

    [Fact]
    internal void 共有_Tagが同じセッションへ通知し自分の変更は通知しない()
    {
        var tag = "ColorSelectorSession.共有." + Guid.NewGuid();
        var firstNotified = 0;
        var secondNotified = 0;
        using var first = new ColorSelectorTabSettingsSession(() => firstNotified++);
        using var second = new ColorSelectorTabSettingsSession(() => secondNotified++);
        var tabs = Tabs();
        try
        {
            first.SetVisibility(tag, "named", false, tabs, []);
            second.Normalize(tag, tabs, []);
            firstNotified = 0;
            secondNotified = 0;

            var change = first.SetVisibility(tag, "theme", false, tabs, []);

            Assert.NotNull(change);
            Assert.Equal(0, firstNotified);
            Assert.Equal(1, secondNotified);
            Assert.Equal("representative=表示, named=非表示, theme=非表示, picker=表示", second.Normalize(tag, tabs, []).ToString());
        }
        finally
        {
            ColorSelectorTabSettingsStore.Set(tag, ColorSelectorTabSettings.Empty);
        }
    }

    [Fact]
    internal void UpdateTag_Tagを変えると別の共有設定へ切り替わる()
    {
        var firstTag = "ColorSelectorSession.切替.A." + Guid.NewGuid();
        var secondTag = "ColorSelectorSession.切替.B." + Guid.NewGuid();
        using var session = new ColorSelectorTabSettingsSession(static () => { });
        var tabs = Tabs();
        try
        {
            ColorSelectorTabSettingsStore.Set(firstTag, new ColorSelectorTabSettings([new("named", false)]));
            ColorSelectorTabSettingsStore.Set(secondTag, new ColorSelectorTabSettings([new("theme", false)]));

            session.UpdateTag(firstTag);
            Assert.DoesNotContain("named=表示", session.Normalize(firstTag, tabs, []).ToString(), StringComparison.Ordinal);

            session.UpdateTag(secondTag);
            Assert.Equal("theme=非表示, representative=表示, named=表示, picker=表示", session.Normalize(secondTag, tabs, []).ToString());
        }
        finally
        {
            ColorSelectorTabSettingsStore.Set(firstTag, ColorSelectorTabSettings.Empty);
            ColorSelectorTabSettingsStore.Set(secondTag, ColorSelectorTabSettings.Empty);
        }
    }

    [Fact]
    internal void Dispose_購読を解除する()
    {
        var tag = "ColorSelectorSession.破棄." + Guid.NewGuid();
        var notified = 0;
        var session = new ColorSelectorTabSettingsSession(() => notified++);
        using var other = new ColorSelectorTabSettingsSession(static () => { });
        var tabs = Tabs();
        try
        {
            session.UpdateTag(tag);
            other.Normalize(tag, tabs, []);
            session.Dispose();
            session.Dispose();

            other.SetVisibility(tag, "named", false, tabs, []);

            Assert.Equal(0, notified);
        }
        finally
        {
            ColorSelectorTabSettingsStore.Set(tag, ColorSelectorTabSettings.Empty);
        }
    }
}
