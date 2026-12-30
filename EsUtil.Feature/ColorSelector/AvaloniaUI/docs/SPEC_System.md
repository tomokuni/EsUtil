# EsUtil.Feature.ColorSelector.AvaloniaUI システム仕様書

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
- [4. 例外処理ポリシー](#4-例外処理ポリシー)
- [5. コンポーネント構成](#5-コンポーネント構成)
- [6. 依存関係](#6-依存関係)

---

## 1. 概要

Avalonia UI の要素だけで色選択の UI を組み立て、**色名・色文字列の規則はコア（`EsUtil.Platform.Core` の `Palette`）へ委譲**します。 一覧のタブ構成・表示テキスト・ツールチップ・レイアウト計算は `EsUtil.Feature.ColorSelector.Core` が単一所有します。 これにより 3 つの UI 版が同じ入力と同じ保存値を共有します。

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| 言語 | C# 14（.NET 10） |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| UI | Avalonia 12.1 以降（`UserControl` / `ComboBox` / `Flyout` / `ColorView`） |
| ログ | `Microsoft.Extensions.Logging.Abstractions`（`LoggerMessage` ソース生成） |
| 色の規則 | `EsUtil.Platform.Core` の `Palette` |
| 一覧の構成と計算 | `EsUtil.Feature.ColorSelector.Core` |

## 3. アーキテクチャ

```mermaid
flowchart LR
    UI["ColorSelectorControl（Avalonia UI）"] --> FC["EsUtil.Feature.ColorSelector.Core<br/>Presenter（提示） / Core（計算）"]
    UI --> PC["EsUtil.Platform.Core<br/>Palette（色名・色文字列・検証）"]
    FC --> PC
```

- **UI 層が持つもの**: 標準のコンボボックス（枠・入力欄・展開ボタン）、その左へ重ねる**現在色の四角**（「■ + 色名」に見せる）、入力と状態の同期、`Flyout` によるタブ付きの一覧とカラーピッカー（`ColorView`）の別ポップアップ、タブの行の右端の歯車ボタンと設定タブ（チェック ボックスと行の左端のつまみのドラッグによる並び替え）、テーマの色の解決（Avalonia のテーマ資源とアクセント色）、文字の実寸計測、ツールチップ、`SelectedColorChanged` と `ColorApplied` の発火。
- **`EsUtil.Feature.ColorSelector.Core` が持つもの**: タブの構成（`ColorSelectorPresenter.CreateTabs`）、表示テキストとツールチップの整形、入力の評価（`EvaluateInput`）、適用の計画、レイアウト計算（`ColorSelectorLayoutMath`）、タブの表示・非表示と並び順の利用者設定（`ColorSelectorTabSettings`）と `TabSettingsGroup` ごとの共有（`ColorSelectorTabSettingsStore`）、設定タブのドラッグ セッション（`ColorSelectorTabReorderSession`）、ピッカーのログ セッション（`ColorSelectorPickerLogSession`）、テーマの色の共通カタログ（`ColorSelectorThemeColors`）。
- **`EsUtil.Platform.Core` が持つもの**: 受理する入力、保存値と表示の形式（`ColorTextFormat`）、色名の表（`ColorNames` / `RepresentativeColorPalette`）、並び順（`ColorSortMode`）、妥当性の判定（`ColorValidation`）。
- **API が指定する範囲と取得・設定**: 基準の並び順（`TabOrder`）、設定タブ（歯車ボタン）の表示（`ShowSettingsTab`）、ドラッグ並べ替えの許可（`CanReorderTabs`）を API が決め、利用者はその範囲の中でだけ設定できる。 API は `TabSettings` で利用可能なタブの表示・非表示と並び順の実効設定を取得・設定できる（設定はこのコントロールの利用可能なタブへ正規化して共有設定へ書き込む）。 同じ `TabSettingsGroup` のコントロールでは同じプロセス内で設定を共有し、`TabSettingsGroup` が null の場合はインスタンス固有。 永続化しない。

## 4. 例外処理ポリシー

共通方針は [`例外処理規約.md`](../../../../.github/例外処理規約.md) に従います。 無効な入力は例外ではなく検証状態（`HasValidationError` / `ValidationErrorMessage`）として扱い、フォーカス喪失時に最後の有効値へ戻します。 解釈できない色文字列はスウォッチを透明として安全に扱います。 `StringToBrushConverter` の `ConvertBack` は未サポートのため `NotSupportedException` を投げます。

## 5. コンポーネント構成

| 型 | 役割 |
| --- | --- |
| `ColorSelectorControl`（`ColorSelectorControl.axaml.cs`） | 公開 API（StyledProperty・イベント・検証状態）。 入力・一覧・ピッカーの 3 経路を `SelectedColor` へ集約する。 入力欄は標準の `ComboBox` で、展開ボタンの押下・`Alt+↓`・`F4` を自前で受けてタブ付きの `Flyout` を出す（標準の一覧は出さない）。 一覧のタブは `ColorSelectorPresenter.CreateTabs` で作り、歯車ボタンから設定タブを開く。 一覧の幅は `ColorSelectorLayoutMath.ResolvePopupWidth` が決め、`FlyoutPresenter` の `MaxWidth` を `double.PositiveInfinity` にして標準テーマの `FlyoutThemeMaxWidth` による上限を外す。「Picker」タブは一覧を閉じ、`ColorSelectorPickerFactory` が作る `ColorView` 入りの別 `Flyout` を開く。 テーマの色はテーマ資源とアクセント色から解決し、`ColorSelectorThemeColors.CreateItems` で項目化する。 |
| `ColorSelectorControl.axaml` | 見た目。 標準のコンボボックス（`PART_Combo`）と、入力欄の左へ重ねた現在色の四角（`PART_CurrentColorSwatch`）。 入力欄の文字を上下の中央にそろえるスタイルと、一覧の行のブラシ（`StringToBrushConverter`）のリソース定義。 |
| `ColorSelectorPickerFactory`（internal） | カラーピッカー（`ColorView`）を格納した `Flyout` の内容を構築する。 初期色は `SelectedColor` を `ColorString.TryParse` で解析（失敗時は白）。 `ColorView.ColorChanged` を保存値へ変換して即時反映し、タブ（スペクトル / パレット / 成分）の選択を覚える。 OK / キャンセルは表示しない。 |
| `StringToBrushConverter`（internal） | 色名・16 進コード（`{色}+{不透明度%}` も可）を `IBrush` へ変換する `IValueConverter`。 解釈できない値は `Brushes.Transparent`。 解析済みのブラシは容量つきで再利用する。 |
| `ColorSelectorLogMessage`（internal・`Logging/`） | `LoggerMessage` ソース生成によるログ定義（設定の変更・一覧を開く・ピッカーを開く・フォーカス喪失）。 |

## 6. 依存関係

`EsUtil.Feature.ColorSelector.Core`・`EsUtil.Platform.Core`・`EsUtil.Platform.AvaloniaUI` と Avalonia（`Avalonia.Controls.ColorPicker` を含む）、ログ抽象だけを参照します（参照の許可範囲は [`依存関係.md`](../../../../.github/依存関係.md)）。 コア（`EsUtil.Feature.ColorSelector.Core`）から提示層への参照は持ちません。
