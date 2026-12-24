# EsUtil.Feature.ZenHan.Core システム仕様書

日本語テキストの全角・半角・かな・記号の変換を提供する層の内部仕様です。

## 目次 <!-- omit from toc -->

- [1. システム概要](#1-システム概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
  - [3.1 依存方向](#31-依存方向)
  - [3.2 変換の流れ](#32-変換の流れ)
- [4. コンポーネント構成](#4-コンポーネント構成)
- [5. 依存関係](#5-依存関係)
- [6. 例外処理ポリシー](#6-例外処理ポリシー)
- [7. テスト方針](#7-テスト方針)
- [8. 設計判断](#8-設計判断)

## 1. システム概要

**変換の定義（データ）と変換の手順（コード）を分けています**。 定義は `ConvertDefine.csv` が単一所有し、T4（`Generated.tt`）が C# の不変リスト（`Define.AllList`）と、カテゴリ・グループごとの集まり（`Define.GroupOf_*`）を生成します。

公開する変換は、定義の集まりを `ConvertPairs`（変換元 → 変換先の組）へ写し、文字列へ順に適用するだけです。 複合メソッド（`ToHan` / `ToZenWithKatakana` など）は「どの集まりを、どの順に適用するか」だけを持ちます。

カテゴリごとの変換方向や置換ルールを指定して変換する用途には、`ZenHanConversionOptions`（モードと置換ルールの設定）と `ZenHanConversionEngine`（変換の実行）を提供します。 エンジンは設定から変換ペアを組み立て、正規化・変換ペアによる置換・連続スペースの整形・ユーザー定義の置換ルールを順に適用します。

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（`extension` ブロック、`field` キーワード、コレクション式） |
| 生成 | T4（`Generated.tt`）。 生成物 `Generated.cs` はコミットする |
| データ | `ConvertDefine.csv`（UTF-8） |
| テスト | xUnit v3 + MTP（`tests/`） |
| Native AOT | `IsAotCompatible=true`（解析警告がないことをビルドで検査） |

## 3. アーキテクチャ

### 3.1 依存方向

```mermaid
flowchart TB
    CSV["ConvertDefine.csv<br/>（変換の定義）"]
    GEN["Generated.cs<br/>Define / GroupOf_*（T4 の生成物）"]
    REC["EntryRecord<br/>（1 件分の定義とキー）"]
    PAIRS["ConvertPairs<br/>（変換元 → 変換先の組）"]
    API["ZenHanConverter<br/>（複合メソッド）"]
    EXT["ZenHanConverterExtensions<br/>（拡張メンバー）"]
    ENUMS["変換モードの列挙型<br/>ZenHanConversionMode ほか"]
    OPT["ZenHanConversionOptions<br/>（モードと置換ルール）"]
    BLD["ConversionPairBuilder<br/>（モードから変換ペアを組み立てる）"]
    ENG["ZenHanConversionEngine<br/>（変換の実行）"]
    CSV --> GEN
    GEN --> REC
    REC --> PAIRS
    PAIRS --> API
    API --> EXT
    PAIRS --> BLD
    ENUMS --> OPT
    OPT --> BLD
    BLD --> ENG
    API --> ENG
    OPT --> ENG
```

依存は上から下への一方向です。 データ（CSV）が定義の所有者であり、コードはそれを写すだけです。

### 3.2 変換の流れ

```mermaid
sequenceDiagram
    participant U as 利用者
    participant C as ZenHanConverter
    participant P as ConvertPairs
    participant R as EntryRecord
    U->>C: ToHan(text)
    C->>C: ToNormalize(text)（前処理）
    C->>P: FromForward(Define.GroupOf_…)
    P->>R: 定義を引く（キャッシュ）
    P->>P: 変換元がすべて 1 文字なら文字の対応表、そうでなければ正規表現で置換
    P-->>C: 置換した文字列
    C-->>U: 変換後の文字列
```

**変換の適用方法は変換元の形で決まります**:

| 変換元 | 適用方法 | 理由 |
| --- | --- | --- |
| すべて 1 文字 | 文字の対応表（1 文字ずつ引いて置換） | 1 文字ずつ置き換えても結果が変わらない。 変換する文字が無ければ渡された文字列をそのまま返す |
| 2 文字以上を含む | 正規表現（変換元を `\|` で連結し、`RegexOptions.NonBacktracking` で照合） | かなと濁点の合成など、長い並びを優先する必要がある（1 文字ずつ置き換えると組み合わせを壊す） |

同一の変換元が複数ある場合は**初出の変換先**を使います。 正規表現は初回の変換時に 1 度だけ構築し、以降は同じインスタンスを使います。

**モード変換では、エンジンが設定から組み立てた変換ペアを使います**:

```mermaid
sequenceDiagram
    participant U as 利用者
    participant E as ZenHanConversionEngine
    participant B as ConversionPairBuilder
    participant P as ConvertPairs
    participant N as ZenHanConverter
    U->>E: Convert(text)
    E->>N: ToNormalize(text)
    E->>P: Convert(正規化した文字列)
    E->>E: 連続スペースの整形（MultiSpaceMode）
    E->>E: ユーザー定義の置換ルール（定義順）
    E-->>U: 変換後の文字列
    Note over E,B: 変換ペアは初回に ConversionPairBuilder.Build で生成し、以降は同じインスタンスを使う
```

連続する半角・全角スペースは `MultiSpaceMode` に従い、1 文字の半角スペース・全角スペースへまとめるか除去します。 ユーザー定義の置換ルールは通常の文字列置換と正規表現置換を定義順に適用し、不正な正規表現のルールは無視します。 正規表現パターンの検証は `ZenHanReplacementRule.TryValidate` が所有し、既定タイムアウトは `ZenHanReplacementRule.DefaultRegexMatchTimeout` が所有します。 正規表現はパターンごとに組み立てたインスタンスをキャッシュし、一致判定の時間は `ZenHanConversionOptions.RegexMatchTimeout` で制限します。

## 4. コンポーネント構成

```text
EsUtil/Feature.ZenHan.Core/
├── docs/
├── src/
│   ├── ZenHanConverter.cs
│   ├── ZenHanConverterExtensions.cs
│   ├── ZenHanConversionEngine.cs
│   ├── ZenHanConversionOptions.cs
│   ├── ZenHanConversionMode.cs
│   ├── ZenHanKanaConversionMode.cs
│   ├── ZenHanPunctuationMode.cs
│   ├── ZenHanYenConversionMode.cs
│   ├── ZenHanSpecialConversionMode.cs
│   ├── ZenHanReplacementRule.cs
│   ├── EsUtil/Feature.ZenHan.Core/src/Core/Internal/ConvertPairs.cs
│   ├── EsUtil/Feature.ZenHan.Core/src/Core/Internal/EntryRecord.cs
│   ├── EsUtil/Feature.ZenHan.Core/src/Core/Internal/Generated.cs（T4 の生成物。 コミットする）
│   ├── EsUtil/Feature.ZenHan.Core/src/Core/Internal/Generated.tt
│   ├── ConvertDefine.csv
│   └── Core/
│       └── Internal/
│           ├── ConversionPairBuilder.cs
│           └── Helper.cs
└── tests/
```

| コンポーネント | 所在 | 内容 |
| --- | --- | --- |
| 変換メソッド | `EsUtil/Feature.ZenHan.Core/src/ZenHanConverter.cs` | 複合メソッド（定義の集まりを順に適用する） |
| 拡張メンバー | `EsUtil/Feature.ZenHan.Core/src/ZenHanConverterExtensions.cs` | 文字列のインスタンス メソッドとして呼ぶ入口 |
| モード変換エンジン | `EsUtil/Feature.ZenHan.Core/src/ZenHanConversionEngine.cs` | モード設定に従う変換の実行（正規化・ペア置換・連続スペース整形・置換ルール適用）と変換ペアのキャッシュ |
| 変換設定 | `EsUtil/Feature.ZenHan.Core/src/ZenHanConversionOptions.cs` | カテゴリ別の変換方向・置換ルール・正規表現タイムアウトの保持 |
| 変換モード | `EsUtil/Feature.ZenHan.Core/src/ZenHanConversionMode.cs` ほか | 文字種別ごとの変換方向の列挙型（`ZenHanConversionMode` / `ZenHanKanaConversionMode` / `ZenHanPunctuationMode` / `ZenHanYenConversionMode` / `ZenHanSpecialConversionMode`） |
| 置換ルール | `EsUtil/Feature.ZenHan.Core/src/ZenHanReplacementRule.cs` | ユーザー定義の置換ルール（置換元・置換先・正規表現かどうか・既定タイムアウト・検証入口） |
| 変換ペアの組み立て | `EsUtil/Feature.ZenHan.Core/src/Core/Internal/ConversionPairBuilder.cs` | モード設定から `ConvertPairs` を組み立てる（内部） |
| 変換ペア（内部） | `EsUtil/Feature.ZenHan.Core/src/Core/Internal/ConvertPairs.cs` | 変換ペアの集合（キャッシュ付き） |
| 定義（内部） | `EsUtil/Feature.ZenHan.Core/src/Core/Internal/EntryRecord.cs` | 1 件分の定義・キーによる取得・キャッシュ |
| 補助 | `EsUtil/Feature.ZenHan.Core/src/Core/Internal/Helper.cs` | `U+XXXX` 表記の復号（内部） |
| 生成物 | `EsUtil/Feature.ZenHan.Core/src/Core/Internal/Generated.cs` | CSV から生成した定義の一覧と集まり |
| 定義のデータ | `EsUtil/Feature.ZenHan.Core/src/ConvertDefine.csv` | 変換の定義（単一所有） |

## 5. 依存関係

- **EsUtil のパッケージを参照しません**。 外部の NuGet パッケージも参照しません（`System.Collections.Immutable` は .NET に含まれます）。
- **利用側**: 特定のアプリに依存しません（テキスト処理の汎用ライブラリ）。
- 許可範囲の規則は [`.github/依存関係.md`](../../../.github/依存関係.md)。

## 6. 例外処理ポリシー

| 状況 | 例外 |
| --- | --- |
| `null` の文字列を渡した | `ArgumentNullException` |
| 存在しないキーで `GetEntry` を呼んだ | `KeyNotFoundException` |
| キーの形式が不正 | `KeyNotFoundException`（メッセージに形式を示す） |
| `ZenHanConversionEngine` の `options` が `null` | `ArgumentNullException` |
| `ZenHanConversionOptions.ReplacementRules` が `null` | `ArgumentNullException` |
| `ZenHanConversionOptions.RegexMatchTimeout` が 0 以下 | `ArgumentOutOfRangeException` |
| ユーザー定義の正規表現が不正 | 例外にせず、そのルールを適用しないで処理を続ける |
| ユーザー定義の正規表現がタイムアウト | `RegexMatchTimeoutException` |

変換の失敗（対象外の文字）は**例外にせず、そのまま返します**（部分的な変換を許すため）。

## 7. テスト方針

- **変換メソッドごとの代表例**（全角・半角・カナ・記号・空白・ダッシュ）を検証します。
- **モード変換**（数字・英字・記号・かな・かな記号・かな約物・円記号/バックスラッシュ・タブ/改行・連続スペース）のカテゴリごとの変換、置換ルール（通常・正規表現・不正なパターンの無視）、変換ペアのキャッシュ、不正な引数の例外を検証します。
- **定義の生成**（CSV の件数と先頭エントリの一致）を検証します。
- **キーによる取得**（階層ごとの `GetEntryKey` と `GetEntry`）と、存在しないキーの例外を検証します。
- **連鎖変換**（`Chain` / `ChainMerge`）の組み合わせを検証します。

## 8. 設計判断

- **定義を CSV に置く**: 変換の追加・修正をコードの変更なしで行えるようにするためです。 生成物もコミットし、T4 を実行できない環境でもビルドできるようにしています。
- **名前空間は `EsUtil.Feature.ZenHan`、アセンブリ名は `EsUtil.Feature.ZenHan.Core`**: 型名（`ZenHanConverter`）をそのままパッケージ名にすると名前空間のセグメントと一致し、配下から型を参照できなくなる（`MA0049`。 `CS0118`）。 そのためパッケージ名は機能名、型名は実装の名前にしています。 層の接尾辞 `.Core` はアセンブリ名だけに付け、名前空間には付けません（`EsUtil.Feature.Loupe.Core` と同じ）。
- **置換は長い変換元から**: 1 文字ずつ置換すると「きゃ」のような 2 文字の定義が壊れるためです。
- **モード設定を変換エンジンから分離する**: `ZenHanConversionOptions` を利用側の設定モデルから独立させることで、特定のアプリに依存せず、カテゴリごとの変換方向を写して再利用できます。 エンジンは設定から変換ペアを組み立て、同じ設定では同じ `ConvertPairs` を使い回します。
- **モード変換の順序を固定する**: 正規化・変換ペアによる置換・連続スペースの整形・ユーザー定義の置換ルールの順に適用します。 置換ルールは変換後の文字列へ定義順に適用するため、モード変換の結果をさらに置き換えられます。
- **生成物の識別子はデータに従う**: `GroupOf_Ascii_Alphabet_Large` のような名前は CSV から機械的に作られます。 命名規則の例外として扱い、ファイル スコープで解析を無効にしています（[`.editorconfig`](../../../.editorconfig)）。
