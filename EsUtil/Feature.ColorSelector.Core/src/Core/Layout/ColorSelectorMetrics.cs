namespace EsUtil.Feature.ColorSelector.Core.Layout;

/// <summary>色選択コントロールの 3 UI で共有する寸法の既定値（DIP・列数）。</summary>
/// <remarks>
/// <b>3 UI で同じ値を使う</b>: 表示の大きさが UI で変わらないよう、セル・タブの間隔・最低幅・格子の列数を
/// ここで単一所有する（UI 固有のテーマ由来の値は UI が持つ）。
/// </remarks>
public static class ColorSelectorMetrics
{
    /// <summary>色の四角（■）1 マスの大きさ（DIP）。</summary>
    public const double SwatchCellSize = 32;

    /// <summary>■ だけの格子の既定の列数。</summary>
    public const int TileSwatchColumns = 10;

    /// <summary>一覧の幅の下限にする格子の列数（格子 8 列分 = 256 DIP）。</summary>
    public const int MinPopupSwatchColumns = 8;

    /// <summary>タブとタブの間の余白（DIP）。</summary>
    public const double TabSpacing = 4;

    /// <summary>タブ 1 つ分の最小幅（DIP。 文言が読める下限）。</summary>
    public const double MinTabWidth = 56;

    /// <summary>タブの題名の文字サイズ（DIP）。</summary>
    public const double CategoryTabFontSize = 11;

    /// <summary>タブの題名の左右の余白（DIP。 実寸を測れない環境の近似に使う）。</summary>
    public const double CategoryTabHorizontalPadding = 8;

    /// <summary>タブの高さ（DIP）。</summary>
    public const double CategoryTabHeight = 22;

    /// <summary>タブの行の右端に置く設定（歯車）ボタンの幅（DIP。 タブの高さと同じ）。</summary>
    public const double TabSettingsButtonWidth = 22;

    /// <summary>一覧の最大の高さ（DIP）。</summary>
    public const double ListMaxHeight = 360;

    /// <summary>入力欄の左に重ねる現在色の四角の一辺（DIP）。</summary>
    public const double CurrentColorSwatchSize = 12;

    /// <summary>現在色の四角の左の余白（DIP）。</summary>
    public const double CurrentColorSwatchMargin = 7;

    /// <summary>現在色の四角と入力欄の文字の間の余白（DIP）。</summary>
    public const double CurrentColorSwatchGap = 5;

    /// <summary>格子の色の四角（■）の一辺（DIP）。</summary>
    public const double SwatchSize = 20;

    /// <summary>表示モードの切替ボタンの幅（DIP）。</summary>
    public const double ViewModeButtonWidth = 105;

    /// <summary>表示モードの切替ボタンの高さ（DIP）。</summary>
    public const double ViewModeButtonHeight = 20;

    /// <summary>設定タブの 1 行の高さ（DIP）。</summary>
    public const double SettingsRowHeight = 26;

    /// <summary>設定タブの行と行の間の余白（DIP）。</summary>
    public const double SettingsRowSpacing = 2;

    /// <summary>設定タブで行の並び替えを始める移動量（DIP）。</summary>
    public const double SettingsDragThreshold = 4;
}
