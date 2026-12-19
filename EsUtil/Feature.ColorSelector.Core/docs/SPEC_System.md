# EsUtil.Feature.ColorSelector.Core システム仕様書

## 目次 <!-- omit from toc -->

- [1. システム概要](#1-システム概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
  - [3.1 層と依存方向](#31-層と依存方向)
  - [3.2 データフロー](#32-データフロー)
- [4. コンポーネント構成](#4-コンポーネント構成)
- [5. 依存関係](#5-依存関係)
- [6. 例外処理ポリシー](#6-例外処理ポリシー)
- [7. テスト方針](#7-テスト方針)

---

## 1. システム概要

`EsUtil.Feature.ColorSelector.Core` は、色選択コントロール（`EsUtil.Ui.<UI>.ColorSelector`）が共有する UI 非依存の計算層と提示層です。 色名・色文字列の規則は `EsUtil.Platform.Core` の `Palette` が単一所有し、本アセンブリは一覧のタブ構成・表示テキスト・ツールチップ・入力の評価・適用計画・レイアウト計算・設定タブのドラッグ状態・ピッカーのログ状態を単一所有します。

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| 言語 | C# 14（.NET 10） |
| ターゲット フレームワーク | `net10.0-windows10.0.17763.0` |
| AOT | `IsAotCompatible=true` |
| 依存 | `EsUtil.Platform.Core` |
| テスト | xUnit v3 + Microsoft Testing Platform |

## 3. アーキテクチャ

### 3.1 層と依存方向

```mermaid
flowchart LR
    UI["EsUtil.Ui.UI.ColorSelector（UI 層）"] --> CS["EsUtil.Feature.ColorSelector.Core<br/>Presenter（提示） / Core（計算）"]
    CS --> PC["EsUtil.Platform.Core<br/>Palette（色名・色文字列・検証）"]
```

- **公開面（`src/` 直下、名前空間 `EsUtil.Feature.ColorSelector`）**: ファサードの `ColorSelectorPresenter` と、そのメンバーに現れる型（`ColorSelectorItem` / `ColorSelectorTabSpec` / `ColorSelectorTabOptions` / `ColorSelectorInputEvaluation` / `ColorSelectorViewModeChange` / `ColorSelectorApplyPlan` / `ColorSelectorCustomTab` / `ColorSelectorCustomColor`）。
- **Presenter（提示、`src/Presenter/<カテゴリ>/`）**: ファサードが組み立てる提示層の型。 テーマの色の共通カタログと項目化（`src/Presenter/Theme` の `ColorSelectorThemeColors` / `ColorSelectorThemeColor`）。
- **Core（計算、`src/Core/<カテゴリ>/`）**: 状態を持たないレイアウト計算と寸法の既定値（`src/Core/Layout` の `ColorSelectorLayoutMath` / `ColorSelectorMetrics`）、タブの表示・並び順の利用者設定と識別子（`src/Core/Tabs` の `ColorSelectorTabSettings` / `ColorSelectorTabSetting` / `ColorSelectorTabSettingsChange` / `ColorSelectorTabKeys`）、`Tag` ごとの共有ストアと 1 コントロール分のセッション（`src/Core/Tabs` の `ColorSelectorTabSettingsStore` / `ColorSelectorTabSettingsSession`）、設定タブのドラッグ セッション（`src/Core/Tabs` の `ColorSelectorTabReorderSession` / `ColorSelectorTabReorderMove`）、ピッカーのログ セッション（`src/Core/Picker` の `ColorSelectorPickerLogSession`）。
- **Core → Presenter の参照禁止**: 計算層の型は提示層の名前空間・型を参照しません（`.github/verify/verify.ps1` が検査します）。
- **UI 層が持つもの**: テーマの色の解決（UI フレームワークのテーマ API）、文字の実寸計測、要素の組み立て・描画・入力処理（設定タブのチェック ボックス・ポインター キャプチャ・行の付け替えを含む）・ログの出力・公開イベント。

### 3.2 データフロー

1. UI がテーマの色をフレームワークのテーマから解決し、`ColorSelectorThemeColor` の並びを作る。
2. `ColorSelectorThemeColors.CreateItems` が一覧の項目へ変換する。
3. `ColorSelectorPresenter.CreateTabs` が表示の設定・表示モード・並び順・カスタム タブから利用可能なタブ定義を作る。
4. `ColorSelectorTabSettings` が利用可能なタブへ、API の基準の並び順と利用者の表示・非表示・並び順（`Tag` があれば `ColorSelectorTabSettingsStore` の共有設定、無ければインスタンス固有の設定）を当てはめ、一覧に出すタブを決める（設定タブには利用可能なタブをすべて並べる）。 利用者は共有設定をストアへ書き込み、同じ `Tag` の他のコントロールへ通知される。
5. UI はタブ定義に従って要素を組み立て、`ColorSelectorLayoutMath` で幅（右端の設定ボタンの幅とタブごとの内容幅を含む）・格子の寸法を計算する。
6. 入力欄の色名表示は、表示中のタブを左から順に `ColorSelectorPresenter.ResolveDisplayName` で探し、最初に一致した 1 つの色名だけを使う（ツールチップは同じ色を定義する複数のタブの色名を列挙する）。
7. 色を確定すると、`ColorSelectorPresenter.Plan*` が返す `ColorSelectorApplyPlan` に従って UI が値を反映し、イベントを発火する。 設定タブのドラッグ並び替えは `ColorSelectorTabReorderSession`、ピッカーのログ状態は `ColorSelectorPickerLogSession` が扱う。

## 4. コンポーネント構成

| 型 | 層 | 役割 |
| --- | --- | --- |
| `ColorSelectorPresenter` | Presenter | タブ・項目・表示テキスト・ツールチップ・色の一致判定・入力の評価・テーマの色の解決・タブ検索・表示モード切替の計画・適用計画を解決するファサード |
| `ColorSelectorLayoutMath` | Core | タブの幅・最低幅・格子の寸法・表示範囲・一覧の内容幅の集計・設定タブのドラッグ移動先・展開ボタンの純粋計算 |
| `ColorSelectorThemeColors` | Presenter（`src/Presenter/Theme`） | テーマの色の共通カタログと項目化 |
| `ColorSelectorMetrics` | Core（`src/Core/Layout`） | 3 UI で共有する寸法の既定値 |
| `ColorSelectorTabSpec` / `ColorSelectorItem` / `ColorSelectorCategory` | Presenter | 一覧のタブと項目のデータ（表示モードの切替可否と現在モードの解決を含む） |
| `ColorSelectorTabOptions` / `ColorSelectorViewModeChange` | Presenter | タブを作る設定の束と、表示モード切替の計画 |
| `ColorSelectorInputEvaluation` | Presenter | 入力の正規化結果と検証状態 |
| `ColorSelectorCustomTab` / `ColorSelectorCustomColor` | Core | 利用者が追加するタブと色の入力型 |
| `ColorSelectorThemeColor` | Presenter（`src/Presenter/Theme`） | UI が解決したテーマの色 |
| `ColorSelectorApplyPlan` | Core | 色を確定したときの適用の計画 |
| `ColorSelectorTabSettings` / `ColorSelectorTabSetting` | Core | タブの表示・非表示と並び順の利用者設定（正規化・表示切替・並べ替え・表示するタブの抽出） |
| `ColorSelectorTabSettingsChange` | Core | タブ設定の変更結果（適用後の生の設定と、ログに出す変更前後の表示） |
| `ColorSelectorTabSettingsSession` | Core | コントロール 1 つ分のタブ設定（インスタンス固有の設定・共有設定の購読・変更の適用） |
| `ColorSelectorTabReorderSession` / `ColorSelectorTabReorderMove` | Core | 設定タブの行のドラッグ状態（押下・しきい値・移動先・確定・取消）と移動結果 |
| `ColorSelectorPickerLogSession` | Core | ピッカーの操作中のログ抑止と、閉じたときの変更前後の色の取り出し |
| `ColorSelectorTabSettingsStore` | Core | 同じ `Tag` のコントロールで共有する設定のストア（取得・設定・弱参照の購読・通知・消去） |
| `ColorSelectorTabKeys` | Core | タブの識別子（`representative` / `named` / `theme` / `picker` / `custom:<題名>`） |

## 5. 依存関係

本アセンブリは `EsUtil.Platform.Core` だけを参照します（参照の許可範囲は `.github/依存関係.md`）。 コアから提示層への参照は持ちません（両層は同じアセンブリ内の型として配置します）。

## 6. 例外処理ポリシー

共通方針は `.github/例外処理規約.md` に従います。 公開メソッドは参照引数の `null` を `ArgumentNullException` で拒否します。 解析できない色文字列・空のタブは例外にせず、`null` または除外した結果として返します。

## 7. テスト方針

`tests/` の単体テストで、タブ構成・表示テキスト・ツールチップ・色の一致判定・適用計画・レイアウト計算・テーマの色の項目化を UI ランタイム無しで検証します。 UI 固有の要素・テーマの解決・イベントは各 UI の `tests/` / `uitests/` が検証します。
