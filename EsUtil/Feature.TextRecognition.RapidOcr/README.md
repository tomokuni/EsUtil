# EsUtil.Feature.TextRecognition.RapidOcr

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.TextRecognition.RapidOcr.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![License](https://img.shields.io/badge/License-MIT-3DA639)

**対応 OS**: Windows 専用（`net10.0-windows10.0.17763.0`）。 Windows 10 バージョン 1809（ビルド 17763）以降

**RapidOCR（PP-OCRv5 / ONNX Runtime）** で画像から文字を取り出す、UI 非依存の `IOcrEngine` の実装です。
名前空間は `EsUtil.Feature.TextRecognition.RapidOcr`、アセンブリ名は `EsUtil.Feature.TextRecognition.RapidOcr` です。

`EsUtil.Feature.TextRecognition.Core`（認識の手順・結果・重ね表示の計画）とは**差し替え可能な関係**にあります。
本パッケージは「OS の OCR を使わず、ONNX のモデルで読む」実装だけを持ちます。

## 1. 概要

- **1 つのモデルで日本語・英語・中国語を読む**: PP-OCRv5 の検出（DB）と認識（CTC）の 2 つの ONNX を使います。 OS の OCR 言語に依存しません。
- **小さい文字に強い**: 検出の入力の長辺を 1280 ピクセルへ縮め、検出した領域を `unclip_ratio`（1.5）で広げてから行ごとに認識します（PaddleOCR と同じ手順。 入力の上限は 4K の画面で認識率が上がるため 960 から 1280 へ上げてある）。
- **モデルは同梱しない**: `RapidOcrOptions.ModelDirectory`（既定はアプリのフォルダー配下の `models/rapidocr`）へ置かれた ONNX と辞書を読みます。 **モデルか ONNX Runtime のネイティブ DLL が無い場合は例外にせず「利用できない」として扱い、認識は `null` を返します**（`GetAvailability()`）。 **利用者の指示で取得できます**（`RapidOcrAssets.DownloadAsync`。 モデル 3 つと ONNX Runtime のネイティブ DLL を取得し、揃っているものは取得しません）。
- **完全にローカル**: 推論は ONNX Runtime だけで完結し、外部へ送信・ダウンロードしません。
- **Native AOT で動く**: `IsAotCompatible` を宣言し、`dotnet publish -p:PublishAot=true` で動作を確認しています。
- **位置は画像ピクセル**: 検出の倍率を戻した座標で返すため、呼び出し側は元画像の座標として重ね表示できます。

## 2. 使い方

```csharp
// 0. モデルと DLL を取得する（利用者の指示で 1 回だけ。 失敗しても例外にせず状態を返す）
var status = await RapidOcrAssets.DownloadAsync(options, progress, cancellationToken);
if (!status.IsReady)
{
    return;
}
```

```csharp
using EsUtil.Feature.TextRecognition.RapidOcr;
using EsUtil.Platform.Core.Ocr;

// 1. モデルの置き場所を指定して作る（省略時は models/rapidocr）
var recognizer = new RapidOcrTextRecognizer(new RapidOcrOptions
{
    ModelDirectory = Path.Combine(AppContext.BaseDirectory, "models", "rapidocr"),
});

// 2. 使えるか確かめる（モデルが無い場合は IsAvailable が false）
var availability = recognizer.GetAvailability();
if (!availability.IsAvailable)
{
    return;
}

// 3. 認識する（結果は行と語の位置。 無い場合は null）
var result = await recognizer.RecognizeAsync(image, availability.Languages[0], cancellationToken);
```

`EsUtil.Feature.TextRecognition.Core` と組み合わせる場合は、`TextRecognitionCore` のコンストラクター（または `OcrEngineChain`）へ渡すだけで、
結果の組み立て・保存（`<画像名>.ocr.json`）・重ね表示の描画計画がそのまま使えます。

### 2.1 モデルのファイル名

| ファイル名 | 用途 |
| --- | --- |
| `ch_PP-OCRv5_det_mobile.onnx` | 文字の位置を検出する |
| `ch_PP-OCRv5_rec_mobile.onnx` | 行の文字を認識する |
| `ppocrv5_dict.txt` | 認識の辞書（1 行 1 文字） |

ファイル名と置き場所の規則は `RapidOcrModelFiles` が単一所有します。 **3 つが揃っているときだけ**使えます。

### 2.2 調整値

`RapidOcrOptions` の主な値は次のとおりです（`Normalize()` が安全域へ収めます）。

| 値 | 既定 | 意味 |
| --- | --- | --- |
| `DetectionInputLimit` | 1280 | 検出へ渡す画像の長辺の上限（ピクセル）。 4K の画面では 960 より認識率が高い（実測: 88〜89% → 95%） |
| `DetectionThreshold` | 0.3 | 文字らしさのしきい値（0〜1） |
| `UnclipRatio` | 1.5 | 検出した領域を広げる比率 |
| `RecognitionHeight` | 48 | 認識へ渡す行の高さ（ピクセル） |
| `MinimumTextScore` | 0.5 | 行として残す確信度の下限 |

## 3. 含まれるもの

- `RapidOcrTextRecognizer`: `IOcrEngine` の実装（`EngineId` は `rapidocr`、`EngineName` は `RapidOCR`）。
- `RapidOcrOptions`: 調整値（開発者が部品へ渡す不変の値）。
- `RapidOcrModelFiles`: モデルと辞書の置き場所（ファイル名の単一所有者）。
- 内部手順（前処理・DB の事後処理・CTC の復号）は `internal` です（単体テストからのみ参照します）。

## 4. 依存

- `EsUtil.Platform.Core`（画像・`IOcrEngine`・座標型）。
- `Microsoft.ML.OnnxRuntime`（推論。ネイティブ DLL を含みます）。

## 5. 対応フレームワーク

`net10.0-windows10.0.17763.0`（Windows 専用）。 Native AOT とトリムに対応します。

## 6. テスト

`tests/` の xUnit v3 + MTP で検証します。

```powershell
dotnet test --project EsUtil/Feature.TextRecognition.RapidOcr/tests/EsUtil.Feature.TextRecognition.RapidOcr.Tests.csproj
```

- 純粋な手順（辞書・CTC の復号・DB の事後処理・調整値の補正）は、モデル無しで検証します。
- 実際の認識は、テストの出力へモデルを置いた場合だけ実行します（無い場合は `Assert.SkipUnless` で省略）。

## 7. ドキュメント

- [API リファレンス](docs/SPEC_API.md)
- [システム仕様書](docs/SPEC_System.md)
- [EsUtil の規約](../../.github/copilot-instructions.md)
- [文字認識の計算層と提示層](../Feature.TextRecognition.Core/README.md)
- [共通基盤（画像・`IOcrEngine`）](../Platform.Core/README.md)

## 8. ライセンス

[MIT License](LICENSE)
