using Xunit;
using EsUtil.Feature.ColorSelector.Core.Tabs;

namespace EsUtil.Feature.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorTabSettings"/> の単体テスト（タブの表示・非表示と並び順）。</summary>
public class ColorSelectorTabSettingsTests
{
    private static ColorSelectorTabSpec[] AvailableTabs() =>
    [
        new("枠線", "custom:枠線", 0, []),
        new("代表", "representative", 8, []),
        new("色名", "named", 0, []),
        new("テーマ", "theme", 0, []),
        new("Picker", "picker", 0, [], IsPicker: true),
    ];

    [Fact]
    internal void Normalize_未設定なら利用可能なタブを既定の順にすべて表示にする()
    {
        var normalized = ColorSelectorTabSettings.Empty.Normalize(AvailableTabs());

        Assert.Equal(
            ["custom:枠線", "representative", "named", "theme", "picker"],
            normalized.Entries.Select(entry => entry.Key));
        Assert.All(normalized.Entries, entry => Assert.True(entry.IsVisible));
    }

    [Fact]
    internal void Normalize_利用者の並びと表示を保ち新しいタブを末尾へ表示で加える()
    {
        var settings = new ColorSelectorTabSettings(
        [
            new("theme", true),
            new("custom:枠線", false),
            new("named", true),
        ]);
        var available = AvailableTabs().Where(tab => tab.Key != "theme").Append(new("テーマ", "theme", 0, [])).ToArray();

        var normalized = settings.Normalize(available);

        Assert.Equal(
            ["theme", "custom:枠線", "named", "representative", "picker"],
            normalized.Entries.Select(entry => entry.Key));
        Assert.False(normalized.Entries.Single(entry => entry.Key == "custom:枠線").IsVisible);
        Assert.True(normalized.Entries.Single(entry => entry.Key == "picker").IsVisible);
    }

    [Fact]
    internal void Normalize_利用可能でないタブを取り除く()
    {
        var settings = new ColorSelectorTabSettings([new("custom:消えた", true), new("named", false)]);

        var normalized = settings.Normalize(AvailableTabs());

        Assert.DoesNotContain(normalized.Entries, entry => entry.Key == "custom:消えた");
        Assert.False(normalized.Entries.Single(entry => entry.Key == "named").IsVisible);
    }

    [Fact]
    internal void Normalize_すべて非表示ならPicker以外の先頭を表示にする()
    {
        var settings = new ColorSelectorTabSettings(
        [
            new("picker", true),
            new("named", false),
            new("representative", false),
        ]);

        var available = AvailableTabs().Where(static tab => tab.Key is "named" or "representative" or "picker").ToArray();

        var normalized = settings.Normalize(available);

        // 並びの中で最初に現れる色を選べるタブ（named）を表示にする
        Assert.True(normalized.Entries.Single(entry => entry.Key == "named").IsVisible);
        Assert.False(normalized.Entries.Single(entry => entry.Key == "representative").IsVisible);
        Assert.Equal(["picker", "named", "representative"], normalized.Entries.Select(entry => entry.Key));
    }

    [Fact]
    internal void Normalize_並び順が未設定なら新しいタブも既定の並びに入る()
    {
        var before = AvailableTabs().Where(static tab => tab.Key != "custom:枠線").ToArray();
        var settings = ColorSelectorTabSettings.Empty.Normalize(before).WithVisibility("named", false);

        var normalized = settings.Normalize(AvailableTabs());

        Assert.Equal(
            ["custom:枠線", "representative", "named", "theme", "picker"],
            normalized.Entries.Select(entry => entry.Key));
        Assert.False(normalized.Entries.Single(entry => entry.Key == "named").IsVisible);
        Assert.True(normalized.Entries.Single(entry => entry.Key == "custom:枠線").IsVisible);
    }

    [Fact]
    internal void Normalize_並び順が設定済みなら新しいタブは末尾へ加える()
    {
        var before = AvailableTabs().Where(static tab => tab.Key != "custom:枠線").ToArray();
        var settings = ColorSelectorTabSettings.Empty.Normalize(before).Move("picker", 0);

        var normalized = settings.Normalize(AvailableTabs());

        Assert.Equal(
            ["picker", "representative", "named", "theme", "custom:枠線"],
            normalized.Entries.Select(entry => entry.Key));
    }

    [Fact]
    internal void Normalize_利用可能なタブが無ければ空にする()
    {
        var normalized = new ColorSelectorTabSettings([new("named", true)]).Normalize([]);

        Assert.Empty(normalized.Entries);
    }

    [Fact]
    internal void WithVisibility_表示と非表示を切り替える()
    {
        var settings = ColorSelectorTabSettings.Empty.Normalize(AvailableTabs());

        var hidden = settings.WithVisibility("named", false);
        Assert.False(hidden.Entries.Single(entry => entry.Key == "named").IsVisible);
        Assert.True(hidden.Entries.Single(entry => entry.Key == "representative").IsVisible);

        var shown = hidden.WithVisibility("named", true);
        Assert.True(shown.Entries.Single(entry => entry.Key == "named").IsVisible);
    }

    [Fact]
    internal void WithVisibility_最後の色を選べるタブは非表示にできない()
    {
        var settings = ColorSelectorTabSettings.Empty
            .Normalize(AvailableTabs())
            .WithVisibility("custom:枠線", false)
            .WithVisibility("named", false)
            .WithVisibility("theme", false);

        var refused = settings.WithVisibility("representative", false);

        Assert.True(refused.Entries.Single(entry => entry.Key == "representative").IsVisible);
        Assert.Same(settings, refused);
    }

    [Fact]
    internal void WithVisibility_Pickerだけの構成では最後のPickerを非表示にできない()
    {
        var picker = new ColorSelectorTabSpec("Picker", "picker", 0, [], IsPicker: true);
        var settings = ColorSelectorTabSettings.Empty.Normalize([picker]);

        Assert.True(settings.Entries.Single(entry => entry.Key == "picker").IsVisible);

        var refused = settings.WithVisibility("picker", false);

        Assert.Same(settings, refused);
    }

    [Fact]
    internal void WithVisibility_色を選べるタブを表示したままならPickerを非表示にできる()
    {
        var settings = ColorSelectorTabSettings.Empty.Normalize(AvailableTabs());

        var hidden = settings.WithVisibility("picker", false);

        Assert.False(hidden.Entries.Single(entry => entry.Key == "picker").IsVisible);
        Assert.True(hidden.Entries.Single(entry => entry.Key == "representative").IsVisible);
    }

    [Fact]
    internal void WithVisibility_変わらない指定や存在しない識別子は同じ設定を返す()
    {
        var settings = ColorSelectorTabSettings.Empty.Normalize(AvailableTabs());

        Assert.Same(settings, settings.WithVisibility("named", true));
        Assert.Same(settings, settings.WithVisibility("unknown", false));
    }

    [Fact]
    internal void Move_非表示のタブも含めて並びを変える()
    {
        var settings = ColorSelectorTabSettings.Empty.Normalize(AvailableTabs())
            .WithVisibility("theme", false);

        var moved = settings.Move("custom:枠線", 2);

        Assert.Equal(
            ["representative", "named", "custom:枠線", "theme", "picker"],
            moved.Entries.Select(entry => entry.Key));
        Assert.False(moved.Entries.Single(entry => entry.Key == "theme").IsVisible);
    }

    [Fact]
    internal void Move_Pickerを先頭へ移動できる()
    {
        var settings = ColorSelectorTabSettings.Empty.Normalize(AvailableTabs());

        var moved = settings.Move("picker", 0);

        Assert.Equal(
            ["picker", "custom:枠線", "representative", "named", "theme"],
            moved.Entries.Select(entry => entry.Key));
    }

    [Fact]
    internal void Move_範囲外は端へ丸める()
    {
        var settings = ColorSelectorTabSettings.Empty.Normalize(AvailableTabs());

        Assert.Equal(
            ["named", "custom:枠線", "representative", "theme", "picker"],
            settings.Move("named", -5).Entries.Select(entry => entry.Key));
        Assert.Equal(
            ["representative", "named", "theme", "picker", "custom:枠線"],
            settings.Move("custom:枠線", 99).Entries.Select(entry => entry.Key));
    }

    [Fact]
    internal void Move_存在しない識別子や同じ位置は同じ設定を返す()
    {
        var settings = ColorSelectorTabSettings.Empty.Normalize(AvailableTabs());

        Assert.Same(settings, settings.Move("unknown", 0));
        Assert.Same(settings, settings.Move("named", 2));
    }

    [Fact]
    internal void WithOrder_指定した並びへ並べ替え指定しないタブは末尾へ置く()
    {
        var settings = ColorSelectorTabSettings.Empty.Normalize(AvailableTabs()).WithVisibility("named", false);

        var ordered = settings.WithOrder(["theme", "picker", "theme", "unknown"]);

        Assert.Equal(
            ["theme", "picker", "custom:枠線", "representative", "named"],
            ordered.Entries.Select(entry => entry.Key));
        Assert.False(ordered.Entries.Single(entry => entry.Key == "named").IsVisible);
    }

    [Fact]
    internal void WithOrder_同じ並びや空の指定は同じ設定を返す()
    {
        var settings = ColorSelectorTabSettings.Empty.Normalize(AvailableTabs());

        Assert.Same(settings, settings.WithOrder([]));
        Assert.Same(settings, settings.WithOrder(["custom:枠線", "representative", "named", "theme", "picker"]));
        Assert.Throws<ArgumentNullException>(() => settings.WithOrder(null!));
    }

    [Fact]
    internal void Normalize_利用可能なタブに無い設定だけなら並び順を未設定として扱う()
    {
        var settings = new ColorSelectorTabSettings([new("unknown", false)]);

        var normalized = settings.Normalize(AvailableTabs(), ["picker", "named"]);

        Assert.Equal(
            ["picker", "named", "custom:枠線", "representative", "theme"],
            normalized.Entries.Select(entry => entry.Key));
        Assert.All(normalized.Entries, entry => Assert.True(entry.IsVisible));
    }

    [Fact]
    internal void WithSettings_利用可能なタブへ正規化し指定に無いタブは残す()
    {
        var settings = new ColorSelectorTabSettings([new("custom:他コントロール", false)]);
        var replacement = new ColorSelectorTabSettings([new("picker", true), new("named", false)]);

        var result = settings.WithSettings(replacement, AvailableTabs());

        Assert.Equal(
            ["picker", "named", "custom:枠線", "representative", "theme", "custom:他コントロール"],
            result.Entries.Select(entry => entry.Key));
        Assert.False(result.Entries.Single(entry => entry.Key == "named").IsVisible);
        Assert.False(result.Entries.Single(entry => entry.Key == "custom:他コントロール").IsVisible);
        Assert.True(result.Entries.Single(entry => entry.Key == "custom:枠線").IsVisible);
    }

    [Fact]
    internal void WithSettings_Emptyで表示と未設定の並びへ戻す()
    {
        var settings = new ColorSelectorTabSettings([new("picker", false), new("named", false)])
            .Normalize(AvailableTabs());

        var result = settings.WithSettings(ColorSelectorTabSettings.Empty, AvailableTabs());

        Assert.Equal(
            ["custom:枠線", "representative", "named", "theme", "picker"],
            result.Entries.Select(entry => entry.Key));
        Assert.All(result.Entries, entry => Assert.True(entry.IsVisible));

        // 並び順は未設定へ戻るため、API の基準の並び順が効く
        Assert.Equal(
            ["theme", "picker", "custom:枠線", "representative", "named"],
            result.Normalize(AvailableTabs(), ["theme", "picker"]).Entries.Select(entry => entry.Key));
    }

    [Fact]
    internal void WithSettings_変わらない指定は同じ設定を返す()
    {
        var settings = new ColorSelectorTabSettings([new("picker", true), new("named", false)]).Normalize(AvailableTabs());

        Assert.Same(settings, settings.WithSettings(settings, AvailableTabs()));
    }

    [Fact]
    internal void WithSettings_nullの引数は例外を送出する()
    {
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettings.Empty.WithSettings(null!, AvailableTabs()));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettings.Empty.WithSettings(ColorSelectorTabSettings.Empty, null!));
    }

    [Fact]
    internal void Apply_非表示を取り除き利用者の並びで返す()
    {
        var available = AvailableTabs();
        var settings = ColorSelectorTabSettings.Empty.Normalize(available)
            .Move("picker", 1)
            .WithVisibility("named", false);

        var tabs = settings.Apply(available);

        Assert.Equal(
            ["custom:枠線", "picker", "representative", "theme"],
            tabs.Select(tab => tab.Key));
        Assert.Same(available[1], tabs.Single(tab => tab.Key == "representative"));
    }

    [Fact]
    internal void Apply_設定が正規化されていなくても利用可能なタブから表示を作る()
    {
        var settings = new ColorSelectorTabSettings([new("theme", true)]);

        var tabs = settings.Apply(AvailableTabs());

        Assert.Equal(
            ["theme", "custom:枠線", "representative", "named", "picker"],
            tabs.Select(tab => tab.Key));
    }

    [Fact]
    internal void コンストラクタ_重複した識別子は先頭だけを使う()
    {
        var settings = new ColorSelectorTabSettings(
        [
            new("named", false),
            new("named", true),
            null!,
            new("theme", true),
        ]);

        Assert.Equal(["named", "theme"], settings.Entries.Select(entry => entry.Key));
        Assert.False(settings.Entries[0].IsVisible);
    }

    [Fact]
    internal void ToString_表示と非表示を1行で表す()
    {
        var settings = new ColorSelectorTabSettings([new("named", true), new("theme", false)]);

        Assert.Equal("named=表示, theme=非表示", settings.ToString());
    }

    [Fact]
    internal void nullの引数は例外を送出する()
    {
        Assert.Throws<ArgumentNullException>(() => new ColorSelectorTabSettings(null!));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettings.Empty.Normalize(null!));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettings.Empty.WithVisibility(null!, false));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettings.Empty.Move(null!, 0));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettings.Empty.Apply(null!));
    }

    [Fact]
    internal void Normalize_APIの基準の並び順を未設定の並びへ当てはめる()
    {
        var settings = ColorSelectorTabSettings.Empty.WithVisibility("named", false, AvailableTabs());

        var normalized = settings.Normalize(AvailableTabs(), ["picker", "named", "unknown"]);

        Assert.Equal(
            ["picker", "named", "custom:枠線", "representative", "theme"],
            normalized.Entries.Select(entry => entry.Key));
        Assert.False(normalized.Entries.Single(entry => entry.Key == "named").IsVisible);
    }

    [Fact]
    internal void Normalize_利用者が並べ替えた後は基準の並びより利用者の並びを使う()
    {
        var settings = ColorSelectorTabSettings.Empty.WithVisibility("named", false, AvailableTabs())
            .WithOrder(["theme", "picker"], AvailableTabs());

        var normalized = settings.Normalize(AvailableTabs(), ["picker", "named"]);

        Assert.Equal(
            ["theme", "picker", "custom:枠線", "representative", "named"],
            normalized.Entries.Select(entry => entry.Key));
        Assert.False(normalized.Entries.Single(entry => entry.Key == "named").IsVisible);
    }

    [Fact]
    internal void Apply_APIの基準の並び順で表示するタブを返す()
    {
        var settings = ColorSelectorTabSettings.Empty.WithVisibility("named", false, AvailableTabs());

        var tabs = settings.Apply(AvailableTabs(), ["picker", "named"]);

        Assert.Equal(["picker", "custom:枠線", "representative", "theme"], tabs.Select(tab => tab.Key));
    }

    [Fact]
    internal void WithVisibility_共有する生の設定として未知のタブを残し設定に無いタブを加える()
    {
        var otherAvailable = (ColorSelectorTabSpec[])
        [
            new("別の画面", "custom:別の画面", 0, []),
            new("代表", "representative", 0, []),
            new("Picker", "picker", 0, [], IsPicker: true),
        ];
        var shared = ColorSelectorTabSettings.Empty.WithVisibility("custom:別の画面", false, otherAvailable);

        var next = shared.WithVisibility("named", false, AvailableTabs());

        Assert.Equal(
            ["custom:別の画面", "named"],
            next.Entries.Select(entry => entry.Key));
        Assert.False(next.Entries.Single(entry => entry.Key == "custom:別の画面").IsVisible);
        Assert.False(next.Entries.Single(entry => entry.Key == "named").IsVisible);

        // 並び順は未設定のまま（API の基準の並びを使い続ける）
        var normalized = next.Normalize(AvailableTabs(), ["picker"]);
        Assert.Equal(
            ["picker", "custom:枠線", "representative", "named", "theme"],
            normalized.Entries.Select(entry => entry.Key));
    }

    [Fact]
    internal void WithVisibility_利用可能なタブで最後の色を選べるタブは隠せない()
    {
        var onlyRepresentative = AvailableTabs().Where(static tab => tab.Key is "representative" or "picker").ToArray();
        var shared = ColorSelectorTabSettings.Empty;

        var next = shared.WithVisibility("representative", false, onlyRepresentative);

        Assert.Same(shared, next);
    }

    [Fact]
    internal void WithOrder_利用可能なタブを利用者の並びへ替え未知のタブは末尾へ残す()
    {
        var otherAvailable = (ColorSelectorTabSpec[])
        [
            new("別の画面", "custom:別の画面", 0, []),
            new("代表", "representative", 0, []),
            new("Picker", "picker", 0, [], IsPicker: true),
        ];
        var shared = ColorSelectorTabSettings.Empty
            .WithVisibility("custom:別の画面", false, otherAvailable)
            .WithVisibility("theme", false, AvailableTabs());

        var next = shared.WithOrder(["picker", "named"], AvailableTabs());

        Assert.Equal(
            ["picker", "named", "custom:枠線", "representative", "theme", "custom:別の画面"],
            next.Entries.Select(entry => entry.Key));
        Assert.False(next.Entries.Single(entry => entry.Key == "theme").IsVisible);
        Assert.False(next.Entries.Single(entry => entry.Key == "custom:別の画面").IsVisible);

        // 利用者の並びとして扱う（同じ並びで再指定しても変わらない）
        Assert.Same(next, next.WithOrder(["picker", "named"], AvailableTabs()));
    }

    [Fact]
    internal void WithVisibility_基準の並び順は変えない()
    {
        var shared = ColorSelectorTabSettings.Empty.WithVisibility("named", false, AvailableTabs());

        var normalized = shared.Normalize(AvailableTabs(), ["picker"]);

        Assert.Equal(
            ["picker", "custom:枠線", "representative", "named", "theme"],
            normalized.Entries.Select(e => e.Key));
    }

    [Fact]
    internal void WithVisibility_利用可能でないタブは表示にできない()
    {
        var available = AvailableTabs().Where(static tab => tab.Key is "representative" or "picker").ToArray();
        var shared = ColorSelectorTabSettings.Empty;

        // API が用意していないタブ（このコントロールに無いタブ）は、利用者が表示へ変えられない
        Assert.Same(shared, shared.WithVisibility("named", true, available));
    }

    [Fact]
    internal void Normalize_基準の並び順が空やnullなら既定の並びを使う()
    {
        var available = AvailableTabs();

        Assert.Equal(
            ["custom:枠線", "representative", "named", "theme", "picker"],
            ColorSelectorTabSettings.Empty.Normalize(available, null).Entries.Select(static entry => entry.Key));
        Assert.Equal(
            ["custom:枠線", "representative", "named", "theme", "picker"],
            ColorSelectorTabSettings.Empty.Normalize(available, []).Entries.Select(static entry => entry.Key));
    }

    [Fact]
    internal void Normalize_APIの基準の並び順にカスタムタブの識別子を含められる()
    {
        var normalized = ColorSelectorTabSettings.Empty.Normalize(AvailableTabs(), ["custom:枠線", "picker"]);

        Assert.Equal(
            ["custom:枠線", "picker", "representative", "named", "theme"],
            normalized.Entries.Select(static entry => entry.Key));
    }

    [Fact]
    internal void 共有する版のnull引数は例外を送出する()
    {
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettings.Empty.Normalize(null!, ["picker"]));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettings.Empty.WithVisibility(null!, false, AvailableTabs()));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettings.Empty.WithVisibility("named", false, null!));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettings.Empty.WithOrder(null!, AvailableTabs()));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettings.Empty.WithOrder(["named"], null!));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorTabSettings.Empty.Apply(null!, ["picker"]));
    }
}
