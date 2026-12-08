using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using EsUtil.Ui.AvaloniaUI.Interop;
using Xunit;

namespace EsUtil.Ui.AvaloniaUI.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorPickerFactory"/> の単体テスト（リアルタイム反映・初期色）。</summary>
/// <remarks>
/// ColorView の生成を含むため、<br/>
/// Avalonia ヘッドレス実行（<c>[AvaloniaFact]</c>）で直列検証する。<br/>
/// 色変更時のリアルタイム反映はファクトリへ渡したコールバック（applyColor）の呼び出しで検証する。
/// </remarks>
[Collection("AvaloniaHeadless")]
public class ColorSelectorPickerFactoryTests
{
    [AvaloniaFact]
    internal void CreateContent_色変更で16進に変換されてリアルタイム反映される()
    {
        string? applied = null;
        var content = ColorSelectorPickerFactory.CreateContent("#FF8800", c => applied = c);

        // ColorView の色を変更するだけで保存値（#AARRGGBB）がコールバックへ渡される
        var colorView = FindColorView(content);
        Assert.NotNull(colorView);
        colorView!.Color = Color.FromRgb(0x12, 0x34, 0x56);
        Dispatcher.UIThread.RunJobs();
        var expected = colorView.Color;

        // 保存値はアルファを含む #AARRGGBB（アルファ先頭8桁）形式で、ColorView.Color と一致する
        Assert.NotNull(applied);
        Assert.Matches("^#[0-9A-F]{8}$", applied);
        Assert.True(Color.TryParse(applied, out var parsed));
        Assert.Equal(expected, parsed);
    }

    [AvaloniaFact]
    internal void CreateContent_アルファ付き色は8桁の16進に変換される()
    {
        string? applied = null;
        var content = ColorSelectorPickerFactory.CreateContent("White", c => applied = c);
        var colorView = FindColorView(content);
        Assert.NotNull(colorView);

        // 半透明（A=128）。 ColorView は HSV(float) 経由で色を保持するため
        // アルファが僅かに量子化される場合がある（128 → 127 など）。
        colorView!.Color = Color.FromAColor(128, Colors.Red);
        Dispatcher.UIThread.RunJobs();
        var expected = colorView.Color;

        // アルファ付きの値も #AARRGGBB（アルファ先頭8桁）へ変換して反映する
        Assert.NotNull(applied);
        Assert.Matches("^#[0-9A-F]{8}$", applied);
        Assert.True(Color.TryParse(applied, out var parsed));
        Assert.Equal(expected, parsed);
    }

    [AvaloniaFact]
    internal void CreateContent_OKキャンセルボタンは表示しない()
    {
        string? applied = null;
        var content = ColorSelectorPickerFactory.CreateContent("#FFFF0000", c => applied = c);

        Assert.Null(FindButtonByContent(content, "OK"));
        Assert.Null(FindButtonByContent(content, "キャンセル"));
    }

    [AvaloniaFact]
    internal void CreateContent_SelectedColorが空でも初期色が白になる()
    {
        var content = ColorSelectorPickerFactory.CreateContent("", _ => { });
        var colorView = FindColorView(content);

        Assert.NotNull(colorView);
        Assert.Equal(Colors.White, colorView!.Color);
    }

    [AvaloniaFact]
    internal void CreateContent_SelectedColorが無効な場合は初期色が白になる()
    {
        var content = ColorSelectorPickerFactory.CreateContent("NotAColor", _ => { });
        var colorView = FindColorView(content);

        Assert.NotNull(colorView);
        Assert.Equal(Colors.White, colorView!.Color);
    }

    [AvaloniaFact]
    internal void CreateContent_SelectedColorが非空で解析不能な場合も白になる()
    {
        // 非空だが Color.TryParse に失敗する値（!IsNullOrWhiteSpace=true && TryParse=false の分岐）
        var content = ColorSelectorPickerFactory.CreateContent("#GGGGGG", _ => { });
        var colorView = FindColorView(content);

        Assert.NotNull(colorView);
        Assert.Equal(Colors.White, colorView!.Color);
    }

    /// <summary>Flyout の Content ツリーから指定テキストの Button を再帰検索する。</summary>
    private static Button? FindButtonByContent(object? content, string text)
    {
        if (content is Button button && button.Content is string s && s == text) return button;
        if (content is Panel panel)
        {
            foreach (var child in panel.Children)
            {
                var result = FindButtonByContent(child, text);
                if (result is not null) return result;
            }
        }
        return null;
    }

    /// <summary>Flyout の Content ツリーから ColorView を再帰検索する。</summary>
    private static ColorView? FindColorView(object? content)
    {
        if (content is ColorView colorView) return colorView;
        if (content is Panel panel)
        {
            foreach (var child in panel.Children)
            {
                var result = FindColorView(child);
                if (result is not null) return result;
            }
        }
        return null;
    }
}
