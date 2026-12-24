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
- **エンジンを差し替えられる**: 認識は `EsUtil.Platform.Core.Ocr.IOcrEngine` の実装（Windows の OCR・OneOCR・RapidOCR）が担い、`OcrEngineChain` が**優先順に試します**（利用できない・文字が無い・失敗した場合は次へ進む）。 採用したエンジンの名前は結果（`.ocr.json`）へ残ります。 **利用できないエンジンは理由（不足しているファイル名・配置先）とともに `Warning` で 1 回だけ記録**します（`RefreshAvailability` で測り直すと再び記録します）。 **エンジンの生成は本層が行いません**（`ITextRecognizerFactory` の実装が行います。 実装は `EsUtil.Feature.TextRecognition.Engines` が持つ）。
- **小さい文字のために拡大してから認識する**: 長辺の上限に収まるなら 1.5 倍へ拡大します（PowerToys の Text Extractor と同じ方針。 画面上の小さいフォントの認識率が上がります）。 収まらなければ等倍、それでも収まらなければ縮小します。 最小の辺が 64 ピクセル未満の画像は余白で埋めます。 **拡大したときはエンジンの好みに応じて輪郭を強調**します（`IOcrEngine.PreferredSharpenAmount`。 Windows の OCR は既定で輪郭を強調します）。
- **言語ごとに行の文字列を選ぶ**: 日本語・中国語は単語を Unicode の文字種で詰めて連結し（「文 字 認 識」にしない）、それ以外は**エンジンが返した行の文字列をそのまま使います**（英語・コードの空白が正しく保たれる）。
- **位置は元画像ピクセル**: 拡大・縮小・余白を戻して元画像の座標で返します。
- **結果を JSON へ保存**: `<画像名>.ocr.json`（元画像の拡張子を置き換える）へ保存し、後から表示を再現できます。
- **重ね表示の描画計画**: 行ごとに描く文字・大きさ（と行の下地の矩形）を UI 非依存の値で返します（Snipping Tool と同じ見た目）。 **画像の位置以外は覆いません**（全面を半透明で覆うと画像が灰色になるため）。 4 つの UI（AvaloniaUI / MewUI / WinUI3 / WinForms）は同じ見た目になります。
- **文字を選べる**: `TextRecognitionTextMap` が文字ごとの位置を持ち、押した位置の文字・語の選択・複数行にまたがる範囲の文字列を取り出せます。 選択の矩形も描画計画が返すため、UI は矩形を塗るだけで選択を表示できます。 **ドラッグ中は行の帯から外れても選択が付いてきます**（最も近い行へ寄せ、行の外へ出た X は端へ丸めます。 文字の上だけを対象にすると、斜めにドラッグしたとき選択が途中で止まり、ポインターの位置と選択の範囲が食い違うため）。
- **選択方式は行選択と矩形選択の 2 つ**（`TextRecognitionSelectionMode`。 既定は**行選択方式**）。 行選択方式は、始点の行は始点から行末まで・中間の行は行全体・終点の行は行頭から終点までを選びます。 矩形選択方式は、マウスの押下（始点）と現在位置（終点）を対角とする**元画像ピクセルの矩形**と少しでも重なる文字を文字単位で選びます（単語の間の空白も矩形と重なれば選択とコピーに含めます）。 **文字の判定と選択のハイライトは、重ねて描く文字の実寸（`ITextRecognitionTextMeasurer`）から求めた位置で行います**（OCR の単語の矩形は実際に描いた文字の幅と一致しないため、それで判定すると選択の端がマウスの位置とずれます）。 矩形選択でも**文字の上で押したときだけ選択を始め**、ダブルクリックの語選択・全選択・コピーはどちらの方式でも使えます。 方式を変えると選択は解除されます。 ドラッグ中に描くのは選択した文字のハイライトだけです（矩形の枠線は描きません）。
- **取り出し方（モード）**: 領域（行ごと）・1 行・表（タブ区切り。 Excel へ貼れる）・単語（指定した位置の語）の 4 種を持ちます。

## 2. 使い方

```csharp
using EsUtil.Feature.TextRecognition;
using EsUtil.Platform.Core.Native.Win;

// 1. 認識の窓口を作る（エンジンの実装は共通基盤の Windows OCR を固定で渡す）
var core = new TextRecognitionCore(new WinOcrTextRecognizer(), logger);

//    複数のエンジンから選ぶ場合は ITextRecognizerFactory の実装を渡す
//    （実装は EsUtil.Feature.TextRecognition.Engines の TextRecognizerFactory）
//    var core = new TextRecognitionCore(factory, logger);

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
//    文字の実寸は UI のコントロール（ITextRecognitionTextMeasurer の実装）から受け取る
var presenter = new TextRecognitionPresenter { ImageDisplayRect = imageDisplayRect, Measurer = overlay };
presenter.SetDocument(document);
var plan = presenter.ResolveDrawPlan();
// plan.Lines の行の下地を塗り、行の TextX / TextY から文字を描く（画像の位置以外は覆わない）

// 5. 選択は提示層が持つ（押した位置・語・全選択・範囲の文字列）
if (presenter.TryHitTest(displayPoint, out var position))
{
    var text = presenter.GetText();
}
```

### 2.1 結果を保存する・読み込む

```csharp
using EsUtil.Feature.TextRecognition;

// 画像のパスから <画像名>.ocr.json を書き出す
core.SaveForImage(imagePath, document);

// 後から読み込む（ファイルが無い・読めない場合は false。 例外は投げない）
if (core.TryLoadForImage(imagePath, out var loaded))
{
    // loaded を使う
}
```

### 2.2 言語を選ぶ

既定では **日本語 → 英語 → 取得できた先頭** の順に選びます。 優先する言語は `TextRecognitionOptions.PreferredLanguageTags` で変えられます。

## 3. 含まれるもの

`TextRecognitionCore`（認識・保存・読み込み・書式の窓口）・`TextRecognitionPresenter`（結果・選択・表示矩形・文字の実寸を持ち、描画計画を解決する提示層の窓口）・`TextRecognitionDocument` / `TextRecognitionDocumentLine`（結果と行）・`TextRecognitionJson`（JSON の書式とパス）・`TextRecognitionOptions`（調整値）・`TextRecognitionDrawPlan` / `TextRecognitionDrawLine` / `TextRecognitionAppearance`（重ね表示の計画・行ごとの文字と大きさ・外観）・`TextRecognitionSelectionMode`（ドラッグの選択方式）・`ITextRecognitionTextMeasurer` / `TextRecognitionTextMetrics`（UI が実装する文字の実寸と文字の境界の位置）・`ITextRecognizerFactory`（エンジンを選ぶ手段の契約）・`OcrEngineChain` / `OcrEngineAttempt` / `OcrEngineAttemptOutcome`（複数のエンジンを優先順に試した結果）。

計画は**文字の位置と、その位置へ描く文字列・文字の大きさ・描き始めの位置**を持ちます（UI は矩形を塗って文字を描くだけで、Snipping Tool のように画像の上の同じ位置へ結果が重なります）。 **描画項目は行の下地 → 選択 → 枠線 → 文字の順**を `ResolveDrawItems()` が単一所有し、4 つの UI で重なり方を揃えます。 **文字の実寸は UI が測ります**（`ITextRecognitionTextMeasurer`。 字幅は UI のフォントで決まるため、測った位置と描いた位置を一致させる必要があります）。

認識の抽象（`ITextRecognizer`）と Windows の実装（`WinOcrTextRecognizer`）は `EsUtil.Platform.Core` が持ちます。

## 4. 依存

- `EsUtil.Platform.Core`（共通基盤。 画像・幾何・OCR の抽象と Windows の実装）
- `Microsoft.Extensions.Logging.Abstractions`（ログの定義だけを持ち、出力先はホストが決める）

**エンジンの実装は参照しません**（OneOCR / RapidOCR の実装を持つのは `EsUtil.Feature.TextRecognition.Engines` です。 エンジンの生成は `ITextRecognizerFactory` の実装が行います）。

規則は [`.github/依存関係.md`](../../.github/依存関係.md)。

## 5. 対応フレームワーク

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（.NET 10） |
| Native AOT | 対応（`IsAotCompatible=true`。 JSON はソース生成を使う） |
| 前提 | Windows の OCR 言語（設定 > 時刻と言語 > 言語 > 光学式文字認識） |

## 6. テスト

`tests/`（xUnit v3 + MTP）。 言語の選択・行の文字列の組み立て・位置の写像・エンジンの試行の順序・描画計画・JSON の往復とパス・結果の保存と読み込みを検証します。 OS の OCR を呼ぶ確認は `EsUtil.Platform.Core` のテストが行い、言語が無い環境は読み飛ばします。

手順は [`.github/検証規約.md`](../../.github/検証規約.md)。

## 7. ドキュメント

- 層の帰属 … [`../README.md`](../README.md)
- 依存の許可範囲 … [`.github/依存関係.md`](../../.github/依存関係.md)
- API リファレンス … [`docs/SPEC_API.md`](docs/SPEC_API.md)
- システム仕様書 … [`docs/SPEC_System.md`](docs/SPEC_System.md)

## 8. ライセンス

[MIT License](LICENSE)
