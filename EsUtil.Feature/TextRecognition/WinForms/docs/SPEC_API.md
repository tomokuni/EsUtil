# EsUtil.Feature.TextRecognition.WinForms API リファレンス

画像を文字認識し、その結果を画像へ重ねて表示するコントロールの公開 API です。

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 型一覧](#2-型一覧)
- [3. TextRecognitionControl](#3-textrecognitioncontrol)
- [4. 使用例](#4-使用例)
- [5. 前提条件（座標系・単位）](#5-前提条件座標系単位)
- [6. 制限事項](#6-制限事項)

---

## 1. 概要

`TextRecognitionControl` は**認識**（`EsUtil.Feature.TextRecognition.Core` の `TextRecognitionCore`）と**表示・選択**（同じアセンブリの `TextRecognitionPresenter`）をまとめたコントロールです。 エンジンの生成は本コントロールが行わず、`Factory`（`ITextRecognizerFactory`）としてホストが渡します（実装は `EsUtil.Feature.TextRecognition.Engines` の `TextRecognizerFactory`）。

## 2. 型一覧

| 型 | 種別 | 内容 |
| --- | --- | --- |
| `TextRecognitionControl` | クラス（公開） | 認識と結果の重ね表示・選択・文字列の取得を行う。 マウスのドラッグ、ダブルクリック、右クリック、Ctrl+C を受け取り、右クリックは選択ハイライト上だけでメニューを開く。 公開メソッドでも選択を操作できる。 `ITextRecognitionTextMeasurer` も実装する。 |

## 3. TextRecognitionControl

| メンバー | 型 | 既定 | 内容 |
| --- | --- | --- | --- |
| `Factory` | `ITextRecognizerFactory?` | `null` | エンジンを選ぶ仕組み（ホストが渡す）。 null は認識できない（表示だけを行う）。 コンストラクターでも設定できる。 |
| `Source` | `EsReadOnlyBitmap?` | `null` | 認識する画像。 差し替えると結果と選択を捨てる。 |
| `ImageDisplayRect` | `EsRect` | 空 | 画像の表示矩形（プレビューの座標・DIP）。 |
| `Engine` | `TextRecognitionEngine` | `Auto` | 指定するエンジン（`Factory` の指定を委譲する）。 |
| `ActiveEngine` / `ActiveEngineName` | `TextRecognitionEngine` / `string` | - | 実際に使うエンジンと表示名。 |
| `IsAvailable` | `bool` | `false` | 認識を実行できるかどうか（`Factory` が無い場合は `false`）。 |
| `Document` / `HasDocument` | `TextRecognitionDocument?` / `bool` | `null` / `false` | 認識した結果。 `Document = document` / `Document = null` で設定・解除できる。 |
| `Selection` | `TextRecognitionTextRange?` | `null` | 行選択方式の選択の範囲。 |
| `RectangleSelection` | `EsRectInt?` | `null` | 矩形選択方式の選択の範囲（元画像ピクセル）。 |
| `SelectionMode` | `TextRecognitionSelectionMode` | `Line` | ドラッグで選択する方式（`Line` = 行選択方式 / `Rectangle` = 矩形選択方式）。 変更すると選択を解除する。 |
| `HasSelection` | `bool` | `false` | 行選択または矩形選択があるかどうか。 |
| `Appearance` | `TextRecognitionAppearance` | `TextRecognitionAppearance.Default` | 認識ハイライト・テキスト・枠線・余白・角丸。 選択ハイライトは `SelectionColor` を使う（既定は薄い紫 `#993399FF`）。 |
| `Plan` | `TextRecognitionDrawPlan` | `TextRecognitionDrawPlan.Empty` | 表示する計画（状態が変わると自動で更新される。 明示的な差し替えもできる）。 |
| `Changed` | `event EventHandler` | - | 結果・選択・計画が変わったときに発生する。 |
| `Logger` / `LogPrefix` | `ILogger` / `string?` | NullLogger / null（既定の接頭辞） | 認識の記録先と接頭辞。 コアと本 UI 層のログ定義へ同じ設定を伝える。 |
| `RecognizeAsync(cancellationToken)` | `Task<TextRecognitionDocument?>` | - | `Source` の画像を認識して表示する（`Source` か `Factory` が無い場合は `InvalidOperationException`）。 |
| `TryLoadForImage(imagePath)` | `bool` | - | `<画像名>.ocr.json` を読み込む。 |
| `SaveForImage(imagePath)` | `void` | - | `<画像名>.ocr.json` へ書き出す。 |
| `GetText()` / `GetText(mode, clickPoint)` | `string` | - | 選択（無ければ全体）・指定した取り出し方の文字列。 |
| `TryCopyAsync()` | `Task<bool>` | - | 選択文字をクリップボードへコピーします。 選択ハイライト上の右クリックメニューの「コピー」と Ctrl+C は本メソッドへ委譲します。 選択が無い場合、またはクリップボードへ書けなかった場合は false を返します（書けなかった場合は Warning で記録します）。 |
| `TryBeginSelection` / `ExtendSelection` / `TrySelectWordAt` / `SelectAll` / `ClearSelection` | - | - | 選択の開始・拡大・語・全選択・解除。 |
| `RefreshAvailability()` | `TextRecognitionAvailability` | - | エンジンの可用性を測り直す。 |
| `Measure(text, fontSize)` | `TextRecognitionTextMetrics` | - | `ITextRecognitionTextMeasurer` の実装。 描画と同じ仕組みで文字の実寸と文字の境界の位置を測る。 |
| `ImageDisplayRect` | `EsRect` | `空` | 画像の表示矩形（DIP）。 `Source` と組で使う。 |
| `BackColor` | `Color` | `SystemColors.Control` | 画像の外側を埋める色（基底の `Control.BackColor`）。 |
| `Font` | `Font` | `Control.DefaultFont` | 文字の大きさの基準にするフォント（基底の `Control.Font`。 変えると行ごとのフォントを作り直す）。 |

**描画の順序**は計画が定めます（角丸ハイライト → 選択ハイライト → 枠線 → 文字）。 選択ハイライトは `TextRecognitionAppearance.SelectionColor` を使います（既定は薄い紫 `#993399FF`）。 文字は基本の元文字サイズを基準にし、ハイライトへ収まらない場合だけ縮小します。 文字は計画の `TextX` / `TextY` から描きます（UI 側で中央へ寄せません）。 **画像の位置以外は覆いません**。

## 4. 使用例

```csharp
using EsUtil.Feature.TextRecognition;
using EsUtil.Feature.TextRecognition.Engines;
using EsUtil.Feature.TextRecognition.WinForms;

var control = new TextRecognitionControl(new TextRecognizerFactory());
control.Source = image;
control.ImageDisplayRect = imageDisplayRect;

var document = await control.RecognizeAsync(cancellationToken);

if (control.TryBeginSelection(pointerPoint))
{
    control.ExtendSelection(dragPoint);
}
var text = control.GetText();
```

## 5. 前提条件（座標系・単位）

- 対象フレームワークは `net10.0-windows10.0.17763.0` です。
- 画像はコアの `EsReadOnlyBitmap` で渡します。 `ImageDisplayRect` と選択の座標は表示の DIP です。
- 認識エンジンの実装はホストが `Factory`（`ITextRecognizerFactory`）として渡します（例: `EsUtil.Feature.TextRecognition.Engines` の `TextRecognizerFactory`）。

## 6. 制限事項

- 画像の表示（パン・ズーム・回転）は持ちません。 本コントロールは認識結果を画像の上の同じ位置へ重ねて描くだけです（WinForms 版は `BackColor` の上へ画像を描きます）。
- 認識エンジンの実装は含みません（`Factory` をホストが渡します）。
