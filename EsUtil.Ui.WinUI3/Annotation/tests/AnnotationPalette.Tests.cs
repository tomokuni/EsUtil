using Xunit;

namespace EsUtil.Ui.WinUI3.Annotation.Tests;

/// <summary>WinUI 3 版の注釈が公開する値のテスト（XAML のランタイムを必要としない範囲）。</summary>
/// <remarks>
/// コントロールの生成は XAML のランタイムを必要とするため、ここでは<b>色の並び</b>だけを確かめる
/// （要素の描画とフォントの一覧は StyledText 側のテストが担う）。
/// </remarks>
public class AnnotationPaletteTests
{
    /// <summary>代表色は 100 色あり、「代表色」のタブを 1 つ作る（Picker は別のフラグで出す）。</summary>
    [Fact]
    internal void 代表色は100色でタブは代表色の1つ()
    {
        var tab = AnnotationPalette.CreatePaletteTab();

        Assert.Equal(100, AnnotationPalette.RepresentativeColors.Count);
        Assert.Equal(AnnotationPalette.PaletteTabTitle, tab.Title);
        Assert.Equal(100, tab.Colors.Count);
        Assert.False(tab.IsList);
        Assert.Equal(0, tab.Columns);
    }

    /// <summary>代表色のタブは系統ごとの行（無彩色 10 色 + 11 系統 + 茶・ベージュ）で並べる。</summary>
    [Fact]
    internal void 代表色のタブは系統ごとの行を持つ()
    {
        var tab = AnnotationPalette.CreatePaletteTab();

        Assert.Equal(12, tab.Rows.Count);
        Assert.Equal(100, tab.Rows.Sum(static row => row.Count));
        Assert.Equal(10, tab.Rows[0].Count); // 無彩色 10 色
        Assert.Equal(10, tab.Rows[2].Count); // 橙（茶・ベージュを含む）
        Assert.Equal(8, tab.Rows[1].Count);  // 赤
        Assert.Equal(8, tab.Rows[11].Count); // 桃
    }


}
