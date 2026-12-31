# EsUtil.Feature.TextRecognition.Engines API リファレンス

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `TextRecognizerFactory`](#21-textrecognizerfactory)
- [3. 使用例](#3-使用例)
- [4. 制限事項](#4-制限事項)

## 1. 前提条件

- 対象フレームワークは `net10.0-windows10.0.17763.0` です。 Windows 10 バージョン 1809（ビルド 17763）以降で動作します。
- Native AOT に対応します（`IsAotCompatible=true`）。
- 認識の手順・エンジンの優先順・フォールバックの規則は `EsUtil.Feature.TextRecognition.Core` が所有します。 本アセンブリはエンジンの実装を選び、生成します。

## 2. 公開 API

### 2.1 `TextRecognizerFactory`

エンジンを選び、指定に応じた実装を生成する `ITextRecognizerFactory` の実装です（`public sealed class`）。

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `TextRecognizerFactory(ILogger? logger = null, RapidOcrOptions? rapidOcrOptions = null, TextRecognitionEngine engine = TextRecognitionEngine.Auto)` | コンストラクター | エンジンを選ぶ仕組みを初期化します。 `logger` が null の場合は記録しません。 `rapidOcrOptions` が null の場合は `DefaultRapidOcrOptions` を使います。 |
| `RapidOcrRoot` | `string`（static・get） | RapidOCR のモデルと DLL を置くフォルダーの既定の位置（`%LOCALAPPDATA%\EsUtil\ocr\rapidocr`）です。 |
| `DefaultRapidOcrOptions` | `RapidOcrOptions`（static・get） | `RapidOcrRoot` 配下の `models` と `runtime` を指す既定の調整値です（`Normalize()` 済み）。 |
| `Engine` | `TextRecognitionEngine` | 指定するエンジン（取得・設定）。 既定は `Auto`。 `TextRecognitionEngines.All` に含まれない値は `Auto` へ戻します。 |
| `ActiveEngine` | `TextRecognitionEngine`（get） | 実際に使うエンジンです。 可用性の判定はキャッシュを使います（測り直す場合は `RefreshAvailability` を呼びます）。 |
| `ActiveEngineId` | `string`（get） | 実際に使うエンジンの識別子です。 |
| `ActiveEngineName` | `string`（get） | 実際に使うエンジンの表示名です。 |
| `Logger` | `ILogger` | 試行の記録に使うロガー（取得・設定）。 null を設定すると記録しません。 |
| `GetAvailability()` | `TextRecognitionAvailability` | 実際に使うエンジンの可用性（利用可否・言語・長辺の上限）を返します。 |
| `RefreshAvailability()` | `TextRecognitionAvailability` | 作成済みのすべてのエンジンの可用性を測り直し、測り直したあとの可用性を返します。 |
| `Create()` | `IOcrEngine` | 指定に応じたエンジン（指定したエンジンを先頭にした試行の並び）を返します。 同じ指定の間は同じ実装を返します。 |
| `GetRapidOcrStatus()` | `RapidOcrAssetStatus` | RapidOCR のモデルと DLL が揃っているかを返します。 |
| `DownloadRapidOcrAsync(IProgress<RapidOcrDownloadProgress>? progress = null, CancellationToken cancellationToken = default)` | `Task<RapidOcrAssetStatus>` | RapidOCR のモデルと DLL を取得し、取得後の状態を返します。 取得後は可用性を測り直します。 |

- 指定したエンジンが利用できない場合も例外にしません。 `Create()` は指定を先頭にし、後ろへ優先順の残りを並べた試行の並びを返します。
- `Engine` を変更すると、次に `Create()` を呼んだときに新しい指定に応じた並びを作ります。

## 3. 使用例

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
// RapidOCR のモデルと DLL を、利用者の指示で取得する
if (!factory.GetRapidOcrStatus().IsReady)
{
    var status = await factory.DownloadRapidOcrAsync(progress, cancellationToken);
}
```

## 4. 制限事項

- **本アセンブリを参照した場合だけ** OneOCR・RapidOCR（ONNX Runtime）の実装が配布物へ入ります。 Windows の OCR だけを使う利用者は `EsUtil.Feature.TextRecognition.Core` だけで動きます。
- **RapidOCR のモデルとネイティブ DLL は同梱しません**。 `DownloadRapidOcrAsync` で取得するか、ホストが配置します。
- **この型は破棄できません**（`IDisposable` を持ちません）。 RapidOCR のネイティブ資源はプロセスの寿命に合わせます。
- エンジンの実装は 1 つずつ作り、使い回します（切り替えのたびに作り直しません）。
