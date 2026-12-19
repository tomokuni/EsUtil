# EsUtil.Ui.AvaloniaUI.ColorSelector システム仕様書

## 目次 <!-- omit from toc -->

- [1. システム概要](#1-システム概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
  - [3.1 レイヤー構造](#31-レイヤー構造)
  - [3.2 依存方向](#32-依存方向)
- [4. 例外処理ポリシー](#4-例外処理ポリシー)
  - [4.1 基本方針](#41-基本方針)
  - [4.2 本プロジェクト固有の例外処理](#42-本プロジェクト固有の例外処理)
- [5. コンポーネント図](#5-コンポーネント図)
- [6. コンポーネント一覧](#6-コンポーネント一覧)
  - [6.1 ColorSelectorControl](#61-colorselectorcontrol)
  - [6.2 ColorSelectorControl.axaml](#62-colorselectorcontrolaxaml)
  - [6.3 ColorSelectorCustomTab / ColorSelectorCustomColor / ColorSelectorTabSpec](#63-colorselectorcustomtab--colorselectorcustomcolor--colorselectortabspec)
  - [6.4 ColorEntry](#64-colorentry)
  - [6.5 ColorSortMode](#65-colorsortmode)
  - [6.6 StringToBrushConverter](#66-stringtobrushconverter)
  - [6.7 ColorString](#67-colorstring)
  - [6.8 入力欄の表記（`TextFormat`）](#68-入力欄の表記textformat)
  - [6.9 ColorValidator](#69-colorvalidator)
  - [6.10 入力欄（標準のコンボボックス + 現在色の四角）の構成](#610-入力欄標準のコンボボックス--現在色の四角の構成)
  - [6.11 ColorSelectorPickerFactory](#611-colorselectorpickerfactory)
- [7. 依存ルール](#7-依存ルール)
- [8. バリデーション状態遷移](#8-バリデーション状態遷移)
- [9. ライフサイクル](#9-ライフサイクル)
- [10. ログ](#10-ログ)
  - [10.1 LogLevel 設定ポリシー](#101-loglevel-設定ポリシー)
  - [10.2 ログ定義一覧](#102-ログ定義一覧)
- [11. テスト](#11-テスト)

---

## 1. システム概要

Avalonia UI の色選択コントロールです（.NET 10.0 / C# 14 / MVVM）。 色名・16 進コードの入力とカラーピッカー（`ColorView` の Flyout）を統合し、選択色のプレビューと検証を自己完結します。

本プロジェクト（`EsUtil.Ui.AvaloniaUI.ColorSelector`）は、このシステムのうち**色選択 UI**（色名 / 16進入力 + ドロップダウン + カラーピッカー）を担う再利用可能なコントロールです。 app の設定画面などから双方向バインディングで利用されます。

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| **プロジェクト** | `EsUtil.Ui.AvaloniaUI.ColorSelector` |
| **ルート名前空間** | `EsUtil.Ui.AvaloniaUI.ColorSelector` |
| **言語** | C# 14（.NET 10.0） |
| **UI フレームワーク** | Avalonia UI 12.1（UserControl / ComboBox / ColorView / Flyout） |
| **ターゲットフレームワーク** | net10.0-windows10.0.17763.0 |
| **ビルドツール** | MSBuild / .NET SDK 10.0 |
| **ログ** | Microsoft.Extensions.Logging.Abstractions（LoggerMessage ソース生成） |
| **テスト** | xUnit v3 + MTP / Avalonia ヘッドレス |
| **依存プロジェクト** | `EsUtil.Feature.ColorSelector.Core` / `EsUtil.Platform.Core`（Avalonia.Controls.ColorPicker の ColorView を利用） |

## 3. アーキテクチャ

### 3.1 レイヤー構造

```text
公開コントロール（ColorSelectorControl: ColorSelectorControl.axaml.cs）
  → 生成（ColorSelectorPickerFactory）
  → 検証（ColorValidator）
  → 対象（ColorEntry / ColorSortMode / ColorString / ColorTextFormat）
  → コンバーター（StringToBrushConverter）
```

### 3.2 依存方向

- 依存は**一方向の階層構造**（XAML → コントロール → 生成/検証 → 対象 / コンバーター）。
- 公開 API（StyledProperty・公開プロパティ）は `ColorSelectorControl.axaml.cs` に集約する。
- 関心事ごとに専用クラスへ委譲し、単一責任（SRP）と疎結合を維持する:
  - カラーピッカーのポップアップ内容構築: `ColorSelectorPickerFactory`（Simple Factory）
  - 色の妥当性検証: `ColorValidator`
- 状態管理はすべて StyledProperty（Avalonia プロパティシステム）に集約する。
- 対象ロジック（`ColorString` / `ColorEntry`）は UI 非依存（Avalonia.Media のみ）。
- 上位APへは双方向バインド（StyledProperty）と PropertyChanged のみで連携。

## 4. 例外処理ポリシー

### 4.1 基本方針

- ライブラリは例外を原則伝播し、上位 AP（app）で処理する。
- UI レイヤー（app）ではユーザー操作起因の例外を各ハンドラで catch し、UI の応答性を維持する。
- ログは LoggerMessage ソース生成（`EsUtil.Ui.AvaloniaUI/ColorSelector/src/Logging/ColorSelectorLogMessage.cs`）で出力する。 高頻度イベントは Debug / Trace、障害は Error で記録する。

### 4.2 本プロジェクト固有の例外処理

- 無効な色入力は例外にせず、バリデーション状態（`HasValidationError` / `ValidationErrorMessage`）で通知し、フォーカス喪失時に最終有効値へ復帰する。
- `StringToBrushConverter.ConvertBack` は未サポートのため `NotSupportedException` を投げる（双方向変換は行わない）。
- 解釈不能な色文字列は `Brushes.Transparent`（スウォッチ背景）として安全に扱う。

## 5. コンポーネント図

```mermaid
flowchart TB
    subgraph Host["上位AP（消費側）"]
        AP["上位AP<br/>SelectedColor 双方向バインド"]
    end
    subgraph CPC["EsUtil.Ui.AvaloniaUI.ColorSelector プロジェクト"]
        direction TB
        Ctl["ColorSelectorControl<br/>public sealed partial : UserControl<br/>（公開 API ＋ イベント処理 ＋ バリデーション状態）"]
        Xaml["ColorSelectorControl.axaml<br/>標準のコンボボックス + 現在色の四角"]
        Fac["ColorSelectorPickerFactory<br/>Simple Factory（カラーピッカー内容構築）"]
        Impl["内部実装<br/>ColorValidator / ColorEntry / ColorString / ColorTextFormat<br/>StringToBrushConverter / ColorSortMode"]
    end
    AP -->|"SelectedColor (TwoWay)"| Ctl
    AP -->|"ColorSortMode / HighlightBorderOnError"| Ctl
    Ctl -->|"HasValidationError / ValidationErrorMessage"| AP
    Xaml --> Ctl
    Ctl --> Fac
    Ctl --> Impl
    Fac --> Impl
```

## 6. コンポーネント一覧

### 6.1 ColorSelectorControl

- **分類**: 公開コントロール（`public sealed partial class : UserControl`）
- **責務**:
  - `SelectedColor`（色名/16進コード）の双方向バインド対応の保持（公開 API は ColorSelectorControl.axaml.cs に集約）
  - 入力バリデーション状態の管理（`UpdateValidationStatus`。 検証自体は `ColorValidator` に委譲）
  - **標準のコンボボックス**の入力を扱い、展開ボタンの押下を自前で受けて標準の一覧を出さず、タブ付きのフライアウトを出す
  - 一覧のポップアップの構築と並び順切替（`ColorSortMode`）
  - 一覧のタブの構成（`CreateTabs`。 既存タブの表示設定と `CustomTabs` から作り、空のタブは作らない）
  - タブの表示切替（`ShowCustomTabs` / `ShowRepresentativeTab` / `ShowThemeColorTab` / `ShowNamedColorTab` / `ShowPickerTab`）
  - **タブの表示・非表示と並び順の利用者設定**（タブの行の右端の歯車ボタン → 設定タブ。 タブごとのチェック ボックスと、行の左端のつまみのドラッグによる並び替え。 状態と正規化・並べ替えの規則はコアの `ColorSelectorTabSettings` が持つ。 同じ `Tag` のコントロールでは同じプロセス内で `ColorSelectorTabSettingsStore` を介して共有し、`Tag` が null の場合はインスタンス固有。 永続化しない）
  - **API が指定する範囲**: 基準の並び順（`TabOrder`）、設定タブ（歯車ボタン）の表示（`ShowSettingsTab`）、ドラッグ並べ替えの許可（`AllowTabReorder`）を API が決め、利用者はその範囲の中でだけ設定できる。 API が非表示にしたタブは利用者も表示できない。 利用者が並べ替えた後は利用者の並びが API の基準の並びより優先する
  - **表示中のタブの色名を入力欄へ出す**（`FormatTabDisplayText` / `ResolveDisplayName`。 表示中のタブを左から順に探し、最初に一致した 1 つの色名だけを表示する。 ツールチップは従来どおり `FormatColorToolTip` が一致する複数のタブの色名を列挙する）。 不透明度は `ColorString.FormatWithName` が決める（`+{n}%` があればその値、無ければアルファ）。
  - 設定タブのドラッグ状態（`ColorSelectorTabReorderSession`）と、タブ検索・初期タブ・表示モード切替の計画（`ColorSelectorPresenter`）をコアへ委譲する。 ピッカーのログ抑止と変更前後の色は `ColorSelectorPickerLogSession` が持つ。
  - 一覧の幅の決定（`ResolveFlyoutWidth`。 **コントロールの幅は一覧へ引き継がず**、一覧だけをタブの行と内容の広い方へ合わせる。 下限は格子 8 列分 = 256 DIP、上限なし。 FlyoutPresenter のテーマで `MaxWidth` を `double.PositiveInfinity` にして標準テーマの `FlyoutThemeMaxWidth` を外す）
  - 入力欄の文字と保存値の同期（`OnTextValueChanged`。 プログラムからの `Text` 変更でも発火させるため、`Text` プロパティの変更を購読する）
  - 無効入力の最終有効値復帰（`OnTextLostFocus`）
  - カラーピッカーの表示（「Picker」タブ → 一覧を閉じ、コンボボックスのドロップダウンと同じ枠線と地色を持つ別ポップアップへ `ColorSelectorPickerFactory.CreateContent` を表示。 色の変更をリアルタイム反映し、ポップアップ外で閉じても一覧は再表示しない。 OK / キャンセルは表示しない）
  - 入力欄の余白調整（`ApplyComboLayout`。 左へ現在色の四角の分を確保する）
  - 入力欄の左の**現在色の四角**（`UpdateCurrentColorSwatch`。 無効な入力の間は隠す）
  - 入力欄と一覧・格子の色のツールチップ（`#AARRGGBB （表示色名+n%）`。 入力欄は一致する色を定義するタブの表示色名を 「, 」区切りで列挙）
  - 一覧の選択状態（現在の色と同じカラーコード（不透明度を含む）の項目を選択状態の外観にする）
  - **色を確定したときの通知**（`ColorApplied`。 同じ色を選び直したときも発生させる）
  - バリデーション失敗時の枠線強調（`UpdateBorderValidationVisual`）
- **公開API**: `SelectedColor` / `ColorSortMode` / `TextFormat` / `HighlightBorderOnError` / `HasValidationError` / `ValidationErrorMessage` / `TextFontSize` / `ShowCustomTabs` / `ShowRepresentativeTab` / `RepresentativeViewMode` / `NamedViewMode` / `ShowThemeColorTab` / `ShowNamedColorTab` / `ShowPickerTab` / `ShowTabTitles` / `CustomTabs` / `ColorApplied` / `Logger` / `LogPrefix`（StyledProperty も同ファイルに定義）
- **構成**: 公開 API（StyledProperty・公開プロパティ）とイベント処理・バリデーション状態を保持し、関心事ごとに専用クラスへ委譲（単一責任・疎結合）
- **内部メソッド（internal）**: `UpdateValidationStatus`（テストからの検証用に公開）
- **依存**: ColorSelectorPickerFactory / ColorValidator / ColorEntry / ColorSortMode / ColorString / ColorTextFormat

### 6.2 ColorSelectorControl.axaml

- **分類**: UI レイアウト（XAML）
- **責務**:
  - **標準のコンボボックス**（`PART_Combo`）の配置（枠・入力欄・展開ボタンはコンボボックスが描く）
  - 入力欄の左の**現在色の四角**（`PART_CurrentColorSwatch`）の配置（入力欄の上へ重ねる。 押下は通す）
  - 入力欄の文字を上下の中央にそろえるスタイル（テーマの既定は上寄せで、四角と高さがずれて見える）
  - 一覧の行のブラシ（`StringToBrushConverter`）のリソース登録
- **依存**: ColorSelectorControl / StringToBrushConverter

### 6.3 ColorSelectorCustomTab / ColorSelectorCustomColor / ColorSelectorTabSpec

- **分類**: 公開レコード（カスタム タブの定義・1 色）と内部レコード（一覧のタブ 1 つ分の解決結果）
- **責務**:
  - `ColorSelectorCustomTab`: タブの題名と並べる色を持つ（利用者が `CustomTabs` へ指定する）
  - `ColorSelectorCustomColor`: 一覧に表示する名前と、選んだときに適用する色を持つ
  - `ColorSelectorTabSpec`: 題名・識別子・項目（`CreateTabs` が表示設定と中身から作る。 空のタブは作らない）
- **依存**: ColorSelectorControl（`CreateTabs` が作る）/ ColorSelectorItem

### 6.4 ColorEntry

- **分類**: 内部レコード（色名 + 色を表す文字列の組。 ドロップダウンの選択肢データ）
- **可視性**: `internal sealed record`（公開 API ではなく内部型。 外部から直接扱わない）
- **責務**:
  - 色の英語名・色名（`Color.TryParse` で解釈可能な文字列）の保持
  - 全色一覧の静的提供（`All` / `AllByHue`）
  - 色相順ソートキーの計算（`GetSortKey`）
- **特徴**: 色一覧は `ColorString.ColorNames`（`ColorString` が構築済みの辞書）を再利用する（リフレクション走査の重複排除・単一所有）。 `Value` パラメータには現在の実装では色名（= `Colors` のプロパティ名）が保持される
- **依存**: ColorString / Avalonia.Media

### 6.5 ColorSortMode

- **分類**: 公開 enum
- **責務**: ドロップダウンの並び順の指定（`ByName` / `ByHue`）
- **依存**: なし

### 6.6 StringToBrushConverter

- **分類**: 公開 IValueConverter（`public sealed class`）
- **責務**: 色名/16進コード → `IBrush`（スウォッチ背景）
- **特徴**: 解釈不能な値は `Brushes.Transparent`。 `ConvertBack` は `NotSupportedException`。 解析済み色のブラシはカラー選択で再利用され、容量管理は `ColorString.AddWithCapacityLimit` に委譲（単一所有）
- **依存**: Avalonia.Media / Avalonia.Data.Converters / ColorString

### 6.7 ColorString

- **分類**: 公開静的ユーティリティ（`public static class`）
- **責務**: 色文字列（色名 / #RRGGBB / #AARRGGBB / +% 形式）の解析・整形・正規化
- **特徴**:
  - 保存値は `ToArgbHex` で `#AARRGGBB`（アルファ先頭 8 桁）へ正規化
  - 画面表示は `ToDisplayText` / `Format` で `{色}+{不透明度%}` 形式へ整形（不透明度 100% は省略）
  - `TryParse` で両形式を受け付ける（色と不透明度の合成）
  - 色 → 色名 の逆引き辞書（ARGB 完全一致 / RGB 一致）を保持し、色名の検索に利用する
  - 容量管理は `AddWithCapacityLimit` ヘルパーに一元化（単一所有。 `StringToBrushConverter` のブラシキャッシュも委譲）
  - `Colors` のリフレクション列挙を単一所有し、`ColorEntry` が再利用する
- **依存**: Avalonia.Media

### 6.8 入力欄の表記（`TextFormat`）

- **分類**: 公開プロパティ（StyledProperty。 値はコアの `ColorTextFormat`）
- **責務**: 入力欄へ出す文字列の形を決める（色名 + 不透明度 / `#AARRGGBB`）
- **特徴**: 変換は `ColorString.ToText`（コア）が単一所有する。 保存値は表記に依らず常に `#AARRGGBB`（入力欄は編集できるため、表記と異なる形の入力も受理する）
- **依存**: EsUtil.Platform.Core.Palette（`ColorTextFormat` / `ColorString`）

### 6.9 ColorValidator

- **分類**: 内部静的ユーティリティ（`internal static class`）
- **責務**: 色文字列（色名 / #RRGGBB / #AARRGGBB / +% 形式）の妥当性検証（`IsValid`）
- **特徴**: 検証は `ColorString.TryParse` に一元委譲（解析ロジックの二重所有を排除）。 UI 非依存のため他プロジェクトでも流用可能
- **依存**: ColorString

### 6.10 入力欄（標準のコンボボックス + 現在色の四角）の構成

- **分類**: XAML のレイアウト
- **責務**: 標準のコンボボックス 1 つで入力欄と展開ボタンをまかない、その左に現在色の四角を重ねて「■ + 色名」に見せる
- **特徴**: 枠・文字・展開ボタンは**コンボボックスのテンプレートが描く**（似せて作り直さない）。 四角は重ねた `Border`（`IsHitTestVisible="False"`）で、入力欄の文字は**コンボボックスの左の余白**（`ApplyComboLayout`）で四角の右から始める。 文字は上下の中央にそろえる（テーマの既定は上寄せで、四角と高さがずれて見える。 XAML のスタイルで内側の `TextBox` の `VerticalContentAlignment` を `Center` にする）
- **依存**: ColorSelectorControl.axaml.cs

### 6.11 ColorSelectorPickerFactory

- **分類**: 内部静的ファクトリ（`internal static class`。 Simple Factory パターン）
- **責務**: カラーピッカー（ColorView）を格納した Flyout の構築と、色変更のリアルタイム反映
- **特徴**: 初期色は `SelectedColor` を `ColorString.TryParse` で解析（失敗時は白）。 `ColorView.ColorChanged` で `ColorString.ToArgbHex` に変換し、コールバック（`Action<string>`）経由で `SelectedColor`へ即時反映する。 OK / キャンセルは表示しない
- **依存**: ColorString / ColorPickerLog / Avalonia.Controls.ColorPicker（ColorView）

## 7. 依存ルール

- 依存方向は**一方向の階層構造**（XAML → コントロール → 生成/検証 → 対象/コンバーター）。
- 公開 API（StyledProperty・公開プロパティ）は `ColorSelectorControl.axaml.cs` に集約する。
- 関心事ごとの専用クラス（Factory / Validator）は internal とし、コントロールからのみ参照する（外部へは公開しない）。
- 依存は 1 方向のみ（コントロール → Factory/Validator → ColorString）。 双方向依存・循環参照は持たない。
- 状態管理はすべて StyledProperty（Avalonia プロパティシステム）に集約し、private フィールドは補助（`_lastValidColor`）のみ。
- 対象ロジック（`ColorString` / `ColorEntry`）は UI 非依存（Avalonia.Media のみ）。
- 上位APへは双方向バインド（StyledProperty）と PropertyChanged のみで連携。

## 8. バリデーション状態遷移

```mermaid
stateDiagram-v2
    [*] --> Valid: SelectedColor 有効
    Valid --> Empty: 空文字
    Valid --> Invalid: 無効な色コード
    Invalid --> Valid: 有効な色コード
    Invalid --> Valid: フォーカス喪失（最終有効値へ復帰）
    Empty --> Valid: 有効な色コード
    Empty --> Invalid: 無効な色コード
    Valid --> [*]
```

- `HasValidationError` / `ValidationErrorMessage` は `SelectedColor` の変更に応じて更新されます。

## 9. ライフサイクル

```mermaid
sequenceDiagram
    participant VM as ViewModel
    participant Ctl as ColorSelectorControl
    participant Cmb as ComboBox
    participant Fly as Flyout(ColorView)

    VM->>Ctl: SelectedColor 設定（TwoWay）
    Ctl->>Ctl: バリデーション判定・最終有効値更新
    Ctl-->>VM: HasValidationError / ValidationErrorMessage

    VM->>Ctl: ColorSortMode 変更
    Ctl->>Cmb: ItemsSource 切替（AllByHue / All）

    Ctl->>Cmb: テキスト入力・ドロップダウン選択
    Cmb-->>Ctl: SelectionChanged / LostFocus
    Ctl->>Ctl: バリデーション・復帰処理

    VM->>Ctl: カラーピッカー起動
    Ctl->>Fly: ShowAt（リアルタイム反映）
    Fly-->>Ctl: ColorChanged → SelectedColor 反映
    Ctl-->>VM: SelectedColor 更新（TwoWay）
```

## 10. ログ

ログ定義は `EsUtil.Ui.AvaloniaUI/ColorSelector/src/Logging/ColorSelectorLogMessage.cs`（internal・LoggerMessage ソース生成）に集約し、`ILogger` の拡張メソッドとして定義する。
各メソッドは `this ILogger` 第一引数で定義し、呼び出し側では logger 引数を省略する（例: `_log.LogSelectedColorChanged(old, new)`）。
ログ出力先の `ILogger` は公開プロパティ `Logger` で注入する（未設定時は `NullLogger` のため出力なし）。
出力先・レベル制御はホストアプリケーションが所有する（本クラスは定義のみ）。

### 10.1 LogLevel 設定ポリシー

トレースログは LogLevel.Trace に限定せず、「重要度 × 発生頻度」でレベルを使い分ける。

| LogLevel | 対象 | 本番での意図 |
| --- | --- | --- |
| `Error` | 例外・失敗（処理継続不可） | 常時出力し、障害を確実に残す |
| `Warning` | 異常だがフォールバックで継続 | 常時出力し、異常発生の痕跡を残す |
| `Information` | ユーザー操作の主要イベント（低頻度） | 常時出力し、操作手順の再現を可能にする |
| `Debug` | 操作イベントの詳細（色選択 / Flyout / 設定変更） | 障害時のみ有効化して解析 |
| `Trace` | 高頻度・極詳細（フォーカス喪失） | 特別な解析時のみ有効化 |

判断基準:

1. 例外・警告は常時残す（`Error` / `Warning`）
2. 操作の起点イベント（低頻度）は `Information`
3. マウス・キー等の操作イベント（中頻度）は `Debug`
4. 高頻度・極詳細は `Trace`
5. 設定変更（変更前後）は `Debug`

### 10.2 ログ定義一覧

| レベル | メソッド | 出力内容 |
| --- | --- | --- |
| `Information` | `ColorSelectorLogMessage.LogSettingChanged` | 設定値の変更（変更前後。 `SelectedColor`） |
| `Debug` | `ColorSelectorLogMessage.LogOpenList` | 一覧を開く（現在の選択色） |
| `Debug` | `ColorSelectorLogMessage.LogOpenPicker` | カラーピッカーを開く（現在の選択色） |
| `Trace` | `ColorSelectorLogMessage.LogLostFocus` | フォーカス喪失（色と有効性） |

## 11. テスト

`tests/` プロジェクト（xUnit v3 + MTP + Avalonia.Headless）で検証しています。

- 公開プロパティ・バリデーション・並び順切替
- イベントハンドラ（SelectionChanged / LostFocus / カラーピッカー）
- コンバーター・ColorEntry の全分岐
- 防御分岐（内部メソッド直接テスト）
