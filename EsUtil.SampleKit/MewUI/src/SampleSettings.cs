using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using EsUtil.Platform.Core.Palette;
using EsUtil.Feature.ColorSelector.MewUI;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.SampleKit.MewUI;

/// <summary>設定パネルの行を組み立てる（サンプル間で見た目と並びを揃える）。</summary>
/// <remarks>
/// <b>並びの規則</b>: 設定パネルは「プロパティ設定」（対象コントロールの公開プロパティ）と
/// 「サンプル設定」（サンプル固有の操作）の 2 つの領域に分ける。 同じ機能のサンプル（Loupe / Marquee 等）は
/// <b>同じ項目を同じ順で並べる</b>（UI 層が違っても同じ）。<br/>
/// <b>項目名の幅</b>: ラベルは左の固定幅へ置き、編集 UI を右へ並べる。
/// </remarks>
public static class SampleSettings
{
    /// <summary>項目名の幅（DIP）。</summary>
    public const double LabelWidth = 120;

    /// <summary>編集 UI の幅（DIP）。</summary>
    public const double EditorWidth = 180;

    /// <summary>設定パネルの文字サイズ（DIP。 テーマの既定値と同じ値を明示して UI 層をまたいで揃える）。</summary>
    public const double FontSize = 12;

    /// <summary>領域の見出しと中身を縦に並べる。</summary>
    /// <param name="title">領域の見出し。</param>
    /// <param name="rows">中身の行。</param>
    /// <returns>見出しと中身を並べた要素。</returns>
    public static StackPanel Area(string title, params Element[] rows)
        => Section(title, rows);

    /// <summary>見出しと行を縦に並べる。</summary>
    /// <param name="title">見出し。</param>
    /// <param name="rows">行。</param>
    /// <returns>見出しと行を並べた要素。</returns>
    public static StackPanel Section(string title, params Element[] rows)
    {
        var body = new StackPanel().Vertical().Spacing(6);
        body.Children(rows);

        var section = new StackPanel().Vertical().Spacing(6);
        section.Children(new Label().Text(title).Bold().FontSize(FontSize), body);
        return section;
    }

    /// <summary>区切り線を作る。</summary>
    /// <returns>横線。</returns>
    public static Border Separator()
        => new() { Height = 1, Background = Color.FromRgb(0x50, 0x50, 0x50) };

    /// <summary>チェック ボックスの行を作る。</summary>
    /// <param name="label">表示する文言。</param>
    /// <param name="initial">初期値。</param>
    /// <param name="apply">変更の反映先。</param>
    /// <returns>チェック ボックス。</returns>
    public static FrameworkElement Check(string label, bool initial, Action<bool> apply)
    {
        var check = new CheckBox().IsChecked(initial).Content(label).FontSize(FontSize);
        check.OnCheckedChanged(apply);

        // 初期値を対象へ反映する（対象の既定値とチェックの初期値が違う場合に表示と状態がずれないようにする）
        apply(initial);
        return check;
    }

    /// <summary>スライダーの行を作る（現在値を数値で表示する）。</summary>
    /// <param name="label">項目名。</param>
    /// <param name="initial">初期値。</param>
    /// <param name="minimum">最小値。</param>
    /// <param name="maximum">最大値。</param>
    /// <param name="step">増減の単位。</param>
    /// <param name="isInteger">整数のみを受け付けるかどうか。</param>
    /// <param name="apply">変更の反映先。</param>
    /// <returns>項目名・スライダー・現在値を並べた行。</returns>
    public static FrameworkElement Slider(
        string label, double initial, double minimum, double maximum, double step, bool isInteger, Action<double> apply)
    {
        var value = new TextBlock().Width(52).VerticalAlignment(VerticalAlignment.Center).FontSize(FontSize);
        value.Text = Format(initial, isInteger);

        var slider = new Slider
        {
            Minimum = minimum,
            Maximum = maximum,
            Value = initial,
            Width = EditorWidth,
            VerticalAlignment = VerticalAlignment.Center,
        };
        slider.SmallChange(step);
        slider.FontSize(FontSize);
        slider.ValueChanged += changed =>
        {
            value.Text = Format(changed, isInteger);
            apply(changed);
        };

        // 初期値を対象へ反映する（対象の既定値とスライダーの初期値が違う場合に表示と状態がずれないようにする）
        apply(initial);
        return Row(label, new StackPanel().Horizontal().Spacing(8).Children(slider, value));
    }

    /// <summary>数値入力の行を作る。</summary>
    /// <param name="label">項目名。</param>
    /// <param name="initial">初期値。</param>
    /// <param name="minimum">最小値。</param>
    /// <param name="maximum">最大値。</param>
    /// <param name="step">増減の単位。</param>
    /// <param name="isInteger">整数のみを受け付けるかどうか。</param>
    /// <param name="apply">変更の反映先。</param>
    /// <returns>項目名と数値入力を並べた行。</returns>
    public static FrameworkElement Number(
        string label, double initial, double minimum, double maximum, double step, bool isInteger, Action<double> apply)
        => NumberRow(label, initial, minimum, maximum, step, isInteger, apply).Element;

    /// <summary>数値入力の行を作る（外から値を更新できる）。</summary>
    /// <param name="label">項目名。</param>
    /// <param name="initial">初期値。</param>
    /// <param name="minimum">最小値。</param>
    /// <param name="maximum">最大値。</param>
    /// <param name="step">増減の単位。</param>
    /// <param name="isInteger">整数のみを受け付けるかどうか。</param>
    /// <param name="apply">変更の反映先。</param>
    /// <returns>行の要素と、値を外から更新する関数。</returns>
    /// <remarks>
    /// 対象コントロールの状態が利用者の操作で変わるとき（一覧の選択など）は、本メソッドの戻り値で表示を追随させる。<br/>
    /// 更新は入力の変更イベントを発火しない（対象を再設定しない）。
    /// </remarks>
    public static SampleField NumberRow(
        string label, double initial, double minimum, double maximum, double step, bool isInteger, Action<double> apply)
    {
        var input = new NumericUpDown()
            .Minimum(minimum)
            .Maximum(maximum)
            .SmallChange(step)
            .IsInteger(isInteger)
            .Width(EditorWidth);
        input.Value = initial;
        input.FontSize(FontSize);

        var updating = false;
        input.OnValueChanged(value =>
        {
            if (!updating)
            {
                apply(value);
            }
        });

        return new SampleField
        {
            Element = Row(label, input),
            SetValue = value =>
            {
                updating = true;
                try
                {
                    input.Value = value;
                }
                finally
                {
                    updating = false;
                }
            },
        };
    }

    /// <summary>選択肢の行を作る。</summary>
    /// <param name="label">項目名。</param>
    /// <param name="choices">選択肢の名前。</param>
    /// <param name="selectedIndex">初期の選択インデックス。</param>
    /// <param name="apply">変更の反映先（選択インデックス）。</param>
    /// <returns>項目名とコンボ ボックスを並べた行。</returns>
    public static FrameworkElement Choice(string label, string[] choices, int selectedIndex, Action<int> apply)
        => ChoiceRow(label, choices, selectedIndex, apply).Element;

    /// <summary>色を選ぶ行を作る。</summary>
    /// <param name="label">項目名。</param>
    /// <param name="initial">初期色。</param>
    /// <param name="apply">確定した色の反映先。</param>
    /// <returns>項目名と <see cref="ColorSelectorControl"/> を並べた行。</returns>
    public static FrameworkElement ColorChoice(string label, DrawingColor initial, Action<DrawingColor> apply)
    {
        var selector = new ColorSelectorControl
        {
            Width = EditorWidth,
            TextFontSize = FontSize,
            SelectedColor = ColorString.ToArgbHex(initial),
        };

        void ApplySelectedColor()
        {
            if (ColorString.TryParse(selector.SelectedColor, out var color, out _))
            {
                apply(DrawingColor.FromArgb(color.A, color.R, color.G, color.B));
            }
        }

        selector.SelectedColorChanged += (_, _) => ApplySelectedColor();
        selector.ColorApplied += (_, _) => ApplySelectedColor();
        return Row(label, selector);
    }

    /// <summary>選択肢の行を作る（外から値を更新できる）。</summary>
    /// <param name="label">項目名。</param>
    /// <param name="choices">選択肢の名前。</param>
    /// <param name="selectedIndex">初期の選択インデックス。</param>
    /// <param name="apply">変更の反映先（選択インデックス）。</param>
    /// <returns>行の要素と、値を外から更新する関数。</returns>
    /// <remarks>
    /// <b>外から更新する用途</b>: 表示テーマのように、<b>アプリの初期化が終わるまで実際の値が読めない項目</b>で使う
    /// （MewUI は <c>Application.Run</c> までテーマを読めないため、初期化前はライトとして扱われる）。<br/>
    /// 初期化後に <see cref="SampleField.SetValue"/> で表示を実際の値へ合わせる（入力の変更イベントは発火しない）。
    /// </remarks>
    public static SampleField ChoiceRow(string label, string[] choices, int selectedIndex, Action<int> apply)
    {
        var combo = new ComboBox().Items(choices).FontSize(FontSize);
        var updating = false;
        combo.SelectedIndex = selectedIndex;
        combo.OnSelectionChanged(_ =>
        {
            if (!updating)
            {
                apply(combo.SelectedIndex);
            }
        });

        // 初期値を対象へ反映する（対象の既定値と選択肢の初期値が違う場合に表示と状態がずれないようにする）
        apply(selectedIndex);

        return new SampleField
        {
            Element = Row(label, combo),
            SetValue = index =>
            {
                updating = true;
                try
                {
                    combo.SelectedIndex = (int)index;
                }
                finally
                {
                    updating = false;
                }
            },
        };
    }

    /// <summary>文字入力の行を作る。</summary>
    /// <param name="label">項目名。</param>
    /// <param name="initial">初期値。</param>
    /// <param name="apply">変更の反映先。</param>
    /// <returns>項目名と入力欄を並べた行。</returns>
    public static FrameworkElement Text(string label, string initial, Action<string> apply)
    {
        var input = new TextBox { Text = initial, Width = EditorWidth };
        input.FontSize(FontSize);
        input.TextChanged += text => apply(text);

        // 初期値を対象へ反映する（対象の既定値と初期値が違う場合に表示と状態がずれないようにする）
        apply(initial);
        return Row(label, input);
    }

    /// <summary>文字入力の行を作る（外から値を更新できる）。</summary>
    /// <param name="label">項目名。</param>
    /// <param name="initial">初期値。</param>
    /// <param name="apply">変更の反映先。</param>
    /// <returns>行の要素と、値を外から更新する関数。</returns>
    /// <remarks>
    /// 対象コントロールの状態が利用者の操作で変わるとき（色の選択など）は、本メソッドの戻り値で表示を追随させる。<br/>
    /// 更新は入力の変更イベントを発火しない（対象を再設定しない）。
    /// </remarks>
    public static SampleField TextRow(string label, string initial, Action<string> apply)
    {
        var input = new TextBox { Text = initial, Width = EditorWidth };
        input.FontSize(FontSize);

        var updating = false;
        input.TextChanged += text =>
        {
            if (!updating)
            {
                apply(text);
            }
        };

        // 初期値を対象へ反映する（対象の既定値と初期値が違う場合に表示と状態がずれないようにする）
        apply(initial);

        return new SampleField
        {
            Element = Row(label, input),
            SetValue = _ => { },
            SetText = text =>
            {
                updating = true;
                try
                {
                    input.Text = text;
                }
                finally
                {
                    updating = false;
                }
            },
        };
    }

    /// <summary>ログ レベルの行を作る（サンプル共通。 すべてのサンプルが同じ並びで持つ）。</summary>
    /// <param name="logging">サンプルのログ。</param>
    /// <param name="selectedIndex">初期の選択インデックス（既定は Debug）。</param>
    /// <returns>項目名とログ レベルの選択を並べた行。</returns>
    public static FrameworkElement LogLevel(SampleLogging logging, int selectedIndex = 1)
    {
        ArgumentNullException.ThrowIfNull(logging);
        return Choice("ログ レベル", [.. SampleLogging.LevelChoices], selectedIndex, logging.SetMinimumLevel);
    }

    /// <summary>ボタンを縦に並べた行を作る。</summary>
    /// <param name="buttons">ボタンの文言と処理。</param>
    /// <returns>ボタンを並べた要素。</returns>
    public static FrameworkElement Buttons(params (string Text, Action Action)[] buttons)
    {
        var panel = new StackPanel().Vertical().Spacing(6);
        foreach (var (text, action) in buttons)
        {
            var button = new Button().Content(text).OnClick(action);
            button.Cursor(CursorType.Hand);
            button.FontSize(FontSize);
            panel.Children(button);
        }

        return panel;
    }

    /// <summary>項目名と編集 UI を横に並べる。</summary>
    /// <param name="label">項目名。</param>
    /// <param name="control">編集 UI。</param>
    /// <returns>並べた行。</returns>
    public static FrameworkElement Row(string label, Element control)
        => new StackPanel().Horizontal().Spacing(8).Children(
            new Label().Text(label).Width(LabelWidth).VerticalTextAlignment(TextAlignment.Center).FontSize(FontSize),
            control);

    /// <summary>値を表示用の文字列へ書式化する。</summary>
    /// <param name="value">値。</param>
    /// <param name="isInteger">整数のみを受け付けるかどうか。</param>
    /// <returns>表示用の文字列。</returns>
    private static string Format(double value, bool isInteger)
        => isInteger
            ? ((int)Math.Round(value)).ToString(CultureInfo.InvariantCulture)
            : value.ToString("0.0", CultureInfo.InvariantCulture);
}
