# EsUtil.Feature.TextRecognition.RapidOcr システム仕様書

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
- [4. 例外処理ポリシー](#4-例外処理ポリシー)
- [5. コンポーネント構成](#5-コンポーネント構成)
- [6. 依存関係](#6-依存関係)

## 1. 概要

RapidOCR（PP-OCRv5 / ONNX Runtime）で画像から文字を取り出す、`EsUtil.Platform.Core.Ocr.IOcrEngine` の実装です。 UI フレームワークに依存しません。 `EsUtil.Feature.TextRecognition.Core` の `OcrEngineChain` から差し替え可能なエンジンとして使えます。

- **1 つのモデルで日本語・英語・中国語を読む**: PP-OCRv5 の検出（DB）と認識（CTC）の 2 つの ONNX を使います。 OS の OCR 言語に依存しません。
- **モデルは同梱しない**: 置き場所の ONNX と辞書を読みます。 無い場合は例外にせず「利用できない」として扱います。 `RapidOcrAssets.DownloadAsync` で利用者の指示により取得できます。
- **位置は画像ピクセル**: 検出の倍率を戻した座標で返します。

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| 言語 | C# 14（.NET 10） |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 推論 | `Microsoft.ML.OnnxRuntime`（ネイティブ DLL を含みます） |
| AOT | `IsAotCompatible=true`。 `dotnet publish -p:PublishAot=true` で動作を確認 |
| テスト | xUnit v3 + MTP |

## 3. アーキテクチャ

```mermaid
flowchart LR
    CORE["EsUtil.Feature.TextRecognition.Core<br/>OcrEngineChain"] --> RECOGNIZER["RapidOcrTextRecognizer（本アセンブリ）"]
    RECOGNIZER --> ENGINE["Internal.RapidOcrEngine"]
    ENGINE --> ORT["ONNX Runtime（Microsoft.ML.OnnxRuntime）"]
    ENGINE --> FILES["RapidOcrModelFiles<br/>ch_PP-OCRv5_det_mobile.onnx / ch_PP-OCRv5_rec_mobile.onnx / ppocrv5_dict.txt"]
    RECOGNIZER --> PLAT["EsUtil.Platform.Core<br/>IOcrEngine / OcrAvailabilityCache / EsReadOnlyBitmap"]
    ASSETS["RapidOcrAssets"] --> FILES
    ASSETS --> RUNTIME["onnxruntime.dll"]
```

- **モデルと DLL の状態は毎回測る**: `RapidOcrAssets.GetStatus` が置き場所のファイルを確かめます。
- **利用できないときは例外にしない**: モデルか DLL が無い場合は `GetAvailability()` が「利用できない」を返し、`RecognizeAsync` は `null` を返します。
- **推論は別スレッドで実行する**: 同期 API のため、呼び出し側のスレッド（UI）を止めないようにします。

## 4. 例外処理ポリシー

共通方針は [`例外処理規約.md`](../../../../.github/例外処理規約.md) に従います。

- モデル・辞書・DLL が無い環境は例外にせず、`null` または「利用できない」可用性を返します。 `DownloadAsync` の失敗も例外にせず、取得できたところまでの状態を返します（途中の `.tmp` は残しません）。
- `RecognizeAsync` は `image` / `language` が null の場合に `ArgumentNullException`、取り消し時に `OperationCanceledException` を送出します。
- `RapidOcrModelFiles.FromDirectory` は空白のフォルダーに `ArgumentException` を送出します。 `RapidOcrAssets.IsRuntimeAvailable` / `LoadNativeRuntime` は null の `options` に `ArgumentNullException` を送出します。
- `RapidOcrAssets.LoadNativeRuntime` は読み込めない DLL を無視し、既定の探索・同梱された DLL に任せます（例外にしません）。

## 5. コンポーネント構成

| 型 | 可視性 | 役割 |
| --- | --- | --- |
| `RapidOcrTextRecognizer` | 公開 | `IOcrEngine` の実装。 可用性のキャッシュ・認識・破棄を担います。 |
| `RapidOcrOptions` | 公開 | 調整値（不変の値）。 `Normalize()` が安全域へ補正します。 |
| `RapidOcrModelFiles` | 公開 | モデルと辞書のファイル名・置き場所の規則（単一所有）です。 |
| `RapidOcrAssets` | 公開 | モデルとネイティブ DLL の状態・取得・読み込みを行います。 |
| `RapidOcrAssetStatus` / `RapidOcrDownloadProgress` | 公開 | 取得状態と進み具合の値です。 |
| `RapidOcrEngine` / `RapidOcrImage` / `RapidOcrTextBox` / `RapidOcrDictionary` / `RapidOcrCtcDecoder` / `RapidOcrDbPostProcessor` | `internal`（`Internal/`） | 推論、画像の前処理、検出（DB）の事後処理、CTC の復号、辞書です。 |

## 6. 依存関係

| 参照先 | 理由 |
| --- | --- |
| `EsUtil.Platform.Core` | `IOcrEngine` / `ITextRecognizer` / `OcrAvailabilityCache` / `EsReadOnlyBitmap` / `TextRecognitionLanguage` / `TextRecognitionResult` / `EsErrors`。 |
| `Microsoft.ML.OnnxRuntime` | 推論（ネイティブ DLL を含みます）。 |

本アセンブリは UI フレームワークを参照しません。 参照してよいプロジェクトの規則は [`.github/依存関係.md`](../../../../.github/依存関係.md) §3 が定めます。
