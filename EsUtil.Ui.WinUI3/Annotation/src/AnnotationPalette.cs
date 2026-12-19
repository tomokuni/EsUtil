using EsUtil.Feature.ColorSelector;
using EsUtil.Ui.WinUI3.ColorSelector;
using EsUtil.Feature.Annotation.Presenter.Editor;

namespace EsUtil.Ui.WinUI3.Annotation;

/// <summary>注釈の色選択で使う代表色（112 色）と、色の選択をその構成にする処理（WinUI3 版）。</summary>
/// <remarks>
/// <b>並びは 4 つの UI 版で同じ</b>である（AvaloniaUI 版・MewUI 版・WinUI 3 版・WinForms 版で同じ色名・同じ値）。<br/>
/// 色は保存値（<c>#AARRGGBB</c>）で持つ（入力欄・保存・描画が同じ文字列を扱う）。<br/>
/// <b>行ごとに表示する</b>: 無彩色 → 赤 → 橙 → 茶 → ベージュ → 黄 → 黄緑 → 緑 → 青緑 → 水色 → 青 → 藍 → 紫 → 桃の
/// 系統ごとに行を分ける（列数は固定しない）。
/// </remarks>
public static class AnnotationPalette
{
    /// <summary>代表色のタブの題名。</summary>
    public const string PaletteTabTitle = AnnotationPaletteCatalog.PaletteTabTitle;

    /// <summary>代表色の並び（色名と保存値 <c>#AARRGGBB</c>）。</summary>
    /// <remarks>定義はコアが単一所有する（<see cref="AnnotationPaletteCatalog.RepresentativeColors"/>）。</remarks>
    public static IReadOnlyList<AnnotationPaletteColor> RepresentativeColors { get; } =
        AnnotationPaletteCatalog.RepresentativeColors;

    /// <summary>代表色の行ごとの並び（無彩色 → 赤 → 橙 → … → 桃の系統ごと）。</summary>
    /// <remarks>定義はコアが単一所有する（<see cref="AnnotationPaletteCatalog.RepresentativeRows"/>）。</remarks>
    public static IReadOnlyList<IReadOnlyList<AnnotationPaletteColor>> RepresentativeRows { get; } =
        AnnotationPaletteCatalog.RepresentativeRows;

    /// <summary>代表色のタブ（行ごとに改行して ■ だけを並べる）を作る。</summary>
    /// <returns>■ だけの格子のタブ（行ごとに色数が異なってよい）。</returns>
    public static ColorSelectorCustomTab CreatePaletteTab()
    {
        var rows = new List<IReadOnlyList<ColorSelectorCustomColor>>(RepresentativeRows.Count);
        foreach (var row in RepresentativeRows)
        {
            var colors = new List<ColorSelectorCustomColor>(row.Count);
            foreach (var color in row)
            {
                colors.Add(new ColorSelectorCustomColor(color.Name, color.Value));
            }

            rows.Add(colors);
        }

        return new ColorSelectorCustomTab(PaletteTabTitle, rows);
    }

    /// <summary>色の選択を注釈向けの構成にする（「代表色」と「Picker」のタブだけを出す）。</summary>
    /// <param name="selector">構成する色の選択。</param>
    /// <param name="showPicker">カラーピッカーのタブも出すかどうか。</param>
    /// <remarks>テーマの色・色名のタブは隠す（注釈の色は代表色から選ぶ）。</remarks>
    public static void Configure(ColorSelectorControl selector, bool showPicker = false)
    {
        ArgumentNullException.ThrowIfNull(selector);

        selector.ShowCustomTabs = true;
        selector.CustomTabs = new ColorSelectorCustomTab[] { CreatePaletteTab() };
        selector.ShowThemeColorTab = false;
        selector.ShowNamedColorTab = false;
        selector.ShowPickerTab = showPicker;
    }

    /// <summary>色の選択を「代表色 + 標準のタブ」の構成にする（設定画面向け）。</summary>
    /// <param name="selector">構成する色の選択。</param>
    /// <remarks>標準のタブも出す（テーマの色・色名・カラーピッカー）。</remarks>
    public static void ConfigureAll(ColorSelectorControl selector)
    {
        ArgumentNullException.ThrowIfNull(selector);

        selector.ShowCustomTabs = true;
        selector.CustomTabs = new ColorSelectorCustomTab[] { CreatePaletteTab() };
        selector.ShowThemeColorTab = true;
        selector.ShowNamedColorTab = true;
        selector.ShowPickerTab = true;
    }
}