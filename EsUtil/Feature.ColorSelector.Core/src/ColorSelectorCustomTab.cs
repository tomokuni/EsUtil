namespace EsUtil.Feature.ColorSelector;

/// <summary>利用者が追加するタブ（「カスタム」タブ）。</summary>
/// <param name="Title">タブの題名（1 つだけ表示するときに見出しとしても使う。 一覧へ追加するときは一意である必要があり、同じ題名は拒否される）。</param>
/// <param name="Colors">一覧に並べる色（並び順がそのまま一覧の順序になる）。</param>
/// <param name="Columns">
/// 色の四角（■）だけを並べるときの列数。 <b>0 は色名付きの一覧</b>、<b>1 以上は ■ だけの格子</b>
/// （その列数。 名前はツールチップで示す）。
/// </param>
/// <remarks>
/// <b>代表色をすぐ選べるようにする</b>: テーマの色と色名だけでは、よく使う色へ素早く届かない。<br/>
/// 利用側は用途ごとのタブ（例: 注釈の枠線の色）を足せる。<br/>
/// 空の <see cref="Colors"/> のタブは表示しない（設定の途中で空になっても壊れない）。<br/>
/// <b>題名は識別子になる</b>: タブの設定や並び順は <c>custom:&lt;題名&gt;</c> で参照するため、同じ一覧に同じ題名のタブは指定できない。<br/>
/// <b>格子はスクロールしない</b>: 数が少なく色で選ぶときは <see cref="Columns"/> を 1 以上にする
/// （16 色なら 6 列 × 3 行、40 色なら 8 列 × 5 行に収まる）。<br/>
/// <b>行ごとに並べるときは <see cref="Rows"/> を使う</b>: 行ごとに色の数が違ってよい（列数は固定しない）。
/// </remarks>
public sealed record ColorSelectorCustomTab(
    string Title,
    IReadOnlyList<ColorSelectorCustomColor> Colors,
    int Columns = 0)
{
    /// <summary>行ごとの色（ジャグ配列。 1 要素が 1 行）。 空でなければ行ごとに改行して格子で並べる。</summary>
    /// <value>空の場合は <see cref="Colors"/> と <see cref="Columns"/> の並べ方を使う。</value>
    public IReadOnlyList<IReadOnlyList<ColorSelectorCustomColor>> Rows { get; init; } = [];

    /// <summary>行ごとの色（ジャグ配列。 1 要素が 1 行）でカスタム タブを作る。</summary>
    /// <param name="title">タブの題名。</param>
    /// <param name="rows">行ごとの色（行の中の並び順がそのまま表示順になる）。</param>
    /// <remarks>
    /// <b>列数は固定しない</b>: 行ごとに色の数が異なってよい（例: 代表色は無彩色 8 色、赤・橙・…は 8 色）。<br/>
    /// 格子の幅は最も長い行に合わせ、各行は左詰めで並べる。
    /// </remarks>
    public ColorSelectorCustomTab(string title, IReadOnlyList<IReadOnlyList<ColorSelectorCustomColor>> rows)
        : this(title, FlattenRows(rows), 0)
    {
        Rows = rows ?? [];
    }

    /// <summary>色名付きの一覧（スクロールする）で並べるかどうかを取得する。</summary>
    /// <value>列数が 0 以下で、行ごとの指定も無い場合は <see langword="true"/>。</value>
    public bool IsList => Columns <= 0 && Rows.Count == 0;

    /// <summary>行ごとの色を 1 本の並びへ連結する。</summary>
    /// <param name="rows">行ごとの色。</param>
    /// <returns>連結した色。</returns>
    private static ColorSelectorCustomColor[] FlattenRows(IReadOnlyList<IReadOnlyList<ColorSelectorCustomColor>>? rows)
        => rows is null ? [] : [.. rows.SelectMany(static row => row ?? [])];
}
