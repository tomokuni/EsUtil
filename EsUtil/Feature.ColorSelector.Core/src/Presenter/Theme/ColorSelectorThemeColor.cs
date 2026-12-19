namespace EsUtil.Feature.ColorSelector.Presenter.Theme;

/// <summary>テーマから解決した 1 色（意味の識別子と保存値）。</summary>
/// <param name="Key">テーマの色の識別子（例: <c>背景</c>）。</param>
/// <param name="Value">解決した色（<c>#AARRGGBB</c>）。</param>
public readonly record struct ColorSelectorThemeColor(string Key, string Value);
