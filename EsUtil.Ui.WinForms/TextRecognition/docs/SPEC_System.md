# EsUtil.Ui.WinForms.TextRecognition システム仕様書

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
- [4. コンポーネント](#4-コンポーネント)
- [5. 依存関係](#5-依存関係)
- [6. 例外処理ポリシー](#6-例外処理ポリシー)

---

## 1. 概要

文字認識の描画計画（`EsUtil.Feature.TextRecognition.Core`）を WinForms の描画 API で表示するコントロールです。
**計算・判断・文言を持たず**、計画の矩形を塗り文字を描くことだけを行います。

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| UI | WinForms |
| Native AOT | 対応（`IsAotCompatible`） |

## 3. アーキテクチャ

```mermaid
flowchart LR
    CORE["EsUtil.Feature.TextRecognition.Core<br/>TextRecognitionPresenter / TextRecognitionDrawPlan / TextRecognitionAppearance"]
    UI["EsUtil.Ui.WinForms.TextRecognition<br/>TextRecognitionControl"]
    HOST["ホスト（アプリ）"]
    HOST -->|Factory・画像・表示矩形を渡す| UI
    CORE -->|計画・選択を解決する| UI
```

**認識と表示の判断は本コントロールが行います**: ホストは `Factory`（エンジンの生成）・画像・表示矩形を渡すだけです。
エンジンの実装は本アセンブリが作らず（`ITextRecognizerFactory` をホストが渡す）、判断と計算は `EsUtil.Feature.TextRecognition.Core` が持ちます。

## 4. コンポーネント

| 型 | 層 | 内容 |
| --- | --- | --- |
| `TextRecognitionControl` | UI | 認識の指示（`RecognizeAsync`）と結果の表示・選択・文字列の取得をまとめる。 計画の矩形・文字を描き、マウスのドラッグ・ダブルクリック・右クリック・Ctrl+C を受けて提示層へ選択操作を委譲し、右クリックは選択ハイライトの矩形だけでメニューを開く。 `ITextRecognitionTextMeasurer` を実装する。 |
| `TextRecognitionTextMeasurer` | UI（`internal`） | GDI+ の `MeasureCharacterRanges` で文字ごとの位置を測る（描画と同じ、余白を持たない書式）。 **境界 `i` は文字 `i` の左端、末尾だけは最後の文字の右端**にする（左端をそのまま境界にすると 1 文字ぶんずれる）。 文字列と大きさごとに結果を覚える。 |
| `PaintTo`（`internal`） | UI | 描画だけを切り出す（ウィンドウを作らずに画素を検証する）。 |

**文字は行の領域の内側へ、計画の `TextX` / `TextY` から描きます**（位置はコアが実測して決めるため、UI 側で中央へ寄せません。 UI が寄せると選択の矩形と文字がずれます。 実測 2026-12-03）。

## 5. 依存関係

| 参照先 | 理由 |
| --- | --- |
| `EsUtil.Platform.Core` | 座標型（`EsRect`）と DPI の倍率。 |
| `EsUtil.Feature.TextRecognition.Core` | 認識の窓口（`TextRecognitionCore`）・提示層（`TextRecognitionPresenter`）・描画計画・外観（公開面に現れるため推移参照で解決する）。 エンジンの実装は参照しない（`Factory` としてホストが渡す）。 |
| `EsUtil.Ui.WinForms.Interop` | 矩形・色の写像。 |

**利用側のプラットフォーム層は参照しません**（独立したパッケージとして配布するため）。

## 6. 例外処理ポリシー

- **`Plan` / `Appearance` に null を設定しても例外にしません**（空・既定として扱う）。
- 描画の失敗は握りつぶしません（描画 API の例外はそのまま呼び出し側へ伝えます）。
