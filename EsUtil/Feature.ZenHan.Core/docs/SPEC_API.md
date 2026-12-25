# EsUtil.Feature.ZenHan.Core API リファレンス

`EsUtil.Feature.ZenHan.Core` の公開 API です（名前空間は `EsUtil.Feature.ZenHan`）。

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `ZenHanConverter`（変換メソッド）](#21-zenhanconverter変換メソッド)
  - [2.2 `ZenHanConverterExtensions`（拡張メンバー）](#22-zenhanconverterextensions拡張メンバー)
  - [2.3 `ZenHanConversionEngine`（モード変換エンジン）](#23-zenhanconversionengineモード変換エンジン)
  - [2.4 `ZenHanConversionOptions`（変換のモード設定）](#24-zenhanconversionoptions変換のモード設定)
  - [2.5 `ZenHanConversionMode`](#25-zenhanconversionmode)
  - [2.6 `ZenHanKanaConversionMode`](#26-zenhankanaconversionmode)
  - [2.7 `ZenHanPunctuationMode`](#27-zenhanpunctuationmode)
  - [2.8 `ZenHanYenConversionMode`](#28-zenhanyenconversionmode)
  - [2.9 `ZenHanSpecialConversionMode`](#29-zenhanspecialconversionmode)
  - [2.10 `ZenHanReplacementRule`](#210-zenhanreplacementrule)
- [3. 契約（利用者が守る・受け取る値）](#3-契約利用者が守る受け取る値)
- [4. 使用例](#4-使用例)
- [5. 制限事項](#5-制限事項)

## 1. 前提条件

- **対象の文字**: 日本語（全角英数字・半角カナ・全角カナ・ひらがな・記号）です。 絵文字や結合文字の正規化は行いません。
- **文字列の正規化**: `ToNormalize` は特殊空白・各種ダッシュの統一と、分離した濁点・半濁点の合成だけを行います（Unicode の NFKC 正規化ではありません）。
- **スレッド**: 変換の定義と変換エンジンはスレッド セーフです。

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

### 2.3 `ZenHanConversionEngine`（モード変換エンジン）

モード設定に従って文字列を変換します。 正規化、変換ペアによる置換、連続スペースの整形、ユーザー定義の置換ルールを順に適用します。

| メンバー | 内容 |
| --- | --- |
| `ZenHanConversionEngine(ZenHanConversionOptions options)` | 変換設定を渡して生成します。 |
| `string Convert(string text)` | 設定に基づいて文字列を変換します。 |

### 2.4 `ZenHanConversionOptions`（変換のモード設定）

全角・半角・かな変換のモードとユーザー定義の置換ルールをまとめます。

| メンバー | 内容 |
| --- | --- |
| `Default` | すべてのモードを変換なしにした既定の設定。 |
| `NumberMode` / `AlphabetMode` / `KanaHanMode` / `KanaZenKatakanaMode` / `KanaZenHiraganaMode` | 数字・英字・かなの変換方向。 |
| `Symbol*Mode` / `Kana*Mode` / `Backslash*Mode` / `Yen*Mode` | 記号、かぎ括弧、円記号などの変換方向。 |
| `TabSpaceMode` / `NewlineMode` / `MultiSpaceMode` | タブ・改行・連続スペースの変換方法。 |
| `ReplacementRules` | 変換後に順に適用する置換ルール。 |
| `RegexMatchTimeout` | 正規表現の一致判定時間（既定は 1 秒）。 |

### 2.5 `ZenHanConversionMode`

| 値 | 内容 |
| --- | --- |
| `None` | 変換しません。 |
| `ToHan` | 全角文字を半角文字へ変換します。 |
| `ToZen` | 半角文字を全角文字へ変換します。 |

### 2.6 `ZenHanKanaConversionMode`

かな（半角カナ・全角カタカナ・全角ひらがな）の変換の方向です。

| 値 | 内容 |
| --- | --- |
| `None` | 変換しません。 |
| `ToHan` | 全角かなを半角カナへ変換します。 |
| `ToZenKatakana` | 半角カナ・全角ひらがなを全角カタカナへ変換します。 |
| `ToZenHiragana` | 半角カナ・全角カタカナを全角ひらがなへ変換します。 |

### 2.7 `ZenHanPunctuationMode`

かな約物（長音記号・読点・句点）の変換の方向です。

| 値 | 内容 |
| --- | --- |
| `None` | 変換しません。 |
| `ToHan` | 全角を半角へ変換します。 |
| `ToZen` | 半角を全角へ変換します。 |
| `ToAscii` | 対応する ASCII 文字へ変換します（例: ー → -）。 |

### 2.8 `ZenHanYenConversionMode`

バックスラッシュ・円記号の変換先です。

| 値 | 内容 |
| --- | --- |
| `None` | 変換しません。 |
| `ToHanBackslash` | 半角バックスラッシュ（`\`）へ変換します。 |
| `ToZenBackslash` | 全角バックスラッシュ（`＼`）へ変換します。 |
| `ToHanYen` | 半角円記号（`¥`）へ変換します。 |
| `ToZenYen` | 全角円記号（`￥`）へ変換します。 |

### 2.9 `ZenHanSpecialConversionMode`

特殊文字（タブ・改行・連続スペース）の変換の方向です。

| 値 | 内容 |
| --- | --- |
| `None` | 変換しません。 |
| `Remove` | 該当する文字を除去します。 |
| `ToHanSpace` | 半角スペースへ変換します。 |
| `ToZenSpace` | 全角スペースへ変換します。 |

### 2.10 `ZenHanReplacementRule`

変換後に適用するユーザー定義の置換ルール（`readonly record struct`）です。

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

- **`ZenHanConversionEngine` は常に `ToNormalize` を適用してから変換します**（すべてのモードが `None` の場合も正規化だけを行います）。
- **`ZenHanConversionEngine` の置換ルールはモード変換と連続スペースの整形の後に定義順で適用します**。
- **`ZenHanConversionEngine` は `options` が null、または `options.ReplacementRules` が null の場合に `ArgumentNullException`、`RegexMatchTimeout` が正の値でない場合に `ArgumentOutOfRangeException` を送出します**。
- **ユーザー定義の不正な正規表現は例外にせず、そのルールを適用しないで処理を続けます**。

## 4. 使用例

```csharp
using EsUtil.Feature.ZenHan;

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

- **ユーザー定義の正規表現が `RegexMatchTimeout` を超えた場合は `RegexMatchTimeoutException` を送出します**（パターンの暴走を止めるため）。
