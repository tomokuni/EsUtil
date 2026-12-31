using System.Globalization;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using EsUtil.Platform.Core.Palette;
using EsUtil.Feature.ColorSelector.AvaloniaUI;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.SampleKit.AvaloniaUI;

/// <summary>設定パネルの行を組み立てる（サンプル間で見た目と並びを揃える）。</summary>
/// <remarks>
/// <b>並びの規則</b>: 設定パネルは「プロパティ設定」（対象コントロールの公開プロパティ）と
/// 「サンプル設定」（サンプル固有の操作）の 2 つの領域に分ける。 同じ機能のサンプル（Loupe / Marquee 等）は
/// <b>同じ項目を同じ順で並べる</b>（UI 層が違っても同じ）。
/// </remarks>
public static class SampleSettings
{
    /// <summary>項目名の幅（DIP）。</summary>
    public const double LabelWidth = 120;

    /// <summary>編集 UI の幅（DIP）。</summary>
    public const double EditorWidth = 180;

    /// <summary>設定パネルの文字サイズ（DIP。 MewUI のテーマ既定値と同じにして UI 層をまたいで揃える）。</summary>
    public const double FontSize = 12;

    /// <summary>行の高さ（DIP。 編集 UI の高さを揃える）。</summary>
    public const double RowHeight = 32;

    /// <summary>領域の見出しと中身を縦に並べる。</summary>
    /// <param name="title">領域の見出し。</param>
    /// <param name="rows">中身の行。</param>
    /// <returns>見出しと中身を並べた要素。</returns>
    public static Control Area(string title, params Control[] rows) => Section(title, rows);

    /// <summary>見出しと行を縦に並べる。</summary>
    /// <param name="title">見出し。</param>
    /// <param name="rows">行。</param>
    /// <returns>見出しと行を並べた要素。</returns>
    public static Control Section(string title, params Control[] rows)
    {
        var body = new StackPanel { Spacing = 6 };
        foreach (var row in rows)
        {
            body.Children.Add(row);
        }

        var section = new StackPanel { Spacing = 6 };
        section.Children.Add(new TextBlock { Text = title, FontWeight = FontWeight.Bold, FontSize = FontSize });
        section.Children.Add(body);
        return section;
    }

    /// <summary>区切り線を作る。</summary>
    /// <returns>横線。</returns>
    public static Control Separator()
        => new Border { Height = 1, Background = new SolidColorBrush(Color.FromRgb(0x50, 0x50, 0x50)) };

    /// <summary>チェック ボックスの行を作る。</summary>
    /// <param name="label">表示する文言。</param>
    /// <param name="initial">初期値。</param>
    /// <param name="apply">変更の反映先。</param>
    /// <returns>チェック ボックス。</returns>
    public static Control Check(string label, bool initial, Action<bool> apply)
    {
        var check = new CheckBox { Content = label, IsChecked = initial, FontSize = FontSize };
        check.IsCheckedChanged += (_, _) => apply(check.IsChecked == true);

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
    public static Control Slider(
        string label, double initial, double minimum, double maximum, double step, bool isInteger, Action<double> apply)
    {
        var value = new TextBlock
        {
            Width = 52,
            VerticalAlignment = VerticalAlignment.Center,
            Text = Format(initial, isInteger),
            FontSize = FontSize,
        };

        var slider = new Avalonia.Controls.Slider
        {
            Minimum = minimum,
            Maximum = maximum,
            Value = initial,
            Width = EditorWidth,
            TickFrequency = step,
            IsSnapToTickEnabled = true,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = FontSize,

            // 行の高さを他の編集 UI（コンボ ボックス・数値入力）へ揃える
            // （テーマの既定ではスライダーだけ高さが大きく、行の間隔が不揃いになる）
            Height = RowHeight,
        };
        slider.PropertyChanged += (_, e) =>
        {
            if (!Equals(e.Property, Avalonia.Controls.Slider.ValueProperty))
            {
                return;
            }

            value.Text = Format(slider.Value, isInteger);
            apply(slider.Value);
        };

        // 初期値を対象へ反映する（対象の既定値とスライダーの初期値が違う場合に表示と状態がずれないようにする）
        apply(initial);

        return Row(label, new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children = { slider, value },
        });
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
    public static Control Number(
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
        var input = new NumericUpDown
        {
            Minimum = (decimal)minimum,
            Maximum = (decimal)maximum,
            Increment = (decimal)step,
            Value = (decimal)initial,
            FormatString = isInteger ? "0" : "0.0",
            Width = EditorWidth,
        };
        var updating = false;
        input.ValueChanged += (_, _) =>
        {
            if (!updating && input.Value is { } value)
            {
                apply((double)value);
            }
        };

        return new SampleField
        {
            Element = Row(label, input),
            SetValue = value =>
            {
                updating = true;
                try
                {
                    input.Value = (decimal)value;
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
    public static Control Choice(string label, string[] choices, int selectedIndex, Action<int> apply)
    {
        var combo = new ComboBox { ItemsSource = choices, SelectedIndex = selectedIndex, Width = EditorWidth, FontSize = FontSize };
        combo.SelectionChanged += (_, _) => apply(combo.SelectedIndex);

        // 初期値を対象へ反映する（対象の既定値と選択肢の初期値が違う場合に表示と状態がずれないようにする）
        apply(selectedIndex);
        return Row(label, combo);
    }

    /// <summary>色を選ぶ行を作る。</summary>
    /// <param name="label">項目名。</param>
    /// <param name="initial">初期色。</param>
    /// <param name="apply">確定した色の反映先。</param>
    /// <returns>項目名と <see cref="ColorSelectorControl"/> を並べた行。</returns>
    public static Control ColorChoice(string label, DrawingColor initial, Action<DrawingColor> apply)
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

    /// <summary>文字入力の行を作る。</summary>
    /// <param name="label">項目名。</param>
    /// <param name="initial">初期値。</param>
    /// <param name="apply">変更の反映先。</param>
    /// <returns>項目名と入力欄を並べた行。</returns>
    public static Control Text(string label, string initial, Action<string> apply)
    {
        var input = new TextBox { Text = initial, Width = EditorWidth, FontSize = FontSize };
        input.TextChanged += (_, _) => apply(input.Text ?? string.Empty);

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
        var input = new TextBox { Text = initial, Width = EditorWidth, FontSize = FontSize };

        var updating = false;
        input.TextChanged += (_, _) =>
        {
            if (!updating)
            {
                apply(input.Text ?? string.Empty);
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
    public static Control LogLevel(SampleLogging logging, int selectedIndex = 1)
    {
        ArgumentNullException.ThrowIfNull(logging);
        return Choice("ログ レベル", [.. SampleLogging.LevelChoices], selectedIndex, logging.SetMinimumLevel);
    }

    /// <summary>ボタンを縦に並べた行を作る。</summary>
    /// <param name="buttons">ボタンの文言と処理。</param>
    /// <returns>ボタンを並べた要素。</returns>
    public static Control Buttons(params (string Text, Action Action)[] buttons)
    {
        var panel = new StackPanel { Spacing = 6 };
        foreach (var (text, action) in buttons)
        {
            var button = new Button { Content = text, HorizontalAlignment = HorizontalAlignment.Stretch, FontSize = FontSize };
            button.Click += (_, _) => action();
            panel.Children.Add(button);
        }

        return panel;
    }

    /// <summary>項目名と編集 UI を横に並べる。</summary>
    /// <param name="label">項目名。</param>
    /// <param name="control">編集 UI。</param>
    /// <returns>並べた行。</returns>
    public static Control Row(string label, Control control)
        => new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children =
            {
                new TextBlock
                {
                    Text = label,
                    Width = LabelWidth,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = FontSize,
                },
                control,
            },
        };

    /// <summary>値を表示用の文字列へ書式化する。</summary>
    /// <param name="value">値。</param>
    /// <param name="isInteger">整数のみを受け付けるかどうか。</param>
    /// <returns>表示用の文字列。</returns>
    private static string Format(double value, bool isInteger)
        => isInteger
            ? ((int)Math.Round(value)).ToString(CultureInfo.InvariantCulture)
            : value.ToString("0.0", CultureInfo.InvariantCulture);
}
