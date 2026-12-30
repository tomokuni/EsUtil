# EsUtil.Feature.TextRecognition.OneOcr システム仕様書

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
- [4. 例外処理ポリシー](#4-例外処理ポリシー)
- [5. コンポーネント構成](#5-コンポーネント構成)
- [6. 依存関係](#6-依存関係)

## 1. 概要

Windows 11 の Snipping Tool（`Microsoft.ScreenSketch`）が同梱する `oneocr.dll` と `oneocr.onemodel` を使って画像から文字を取り出す、`EsUtil.Platform.Core.Ocr.IOcrEngine` の実装です。 UI フレームワークに依存しません。 `EsUtil.Feature.TextRecognition.Core` の `OcrEngineChain` から差し替え可能なエンジンとして使えます。

- **追加の配布物が不要**: ネイティブ ライブラリとモデルは Snipping Tool のものを使用します。
- **可用性は動的に判定してキャッシュする**: Snipping Tool が無い・ファイルが読めない環境は例外にせず「利用できない」を返します。 判定は `OcrAvailabilityCache` が保持し、`RefreshAvailability()` が呼ばれたときだけ測り直します。
- **位置は画像ピクセル**: 4 点の外接枠を画像の内側へ収めた整数矩形にして返します。

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| 言語 | C# 14（.NET 10） |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| AOT | `IsAotCompatible=true`。 P/Invoke は `LibraryImport` が生成する |
| テスト | xUnit v3 + MTP |

## 3. アーキテクチャ

```mermaid
flowchart LR
    CORE["EsUtil.Feature.TextRecognition.Core<br/>OcrEngineChain"] --> ENGINE["OneOcrEngine（本アセンブリ）"]
    ENGINE --> LOCATOR["OneOcrLocator / OneOcrRuntime / OneOcrFiles"]
    ENGINE --> SESSION["Internal.OneOcrSession / OneOcrNative"]
    SESSION --> NATIVE["oneocr.dll / onnxruntime.dll / oneocr.onemodel（Snipping Tool）"]
    ENGINE --> PLAT["EsUtil.Platform.Core<br/>IOcrEngine / OcrAvailabilityCache / EsReadOnlyBitmap"]
```

- **DLL のコピーが必要**: Snipping Tool のフォルダーから `NativeLibrary.Load` すると `E_ACCESSDENIED` で失敗します。 `OneOcrRuntime` が **DLL だけ**を `%LOCALAPPDATA%\EsUtil\ocr\oneocr\<パッケージのフォルダー名>` へ版ごとに 1 回コピーします。
- **モデルはコピーしない**: `oneocr.onemodel` は Snipping Tool のインストール先のものをそのまま参照します。
- **認識は別スレッドで実行する**: ネイティブの呼び出しは同期 API のため、呼び出し側のスレッド（UI）を止めないようにします。

## 4. 例外処理ポリシー

共通方針は [`例外処理規約.md`](../../../../.github/例外処理規約.md) に従います。

- Snipping Tool が見つからない・ファイルが読めない・DLL をコピーできない環境は例外にせず、`null` または「利用できない」可用性を返します。
- `RecognizeAsync` は `image` / `language` が null の場合に `ArgumentNullException`、破棄後に `ObjectDisposedException`、取り消し時に `OperationCanceledException` を送出します。 利用できない場合は `null` を返します。

## 5. コンポーネント構成

| 型 | 可視性 | 役割 |
| --- | --- | --- |
| `OneOcrEngine` | 公開 | `IOcrEngine` の実装。 可用性のキャッシュ・認識・破棄を担います。 |
| `OneOcrLocator` | 公開 | Snipping Tool のインストール先を解決します（最も新しい版を選びます）。 |
| `OneOcrRuntime` | 公開 | 読み込める置き場所への DLL の用意（版ごとに 1 回）を行います。 |
| `OneOcrFiles` | 公開 | ファイル名と置き場所の規則です（単一所有）。 |
| `OneOcrNative` / `OneOcrSession` / `OneOcrImage` / `OneOcrQuad` / `OneOcrNativeSearchPaths` | `internal`（`Internal/`） | ネイティブの呼び出しと画像・座標の写像です。 |

## 6. 依存関係

| 参照先 | 理由 |
| --- | --- |
| `EsUtil.Platform.Core` | `IOcrEngine` / `ITextRecognizer` / `OcrAvailabilityCache` / `EsReadOnlyBitmap` / `TextRecognitionLanguage` / `TextRecognitionResult` / `EsErrors`。 |

外部の NuGet パッケージは参照しません。 実行時には Snipping Tool が持つネイティブ ライブラリとモデルを使います（配布物には同梱しません）。 参照してよいプロジェクトの規則は [`.github/依存関係.md`](../../../../.github/依存関係.md) §3 が定めます。
