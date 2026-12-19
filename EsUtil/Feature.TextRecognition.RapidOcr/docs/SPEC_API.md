# EsUtil.Feature.TextRecognition.RapidOcr API リファレンス

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `RapidOcrTextRecognizer`](#21-rapidocrtextrecognizer)
  - [2.2 `RapidOcrOptions`](#22-rapidocroptions)
  - [2.3 `RapidOcrModelFiles`](#23-rapidocrmodelfiles)
  - [2.4 `RapidOcrAssets`](#24-rapidocrassets)
  - [2.5 `RapidOcrAssetStatus` / `RapidOcrDownloadProgress`](#25-rapidocrassetstatus--rapidocrdownloadprogress)
- [3. 使用例](#3-使用例)
- [4. 制限事項](#4-制限事項)

## 1. 前提条件

- 対象フレームワークは `net10.0-windows10.0.17763.0` です。 Windows 10 バージョン 1809（ビルド 17763）以降で動作します。
- Native AOT に対応します（`IsAotCompatible=true`）。
- モデルと辞書は同梱しません。 置き場所は `RapidOcrOptions.ModelDirectory`（既定はアプリのフォルダー配下の `models/rapidocr`）です。 ONNX Runtime のネイティブ DLL は取得するか、アプリのフォルダーへ同梱します。

## 2. 公開 API

### 2.1 `RapidOcrTextRecognizer`

RapidOCR（PP-OCRv5 / ONNX Runtime）で画像から文字を取り出す `IOcrEngine` の実装です（`public sealed class`。 `IOcrEngine` と `IDisposable` を実装します）。

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `RapidOcrTextRecognizer(RapidOcrOptions? options = null)` | コンストラクター | 調整値（`Normalize()` 済み）で初期化します。 null の場合は `RapidOcrOptions.Default` を使います。 |
| `EngineName` | `string`（get） | `"RapidOCR"` です。 |
| `EngineId` | `string`（get） | `"rapidocr"` です。 |
| `DisplayName` | `string`（get） | `"RapidOCR（ONNX）"` です。 |
| `MaxImageDimension` | `int`（get） | `0`（上限なし）です。 検出の入力の長辺は `RapidOcrOptions.DetectionInputLimit` へ縮めます。 |
| `ModelFiles` | `RapidOcrModelFiles`（get） | モデルと辞書の置き場所です。 |
| `GetAvailability()` | `TextRecognitionAvailability` | 利用できるかと言語を返します。 判定はキャッシュします。 |
| `RefreshAvailability()` | `TextRecognitionAvailability` | 可用性を測り直し、キャッシュを更新して返します。 |
| `RecognizeAsync(EsReadOnlyBitmap image, TextRecognitionLanguage language, CancellationToken cancellationToken = default)` | `Task<TextRecognitionResult?>` | 画像を指定した言語で認識します。 利用できない場合は `null` を返します。 |
| `Dispose()` | `void` | 推論に使うネイティブの資源を破棄します。 |

- 認識は別スレッドで実行し、呼び出し側のスレッド（UI）を止めません。
- `ArgumentNullException`（`image` / `language` が null）、`OperationCanceledException`（取り消し）を送出します。

### 2.2 `RapidOcrOptions`

RapidOCR の調整値（`public sealed record`）です。 `Normalize()` が値を安全域へ補正します。

| メンバー | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| `DefaultModelDirectoryName` | `string`（const） | `"models/rapidocr"` | モデルと辞書を置くフォルダーの既定の名前です。 |
| `ModelDirectory` | `string` | アプリのフォルダー配下の `models/rapidocr` | モデルと辞書を置くフォルダーです。 |
| `RuntimeDirectory` | `string` | 空（`Normalize()` が `ModelDirectory` の下の `runtime` を補います） | ONNX Runtime のネイティブ DLL を置くフォルダーです。 |
| `DetectionInputLimit` | `int` | `1280` | 検出へ渡す画像の長辺の上限（ピクセル）です。 |
| `DetectionThreshold` | `double` | `0.3` | 文字らしさのしきい値（0〜1）です。 |
| `UnclipRatio` | `double` | `1.5` | 検出した領域を広げる比率です。 |
| `RecognitionHeight` | `int` | `48` | 認識へ渡す行の高さ（ピクセル）です。 |
| `MaxRecognitionWidth` | `int` | `1600` | 認識へ渡す行の幅の上限（ピクセル）です。 |
| `MinimumTextScore` | `double` | `0.5` | 行として残す確信度の下限です。 |
| `MinimumLineHeight` | `int` | `3` | 行の最小の高さ（元画像ピクセル）です。 |
| `Default` | `RapidOcrOptions`（static・get） | 既定値 | 既定の調整値です。 |
| `Normalize()` | `RapidOcrOptions` | - | しきい値・倍率・寸法を安全域へ収めた調整値を返します。 |

### 2.3 `RapidOcrModelFiles`

RapidOCR のモデルと辞書の置き場所を表すレコードです（`public sealed record`）。

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `RapidOcrModelFiles(string Directory, string DetectionModel, string RecognitionModel, string Dictionary)` | コンストラクター | フォルダーと各ファイルのパスを保持します。 |
| `DetectionModelFileName` | `string`（const） | `"ch_PP-OCRv5_det_mobile.onnx"` です。 |
| `RecognitionModelFileName` | `string`（const） | `"ch_PP-OCRv5_rec_mobile.onnx"` です。 |
| `DictionaryFileName` | `string`（const） | `"ppocrv5_dict.txt"` です。 |
| `FromDirectory(string modelDirectory)` | `RapidOcrModelFiles`（static） | フォルダーから各ファイルのパスを組み立てます（存在は確かめません）。 空白の場合は `ArgumentException` を送出します。 |
| `Exists()` | `bool` | 検出モデル・認識モデル・辞書の 3 つが揃っているかを返します。 |

### 2.4 `RapidOcrAssets`

RapidOCR のモデルとネイティブ DLL を、要求されたときに取得する静的クラスです。

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `DetectionModelUri` / `RecognitionModelUri` / `DictionaryUri` | `string`（const） | モデルと辞書の取得元です。 |
| `RuntimePackageUriFormat` | `string`（const） | ONNX Runtime のパッケージの取得元の書式です（`{0}` に版を入れます）。 |
| `GetStatus(RapidOcrOptions? options = null)` | `RapidOcrAssetStatus`（static） | モデルと DLL の状態を返します。 null の場合は `RapidOcrOptions.Default` を使います。 |
| `IsRuntimeAvailable(RapidOcrOptions options)` | `bool`（static） | ONNX Runtime のネイティブ DLL が見つかるかを返します。 取得した DLL、アプリのフォルダー、同梱された DLL の順に探します。 `options` が null の場合は `ArgumentNullException` を送出します。 |
| `LoadNativeRuntime(RapidOcrOptions options)` | `void`（static） | 取得したネイティブ DLL を読み込みます。 無い場合や読み込めない場合は何もしません。 `options` が null の場合は `ArgumentNullException` を送出します。 |
| `DownloadAsync(RapidOcrOptions? options = null, IProgress<RapidOcrDownloadProgress>? progress = null, CancellationToken cancellationToken = default)` | `Task<RapidOcrAssetStatus>`（static） | モデルとネイティブ DLL を取得し（揃っているものは取得しない）、取得後の状態を返します。 失敗しても例外にせず、取得できたところまでの状態を返します。 取り消しは `OperationCanceledException` を送出します。 |

### 2.5 `RapidOcrAssetStatus` / `RapidOcrDownloadProgress`

| 型 | メンバー | 説明 |
| --- | --- | --- |
| `RapidOcrAssetStatus` | `ModelsAvailable` / `RuntimeAvailable` / `ModelDirectory` / `RuntimeDirectory` | モデルと辞書が揃っているか、ネイティブ DLL が見つかるか、それぞれの置き場所です。 |
| `RapidOcrAssetStatus` | `IsReady` / `MissingCount` | 両方が揃っているか / 取得が必要なものの数（モデルが無ければ 3、DLL が無ければ 1）です。 |
| `RapidOcrDownloadProgress` | `Item` / `CompletedItems` / `TotalItems` / `BytesReceived` / `TotalBytes` | 取得中のファイル名、取得し終えた数、全体の数、受け取ったバイト数、全体のバイト数（不明なら `null`）です。 |

## 3. 使用例

```csharp
using EsUtil.Feature.TextRecognition.RapidOcr;
using EsUtil.Platform.Core.Ocr;

// モデルと DLL を取得する（利用者の指示で 1 回だけ。 失敗しても例外にせず状態を返す）
var status = await RapidOcrAssets.DownloadAsync(options, progress, cancellationToken);
if (!status.IsReady)
{
    return;
}

// モデルの置き場所を指定して作る（省略時は models/rapidocr）
using var recognizer = new RapidOcrTextRecognizer(new RapidOcrOptions
{
    ModelDirectory = Path.Combine(AppContext.BaseDirectory, "models", "rapidocr"),
});

var availability = recognizer.GetAvailability();
if (!availability.IsAvailable)
{
    return;
}

var result = await recognizer.RecognizeAsync(image, availability.Languages[0], cancellationToken);
```

## 4. 制限事項

- **モデルとネイティブ DLL は同梱しません**。 取得するか、ホストが配置します。 無い場合は例外にせず「利用できない」として扱い、認識は `null` を返します。
- **推論は ONNX Runtime だけで完結します**。 `DownloadAsync` を呼ばない限り外部へ通信しません。
- **エンジンは破棄できます**（`Dispose`）。 `RapidOcrAssets.LoadNativeRuntime` で読み込んだ DLL はプロセスの寿命に合わせます。
- 内部手順（前処理・DB の事後処理・CTC の復号・辞書）は `internal`（`Internal/`）です（利用側から参照できません）。
