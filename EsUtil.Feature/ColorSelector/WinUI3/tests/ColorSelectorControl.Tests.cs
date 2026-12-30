using EsUtil.Feature.ColorSelector.WinUI3.Logging;
using Microsoft.Extensions.Logging;
using Xunit;

namespace EsUtil.Feature.ColorSelector.WinUI3.Tests;

/// <summary>色選択コントロール（WinUI 3 版）の単体テスト（XAML ランタイム不要の範囲）。</summary>
/// <remarks>
/// WinUI のコントロールは XAML ランタイム（<c>Application</c>）を必要とするため、コントロールを生成せずに
/// 検証できる範囲（ポップアップの位置計算・入力欄の外観・ログ定義）を対象にする。<br/>
/// 一覧のタブ・表示テキスト・幅の計算は Core（<c>EsUtil.Feature.ColorSelector.Core</c>）のテストが検証する。<br/>
/// 実際の入力と表示はサンプル アプリと手動確認書（<c>uitests_manual/SPEC_ManualTest.md</c>）で確認する。
/// </remarks>
public class ColorSelectorControlTests
{
    // ====================================================================
    // ポップアップの位置
    // ====================================================================

    /// <summary>ポップアップの縦位置と横位置を求める。</summary>
    /// <param name="anchorX">アンカーの左端の位置（ウィンドウ内 DIP）。</param>
    /// <param name="anchorY">アンカーの上端の位置（ウィンドウ内 DIP）。</param>
    /// <param name="anchorHeight">アンカーの高さ（DIP）。</param>
    /// <param name="popupHeight">ポップアップの高さ（DIP）。</param>
    /// <param name="visibleTop">画面の作業領域の上端（ウィンドウ内 DIP）。</param>
    /// <param name="visibleBottom">画面の作業領域の下端（ウィンドウ内 DIP）。</param>
    /// <param name="expectedX">期待する横オフセット（DIP）。</param>
    /// <param name="expectedY">期待する縦オフセット（DIP）。</param>
    [Theory]
    [InlineData(120, 100, 40, 200, 0, 600, 120, 140)] // 下に収まるのでアンカーの下へ出す
    [InlineData(120, 500, 40, 200, 0, 600, 120, 300)] // 下に収まらず上に収まるので上へ反転する
    [InlineData(120, 300, 40, 500, 0, 600, 120, 340)] // 上下どちらにも収まらないので切り詰めず下へ出す
    [InlineData(120, 360, 40, 200, 0, 600, 120, 400)] // 下の端が作業領域の下端とちょうど一致するので反転しない
    [InlineData(120, 200, 250, 200, 0, 600, 120, 0)] // 上へ反転して上端がちょうど 0 になる
    [InlineData(500, 100, 40, 200, 0, 600, 500, 140)] // 横はアンカーの左端にそろえ、右へはみ出しても詰めない
    [InlineData(0, 0, 20, 100, 0, 50, 0, 20)] // 作業領域より大きいポップアップも切り詰めず下へ出す
    [InlineData(120, 300, 40, 200, 0, 500, 120, 100)] // ウィンドウの下端が画面の外でも、作業領域の下端に収まらず上に収まるなら上へ反転する
    [InlineData(120, 300, 40, 200, 100, 500, 120, 100)] // 上へ反転して上端が作業領域の上端とちょうど一致する
    [InlineData(120, 200, 40, 500, 100, 600, 120, 240)] // 上へ反転すると作業領域の上端より上へ出るので切り詰めず下へ出す
    internal void ResolvePopupOffset_配置を決める(
        double anchorX, double anchorY, double anchorHeight, double popupHeight, double visibleTop, double visibleBottom, double expectedX, double expectedY)
    {
        var (horizontalOffset, verticalOffset) = ColorSelectorControl.ResolvePopupOffset(
            anchorX, anchorY, anchorHeight, popupHeight, visibleTop, visibleBottom);

        Assert.Equal(expectedX, horizontalOffset);
        Assert.Equal(expectedY, verticalOffset);
    }

    // ====================================================================
    // 入力欄の外観（現在色の四角と文字の位置）
    // ====================================================================

    /// <summary>リスト表示の行が左側で詰まらない余白を持つことを検証する。</summary>
    [Fact]
    internal void リスト表示の行には左の余白を持つ()
        => Assert.Equal(8.0, ColorSelectorControl.ListRowLeftPadding);

    /// <summary>入力欄の左に現在色の四角を出し、文字をその右から始めることを検証する。</summary>
    /// <remarks>
    /// 標準のコンボボックスは文字しか出せないため、四角を重ねて「■ + 色名」に見せる。<br/>
    /// 文字が四角に重ならないよう、内側の入力欄の左の余白を空ける（AvaloniaUI 版と同じ 24 DIP）。
    /// </remarks>
    [Fact]
    internal void 入力欄の左に現在色の四角を出し文字を右へ寄せる()
    {
        Assert.True(
            ColorSelectorControl.TryResolveCurrentColorSwatch("#FFDC2626", out _),
            "有効な色なのに四角を出さない");

        // 左の余白 7 + 四角 12 + 間隔 5 = 24 で、文字は四角の右端（19）より後ろから始まる
        Assert.Equal(24.0, ColorSelectorControl.TextLeftIndent);
    }

    /// <summary>現在色の四角が選んだ色で塗られ、無効な入力の間は隠れることを検証する。</summary>
    /// <remarks>無効な入力の間も前の色を出すと、その色が選ばれていると誤解される。</remarks>
    [Fact]
    internal void 現在色の四角は選んだ色で塗る()
    {
        Assert.True(ColorSelectorControl.TryResolveCurrentColorSwatch("#FFDC2626", out var swatchColor));
        Assert.Equal(0xFF, swatchColor.A);
        Assert.Equal(0xDC, swatchColor.R);
        Assert.Equal(0x26, swatchColor.G);
        Assert.Equal(0x26, swatchColor.B);

        Assert.False(ColorSelectorControl.TryResolveCurrentColorSwatch("not-a-color", out _));
    }

    // ====================================================================
    // ログ
    // ====================================================================

    /// <summary>ログの書式が共通であることを検証する。</summary>
    [Fact]
    internal void ログの書式は共通である()
    {
        var logger = new RecordingLogger();
        try
        {
            logger.LogSettingChanged("SelectedColor", "#FFFFFFFF", "#80FF0000");

            Assert.Equal("[ColorSelector] 設定: SelectedColor #FFFFFFFF → #80FF0000", Assert.Single(logger.Messages));
            Assert.Equal(LogLevel.Information, Assert.Single(logger.Levels));
        }
        finally
        {
        }
    }

    /// <summary>選択値、タブ設定、カスタムタブ、入力検証の公開入口を検証する。</summary>
    [Fact]
    internal void 公開API_色入力タブ設定の入口を持つ()
    {
        var type = typeof(ColorSelectorControl);

        Assert.NotNull(type.GetProperty(nameof(ColorSelectorControl.SelectedColor)));
        Assert.NotNull(type.GetEvent(nameof(ColorSelectorControl.SelectedColorChanged)));
        Assert.NotNull(type.GetProperty(nameof(ColorSelectorControl.TextFormat)));
        Assert.NotNull(type.GetProperty(nameof(ColorSelectorControl.ShouldHighlightBorderOnError)));
        Assert.NotNull(type.GetProperty(nameof(ColorSelectorControl.HasValidationError)));
        Assert.NotNull(type.GetProperty(nameof(ColorSelectorControl.ValidationErrorMessage)));
        Assert.NotNull(type.GetProperty(nameof(ColorSelectorControl.CustomTabs)));
        Assert.NotNull(type.GetProperty(nameof(ColorSelectorControl.TabOrder)));
        Assert.NotNull(type.GetProperty(nameof(ColorSelectorControl.TabSettings)));
        Assert.NotNull(type.GetProperty(nameof(ColorSelectorControl.TabSettingsGroup)));
        Assert.NotNull(type.GetProperty(nameof(ColorSelectorControl.ShowSettingsTab)));
        Assert.NotNull(type.GetProperty(nameof(ColorSelectorControl.CanReorderTabs)));
        Assert.NotNull(type.GetMethod(nameof(ColorSelectorControl.RequestApply)));
    }

    /// <summary>標準タブは代表、色名、テーマ、Pickerの順で公開されることを検証する。</summary>
    [Fact]
    internal void Presenter_標準タブの順を持つ()
    {
        Assert.Equal(
            (string[])["代表", "色名", "テーマ", "Picker"],
            EsUtil.Feature.ColorSelector.ColorSelectorPresenter.StandardTabTitles);
    }

    /// <summary>タブ設定の並べ替えと表示切替の計画を適用できることを検証する。</summary>
    [Fact]
    internal void TabSettings_表示と並べ替えの計画を解決する()
    {
        var settings = new EsUtil.Feature.ColorSelector.ColorSelectorTabSettings(
        (EsUtil.Feature.ColorSelector.ColorSelectorTabSetting[])
        [
            new EsUtil.Feature.ColorSelector.ColorSelectorTabSetting("代表", true),
            new EsUtil.Feature.ColorSelector.ColorSelectorTabSetting("色名", true),
            new EsUtil.Feature.ColorSelector.ColorSelectorTabSetting("テーマ", true),
            new EsUtil.Feature.ColorSelector.ColorSelectorTabSetting("Picker", true),
        ]);
        var updated = settings.WithVisibility("色名", false);

        Assert.False(updated.Entries.Single(static entry => entry.Key == "色名").IsVisible);
        Assert.True(updated.Entries.Single(static entry => entry.Key == "代表").IsVisible);
    }
}