# EsUtil.Feature.ColorSelector.MewUI システム仕様書

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
- [4. 例外処理ポリシー](#4-例外処理ポリシー)
- [5. コンポーネント構成](#5-コンポーネント構成)
- [6. 依存関係](#6-依存関係)

---

## 1. 概要

MewUI の要素だけで色選択の UI を組み立て、**色名・色文字列の規則はコア（`EsUtil.Platform.Core` の `Palette`）へ委譲**します。 これにより 3 つの UI 版が同じ入力と同じ保存値を共有します。

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| 言語 | C# 14（.NET 10） |
| UI | MewUI 0.23.0（`Grid` / `ComboBox` / `TextBox` / `Button` / `ToggleButton` / `ListBox` / `UniformGrid` / `Popup` / `ColorPicker`） |
| ログ | `Microsoft.Extensions.Logging.Abstractions`（`LoggerMessage` ソース生成） |
| 色の規則 | `EsUtil.Feature.ColorSelector.Core`（一覧の構成・計算）と `EsUtil.Platform.Core` の `Palette` |

## 3. アーキテクチャ

```mermaid
graph TD
  UI["ColorSelectorControl（MewUI）"] --> FC["EsUtil.Feature.ColorSelector.Core（一覧の構成・表示テキスト・レイアウト計算）"]
  UI --> Core["Palette（Platform.Core）"]
  UI --> Mew["MewUI の要素（ComboBox / TextBox / ToggleButton / ListBox / UniformGrid / Popup / ColorPicker）"]
  FC --> Core
  Core --> Names["ColorNames（Windows 標準の色名）"]
  Core --> Str["ColorString（解析・整形）"]
  Core --> Val["ColorValidation（妥当性）"]
```

- **UI 層が持つもの**: 標準のコンボボックス（枠と展開ボタン）と、その文字の位置へ重ねるテキスト入力（編集可の代替）、入力欄の左の**現在色の四角**（「■ + 色名」に見せる）、入力と状態の同期、標準タブ（代表 / 色名 / テーマ / Picker）とカスタム タブを持つポップアップとピッカーの開閉、タブの行の右端の歯車ボタンと設定タブ（タブごとのチェック ボックスと、行の左端のつまみのドラッグによる並び替え）、ツールチップ、テーマの色の解決（MewUI のパレット）、`SelectedColorChanged` と `ColorApplied`（一覧・ピッカーで確定したとき）の発火、一覧のタブの構成（表示の設定と `CustomTabs` から作り直す）と並べ方（列数 0 の一覧 / 1 以上の ■ の格子）・幅の決定。
- **`EsUtil.Feature.ColorSelector.Core` が持つもの**: 一覧のタブ構成（`ColorSelectorPresenter.CreateTabs`）、表示テキストとツールチップの整形、入力の評価（`EvaluateInput`）、適用の計画（`PlanItemSelection` / `PlanPickerRealtimeSelection`）、一覧の幅の計算（`ColorSelectorLayoutMath.ResolvePopupWidth`）、タブの表示・非表示と並び順の利用者設定（`ColorSelectorTabSettings`）と `TabSettingsGroup` ごとの共有（`ColorSelectorTabSettingsStore`）。
- **`EsUtil.Platform.Core` が持つもの**: 受理する入力、保存値と表示の形式（`ColorTextFormat`）、色名の表、並び順、妥当性の判定。
- **API が指定する範囲と取得・設定**: 基準の並び順（`TabOrder`）、設定タブ（歯車ボタン）の表示（`ShowSettingsTab`）、ドラッグ並べ替えの許可（`CanReorderTabs`）を API が決め、利用者はその範囲の中でだけ設定できる。 API は `TabSettings` で利用可能なタブの表示・非表示と並び順の実効設定を取得・設定できる（設定はこのコントロールの利用可能なタブへ正規化して共有設定へ書き込む）。 同じ `TabSettingsGroup` のコントロールでは同じプロセス内で設定を共有し、`TabSettingsGroup` が null の場合はインスタンス固有。 永続化しない。

## 4. 例外処理ポリシー

共通方針は [`例外処理規約.md`](../../../../.github/例外処理規約.md) に従います。 本プロジェクト固有の扱いはありません（無効な入力は例外ではなく検証状態として扱います）。

## 5. コンポーネント構成

| 型 | 役割 |
| --- | --- |
| `ColorSelectorControl` | 公開 API。 入力・一覧・ピッカーの 3 経路を `SelectedColor` へ集約する。 **入力欄は標準の `ComboBox`**（枠と展開ボタン）と、その文字の位置へ重ねた `TextBox`（編集可の代替）で成り、**展開ボタン（右端 30 DIP）の押下と Alt+↓ / F4 を自前で受けて**標準の一覧の代わりにタブ付きの `Popup`（MewUI の `Popup`。 標準の影が付き、外側の押下とフォーカスの移動で閉じる）を直接出す（開いてから閉じる方式は使わない）。 標準タブは「代表 / 色名 / テーマ / Picker」、カスタム タブは先頭へ複数追加できる。 一覧のタブは表示の設定と `CustomTabs` から `CreateTabs` で作り、`RefreshList` のたびに `ToggleButton` と**中身の入れ物**を作り直し、中身は `ApplyTab` が最初に表示するときに作る（開いていないカラーピッカーのタブを生成しない）。 タブごとに中身の高さが違うため、`ApplyTab` は開いている一覧の大きさを測り直す。 タブの中身は「色スウォッチ + 色名」の `ListBox` と、■ の格子（行ごとの指定が無いときは `Columns` 列に並べる `UniformGrid`、行ごとの指定があるときは系統ごとの行で改行して並べる縦の `StackPanel`。 スクロールしない）。 「Picker」タブは MewUI の `ColorPicker` がドロップダウンのため、一覧を閉じてから枠線・背景を持つ 1×1 のピッカーを開く（ドロップダウン外をクリックして閉じても一覧は再表示しない）。 入力欄の色名は表示中のタブを左から順に探し、最初に一致した 1 つの色名だけを出す（ツールチップは一致する複数のタブの色名を列挙する）。 一覧の幅は `ResolveFlyoutWidth` が決め、コントロールの幅は一覧へ引き継がない。 表示中のタブへ一覧の幅を均等割りし、非表示タブ分を残りへ配分しない。 |
| `ColorSelectorCustomTab` | 利用者が追加するタブ（`Title` / `Colors` / `Columns`、または `Title` / `Rows`（行ごとのジャグ配列）。 `Rows` があれば行ごとに改行して格子で並べる）。 空の `Colors` は表示しない |
| `ColorSelectorCustomColor` | カスタム タブの 1 色（一覧に表示する名前と、選んだときに適用する色） |
| `ColorSelectorCategory`（コア） | 一覧の項目の分類（`Representative` / `Theme` / `Named` / `Custom`） |
| `ColorSelectorItem`（コア） | 一覧の 1 件（表示名・適用値・分類・テーマの識別子。 `ToolTipText` は `#AARRGGBB （表示色名+n%）` のツールチップ表記を返す） |
| `ColorSelectorTabSpec`（コア） | 一覧の 1 タブ（題名・識別子・列数・項目・カラーピッカーか・行ごとの項目 `Rows`。 `HasRows` / `GridColumns` / `GridRows` が格子の並びを決める。 表示の設定と中身から作り、空のタブは作らない） |
| `ColorSelectorLogMessage`（内部・`Logging/`） | 変更の記録（`設定: <設定名> <旧> → <新>`）。 `LoggerMessage` ソース生成によるログ定義 |

## 6. 依存関係

`EsUtil.Feature.ColorSelector.Core`・`EsUtil.Platform.Core`・`EsUtil.Platform.MewUI` と MewUI、ログ抽象だけを参照します（参照の許可範囲は [`依存関係.md`](../../../../.github/依存関係.md)）。
