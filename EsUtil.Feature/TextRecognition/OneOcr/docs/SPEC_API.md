# EsUtil.Feature.TextRecognition.OneOcr API リファレンス

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `OneOcrEngine`](#21-oneocrengine)
  - [2.2 `OneOcrLocator`](#22-oneocrlocator)
  - [2.3 `OneOcrRuntime`](#23-oneocrruntime)
  - [2.4 `OneOcrFiles`](#24-oneocrfiles)
- [3. 使用例](#3-使用例)
- [4. 制限事項](#4-制限事項)

## 1. 前提条件

- 対象フレームワークは `net10.0-windows10.0.17763.0` です。 Windows 10 バージョン 1809（ビルド 17763）以降で動作します。
- Native AOT に対応します（`IsAotCompatible=true`）。
- OneOCR のファイル（`oneocr.dll` / `onnxruntime.dll` / `oneocr.onemodel`）は Windows 11 の Snipping Tool（`Microsoft.ScreenSketch`）が同梱するものを使用します。 本パッケージへは同梱しません。

## 2. 公開 API

### 2.1 `OneOcrEngine`

OneOCR（Windows 11 の Snipping Tool が同梱する `oneocr.dll`）で画像から文字を取り出す `IOcrEngine` の実装です（`public sealed class`。 `IOcrEngine` と `IDisposable` を実装します）。

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `OneOcrEngine()` | コンストラクター | エンジンを初期化します。 可用性の判定は最初の問い合わせまで行いません。 |
| `EngineName` | `string`（get） | `"OneOCR"`（保存する結果へ残す名前）です。 |
| `EngineId` | `string`（get） | `"oneocr"`（設定の保存・ログへ残す識別子）です。 |
| `DisplayName` | `string`（get） | `"OneOCR（Snipping Tool）"`（利用者へ見せる名前）です。 |
| `MaxImageDimension` | `int`（get） | `0`（上限なし）です。 |
| `GetAvailability()` | `TextRecognitionAvailability` | 利用できるかと言語を返します。 判定はキャッシュします。 |
| `RefreshAvailability()` | `TextRecognitionAvailability` | 可用性を測り直し、キャッシュを更新して返します。 |
| `RecognizeAsync(EsReadOnlyBitmap image, TextRecognitionLanguage language, CancellationToken cancellationToken = default)` | `Task<TextRecognitionResult?>` | 画像を指定した言語で認識します。 利用できない場合は `null` を返します。 |
| `Dispose()` | `void` | ネイティブの資源を破棄します。 |

- 認識は別スレッドで実行し、呼び出し側のスレッド（UI）を止めません。
- `ArgumentNullException`（`image` / `language` が null）、`ObjectDisposedException`（破棄後）、`OperationCanceledException`（取り消し）を送出します。

### 2.2 `OneOcrLocator`

Snipping Tool のインストール先（`oneocr.dll` とモデル）を解決する静的クラスです。

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `PackageFamilyName` | `string`（const） | `"Microsoft.ScreenSketch_8wekyb3d8bbwe"`（Snipping Tool のパッケージ ファミリ名）です。 |
| `Find()` | `OneOcrFiles?`（static） | Snipping Tool のファイルの置き場所を探します。 複数の版がある場合は最も新しい版を選びます。 見つからない場合は `null` を返します。 |

### 2.3 `OneOcrRuntime`

Snipping Tool の DLL を読み込める置き場所（`%LOCALAPPDATA%\EsUtil\ocr\oneocr\<版>`）へ用意する静的クラスです。

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `Prepare(OneOcrFiles source, string? cacheRoot = null)` | `OneOcrFiles?`（static） | `source` の DLL と ONNX Runtime の DLL を版ごとのフォルダーへ 1 回だけコピーし、読み込める DLL とモデルの置き場所を返します。 モデルはコピーせず `source` のものを参照します。 用意できない場合は `null` を返します。 `source` が null の場合は `ArgumentNullException` を送出します。 |

### 2.4 `OneOcrFiles`

OneOCR のファイル（DLL・ランタイム・モデル）の置き場所を表すレコードです（`public sealed record`）。

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `OneOcrFiles(string Directory, string Library, string Runtime, string Model)` | コンストラクター | フォルダーと各ファイルのパスを保持します。 |
| `LibraryFileName` | `string`（const） | `"oneocr.dll"` です。 |
| `RuntimeFileName` | `string`（const） | `"onnxruntime.dll"` です。 |
| `ModelFileName` | `string`（const） | `"oneocr.onemodel"` です。 |
| `FolderName` | `string`（const） | `"SnippingTool"`（Snipping Tool のインストール先のフォルダー名）です。 |
| `FromDirectory(string directory)` | `OneOcrFiles`（static） | フォルダーから各ファイルのパスを組み立てます（存在は確かめません）。 |
| `Exists()` | `bool` | DLL・ランタイム・モデルのすべてが存在するかを返します。 |

## 3. 使用例

```csharp
using EsUtil.Feature.TextRecognition.OneOcr;
using EsUtil.Platform.Core.Ocr;

// 1. エンジンを作る（可用性の判定は最初の問い合わせまで行わない）
using var engine = new OneOcrEngine();

// 2. 使えるか確かめる（Snipping Tool が無い場合は IsAvailable が false）
var availability = engine.GetAvailability();
if (!availability.IsAvailable)
{
    return;
}

// 3. 認識する（言語は指定しない。 結果は行と単語の位置）
var result = await engine.RecognizeAsync(image, availability.Languages[0], cancellationToken);
```

## 4. 制限事項

- **Snipping Tool が必要です**: Windows 11 の Snipping Tool（`Microsoft.ScreenSketch`）が無い環境では利用できません（例外にせず「利用できない」を返します）。
- **Snipping Tool のファイルは同梱しません**。 DLL だけを `%LOCALAPPDATA%\EsUtil\ocr\oneocr` へコピーし、モデルは Snipping Tool のインストール先のものを参照します。
- ネイティブの構造体・呼び出し（`OneOcrNative` / `OneOcrSession` など）は `internal` です（利用側から参照できません）。
