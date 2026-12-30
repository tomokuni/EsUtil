# EsUtil.Feature.TextRecognition.Engines システム仕様書

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
- [4. 例外処理ポリシー](#4-例外処理ポリシー)
- [5. コンポーネント構成](#5-コンポーネント構成)
- [6. 依存関係](#6-依存関係)

## 1. 概要

文字認識（OCR）の**エンジンを選び、生成する実装**を提供するアセンブリです。 優先順（OneOCR → RapidOCR → Windows の OCR）とフォールバックの規則は `EsUtil.Feature.TextRecognition.Core` が持ち、本アセンブリは指定に応じたエンジンの実装（`OneOcrEngine` / `RapidOcrTextRecognizer` / `WinOcrTextRecognizer`）を生成し、`OcrEngineChain` に渡します。

- **必要な実装だけを配布物へ入れる**: 本アセンブリを参照した場合だけ OneOCR・RapidOCR の実装が含まれます。
- **エンジンは 1 つずつ作り、使い回す**: 可用性の判定や OneOCR のパイプラインの初期化は重いため、切り替えのたびに作り直しません。
- **RapidOCR のモデルは同梱しない**: `GetRapidOcrStatus` で状態を確かめ、`DownloadRapidOcrAsync` で利用者の環境へ取得します。

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| 言語 | C# 14（.NET 10） |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| AOT | `IsAotCompatible=true` |
| ログ | `Microsoft.Extensions.Logging.Abstractions` |
| テスト | xUnit v3 + MTP |

## 3. アーキテクチャ

```mermaid
flowchart LR
    HOST["ホスト（アプリ / UI コントロール）"] --> FACTORY["TextRecognizerFactory（本アセンブリ）"]
    FACTORY --> CORE["EsUtil.Feature.TextRecognition.Core<br/>ITextRecognizerFactory / OcrEngineChain / エンジンの規則"]
    FACTORY --> ONE["EsUtil.Feature.TextRecognition.OneOcr<br/>OneOcrEngine"]
    FACTORY --> RAPID["EsUtil.Feature.TextRecognition.RapidOcr<br/>RapidOcrTextRecognizer"]
    FACTORY --> WIN["EsUtil.Platform.Core<br/>WinOcrTextRecognizer"]
    ONE --> PLAT["EsUtil.Platform.Core<br/>IOcrEngine / OcrAvailabilityCache"]
    RAPID --> PLAT
    WIN --> PLAT
```

- **規則と生成を分ける**: 優先順・識別子・フォールバックは `TextRecognitionEngines` / `OcrEngineChain`（Core）が持ちます。 本アセンブリは実装の生成と RapidOCR の取得だけを持ちます。
- **指定したエンジンが使えないとき**: `Create()` は指定を先頭にし、後ろへ優先順の残りを並べた試行の並びを返します。 認識のときに先頭が使えなければ次のエンジンへ進みます。
- **キャッシュ**: 可用性の判定は各エンジンの `OcrAvailabilityCache` が保持し、`RefreshAvailability()` が呼ばれたときだけ測り直します。

## 4. 例外処理ポリシー

共通方針は [`例外処理規約.md`](../../../../.github/例外処理規約.md) に従います。

- 利用できないエンジンは例外にせず、可用性（`GetAvailability()`）の値で表します。
- `DownloadRapidOcrAsync` は取得に失敗しても例外にせず、取得できたところまでの状態（`RapidOcrAssetStatus`）を返します。 取り消しは `OperationCanceledException` を伝えます。
- 引数の null はコンストラクターと各メソッドで既定値へ解決するか、`ArgumentNullException` を送出します（例: `RapidOcrOptions` が null の場合は `DefaultRapidOcrOptions`）。

## 5. コンポーネント構成

| 型 | 層 | 役割 |
| --- | --- | --- |
| `TextRecognizerFactory` | 公開 | `ITextRecognizerFactory` の実装。 指定したエンジンに応じた `IOcrEngine` を生成し、RapidOCR の状態と取得を提供します。 |
| `EsUtil.Feature.TextRecognition.Core` の `ITextRecognizerFactory` / `TextRecognitionEngines` / `OcrEngineChain` | Core | エンジンの規則（優先順・識別子・フォールバック）と生成の契約です。 |
| `EsUtil.Feature.TextRecognition.OneOcr` の `OneOcrEngine` | 実装 | OneOCR（Snipping Tool の `oneocr.dll`）の `IOcrEngine` の実装です。 |
| `EsUtil.Feature.TextRecognition.RapidOcr` の `RapidOcrTextRecognizer` と `RapidOcrAssets` | 実装 | RapidOCR（ONNX Runtime）の `IOcrEngine` の実装と、モデル・DLL の取得です。 |
| `WinOcrTextRecognizer`（`EsUtil.Platform.Core`） | 実装 | Windows の OCR（`Windows.Media.Ocr`）の `IOcrEngine` の実装です。 |

## 6. 依存関係

| 参照先 | 理由 |
| --- | --- |
| `EsUtil.Platform.Core` | `IOcrEngine` / `OcrAvailabilityCache` / `WinOcrTextRecognizer` / 画像・言語の型。 |
| `EsUtil.Feature.TextRecognition.Core` | `ITextRecognizerFactory` / `TextRecognitionEngines` / `OcrEngineChain` の契約。 |
| `EsUtil.Feature.TextRecognition.OneOcr` | OneOCR のエンジンの実装。 |
| `EsUtil.Feature.TextRecognition.RapidOcr` | RapidOCR のエンジンの実装とモデル・DLL の取得。 |
| `Microsoft.Extensions.Logging.Abstractions` | ログの抽象。 出力先はホストが決めます。 |

本アセンブリは UI フレームワークを参照しません。 参照してよいプロジェクトの規則は [`.github/依存関係.md`](../../../../.github/依存関係.md) §3 が定めます（`DEP0007`）。
