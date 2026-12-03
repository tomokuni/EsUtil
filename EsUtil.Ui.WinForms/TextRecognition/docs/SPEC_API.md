# EsUtil.Ui.WinForms.TextRecognition API リファレンス

文字認識（OCR）の結果を画像へ重ねるコントロールの公開 API です。

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 型一覧](#2-型一覧)
- [3. TextRecognitionOverlayControl](#3-textrecognitionoverlaycontrol)
- [4. 使用例](#4-使用例)

---

## 1. 概要

`TextRecognitionOverlayControl` は `TextRecognitionDrawPlan`（描画計画）を表示するだけのコントロールです。
位置・文字の大きさ・選択の矩形・色は `EsUtil.Feature.TextRecognition.Core` が単一所有し、本コントロールは計算・判断・文言を持ちません。

## 2. 型一覧

| 型 | 種別 | 内容 |
| --- | --- | --- |
| `TextRecognitionOverlayControl` | クラス（公開） | 描画計画を重ねて表示するコントロール。 入力は受け取らない。 `ITextRecognitionTextMeasurer` も実装する。 |

## 3. TextRecognitionOverlayControl

| メンバー | 型 | 既定 | 内容 |
| --- | --- | --- | --- |
| `Plan` | `TextRecognitionDrawPlan` | `TextRecognitionDrawPlan.Empty` | 表示する計画。 null は空として扱う。 |
| `Appearance` | `TextRecognitionAppearance` | `TextRecognitionAppearance.Default` | 色・枠線の太さ。 null は既定として扱う。 |
| `Measure(text, fontSize)` | `TextRecognitionTextMetrics` | - | `ITextRecognitionTextMeasurer` の実装。 描画と同じ仕組みで文字の実寸と文字の境界の位置を測る（計画の解決へ渡す）。 |
| `Source` | `EsReadOnlyBitmap?` | `null` | 自分で描く画像。 設定すると面へ画像も描く（下のコントロールと合成できないため）。 |
| `SourceBounds` | `EsRect?` | `null` | 画像の表示矩形（DIP）。 `Source` と組で使う。 |
| `BackgroundColor` | `Color` | `SystemColors.Control` | 画像の外側を埋める色。 |
| `BaseFont` | `Font` | `Control.DefaultFont` | 文字の大きさの基準にするフォント。 |

**描画の順序**は計画が定めます（行の下地 → 選択 → 枠線 → 文字）。 **画像の位置以外は覆いません**。

## 4. 使用例

```csharp
using EsUtil.Feature.TextRecognition;

var presenter = new TextRecognitionPresenter();
overlay.Appearance = presenter.Appearance;
overlay.Plan = presenter.ResolveDrawPlan(document, imageDisplayRect, selection, overlay);
```
