namespace EsUtil.Feature.ZenHan;

/// <summary>全角・半角・かな変換のモードと置換ルールをまとめた不変の設定です。</summary>
/// <remarks>
/// 文字カテゴリごとの変換方向（<see cref="ZenHanConversionMode"/> など）と、変換後に適用する
/// ユーザー定義の置換ルール（<see cref="ReplacementRules"/>）を保持します。<br/>
/// すべてのモードの既定値は <see cref="ZenHanConversionMode.None"/> などの「変換なし」であり、
/// 部分変更は <see cref="Default"/> を基点にした <c>with</c> 式で行えます。
/// </remarks>
public sealed record ZenHanConversionOptions
{
    /// <summary>すべてのモードを変換なしにした既定の設定です。</summary>
    public static ZenHanConversionOptions Default { get; } = new();

    /// <summary>数字（0-9）の変換方向を取得します。</summary>
    /// <value>数字の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode NumberMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>英字（A-Z・a-z）の変換方向を取得します。</summary>
    /// <value>英字の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode AlphabetMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>丸括弧（（）・()）の変換方向を取得します。</summary>
    /// <value>丸括弧の左右に適用する変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolParenthesisMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>角括弧（［］・[]）の変換方向を取得します。</summary>
    /// <value>角括弧の左右に適用する変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolSquareBracketMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>波括弧（｛｝・{}）の変換方向を取得します。</summary>
    /// <value>波括弧の左右に適用する変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolCurlyBracketMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>ダブルクォート（”・"）の変換方向を取得します。</summary>
    /// <value>ダブルクォートの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolDoubleQuoteMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>シングルクォート（’・'）の変換方向を取得します。</summary>
    /// <value>シングルクォートの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolSingleQuoteMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>カンマ（，・,）の変換方向を取得します。</summary>
    /// <value>カンマの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolCommaMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>ピリオド（．・.）の変換方向を取得します。</summary>
    /// <value>ピリオドの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolPeriodMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>コロン（：・:）の変換方向を取得します。</summary>
    /// <value>コロンの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolColonMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>セミコロン（；・;）の変換方向を取得します。</summary>
    /// <value>セミコロンの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolSemicolonMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>小なり記号（＜・&lt;）の変換方向を取得します。</summary>
    /// <value>小なり記号の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolLessThanMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>等号（＝・=）の変換方向を取得します。</summary>
    /// <value>等号の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolEqualMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>大なり記号（＞・&gt;）の変換方向を取得します。</summary>
    /// <value>大なり記号の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolGreaterThanMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>プラス記号（＋・+）の変換方向を取得します。</summary>
    /// <value>プラス記号の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolPlusMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>ハイフン マイナス（－・-）の変換方向を取得します。</summary>
    /// <value>ハイフン マイナスの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolHyphenMinusMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>感嘆符（！・!）の変換方向を取得します。</summary>
    /// <value>感嘆符の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolExclamationMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>番号記号（＃・#）の変換方向を取得します。</summary>
    /// <value>番号記号の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolSharpMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>ドル記号（＄・$）の変換方向を取得します。</summary>
    /// <value>ドル記号の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolDollarMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>パーセント記号（％・%）の変換方向を取得します。</summary>
    /// <value>パーセント記号の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolPercentMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>アンパサンド（＆・&amp;）の変換方向を取得します。</summary>
    /// <value>アンパサンドの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolAmpersandMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>アスタリスク（＊・*）の変換方向を取得します。</summary>
    /// <value>アスタリスクの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolAsteriskMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>スラッシュ（／・/）の変換方向を取得します。</summary>
    /// <value>スラッシュの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolSlashMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>はてな記号（？・?）の変換方向を取得します。</summary>
    /// <value>はてな記号の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolQuestionMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>アットマーク（＠・@）の変換方向を取得します。</summary>
    /// <value>アットマークの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolAtMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>キャレット（＾・^）の変換方向を取得します。</summary>
    /// <value>キャレットの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolCaretMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>アンダーバー（＿・_）の変換方向を取得します。</summary>
    /// <value>アンダーバーの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolUnderBarMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>バッククォート（‘・`）の変換方向を取得します。</summary>
    /// <value>バッククォートの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolBackquoteMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>縦線（｜・|）の変換方向を取得します。</summary>
    /// <value>縦線の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolVerticalBarMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>チルダ（～・~）の変換方向を取得します。</summary>
    /// <value>チルダの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolTildeMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>スペース（　・ ）の変換方向を取得します。</summary>
    /// <value>全角スペースと半角スペースの変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode SymbolSpaceMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>半角カナの変換方向を取得します。</summary>
    /// <value><see cref="ZenHanKanaConversionMode.ToZenKatakana"/> は半角カナを全角カタカナへ、<see cref="ZenHanKanaConversionMode.ToZenHiragana"/> は半角カナを全角ひらがなへ変換します。 既定は <see cref="ZenHanKanaConversionMode.None"/> です。</value>
    public ZenHanKanaConversionMode KanaHanMode { get; init; } = ZenHanKanaConversionMode.None;

    /// <summary>全角カタカナの変換方向を取得します。</summary>
    /// <value><see cref="ZenHanKanaConversionMode.ToHan"/> は半角カナへ、<see cref="ZenHanKanaConversionMode.ToZenHiragana"/> は全角ひらがなへ変換します。 既定は <see cref="ZenHanKanaConversionMode.None"/> です。</value>
    public ZenHanKanaConversionMode KanaZenKatakanaMode { get; init; } = ZenHanKanaConversionMode.None;

    /// <summary>全角ひらがなの変換方向を取得します。</summary>
    /// <value><see cref="ZenHanKanaConversionMode.ToHan"/> は半角カナへ、<see cref="ZenHanKanaConversionMode.ToZenHiragana"/> は全角カタカナへ変換します。 既定は <see cref="ZenHanKanaConversionMode.None"/> です。</value>
    public ZenHanKanaConversionMode KanaZenHiraganaMode { get; init; } = ZenHanKanaConversionMode.None;

    /// <summary>濁点（゛・ﾞ）の変換方向を取得します。</summary>
    /// <value>濁点の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode KanaVoiceMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>半濁点（゜・ﾟ）の変換方向を取得します。</summary>
    /// <value>半濁点の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode KanaSemiVoiceMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>中黒（・･）の変換方向を取得します。</summary>
    /// <value>中黒の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode KanaMiddleDotMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>左かぎ括弧（「・｢）の変換方向を取得します。</summary>
    /// <value>左かぎ括弧の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode KanaLeftCornerBracketMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>右かぎ括弧（」・｣）の変換方向を取得します。</summary>
    /// <value>右かぎ括弧の変換方向。 既定は <see cref="ZenHanConversionMode.None"/> です。</value>
    public ZenHanConversionMode KanaRightCornerBracketMode { get; init; } = ZenHanConversionMode.None;

    /// <summary>長音記号（ー・ｰ・-）の変換方向を取得します。</summary>
    /// <value>長音記号の変換方向。 既定は <see cref="ZenHanPunctuationMode.None"/> です。</value>
    public ZenHanPunctuationMode KanaProlongMode { get; init; } = ZenHanPunctuationMode.None;

    /// <summary>句点（。・｡・.）の変換方向を取得します。</summary>
    /// <value>句点の変換方向。 既定は <see cref="ZenHanPunctuationMode.None"/> です。</value>
    public ZenHanPunctuationMode KanaPeriodMode { get; init; } = ZenHanPunctuationMode.None;

    /// <summary>読点（、・､・,）の変換方向を取得します。</summary>
    /// <value>読点の変換方向。 既定は <see cref="ZenHanPunctuationMode.None"/> です。</value>
    public ZenHanPunctuationMode KanaCommaMode { get; init; } = ZenHanPunctuationMode.None;

    /// <summary>半角バックスラッシュ（\）の変換方向を取得します。</summary>
    /// <value>半角バックスラッシュの変換先。 既定は <see cref="ZenHanYenConversionMode.None"/> です。</value>
    public ZenHanYenConversionMode BackslashHanMode { get; init; } = ZenHanYenConversionMode.None;

    /// <summary>全角バックスラッシュ（＼）の変換方向を取得します。</summary>
    /// <value>全角バックスラッシュの変換先。 既定は <see cref="ZenHanYenConversionMode.None"/> です。</value>
    public ZenHanYenConversionMode BackslashZenMode { get; init; } = ZenHanYenConversionMode.None;

    /// <summary>半角円記号（¥）の変換方向を取得します。</summary>
    /// <value>半角円記号の変換先。 既定は <see cref="ZenHanYenConversionMode.None"/> です。</value>
    public ZenHanYenConversionMode YenHanMode { get; init; } = ZenHanYenConversionMode.None;

    /// <summary>全角円記号（￥）の変換方向を取得します。</summary>
    /// <value>全角円記号の変換先。 既定は <see cref="ZenHanYenConversionMode.None"/> です。</value>
    public ZenHanYenConversionMode YenZenMode { get; init; } = ZenHanYenConversionMode.None;

    /// <summary>タブ文字の変換方向を取得します。</summary>
    /// <value>タブ文字の変換方法。 既定は <see cref="ZenHanSpecialConversionMode.None"/> です。</value>
    public ZenHanSpecialConversionMode TabSpaceMode { get; init; } = ZenHanSpecialConversionMode.None;

    /// <summary>改行文字の変換方向を取得します。</summary>
    /// <value>改行（<c>\r\n</c>・<c>\n</c>・<c>\r</c>）の変換方法。 既定は <see cref="ZenHanSpecialConversionMode.None"/> です。</value>
    public ZenHanSpecialConversionMode NewlineMode { get; init; } = ZenHanSpecialConversionMode.None;

    /// <summary>連続するスペースの変換方向を取得します。</summary>
    /// <value>連続する半角・全角スペースの変換方法。 既定は <see cref="ZenHanSpecialConversionMode.None"/> です。</value>
    public ZenHanSpecialConversionMode MultiSpaceMode { get; init; } = ZenHanSpecialConversionMode.None;

    /// <summary>変換後に順に適用するユーザー定義の置換ルールを取得します。</summary>
    /// <value>置換ルールの一覧。 既定は空（置換なし）です。</value>
    public IReadOnlyList<ZenHanReplacementRule> ReplacementRules { get; init; } = [];

    /// <summary>ユーザー定義の正規表現に許す一致判定の時間を取得します。</summary>
    /// <value>正規表現のタイムアウト。 既定は 1 秒です。</value>
    public TimeSpan RegexMatchTimeout { get; init; } = ZenHanReplacementRule.DefaultRegexMatchTimeout;
}
