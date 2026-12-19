using Xunit;
using EsUtil.Feature.ColorSelector.Core.Tabs;

namespace EsUtil.Feature.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorTabSettingsStore"/> の単体テスト（<c>Tag</c> ごとの共有・通知・解除）。</summary>
[Collection("ColorSelectorTabSettingsStore")]
public class ColorSelectorTabSettingsStoreTests
{
    [Fact]
    internal void Set_同じ内容の文字列Tagを共有する()
    {
        var tagA = "ColorSelectorTag.文字列共有." + Guid.NewGuid();
        var tagB = "ColorSelectorTag.文字列共有." + Guid.NewGuid();
        var tagA2 = new string(tagA.AsSpan());
        var settings = new ColorSelectorTabSettings([new("named", false)]);

        try
        {
            ColorSelectorTabSettingsStore.Set(tagA, settings);

            Assert.Same(settings, ColorSelectorTabSettingsStore.Get(tagA2));
            Assert.Same(ColorSelectorTabSettings.Empty, ColorSelectorTabSettingsStore.Get(tagB));
        }
        finally
        {
            ColorSelectorTabSettingsStore.Set(tagA, ColorSelectorTabSettings.Empty);
        }
    }

    [Fact]
    internal void nullのTagは共有しない()
    {
        var settings = new ColorSelectorTabSettings([new("named", false)]);

        ColorSelectorTabSettingsStore.Set(null, settings);

        Assert.Same(ColorSelectorTabSettings.Empty, ColorSelectorTabSettingsStore.Get(null));
    }

    [Fact]
    internal void Set_購読している購読者へ新しい設定を通知する()
    {
        var tag = "ColorSelectorTag.通知." + Guid.NewGuid();
        var subscriber = new object();
        var received = new List<ColorSelectorTabSettings>();
        var first = new ColorSelectorTabSettings([new("named", false)]);
        var second = new ColorSelectorTabSettings([new("theme", false)]);
        using var subscription = ColorSelectorTabSettingsStore.Subscribe(
            tag,
            subscriber,
            (target, settings) =>
            {
                Assert.Same(subscriber, target);
                received.Add(settings);
            });

        ColorSelectorTabSettingsStore.Set(tag, first);
        ColorSelectorTabSettingsStore.Set(tag, first);
        ColorSelectorTabSettingsStore.Set(tag, second);

        Assert.Equal([first, second], received);
    }

    [Fact]
    internal async Task Set_並行する変更の通知は後から古い設定を届けない()
    {
        var tag = "ColorSelectorTag.並行." + Guid.NewGuid();
        var subscriber = new object();
        var first = new ColorSelectorTabSettings([new("named", false)]);
        var second = new ColorSelectorTabSettings([new("theme", false)]);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim(false);
        var received = new List<ColorSelectorTabSettings>();
        var token = TestContext.Current.CancellationToken;
        using var subscription = ColorSelectorTabSettingsStore.Subscribe(tag, subscriber, (_, settings) =>
        {
            received.Add(settings);
            if (ReferenceEquals(settings, first))
            {
                entered.TrySetResult();
                release.Wait(token);
            }
        });

        var firstSet = Task.Run(() => ColorSelectorTabSettingsStore.Set(tag, first), token);
        await entered.Task.WaitAsync(token);
        var secondSet = Task.Run(() => ColorSelectorTabSettingsStore.Set(tag, second), token);

        // 通知が直列化されているため、2 つ目の Set は 1 つ目の通知が終わるまで完了しない
        var completed = await Task.WhenAny(secondSet, Task.Delay(TimeSpan.FromMilliseconds(200), token));
        Assert.NotSame(secondSet, completed);
        release.Set();
        await Task.WhenAll(firstSet, secondSet);

        Assert.Equal([first, second], received);
        Assert.Same(second, ColorSelectorTabSettingsStore.Get(tag));
        ColorSelectorTabSettingsStore.Set(tag, ColorSelectorTabSettings.Empty);
    }

    [Fact]
    internal void Subscribe_破棄すると通知されない()
    {
        var tag = "ColorSelectorTag.解除." + Guid.NewGuid();
        var subscriber = new object();
        var count = 0;
        var subscription = ColorSelectorTabSettingsStore.Subscribe(tag, subscriber, (_, _) => count++);

        ColorSelectorTabSettingsStore.Set(tag, new ColorSelectorTabSettings([new("named", false)]));
        subscription.Dispose();
        subscription.Dispose();
        ColorSelectorTabSettingsStore.Set(tag, new ColorSelectorTabSettings([new("theme", false)]));

        Assert.Equal(1, count);
    }

    [Fact]
    internal void Subscribe_別のTagへは通知しない()
    {
        var tag = "ColorSelectorTag.別Tag." + Guid.NewGuid();
        var other = "ColorSelectorTag.別Tag.他." + Guid.NewGuid();
        var subscriber = new object();
        var count = 0;
        using var subscription = ColorSelectorTabSettingsStore.Subscribe(tag, subscriber, (_, _) => count++);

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
    internal void Clear_すべてのTagの設定を消して空を通知する()
    {
        var tag = "ColorSelectorTag.消去." + Guid.NewGuid();
        var subscriber = new object();
        ColorSelectorTabSettings? notified = null;
        using var subscription = ColorSelectorTabSettingsStore.Subscribe(tag, subscriber, (_, settings) => notified = settings);
        ColorSelectorTabSettingsStore.Set(tag, new ColorSelectorTabSettings([new("named", false)]));

        ColorSelectorTabSettingsStore.Clear();

        Assert.Same(ColorSelectorTabSettings.Empty, ColorSelectorTabSettingsStore.Get(tag));
        Assert.Same(ColorSelectorTabSettings.Empty, notified);
    }

    [Fact]
    internal void Clear_設定が無いTagの購読者には通知しない()
    {
        var tag = "ColorSelectorTag.消去.未設定." + Guid.NewGuid();
        var subscriber = new object();
        var count = 0;
        using var subscription = ColorSelectorTabSettingsStore.Subscribe(tag, subscriber, (_, _) => count++);

        ColorSelectorTabSettingsStore.Clear();

        Assert.Equal(0, count);
    }

    [Fact]
    internal void Set_設定を消去した後に同じTagへ設定すると再び通知する()
    {
        var tag = "ColorSelectorTag.消去後." + Guid.NewGuid();
        var subscriber = new object();
        var received = new List<ColorSelectorTabSettings>();
        using var subscription = ColorSelectorTabSettingsStore.Subscribe(tag, subscriber, (_, settings) => received.Add(settings));
        var settings = new ColorSelectorTabSettings([new("named", false)]);
        ColorSelectorTabSettingsStore.Set(tag, settings);
        ColorSelectorTabSettingsStore.Clear();

        ColorSelectorTabSettingsStore.Set(tag, settings);

        Assert.Equal([settings, ColorSelectorTabSettings.Empty, settings], received);
        Assert.Same(settings, ColorSelectorTabSettingsStore.Get(tag));
    }
}
