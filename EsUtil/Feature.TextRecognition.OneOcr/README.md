# EsUtil.Feature.TextRecognition.OneOcr

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.TextRecognition.OneOcr.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![License](https://img.shields.io/badge/License-MIT-3DA639)

**対応 OS**: Windows 専用（`net10.0-windows10.0.17763.0`）。 Windows 10 バージョン 1809（ビルド 17763）以降

**OneOCR**（Windows 11 の Snipping Tool が同梱する `oneocr.dll`）で画像から文字を取り出す、UI 非依存の
`IOcrEngine` の実装です。 名前空間は `EsUtil.Feature.TextRecognition.OneOcr`、アセンブリ名は
`EsUtil.Feature.TextRecognition.OneOcr` です。

`EsUtil.Feature.TextRecognition.Core`（認識の手順・結果・重ね表示の計画）とは**差し替え可能な関係**にあります。

## 1. 概要

- **追加の配布物が不要**: Windows 11 の Snipping Tool（`Microsoft.ScreenSketch`）が持つネイティブ ライブラリとモデルを使います（外部への送信・追加のダウンロードは行いません）。
- **可用性は動的に判定してキャッシュする**: Snipping Tool が無い・ファイルが読めない環境は例外にせず「利用できない」を返します。 判定は `OcrAvailabilityCache` が保持し、`RefreshAvailability()` が呼ばれたときだけ測り直します。
- **位置は画像ピクセル**: 4 点の外接枠を画像の内側へ収めた整数矩形にして返します。
- **Native AOT で動く**: P/Invoke は `LibraryImport` が生成し、構造体はポインターから直接読みます。

### 1.1 DLL の読み込み（実測にもとづく制約）

**Snipping Tool のフォルダーから `NativeLibrary.Load` すると `E_ACCESSDENIED` で失敗します**（実測 2026-12-01）。
そのため本パッケージは **DLL だけ**を `%LOCALAPPDATA%\EsUtil\ocr\oneocr\<パッケージのフォルダー名>` へ 1 回コピーし、
そこから読み込みます（`OneOcrRuntime` が単一所有する）。

- **モデル（`oneocr.onemodel`）はコピーしません**: Snipping Tool のインストール先のファイルをそのまま参照します（読み取りは許可されている）。
- **版ごとに別のフォルダー**を使うため、Snipping Tool が更新されたら新しい DLL がコピーされます。
- **アプリやリポジトリへは同梱しません**（配布物へ Snipping Tool のファイルを含めない）。

## 2. 使い方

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

`EsUtil.Platform.Core.Ocr.IOcrEngine` の共通の入力（`EsReadOnlyBitmap` と `TextRecognitionLanguage`）と
出力（`TextRecognitionResult`）を使うため、`OcrEngineChain`（`EsUtil.Feature.TextRecognition.Core`）で
ほかのエンジンと優先順に組み合わせられます。

## 3. 含まれるもの

- `OneOcrEngine`: `IOcrEngine` の実装（`EngineId` は `oneocr`）。
- `OneOcrLocator`: Snipping Tool のインストール先の解決（最も新しい版を選ぶ）。
- `OneOcrRuntime`: 読み込める置き場所への DLL の用意（版ごとに 1 回）。
- `OneOcrFiles`: ファイル名と置き場所の規則（単一所有）。
- ネイティブの呼び出し（`OneOcrNative` / `OneOcrSession`）は `internal` です。

## 4. 依存

- `EsUtil.Platform.Core`（画像・`IOcrEngine`・座標型）。

外部の NuGet パッケージは参照しません（Snipping Tool のファイルだけを使います）。

## 5. 対応フレームワーク

`net10.0-windows10.0.17763.0`（Windows 専用）。 Native AOT とトリムに対応します。

## 6. テスト

`tests/` の xUnit v3 + MTP で検証します。

```powershell
dotnet test --project EsUtil/Feature.TextRecognition.OneOcr/tests/EsUtil.Feature.TextRecognition.OneOcr.Tests.csproj
```

- 置き場所の規則・可用性のキャッシュは、Snipping Tool が無い環境でも検証します。
- 実際の認識は、Snipping Tool が入っている環境だけ実行します（無い場合は `Assert.SkipUnless` で省略）。

## 7. ドキュメント

- [API リファレンス](docs/SPEC_API.md)
- [システム仕様書](docs/SPEC_System.md)
- [EsUtil の規約](../../.github/copilot-instructions.md)
- [文字認識の計算層と提示層](../Feature.TextRecognition.Core/README.md)
- [共通基盤（画像・`IOcrEngine`）](../Platform.Core/README.md)

## 8. ライセンス

[MIT License](LICENSE)
