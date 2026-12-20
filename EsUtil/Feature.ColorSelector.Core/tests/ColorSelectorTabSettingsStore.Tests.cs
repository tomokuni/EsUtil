using Xunit;
using EsUtil.Feature.ColorSelector.Core.Tabs;

namespace EsUtil.Feature.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorTabSettingsStore"/> の単体テスト（グループごとの共有・通知・解除）。</summary>
[Collection("ColorSelectorTabSettingsStore")]
public class ColorSelectorTabSettingsStoreTests
{
    [Fact]
    internal void Set_同じ内容の文字列グループを共有し大文字小文字は区別する()
    {
        var groupA = "ColorSelectorGroup.文字列共有." + Guid.NewGuid();
        var groupB = "ColorSelectorGroup.文字列共有." + Guid.NewGuid();
        var groupA2 = new string(groupA.AsSpan());
        var settings = new ColorSelectorTabSettings([new("named", false)]);

        try
        {
            ColorSelectorTabSettingsStore.Set(groupA, settings);

            Assert.Same(settings, ColorSelectorTabSettingsStore.Get(groupA2));
            Assert.Same(ColorSelectorTabSettings.Empty, ColorSelectorTabSettingsStore.Get(groupA.ToUpperInvariant()));
            Assert.Same(ColorSelectorTabSettings.Empty, ColorSelectorTabSettingsStore.Get(groupB));
        }
        finally
        {
            ColorSelectorTabSettingsStore.Set(groupA, ColorSelectorTabSettings.Empty);
        }
    }

    [Fact]
    internal void nullのグループは共有しない()
    {
        var settings = new ColorSelectorTabSettings([new("named", false)]);

        ColorSelectorTabSettingsStore.Set(null, settings);

        Assert.Same(ColorSelectorTabSettings.Empty, ColorSelectorTabSettingsStore.Get(null));
    }

    [Fact]
    internal void Set_購読している購読者へ新しい設定を通知する()
    {
        var group = "ColorSelectorGroup.通知." + Guid.NewGuid();
        var subscriber = new object();
        var received = new List<ColorSelectorTabSettings>();
        var first = new ColorSelectorTabSettings([new("named", false)]);
        var second = new ColorSelectorTabSettings([new("theme", false)]);
        using var subscription = ColorSelectorTabSettingsStore.Subscribe(
            group,
            subscriber,
            (target, settings) =>
            {
                Assert.Same(subscriber, target);
                received.Add(settings);
            });

        ColorSelectorTabSettingsStore.Set(group, first);
        ColorSelectorTabSettingsStore.Set(group, first);
        ColorSelectorTabSettingsStore.Set(group, second);

        Assert.Equal([first, second], received);
    }

    [Fact]
    internal async Task Set_並行する変更の通知は後から古い設定を届けない()
    {
        var group = "ColorSelectorGroup.並行." + Guid.NewGuid();
        var subscriber = new object();
        var first = new ColorSelectorTabSettings([new("named", false)]);
        var second = new ColorSelectorTabSettings([new("theme", false)]);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim(false);
        var received = new List<ColorSelectorTabSettings>();
        var token = TestContext.Current.CancellationToken;
        using var subscription = ColorSelectorTabSettingsStore.Subscribe(group, subscriber, (_, settings) =>
        {
            received.Add(settings);
            if (ReferenceEquals(settings, first))
            {
                entered.TrySetResult();
                release.Wait(token);
            }
        });

        var firstSet = Task.Run(() => ColorSelectorTabSettingsStore.Set(group, first), token);
        await entered.Task.WaitAsync(token);
        var secondSet = Task.Run(() => ColorSelectorTabSettingsStore.Set(group, second), token);

        // 通知が直列化されているため、2 つ目の Set は 1 つ目の通知が終わるまで完了しない
        var completed = await Task.WhenAny(secondSet, Task.Delay(TimeSpan.FromMilliseconds(200), token));
        Assert.NotSame(secondSet, completed);
        release.Set();
        await Task.WhenAll(firstSet, secondSet);

        Assert.Equal([first, second], received);
        Assert.Same(second, ColorSelectorTabSettingsStore.Get(group));
        ColorSelectorTabSettingsStore.Set(group, ColorSelectorTabSettings.Empty);
    }

    [Fact]
    internal void Subscribe_破棄すると通知されない()
    {
        var group = "ColorSelectorGroup.解除." + Guid.NewGuid();
        var subscriber = new object();
        var count = 0;
        var subscription = ColorSelectorTabSettingsStore.Subscribe(group, subscriber, (_, _) => count++);

        ColorSelectorTabSettingsStore.Set(group, new ColorSelectorTabSettings([new("named", false)]));
        subscription.Dispose();
        subscription.Dispose();
        ColorSelectorTabSettingsStore.Set(group, new ColorSelectorTabSettings([new("theme", false)]));

        Assert.Equal(1, count);
    }

    [Fact]
    internal void Subscribe_別のグループへは通知しない()
    {
        var group = "ColorSelectorGroup.別グループ." + Guid.NewGuid();
        var other = "ColorSelectorGroup.別グループ.他." + Guid.NewGuid();
        var subscriber = new object();
        var count = 0;
        using var subscription = ColorSelectorTabSettingsStore.Subscribe(group, subscriber, (_, _) => count++);

        ColorSelectorTabSettingsStore.Set(other, new ColorSelectorTabSettings([new("named", false)]));

        Assert.Equal(0, count);
    }

    [Fact]
    internal void Subscribe_nullの引数は例外を送出する()
    {
        var subscriber = new object();
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettingsStore.Subscribe("t", null!, (_, _) => { }));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettingsStore.Subscribe("t", subscriber, null!));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettingsStore.Set("t", null!));
        Assert.Same(ColorSelectorTabSettings.Empty, ColorSelectorTabSettingsStore.Get(null));
        Assert.NotNull(ColorSelectorTabSettingsStore.Subscribe(null, subscriber, (_, _) => { }));
    }

    [Fact]
    internal void Clear_すべてのグループの設定を消して空を通知する()
    {
        var group = "ColorSelectorGroup.消去." + Guid.NewGuid();
        var subscriber = new object();
        ColorSelectorTabSettings? notified = null;
        using var subscription = ColorSelectorTabSettingsStore.Subscribe(group, subscriber, (_, settings) => notified = settings);
        ColorSelectorTabSettingsStore.Set(group, new ColorSelectorTabSettings([new("named", false)]));

        ColorSelectorTabSettingsStore.Clear();

        Assert.Same(ColorSelectorTabSettings.Empty, ColorSelectorTabSettingsStore.Get(group));
        Assert.Same(ColorSelectorTabSettings.Empty, notified);
    }

    [Fact]
    internal void Clear_設定が無いグループの購読者には通知しない()
    {
        var group = "ColorSelectorGroup.消去.未設定." + Guid.NewGuid();
        var subscriber = new object();
        var count = 0;
        using var subscription = ColorSelectorTabSettingsStore.Subscribe(group, subscriber, (_, _) => count++);

        ColorSelectorTabSettingsStore.Clear();

        Assert.Equal(0, count);
    }

    [Fact]
    internal void Set_設定を消去した後に同じグループへ設定すると再び通知する()
    {
        var group = "ColorSelectorGroup.消去後." + Guid.NewGuid();
        var subscriber = new object();
        var received = new List<ColorSelectorTabSettings>();
        using var subscription = ColorSelectorTabSettingsStore.Subscribe(group, subscriber, (_, settings) => received.Add(settings));
        var settings = new ColorSelectorTabSettings([new("named", false)]);
        ColorSelectorTabSettingsStore.Set(group, settings);
        ColorSelectorTabSettingsStore.Clear();

        ColorSelectorTabSettingsStore.Set(group, settings);

        Assert.Equal([settings, ColorSelectorTabSettings.Empty, settings], received);
        Assert.Same(settings, ColorSelectorTabSettingsStore.Get(group));
    }
}
