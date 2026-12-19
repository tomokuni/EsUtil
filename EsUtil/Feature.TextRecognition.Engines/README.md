# EsUtil.Feature.TextRecognition.Engines

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.TextRecognition.Engines.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![License](https://img.shields.io/badge/License-MIT-3DA639)

**対応 OS**: Windows 専用（`net10.0-windows10.0.17763.0`）。 Windows 10 バージョン 1809（ビルド 17763）以降

文字認識（OCR）の**エンジンを選び、生成する実装**です。 名前空間は `EsUtil.Feature.TextRecognition.Engines`、アセンブリ名は `EsUtil.Feature.TextRecognition.Engines` です。

**このアセンブリを参照した場合だけ** OneOCR・RapidOCR（ONNX Runtime）の実装が配布物へ入ります。 Windows の OCR だけを使う利用者は `EsUtil.Feature.TextRecognition.Core` だけで動きます（`ITextRecognizerFactory` を自分で実装するか、Windows の OCR を固定で渡します）。

## 1. 概要

- **エンジンの生成を単一所有する**: 優先順（OneOCR → RapidOCR → Windows の OCR）とフォールバックの**規則**は `EsUtil.Feature.TextRecognition.Core` が持ち、**実装の生成**は本アセンブリの `TextRecognizerFactory` が行います。
- **エンジンは 1 つずつ作り、使い回す**: 可用性の判定（Snipping Tool の照会・モデルの確認）と OneOCR のパイプラインの初期化は重いため、切り替えのたびに作り直しません。
- **RapidOCR のモデルは同梱しない**: `GetRapidOcrStatus` で状態を確かめ、`DownloadRapidOcrAsync` で利用者のデータ（`%LOCALAPPDATA%\EsUtil\ocr\rapidocr`）へ取得します。

## 2. 使い方

ホスト（アプリ・サンプル）が本実装を作り、`EsUtil.Feature.TextRecognition.Core` の窓口か UI コントロールへ渡します。

```csharp
using EsUtil.Feature.TextRecognition;
using EsUtil.Feature.TextRecognition.Engines;

// エンジンを選ぶ仕組み（1 つだけ作って使い回す）
var factory = new TextRecognizerFactory { Engine = TextRecognitionEngine.Auto };

// 認識の窓口へ渡す（保存・読み込み・書式もこの窓口が持つ）
var core = new TextRecognitionCore(factory, logger);

var document = await core.RecognizeAsync(image, cancellationToken);
```

```csharp
// UI コントロールへ渡す（UI はエンジンの実装を作らない）
var control = new TextRecognitionControl(factory);
```

RapidOCR のモデルと DLL は、利用者の指示で取得します。

```csharp
if (!factory.GetRapidOcrStatus().IsReady)
{
    await factory.DownloadRapidOcrAsync(progress, cancellationToken);
}
```

## 3. 含まれるもの

`TextRecognizerFactory`（エンジンの選択・生成・可用性の測り直し・RapidOCR の取得）。

規則（優先順・識別子・フォールバック）は `EsUtil.Feature.TextRecognition.Core` の `TextRecognitionEngines` / `OcrEngineChain` が持つため、本アセンブリは持ちません。

## 4. 依存

- `EsUtil.Feature.TextRecognition.Core`（共通の契約とエンジンの規則）
- `EsUtil.Feature.TextRecognition.OneOcr` / `EsUtil.Feature.TextRecognition.RapidOcr`（エンジンの実装）
- `EsUtil.Platform.Core`（画像・OCR の抽象と Windows の実装）
- `Microsoft.Extensions.Logging.Abstractions`（ログの定義だけを持ち、出力先はホストが決める）

規則は [`.github/依存関係.md`](../../.github/依存関係.md)。

## 5. 対応フレームワーク

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（.NET 10） |
| Native AOT | 対応（`IsAotCompatible=true`） |

## 6. テスト

`tests/`（xUnit v3 + MTP）。 エンジンの指定の正規化、契約の実装、RapidOCR の置き場所を検証します（OS の照会を伴う可用性の判定は、実際の環境に依存するため単体テストで固定しません）。

手順は [`.github/検証規約.md`](../../.github/検証規約.md)。

## 7. ドキュメント

- [API リファレンス](docs/SPEC_API.md)
- [システム仕様書](docs/SPEC_System.md)
- 層の帰属 … [`../README.md`](../README.md)
- 依存の許可範囲 … [`.github/依存関係.md`](../../.github/依存関係.md)
- 文字認識の計算層と提示層 … [`../Feature.TextRecognition.Core/README.md`](../Feature.TextRecognition.Core/README.md)
- 共通基盤（画像・`IOcrEngine`） … [`../Platform.Core/README.md`](../Platform.Core/README.md)

## 8. ライセンス

[MIT License](LICENSE)
