# EsUtil.Feature.StyledText.WinUI3 システム仕様書

## 目次

- [1. 概要](#1-概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
- [4. コンポーネント](#4-コンポーネント)
- [5. 依存関係](#5-依存関係)
- [6. 例外処理ポリシー](#6-例外処理ポリシー)

## 1. 概要

| 項目 | 内容 |
| --- | --- |
| 目的 | 書式付きの本文を、入力欄を重ねずにその場で表示・編集する |
| 対象 UI | WinUI3 |
| 座標 | 元画像ピクセル（`SourceToClientScaling` で DIP へ写す） |
| 文字位置 | 本文の先頭からの文字数（移動・削除は書記素クラスタの境界） |

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 参照 | `EsUtil.Feature.StyledText.Core` / `EsUtil.Platform.Core` / `EsUtil.Platform.WinUI3`（色の変換とブラシのキャッシュ） / `EsUtil.Feature.ColorSelector.WinUI3`（書式バーの色の選択） |
| 描画 | XAML の TextBlock |
| テスト | なし（本文の規則は `EsUtil.Feature.StyledText.Core` のテストが検証する） |

## 3. アーキテクチャ

- **規則は本コントロールが使う機能アセンブリ（`EsUtil.Feature.StyledText.Core`）が単一所有します**: 折り返しと行の配置は `TextLayout`、行と文字位置の対応は `TextLineIndex` / `TextLineLayout`、書記素クラスタは `TextCursor`、本文の値と編集の状態は `TextEditor`（状態は `TextEditState`）、キーの割り当ては `TextEditKeyMap` です。
- **本コントロールはフレームワーク固有の配線だけを行います**: 描画・入力イベント・IME・クリップボード・フォーカス。
- **本文の値と編集の状態はコアの `TextEditor` が単一所有します**: コントロールは値と状態の写しを持たず、編集の結果は新しい `RichText` として `RichTextValue` へ書き戻します。

## 4. コンポーネント

| コンポーネント | 責務 |
| --- | --- |
| `StyledTextControl` | 本文の描画・入力の受付・API の公開（IME の配線は部分クラスへ分ける） |
| `RichTextPainter`（内部） | XAML のテキスト エンジンで実寸を測る（公開の `TextMeasurer` の既定） |
| `StyledTextFormatBarControls`（内部） | 書式バーの行の部品（数値・選択肢・装飾の切り替え） |

**ログ**: 定義は本アセンブリではなくコアの `TextLogMessage` が単一所有します（接頭辞 `[StyledText]`）。 コントロールの `Logger` / `LogPrefix` は編集器（`TextEditor`）へ渡し、生成と設定の変更をコントロールが、編集・選択・クリップボード操作をコアが記録します。

## 5. 依存関係

| 方向 | 内容 |
| --- | --- |
| 許可 | 本アセンブリ → `EsUtil.Feature.StyledText.Core` / `EsUtil.Platform.Core` / `EsUtil.Platform.WinUI3`（色の変換とブラシのキャッシュ） / `EsUtil.Feature.ColorSelector.WinUI3` |
| 許可 | 注釈の UI 層（同一 UI の別コントロール）→ 本アセンブリ |
| 禁止 | 本アセンブリ → 注釈の機能（特定の機能の語彙に依存しない） |

規則の所有者は [`.github/依存関係.md`](../../../../.github/依存関係.md) です。

## 6. 例外処理ポリシー

| 場面 | 扱い |
| --- | --- |
| 引数が null | `ArgumentNullException`（公開メソッドの入口で 1 回だけ検証する） |
| 文字位置が範囲外 | 例外にしない（本文の範囲・クラスタの境界へ丸める） |
| 大きさが 0 | 何も描かない（レイアウト前の状態は正常） |
| クリップボードが使えない | 何もしない（環境によっては取得できない） |

共通方針は [`.github/例外処理規約.md`](../../../../.github/例外処理規約.md) が所有します。
