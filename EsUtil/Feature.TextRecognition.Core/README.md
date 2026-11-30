# EsUtil.Feature.TextRecognition.Core

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.TextRecognition.Core.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![License](https://img.shields.io/badge/License-MIT-3DA639)

**対応 OS**: Windows 専用（`net10.0-windows10.0.17763.0`）。 Windows 10 バージョン 1809（ビルド 17763）以降

画像から文字を取り出す**文字認識（OCR）**の UI 非依存の計算層と提示層です。 名前空間は `EsUtil.Feature.TextRecognition`、アセンブリ名は `EsUtil.Feature.TextRecognition.Core` です。

認識は Windows の OCR（`Windows.Media.Ocr`）を使います。 追加のモデル・ネイティブ DLL を持たず、完全にローカルで動きます。 この層は**認識の手順（言語の選択・縮小・行の組み立て・位置の写像）と、結果の保存・重ね表示の計画**を持ち、OS の呼び出し（`ITextRecognizer` の実装）は `EsUtil.Platform.Core` が持ちます。

## 1. 概要

- **Windows の OCR 言語を使う**: 日本語・英語などの認識言語は Windows の言語オプションで入ります。 言語が無い環境でも例外にせず「利用できない」として扱います。
- **日本語に余分な空白を入れない**: OS の行の文字列は単語を空白で連結するため、そのまま使うと「文 字 認 識」になります。 単語の位置の間隔と文字の種類から行の文字列を組み立てます。
- **位置は元画像ピクセル**: 長辺が認識の上限（10000 ピクセル）を超える画像は縮小して認識し、結果の位置を元画像の座標へ戻します。
- **結果を JSON へ保存**: `<画像名>.ocr.json`（元画像の拡張子を置き換える）へ保存し、後から表示を再現できます。
- **重ね表示の描画計画**: 文字の位置を除いた半透明のマスク（Snipping Tool の文字選択に近い見た目）を、UI 非依存の矩形の一覧として返します。 4 つの UI（AvaloniaUI / MewUI / WinUI3 / WinForms）は同じ見た目になります。

## 2. 使い方

```csharp
using EsUtil.Feature.TextRecognition;
using EsUtil.Platform.Core.Native.Win;

// 1. 認識の窓口を作る（実装は共通基盤の Windows OCR）
var core = new TextRecognitionCore(new WinOcrTextRecognizer(), logger);

// 2. 画像を認識する（元画像は変更しない）
var document = await core.RecognizeAsync(readOnlyBitmap, cancellationToken);
if (document is null)
{
    // 言語が無い・認識できなかった（理由はログに出る）
    return;
}

// 3. 結果の文字列（行を改行で連結したもの）
var text = document.Text;

// 4. 画像へ重ねる描画計画（表示矩形はプレビュー内の画像の位置）
var presenter = new TextRecognitionPresenter();
var plan = presenter.ResolveDrawPlan(document, imageDisplayRect);
// plan.MaskRects を半透明で塗り、plan.Lines の行の下地を塗って文字を描く
```

### 2.1 結果を保存する・読み込む

```csharp
using EsUtil.Feature.TextRecognition;

// 画像のパスから <画像名>.ocr.json を書き出す
core.SaveForImage(imagePath, document);

// 後から読み込む（ファイルが無い・読めない場合は null）
var loaded = core.TryLoadForImage(imagePath);
```

### 2.2 言語を選ぶ

既定では **日本語 → 英語 → 取得できた先頭** の順に選びます。 優先する言語は `TextRecognitionOptions.PreferredLanguageTags` で変えられます。

## 3. 含まれるもの

`TextRecognitionCore`（認識・保存・読み込みの窓口）・`TextRecognitionDocument` / `TextRecognitionDocumentLine`（結果と行）・`TextRecognitionJson`（JSON の書式とパス）・`TextRecognitionOptions`（調整値）・`TextRecognitionPresenter` / `TextRecognitionDrawPlan` / `TextRecognitionDrawLine` / `TextRecognitionAppearance`（重ね表示の計画・行ごとの文字と大きさ・外観）。

計画は**文字の位置と、その位置へ描く文字列・文字の大きさ**を持ちます（UI は矩形を塗って文字を描くだけで、Snipping Tool のように画像の上の同じ位置へ結果が重なります）。

認識の抽象（`ITextRecognizer`）と Windows の実装（`WinOcrTextRecognizer`）は `EsUtil.Platform.Core` が持ちます。

## 4. 依存

- `EsUtil.Platform.Core`（共通基盤。 画像・幾何・OCR の抽象と Windows の実装）
- `Microsoft.Extensions.Logging.Abstractions`（ログの定義だけを持ち、出力先はホストが決める）

規則は [`.github/依存関係.md`](../../.github/依存関係.md)。

## 5. 対応フレームワーク

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（.NET 10） |
| Native AOT | 対応（`IsAotCompatible=true`。 JSON はソース生成を使う） |
| 前提 | Windows の OCR 言語（設定 > 時刻と言語 > 言語 > 光学式文字認識） |

## 6. テスト

`tests/`（xUnit v3）。 言語の選択・行の文字列の組み立て・位置の写像・マスクの分解・描画計画・JSON の往復とパス・結果の保存と読み込みを検証します。 OS の OCR を呼ぶ確認は `EsUtil.Platform.Core` のテストが行い、言語が無い環境は読み飛ばします。

手順は [`.github/検証手順.md`](../../.github/検証手順.md)。

## 7. ドキュメント

- 層の帰属 … [`../README.md`](../README.md)
- 依存の許可範囲 … [`.github/依存関係.md`](../../.github/依存関係.md)
- API リファレンス … [`docs/SPEC_API.md`](docs/SPEC_API.md)
- システム仕様書 … [`docs/SPEC_System.md`](docs/SPEC_System.md)

## 8. ライセンス

[MIT License](LICENSE)
