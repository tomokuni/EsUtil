# EsUtil.Feature.ZenHan.Core API リファレンス

`EsUtil.Feature.ZenHan.Core` の公開 API です（名前空間は `EsUtil.Feature.ZenHan`）。

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `ZenHanConverter`（変換メソッド）](#21-zenhanconverter変換メソッド)
  - [2.2 `ZenHanConverterExtensions`（拡張メンバー）](#22-zenhanconverterextensions拡張メンバー)
  - [2.3 `ConvertPairs`（変換ペアの集合）](#23-convertpairs変換ペアの集合)
  - [2.4 `EntryRecord`（1 件分の定義）](#24-entryrecord1-件分の定義)
  - [2.5 `Define`（生成した定義の一覧）](#25-define生成した定義の一覧)
  - [2.6 `ZenHanConversionEngine`（モード変換エンジン）](#26-zenhanconversionengineモード変換エンジン)
  - [2.7 `ZenHanConversionOptions`（変換のモード設定）](#27-zenhanconversionoptions変換のモード設定)
  - [2.8 `ZenHanConversionMode`](#28-zenhanconversionmode)
  - [2.9 `ZenHanKanaConversionMode`](#29-zenhankanaconversionmode)
  - [2.10 `ZenHanPunctuationMode`](#210-zenhanpunctuationmode)
  - [2.11 `ZenHanYenConversionMode`](#211-zenhanyenconversionmode)
  - [2.12 `ZenHanSpecialConversionMode`](#212-zenhanspecialconversionmode)
  - [2.13 `ZenHanReplacementRule`](#213-zenhanreplacementrule)
- [3. 契約（利用者が守る・受け取る値）](#3-契約利用者が守る受け取る値)
- [4. 使用例](#4-使用例)
- [5. 制限事項](#5-制限事項)

## 1. 前提条件

- **対象の文字**: 日本語（全角英数字・半角カナ・全角カナ・ひらがな・記号）です。 絵文字や結合文字の正規化は行いません。
- **文字列の正規化**: `ToNormalize` は特殊空白・各種ダッシュの統一と、分離した濁点・半濁点の合成だけを行います（Unicode の NFKC 正規化ではありません）。
- **スレッド**: 変換の定義（`Define` と `EntryRecord` のキャッシュ）は不変またはスレッド セーフです。 `ConvertPairs` は内部でキャッシュを遅延初期化します。

## 2. 公開 API

名前空間は `EsUtil.Feature.ZenHan`、アセンブリ名は `EsUtil.Feature.ZenHan.Core` です（型 `ZenHanConverter` はパッケージ名と一致しません。 名前空間のセグメントと型名を一致させない規則 `MA0049` のためです）。

### 2.1 `ZenHanConverter`（変換メソッド）

すべて静的メソッドで、文字列を返します。

| メソッド | 内容 |
| --- | --- |
| `ToNormalize(string text)` | 特殊空白・各種ダッシュを正規化し、分離した濁点・半濁点を合成します。 |
| `ToHan(string text)` | 数字・英字・記号・カナを半角へ統一します。 |
| `ToZenWithKatakana(string text)` | 全角化し、半角カナを全角カタカナへ統一します。 |
| `ToZenWithHiragana(string text)` | 全角化し、カナをひらがなへ統一します。 |
| `ToHanOnlyAscii(string text)` | ASCII（英数字・記号）だけを半角へ統一します。 |
| `ToZenOnlyAscii(string text)` | ASCII（英数字・記号）だけを全角へ統一します。 |
| `ToHanOnlyKana(string text)` | カナ（ひらがな・カタカナ）だけを半角カナへ統一します。 |
| `ToHanOnlyKatakana(string text)` | カタカナだけを半角カナへ統一します。 |
| `ToZenOnlyKatakana(string text)` | カタカナだけを全角カタカナへ統一します。 |
| `ToZenKatakanaOnlyKana(string text)` | カナだけを全角カタカナへ統一します。 |
| `ToZenHiraganaOnlyKana(string text)` | カナだけをひらがなへ統一します。 |
| `ToUpperCase(string text)` | 英字を大文字へ統一します。 |
| `ToLowerCase(string text)` | 英字を小文字へ統一します。 |
| `ToSpaceFromTab(string text)` | タブを空白へ置き換えます。 |
| `ToHanYenFromBackslash(string text)` | バックスラッシュを半角の円記号（`¥`）へ置き換えます。 |

### 2.2 `ZenHanConverterExtensions`（拡張メンバー）

`string` のインスタンス メソッドとして同じ変換を呼べます（C# 14 の `extension` ブロック。 `using EsUtil.Feature.ZenHan;` だけで使えます）。 メソッド名は 2.1 と同じです（例: `"ＡＢＣ".ToHan()`）。

### 2.3 `ConvertPairs`（変換ペアの集合）

変換元 → 変換先の組を保持し、文字列の置換を行います（`IEnumerable<(string Source, string Target)>`）。

| メンバー | 内容 |
| --- | --- |
| `ConvertPairs(IEnumerable<(string Source, string Target)> pairs)` | 組を渡して生成します。 |
| `Empty` | 空の集合。 |
| `FromForward(EntryRecord entry)` / `FromForward(string key)` | 定義の「変換前 → 変換後」の組を作ります。 |
| `FromInverse(EntryRecord entry)` / `FromInverse(string key)` | 定義の「変換後 → 変換前」の組を作ります。 |
| `FromFunc(string key, Func<IEnumerable<(string Source, string Target)>> func)` | 遅延生成の組を作ります。 |
| `Concat(params IEnumerable<(string Source, string Target)>[] pairs)` | 複数の組を連結します。 |
| `operator +` / `Add(left, right)` | 2 つの集合を連結します（`Concat` の `params` 版は呼び出しごとに配列を作るため、2 つの連結にはこちらを使います）。 |
| `Chain(ConvertPairs second, bool includeUnmatchedFirst, bool includeUnmatchedSecond)` | 2 段の連鎖変換を組み立てます（1 段目の変換先を 2 段目の変換元として使う）。 |
| `Chain(ConvertPairs second)` / `ChainMerge(ConvertPairs second)` | 連鎖の簡易形（前者は一致しない要素を捨て、後者は残す）。 |
| `Convert(string text)` | 保持している組で文字列を置換します（変換元がすべて 1 文字なら文字の対応表、2 文字以上を含む場合は長い並びを優先する正規表現で照合します。 詳細は [`SPEC_System.md`](SPEC_System.md) §3.2）。 |

### 2.4 `EntryRecord`（1 件分の定義）

1 件分の変換定義です（`Category` / `Group` / `SubGroup` / `Forward` / `Inverse` / `Source` / `Target` / `Name` / `Summary`）。

| メンバー | 内容 |
| --- | --- |
| `EntryRecord(string Category, string Group, string SubGroup, string Forward, string Inverse, string Source, string Target, string Name, string Summary)` | 各項目を渡して生成します。 |
| `EntryRecord((string, …) t)` / `implicit operator EntryRecord` / `ToEntryRecord(t)` | タプルから生成します。 |
| `Deconstruct(out string Source, out string Target)` | 変換元と変換先だけを取り出します。 |
| `Deconstruct(out string Category, … out string Summary)` | すべての項目を取り出します。 |
| `GetEntryList(string entryKey)` | キーに一致する定義の一覧を返します（`Forward\|Category\|Group\|SubGroup\|Name` の階層）。 |
| `GetEntry(string entryKey)` | キーに一致する定義を 1 件返します。 |
| `GetEntryKey(string forward, …)` | 定義を引くためのキーを組み立てます（引数の数だけ階層を深くします）。 |

### 2.5 `Define`（生成した定義の一覧）

CSV から生成した定義です（`Generated.cs`。 T4 で生成）。

| メンバー | 内容 |
| --- | --- |
| `Define.AllList` | CSV の全エントリ（`ImmutableList<EntryRecord>`）。 初回アクセス時に生成します。 |
| `Define.GroupOf_*` | カテゴリ・グループごとの定義の集まり（例: `Define.GroupOf_Ascii_Alphabet_Large`）。 変換の対象を絞るときに使います。 |

### 2.6 `ZenHanConversionEngine`（モード変換エンジン）

`ZenHanConversionOptions` のモード設定に従って文字列を変換します。 変換は「正規化 → 変換ペアによる置換 → 連続スペースの整形 → ユーザー定義の置換ルール」の順に行います。

| メンバー | 内容 |
| --- | --- |
| `ZenHanConversionEngine(ZenHanConversionOptions options)` | 変換のモード設定を渡して生成します。 |
| `ConvertPairs GetConvertPairs()` | 設定から組み立てた変換ペアを取得します。 同じインスタンスでは同じインスタンスを返します。 |
| `string Convert(string text)` | 設定に基づいて文字列を変換します。 `null` は空文字を返し、空文字はそのまま返します。 |

- 変換ペアは初回の `GetConvertPairs()` または `Convert()` で組み立て、以降は再利用します。
- インスタンスのメソッドは複数スレッドから同時に呼び出せます。

### 2.7 `ZenHanConversionOptions`（変換のモード設定）

全角・半角・かな変換のモードと、変換後に適用するユーザー定義の置換ルールをまとめた不変の設定（`record`）です。 すべてのプロパティは `init` 専用で、`Default` を基点にした `with` 式で部分変更できます。

| プロパティ | 内容 |
| --- | --- |
| `Default` | すべてのモードを変換なしにした既定の設定（`static`）。 |
| `NumberMode` / `AlphabetMode` | 数字・英字の変換方向（`ZenHanConversionMode`）。 既定は `None`。 |
| `SymbolParenthesisMode` / `SymbolSquareBracketMode` / `SymbolCurlyBracketMode` | 括弧の左右に適用する変換方向（`ZenHanConversionMode`）。 既定は `None`。 |
| `SymbolDoubleQuoteMode` / `SymbolSingleQuoteMode` | ダブルクォート・シングルクォートの変換方向（`ZenHanConversionMode`）。 既定は `None`。 |
| `SymbolCommaMode` / `SymbolPeriodMode` / `SymbolColonMode` / `SymbolSemicolonMode` | カンマ・ピリオド・コロン・セミコロンの変換方向（`ZenHanConversionMode`）。 既定は `None`。 |
| `SymbolLessThanMode` / `SymbolEqualMode` / `SymbolGreaterThanMode` | 小なり記号・等号・大なり記号の変換方向（`ZenHanConversionMode`）。 既定は `None`。 |
| `SymbolPlusMode` / `SymbolHyphenMinusMode` / `SymbolExclamationMode` | プラス・ハイフン マイナス・感嘆符の変換方向（`ZenHanConversionMode`）。 既定は `None`。 |
| `SymbolSharpMode` / `SymbolDollarMode` / `SymbolPercentMode` / `SymbolAmpersandMode` | 番号記号・ドル記号・パーセント記号・アンパサンドの変換方向（`ZenHanConversionMode`）。 既定は `None`。 |
| `SymbolAsteriskMode` / `SymbolSlashMode` / `SymbolQuestionMode` / `SymbolAtMode` | アスタリスク・スラッシュ・はてな記号・アットマークの変換方向（`ZenHanConversionMode`）。 既定は `None`。 |
| `SymbolCaretMode` / `SymbolUnderBarMode` / `SymbolBackquoteMode` | キャレット・アンダーバー・バッククォートの変換方向（`ZenHanConversionMode`）。 既定は `None`。 |
| `SymbolVerticalBarMode` / `SymbolTildeMode` / `SymbolSpaceMode` | 縦線・チルダ・スペースの変換方向（`ZenHanConversionMode`）。 既定は `None`。 |
| `KanaHanMode` | 半角カナの変換方向（`ZenHanKanaConversionMode`）。 既定は `None`。 |
| `KanaZenKatakanaMode` | 全角カタカナの変換方向（`ZenHanKanaConversionMode`）。 既定は `None`。 |
| `KanaZenHiraganaMode` | 全角ひらがなの変換方向（`ZenHanKanaConversionMode`）。 既定は `None`。 |
| `KanaVoiceMode` / `KanaSemiVoiceMode` | 濁点・半濁点の変換方向（`ZenHanConversionMode`）。 既定は `None`。 |
| `KanaMiddleDotMode` / `KanaLeftCornerBracketMode` / `KanaRightCornerBracketMode` | 中黒・左かぎ括弧・右かぎ括弧の変換方向（`ZenHanConversionMode`）。 既定は `None`。 |
| `KanaProlongMode` / `KanaPeriodMode` / `KanaCommaMode` | 長音記号・句点・読点の変換方向（`ZenHanPunctuationMode`）。 既定は `None`。 |
| `BackslashHanMode` / `BackslashZenMode` | 半角バックスラッシュ・全角バックスラッシュの変換先（`ZenHanYenConversionMode`）。 既定は `None`。 |
| `YenHanMode` / `YenZenMode` | 半角円記号・全角円記号の変換先（`ZenHanYenConversionMode`）。 既定は `None`。 |
| `TabSpaceMode` | タブ文字の変換方法（`ZenHanSpecialConversionMode`）。 既定は `None`。 |
| `NewlineMode` | 改行（`\r\n`・`\n`・`\r`）の変換方法（`ZenHanSpecialConversionMode`）。 既定は `None`。 |
| `MultiSpaceMode` | 連続する半角・全角スペースの変換方法（`ZenHanSpecialConversionMode`）。 既定は `None`。 |
| `ReplacementRules` | 変換後に順に適用するユーザー定義の置換ルール（`IReadOnlyList<ZenHanReplacementRule>`）。 既定は空です。 |
| `RegexMatchTimeout` | ユーザー定義の正規表現に許す一致判定の時間（`TimeSpan`）。 既定は 1 秒です。 |

### 2.8 `ZenHanConversionMode`

文字種別ごとの全角・半角変換の方向です。

| 値 | 内容 |
| --- | --- |
| `None` | 変換しません。 |
| `ToHan` | 全角文字を半角文字へ変換します。 |
| `ToZen` | 半角文字を全角文字へ変換します。 |

### 2.9 `ZenHanKanaConversionMode`

かな（半角カナ・全角カタカナ・全角ひらがな）の変換の方向です。

| 値 | 内容 |
| --- | --- |
| `None` | 変換しません。 |
| `ToHan` | 全角かなを半角カナへ変換します。 |
| `ToZenKatakana` | 半角カナ・全角ひらがなを全角カタカナへ変換します。 |
| `ToZenHiragana` | 半角カナ・全角カタカナを全角ひらがなへ変換します。 |

### 2.10 `ZenHanPunctuationMode`

かな約物（長音記号・読点・句点）の変換の方向です。

| 値 | 内容 |
| --- | --- |
| `None` | 変換しません。 |
| `ToHan` | 全角を半角へ変換します。 |
| `ToZen` | 半角を全角へ変換します。 |
| `ToAscii` | 対応する ASCII 文字へ変換します（例: ー → -）。 |

### 2.11 `ZenHanYenConversionMode`

バックスラッシュ・円記号の変換先です。

| 値 | 内容 |
| --- | --- |
| `None` | 変換しません。 |
| `ToHanBackslash` | 半角バックスラッシュ（`\`）へ変換します。 |
| `ToZenBackslash` | 全角バックスラッシュ（`＼`）へ変換します。 |
| `ToHanYen` | 半角円記号（`¥`）へ変換します。 |
| `ToZenYen` | 全角円記号（`￥`）へ変換します。 |

### 2.12 `ZenHanSpecialConversionMode`

特殊文字（タブ・改行・連続スペース）の変換の方向です。

| 値 | 内容 |
| --- | --- |
| `None` | 変換しません。 |
| `Remove` | 該当する文字を除去します。 |
| `ToHanSpace` | 半角スペースへ変換します。 |
| `ToZenSpace` | 全角スペースへ変換します。 |

### 2.13 `ZenHanReplacementRule`

変換後に適用するユーザー定義の置換ルール（`record`）です。

| メンバー | 内容 |
| --- | --- |
| `ZenHanReplacementRule(string Search, string Replace, bool IsRegex = false)` | 置換元・置換先・正規表現かどうかを渡して生成します。 |
| `Search` / `Replace` / `IsRegex` | 置換元の文字列・置換先の文字列・正規表現として扱うかどうかです。 |
| `DefaultRegexMatchTimeout` | 正規表現に許す既定の一致判定時間（1 秒）です。 |
| `TryValidate(out string? errorMessage)` | ルールの空要素と正規表現を既定タイムアウトで検証します。 |
| `TryValidate(string? search, bool isRegex, out Exception? error)` | 正規表現パターンだけを既定タイムアウトで検証します（UI 固有の文言を持たない）。 |
| `TryValidate(string? search, string? replace, bool isRegex, out string? errorMessage)` | 置換ルール全体を既定タイムアウトで検証します。 |
| `ValidateRegexMatchTimeout(TimeSpan matchTimeout)` | タイムアウトが正の値であることを検証します。 |

- `Search` が空または null のルールは変換時に無視されます。
- `IsRegex` が true のルールのうち、パターンが不正なルールは無視して後続のルールを適用します。
- 正規表現パターンの検証は `ZenHanReplacementRule.TryValidate` が所有します。既定タイムアウトは `DefaultRegexMatchTimeout` が所有します。

## 3. 契約（利用者が守る・受け取る値）

- **`null` は受け付けません**（`ArgumentNullException`）。
- **変換は冪等ではありません**。 例: `ToHan` の後に `ToZenWithKatakana` を適用すると、元の文字と一致しない場合があります（半角カナは全角カタカナへ寄るため）。
- **`GetEntry` はキーが見つからない場合に例外を送出します**（`KeyNotFoundException`）。 存在が不確かな場合は `GetEntryList` を使います。
- **キーの区切りは `|`** です（例: `Ascii|Alphabet|Large|Ａ`）。
- **`ZenHanConversionEngine` は常に `ToNormalize` を適用してから変換します**（すべてのモードが `None` の場合も正規化だけを行います）。
- **`ZenHanConversionEngine` の置換ルールはモード変換と連続スペースの整形の後に定義順で適用します**。
- **`ZenHanConversionEngine` は `options` が null、または `options.ReplacementRules` が null の場合に `ArgumentNullException`、`RegexMatchTimeout` が正の値でない場合に `ArgumentOutOfRangeException` を送出します**。
- **ユーザー定義の不正な正規表現は例外にせず、そのルールを適用しないで処理を続けます**。

## 4. 使用例

```csharp
using EsUtil.Feature.ZenHan;

var pairs = ConvertPairs.FromForward(Define.GroupOf_Ascii_Alphabet_Large);
var han = pairs.Convert("ＡＢＣ");          // "ABC"

// 2 段の連鎖（全角英字 → 半角英字 → 大文字）
var chained = ConvertPairs.FromForward(Define.GroupOf_Ascii)
    .Chain(ConvertPairs.FromForward(Define.GroupOf_Ascii_Alphabet_Large));
```

```csharp
using EsUtil.Feature.ZenHan;

// モード設定に従う変換（数字・英字を半角、半角カナを全角カタカナ、連続スペースを 1 つへ）
var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
{
    NumberMode = ZenHanConversionMode.ToHan,
    AlphabetMode = ZenHanConversionMode.ToHan,
    KanaHanMode = ZenHanKanaConversionMode.ToZenKatakana,
    SymbolParenthesisMode = ZenHanConversionMode.ToHan,
    MultiSpaceMode = ZenHanSpecialConversionMode.ToHanSpace,
    ReplacementRules = [new ZenHanReplacementRule("旧", "新")],
});
var converted = engine.Convert("２０２４年ＡＢＣ（ｱｲｳ）  旧");   // "2024年ABC(アイウ) 新"
```

## 5. 制限事項

- **Unicode の正規化（NFKC など）は行いません**。 正規化が必要な場合は `string.Normalize` を併用してください。
- **変換の定義は CSV が単一所有します**。 定義を変えるときは `ConvertDefine.csv` を直して `Generated.tt` を再生成します（生成物もコミットします）。
- **`Define.GroupOf_*` の型名は CSV から機械的に作られます**（`_` を含みます）。 名前はデータに追随するため、識別子の命名規則の例外として扱います（[`.editorconfig`](../../../.editorconfig) のファイル スコープの抑止）。
- **ユーザー定義の正規表現が `RegexMatchTimeout` を超えた場合は `RegexMatchTimeoutException` を送出します**（パターンの暴走を止めるため）。
