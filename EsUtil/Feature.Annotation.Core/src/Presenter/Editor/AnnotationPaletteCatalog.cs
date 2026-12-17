using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Palette;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.Annotation.Presenter.Editor;

/// <summary>注釈の色選択で使う代表色の定義（単一所有）。</summary>
/// <remarks>
/// <b>定義は 1 か所</b>: 書式バー・右クリックのフライアウト・設定ペインが同じ並びを使う。<br/>
/// 4 つの UI 版がそれぞれ色名と値を持つと、版ごとに色が違う危険がある。<br/>
/// <b>UI はタブの見た目だけを作る</b>: 色選択コントロールの型は UI ごとに違うため、<br/>
/// タブを組み立てるのは各 UI が行い、色名と値は本クラスから取る。<br/>
/// <b>色と並びは共通基盤が単一所有する</b>: <see cref="RepresentativeColorPalette.All"/>（112 色・色相順）をそのまま使う。
/// </remarks>
public static class AnnotationPaletteCatalog
{
    /// <summary>代表色のタブの題名。</summary>
    /// <remarks>
    /// <b>タブは 2 つだけ</b>（「代表色」と「Picker」）: ■ の格子と色名の一覧を別のタブに分けると、<br/>
    /// 目的の色へ届くまでの手数が増えるだけで、同じ代表色を 2 通りに見せる意味が薄い。<br/>
    /// 格子の各 ■ の色名は入力欄へ出るため、一覧が無くても色名は分かる。
    /// </remarks>
    public const string PaletteTabTitle = "代表色";

    /// <summary>代表色の並び（色名と保存値 <c>#AARRGGBB</c>）。</summary>
    /// <remarks>
    /// 共通基盤の <see cref="RepresentativeColorPalette.All"/> と同じ 112 色・同じ順序（色相順。 無彩色 → 赤 → 橙 → 黄 →
    /// 黄緑 → 緑 → 青緑 → 水色 → 青 → 藍 → 紫 → 桃。 同じ系統は濃い色から薄い色）。 値は 112 色すべて異なる。
    /// </remarks>
    public static IReadOnlyList<AnnotationPaletteColor> RepresentativeColors { get; } =
        [.. RepresentativeColorPalette.All.Select(static entry => new AnnotationPaletteColor(entry.Name, entry.Color.ToHexText()))];

    /// <summary>代表色の行ごとの並び（無彩色 → 赤 → 橙 → … → 桃の系統ごと）。</summary>
    /// <remarks>
    /// 共通基盤の <see cref="RepresentativeColorPalette.Rows"/> と同じ行・同じ順序。
    /// 色選択の格子はこの行ごとに改行して表示する（列数は固定しない）。
    /// </remarks>
    public static IReadOnlyList<IReadOnlyList<AnnotationPaletteColor>> RepresentativeRows { get; } =
        [.. RepresentativeColorPalette.Rows.Select(static row => (IReadOnlyList<AnnotationPaletteColor>)[.. row.Select(static entry => new AnnotationPaletteColor(entry.Name, entry.Color.ToHexText()))])];

    /// <summary>代表色を <c>#AARRGGBB</c> の文字列として取得する。</summary>
    /// <param name="name">色名。</param>
    /// <returns>保存値の文字列。 見つからない場合は <see langword="null"/>。</returns>
    public static string? GetHex(string name)
    {
        foreach (var color in RepresentativeColors)
        {
            if (string.Equals(color.Name, name, StringComparison.Ordinal))
            {
                return color.Value;
            }
        }

        return null;
    }

    /// <summary>代表色を色として取得する。</summary>
    /// <param name="name">色名。</param>
    /// <param name="color">色。</param>
    /// <returns>見つかった場合は <see langword="true"/>。</returns>
    public static bool TryGetColor(string name, out DrawingColor color)
    {
        if (GetHex(name) is { Length: > 0 } hex && DrawingColorExtensions.TryParseHexText(hex, out var parsed))
        {
            color = parsed;
            return true;
        }

        color = default;
        return false;
    }
}
