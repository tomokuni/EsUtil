using EsUtil.Platform.Core.Palette;

namespace EsUtil.Feature.ColorSelector;

/// <summary>一覧に出すタブの構成（表示の設定・表示モード・並び順）。</summary>
/// <remarks>
/// <b>引数の順序違いを防ぐ</b>: タブを作るときの同じ意味の設定を 1 つの型へまとめる。
/// 設定の既定値は UI の既定値と同じ（すべて表示・代表はタイル表示・色名はリスト表示・並びは色相順）。
/// </remarks>
public sealed record ColorSelectorTabOptions
{
    /// <summary>カスタム タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は <see langword="true"/>。</value>
    public bool ShowCustomTabs { get; init; } = true;

    /// <summary>「テーマ」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は <see langword="true"/>。</value>
    public bool ShowThemeColorTab { get; init; } = true;

    /// <summary>「色名」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は <see langword="true"/>。</value>
    public bool ShowNamedColorTab { get; init; } = true;

    /// <summary>「Picker」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は <see langword="true"/>。</value>
    public bool ShowPickerTab { get; init; } = true;

    /// <summary>「代表」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は <see langword="true"/>。</value>
    public bool ShowRepresentativeTab { get; init; } = true;

    /// <summary>「代表」タブの表示モードを取得または設定する。</summary>
    /// <value>リスト表示またはタイル表示（既定はタイル表示）。</value>
    public ColorSelectorViewMode RepresentativeViewMode { get; init; } = ColorSelectorViewMode.SwatchGrid;

    /// <summary>「色名」タブの表示モードを取得または設定する。</summary>
    /// <value>リスト表示またはタイル表示（既定はリスト表示）。</value>
    public ColorSelectorViewMode NamedViewMode { get; init; } = ColorSelectorViewMode.List;

    /// <summary>「色名」タブの並び順を取得または設定する。</summary>
    /// <value>色名順または色相順（既定は色相順）。</value>
    public ColorSortMode NamedSortMode { get; init; } = ColorSortMode.ByHue;
}
