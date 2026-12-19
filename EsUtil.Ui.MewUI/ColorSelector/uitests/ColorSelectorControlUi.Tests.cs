using System.Reflection;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using EsUtil.Feature.ColorSelector;
using Xunit;
using EsUtil.Feature.ColorSelector.Core.Tabs;

namespace EsUtil.Ui.MewUI.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorControl"/> の UI 操作テスト（ウィンドウ表示と入力の模擬を必要とする範囲）。</summary>
/// <remarks>
/// 設定タブのつまみのドラッグによる並び替えを、実際のウィンドウとマウス入力の模擬で検証する。<br/>
/// ウィンドウを開かずに検証できるタブの表示切替・歯車ボタンの操作は <c>tests/</c>（UnitTest）が持つ。<br/>
/// MewUI のビジュアル ツリーはスレッド セーフでないため直列化する。
/// </remarks>
[Collection("MewUI")]
public class ColorSelectorControlUiTests
{
    /// <summary>設定タブの行（タブごとの行）を取得する。</summary>
    /// <param name="control">対象のコントロール。</param>
    /// <returns>行の一覧。</returns>
    private static StackPanel SettingsRows(ColorSelectorControl control)
        => Assert.IsType<StackPanel>(Assert.Single(control.SettingsPanel.Children));

    /// <summary>設定タブの行から、指定した識別子の行のチェック ボックスを取得する。</summary>
    /// <param name="control">対象のコントロール。</param>
    /// <param name="index">行の位置。</param>
    /// <returns>チェック ボックス。</returns>
    private static CheckBox RowCheckBox(ColorSelectorControl control, int index)
        => Assert.IsType<CheckBox>(Assert.IsType<StackPanel>(Assert.IsType<Border>(SettingsRows(control)[index]).Child!).Children[^1]);

    /// <summary>設定タブの行から、指定した位置のつまみ（≡）を取得する。</summary>
    /// <param name="control">対象のコントロール。</param>
    /// <param name="index">行の位置。</param>
    /// <returns>つまみ。</returns>
    private static Border RowGrip(ColorSelectorControl control, int index)
        => Assert.IsType<Border>(Assert.IsType<StackPanel>(Assert.IsType<Border>(SettingsRows(control)[index]).Child!).Children[0]);

    /// <summary>MewUI の内部入力メソッド（<c>RaiseMouse*</c>）を呼ぶ。</summary>
    /// <param name="target">対象の要素。</param>
    /// <param name="name">メソッド名（<c>RaiseMouseDown</c> / <c>RaiseMouseMove</c> / <c>RaiseMouseUp</c>）。</param>
    /// <param name="args">マウスの引数。</param>
    private static void RaiseMouse(UIElement target, string name, MouseEventArgs args)
    {
        var method = typeof(UIElement).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingMethodException(typeof(UIElement).FullName, name);
        _ = method.Invoke(target, [args]);
    }

    /// <summary>指定したウィンドウ座標のマウス引数を作る。</summary>
    /// <param name="x">ウィンドウ座標の X。</param>
    /// <param name="y">ウィンドウ座標の Y。</param>
    /// <param name="leftButton">左ボタンを押しているかどうか。</param>
    /// <returns>マウスの引数。</returns>
    private static MouseEventArgs Mouse(double x, double y, bool leftButton)
        => new(
            new Point(x, y),
            new Point(x, y),
            MouseButton.Left,
            leftButton,
            false,
            false,
            1,
            ModifierKeys.None);

    [Fact]
    internal void 設定タブ_つまみをドラッグすると並び順が変わる()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };
        // e.GetPosition はウィンドウへの接続を要求するため、実際のウィンドウを表示して一覧（ポップアップ）を開く
        DragResult result = default;
        using (var window = new Window { WindowSize = WindowSize.Fixed(400, 600), Content = control })
        {
            Application.Run(window, _ =>
            {
                window.Loaded += () =>
                {
                    try
                    {
                        control.ToggleList();
                        control.ApplySettings();
                        var dragged = DragFirstRowTo(control, 2);

                        // 並び替えた後、通常のタブ（2 番目の「色名」）を選ぶと設定タブが閉じてそのタブが開く
                        var normalTab = Assert.IsType<ToggleButton>(control.TabStrip[1]);
                        var settingsOpenBeforeSelect = control.IsSettingsOpen;
                        normalTab.IsChecked = true;
                        result = dragged with
                        {
                            SettingsOpenBeforeSelect = settingsOpenBeforeSelect,
                            SettingsOpenAfterSelect = control.IsSettingsOpen,
                            SelectedNormalTabChecked = normalTab.IsChecked == true,
                        };
                    }
                    finally
                    {
                        window.Close();
                    }
                };
            });
        }

        // ドラッグ中は行が入れ替わる（先頭行は元の 2 番目の行 = 代表になる）。 離す前はタブの並びに反映されない
        Assert.NotNull(result.TabsBeforeRelease);
        Assert.NotNull(result.TabsAfterRelease);
        Assert.Same(result.Checks![1], result.FirstRowCheckWhileDragging);
        Assert.Equal(
            ["custom:枠線", ColorSelectorTabKeys.Representative, ColorSelectorTabKeys.Named, ColorSelectorTabKeys.Picker],
            result.TabsBeforeRelease);
        Assert.Equal(
            [ColorSelectorTabKeys.Representative, ColorSelectorTabKeys.Named, "custom:枠線", ColorSelectorTabKeys.Picker],
            result.TabsAfterRelease);

        // 通常のタブを押すと設定タブが閉じ、そのタブが選ばれる
        Assert.True(result.SettingsOpenBeforeSelect);
        Assert.False(result.SettingsOpenAfterSelect);
        Assert.True(result.SelectedNormalTabChecked);
    }

    /// <summary>テーマの色を選ぶと変更が通知され、直接の色設定で識別子が外れることを検証する。</summary>
    [Fact]
    internal void テーマの色を選ぶと変更が通知され直接の色設定で識別子が外れる()
    {
        string? expectedTheme = null;
        string? colorAfterTheme = null;
        int raisedAfterTheme = -1;
        string? themeKeyAfterDirect = null;
        string? colorAfterDirect = null;
        int raisedAfterDirect = -1;

        var control = new ColorSelectorControl { SelectedColor = "#FF123456" };
        using (var window = new Window { WindowSize = WindowSize.Fixed(400, 600), Content = control })
        {
            Application.Run(window, _ =>
            {
                window.Loaded += () =>
                {
                    try
                    {
                        var raised = 0;
                        control.SelectedColorChanged += (_, _) => raised++;
                        Assert.True(control.TryResolveThemeColor("背景", out expectedTheme));

                        control.SelectedThemeColor = "背景";
                        colorAfterTheme = control.SelectedColor;
                        raisedAfterTheme = raised;

                        control.SelectedColor = "Red";
                        themeKeyAfterDirect = control.SelectedThemeColor;
                        colorAfterDirect = control.SelectedColor;
                        raisedAfterDirect = raised;
                    }
                    finally
                    {
                        window.Close();
                    }
                };
            });
        }

        Assert.NotNull(expectedTheme);
        Assert.Equal(expectedTheme, colorAfterTheme);
        Assert.Equal(1, raisedAfterTheme);
        Assert.Null(themeKeyAfterDirect);
        Assert.Equal("#FFFF0000", colorAfterDirect);
        Assert.Equal(2, raisedAfterDirect);
    }

    /// <summary>設定タブの先頭行のつまみを掴んで、指定した行の位置へドラッグして離した結果。</summary>
    /// <param name="Checks">ドラッグ前の行ごとのチェック ボックス。</param>
    /// <param name="FirstRowCheckWhileDragging">ドラッグ中の先頭行のチェック ボックス。</param>
    /// <param name="TabsBeforeRelease">離す前のタブの並び。</param>
    /// <param name="TabsAfterRelease">離した後のタブの並び。</param>
    /// <param name="SettingsOpenBeforeSelect">通常のタブを選ぶ前に設定タブが開いていたかどうか。</param>
    /// <param name="SettingsOpenAfterSelect">通常のタブを選んだ後に設定タブが開いているかどうか。</param>
    /// <param name="SelectedNormalTabChecked">選んだ通常のタブのボタンが選択状態かどうか。</param>
    private readonly record struct DragResult(
        CheckBox[]? Checks,
        CheckBox? FirstRowCheckWhileDragging,
        string[]? TabsBeforeRelease,
        string[]? TabsAfterRelease,
        bool SettingsOpenBeforeSelect = false,
        bool SettingsOpenAfterSelect = true,
        bool SelectedNormalTabChecked = false);

    /// <summary>設定タブの先頭行のつまみを掴んで、指定した行の位置へドラッグして離す。</summary>
    /// <param name="control">対象のコントロール。</param>
    /// <param name="targetRow">移動先の行の位置（0 始まり）。</param>
    /// <returns>ドラッグ中の状態と前後のタブの並び。</returns>
    private static DragResult DragFirstRowTo(ColorSelectorControl control, int targetRow)
    {
        var rows = SettingsRows(control);
        var grip = RowGrip(control, 0);
        var checks = Enumerable.Range(0, rows.Count).Select(index => RowCheckBox(control, index)).ToArray();

        // ウィンドウ座標 = rows のウィンドウ内の原点 + rows 内のローカル座標（GetPosition(rows) の戻り値から原点を求める）
        var origin = Mouse(0, 0, leftButton: false).GetPosition(rows);
        var rowsOrigin = new Point(-origin.X, -origin.Y);
        const double rowHeight = 26;
        const double rowSpacing = 2;
        var startLocalY = (rowHeight / 2) + 0.5;
        var targetLocalY = (targetRow * (rowHeight + rowSpacing)) + (rowHeight / 2) + 0.5;

        RaiseMouse(grip, "RaiseMouseDown", Mouse(rowsOrigin.X + 4, rowsOrigin.Y + startLocalY, leftButton: true));
        RaiseMouse(grip, "RaiseMouseMove", Mouse(rowsOrigin.X + 6, rowsOrigin.Y + targetLocalY, leftButton: true));
        var firstRowCheckWhileDragging = RowCheckBox(control, 0);
        var tabsBeforeRelease = control.CreateTabs().Select(tab => tab.Key).ToArray();

        RaiseMouse(grip, "RaiseMouseUp", Mouse(rowsOrigin.X + 6, rowsOrigin.Y + targetLocalY, leftButton: false));
        var tabsAfterRelease = control.CreateTabs().Select(tab => tab.Key).ToArray();
        return new DragResult(checks, firstRowCheckWhileDragging, tabsBeforeRelease, tabsAfterRelease);
    }
}
