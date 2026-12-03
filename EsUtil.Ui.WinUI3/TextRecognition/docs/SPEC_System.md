# EsUtil.Ui.WinUI3.TextRecognition システム仕様書

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
- [4. コンポーネント](#4-コンポーネント)
- [5. 依存関係](#5-依存関係)
- [6. 例外処理ポリシー](#6-例外処理ポリシー)

---

## 1. 概要

文字認識の描画計画（`EsUtil.Feature.TextRecognition.Core`）を WinUI3 の描画 API で表示するコントロールです。
**計算・判断・文言を持たず**、計画の矩形を塗り文字を描くことだけを行います。

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| UI | WinUI3 |
| Native AOT | 対応（`IsAotCompatible`） |

## 3. アーキテクチャ

```mermaid
flowchart LR
    CORE["EsUtil.Feature.TextRecognition.Core<br/>TextRecognitionPresenter / TextRecognitionDrawPlan / TextRecognitionAppearance"]
    UI["EsUtil.Ui.WinUI3.TextRecognition<br/>TextRecognitionOverlayControl"]
    HOST["ホスト（アプリ）"]
    HOST -->|計画と外観を渡す| UI
    CORE -->|計画を解決する| HOST
```

**描画計画の解決はホストが行います**: 画像の表示矩形はホスト（プレビューのコントロール）しかしらないためです。
本コントロールは受け取った計画をそのまま写します。

## 4. コンポーネント

| 型 | 層 | 内容 |
| --- | --- | --- |
| `TextRecognitionOverlayControl` | UI | 計画の矩形・文字を描く。 入力を受け取らない。 `ITextRecognitionTextMeasurer` を実装する。 |
| `TextRecognitionTextMeasurer` | UI（`internal`） | `TextBlock` の実測で文字ごとの幅を測り、合計を実寸の幅へ合わせる。 文字列と大きさごとに結果を覚える。 |
| `TextRecognitionShapePlan` / `TextRecognitionShape` / `TextRecognitionShapeKind` | UI（`internal`） | 計画から XAML の要素の並びを解決する（行の下地 → 選択 → 枠線 → 文字）。 |

**文字は行の領域の内側へ、計画の `TextX` / `TextY` から描きます**（位置はコアが実測して決めるため、UI 側で中央へ寄せません。 UI が寄せると選択の矩形と文字がずれます。 実測 2026-12-03）。

## 5. 依存関係

| 参照先 | 理由 |
| --- | --- |
| `EsUtil.Platform.Core` | 座標型（`EsRect`）と DPI の倍率。 |
| `EsUtil.Feature.TextRecognition.Core` | 描画計画・外観（公開面に現れるため推移参照で解決する）。 |
| `EsUtil.Ui.WinUI3.Interop` | 矩形・色の写像。 |

**利用側のプラットフォーム層は参照しません**（独立したパッケージとして配布するため）。

## 6. 例外処理ポリシー

- **`Plan` / `Appearance` に null を設定しても例外にしません**（空・既定として扱う）。
- 描画の失敗は握りつぶしません（描画 API の例外はそのまま呼び出し側へ伝えます）。
