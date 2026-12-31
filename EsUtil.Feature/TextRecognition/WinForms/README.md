# EsUtil.Feature.TextRecognition.WinForms

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.TextRecognition.WinForms.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![UI](https://img.shields.io/badge/UI-WinForms-8D46D6)
![License](https://img.shields.io/badge/License-MIT-3DA639)

> プロジェクト名: `EsUtil.Feature.TextRecognition.WinForms`（WinForms 版）。 認識の手順・結果・描画計画は `EsUtil.Feature.TextRecognition.Core` が持ちます。

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 機能一覧](#2-機能一覧)
- [3. システム要件](#3-システム要件)
- [4. インストール](#4-インストール)
- [5. クイックスタート](#5-クイックスタート)
- [6. 他の UI 版との違い](#6-他の-ui-版との違い)
- [7. カスタマイズ](#7-カスタマイズ)
- [8. ログ](#8-ログ)
- [9. 未対応](#9-未対応)
- [10. サンプルアプリケーション](#10-サンプルアプリケーション)
- [11. ドキュメント](#11-ドキュメント)
- [12. プロジェクト構成](#12-プロジェクト構成)
- [13. テスト](#13-テスト)
- [14. ライセンス](#14-ライセンス)

---

## 1. 概要

画像を**文字認識し、その結果を画像の上の同じ位置へ重ねて表示**する WinForms 版 のコントロールです。 **認識の手順**（言語の選択・拡大・行の組み立て）は `EsUtil.Feature.TextRecognition.Core` の `TextRecognitionCore` が、**選択の範囲・描画計画**は同じアセンブリの `TextRecognitionPresenter` が単一所有します。 本コントロールは**描画 API への写像と入力の転送だけ**を行います（判断・計算・文言を持ちません）。

- **画像の位置以外を覆いません**（全面を半透明で覆うと画像が灰色になるため。 重ねるのは行の下地と文字だけです）。
- **エンジンの実装を作りません**（`Factory`（`ITextRecognizerFactory`）をホストが渡します。 実装は `EsUtil.Feature.TextRecognition.Engines` の `TextRecognizerFactory` です）。
- **マウスとキーをコントロールが受け取ります**（ドラッグとダブルクリックで文字を選び、選択ハイライト上の右クリックメニューと Ctrl+C で選択文字をコピーします）。 公開メソッド（`TryBeginSelection` / `ExtendSelection` / `TrySelectWordAt` / `TryCopyAsync`）から操作することもできます。

## 2. 機能一覧

- **認識**: `Source`（認識する画像）と `ImageDisplayRect`（画像の表示矩形）を設定し、`RecognizeAsync` を呼びます。 結果は `Document` に入ります。
- **描画計画の表示**: `Plan`（`TextRecognitionDrawPlan`）の行の下地・選択・枠線・文字を表示します（**並べる順序は描画計画が定めます**）。
- **外観の指定**: `Appearance`（`TextRecognitionAppearance`）で認識ハイライト・選択ハイライト・文字・枠線の色と太さを指定します（選択ハイライトの既定色は薄い紫 `#993399FF`。 既定の外観は `TextRecognitionAppearance.Default`）。
- **角丸ハイライトと透明度**: 認識ハイライトを角丸で描き、ハイライト色・テキスト色のアルファ値で透明度を指定します。
- **文字の選択とコピー**: マウスのドラッグとダブルクリックで選び、複数行の選択にも対応し、Ctrl+C または選択ハイライト上のコンテキストメニューの「コピー」で選択文字をコピーします。 **選択方式は行選択と矩形選択の 2 つ**（`SelectionMode`。 既定は行選択）で、行選択は始点行の始点〜行末・中間の行は行全体・終点行は行頭〜終点、矩形選択はドラッグの始点と終点を対角とする矩形（元画像ピクセル）と重なる文字を文字単位で選びます（単語間の空白も矩形内なら含めます）。 **行選択のドラッグ中は行の帯から外れても選択が付いてきます**（最も近い行へ寄せ、行の外へ出た X は端へ丸めます）。 ダブルクリックの語選択・全選択・コピーはどちらの方式でも使えます。
- **文字を読める形で置く**: 行の領域の内側へ、計画の `TextX` / `TextY` から描きます（位置はコアが文字の実寸から決めるため、UI 側で中央へ寄せません）。 コントロール自身が `ITextRecognitionTextMeasurer` を実装します（描画と同じ仕組みで測るため、選択の範囲と文字が一致します）。
- **選択と文字列**: `SelectionMode` / `Selection` / `RectangleSelection` / `HasSelection` / `TryBeginSelection` / `ExtendSelection` / `TrySelectWordAt` / `SelectAll` / `ClearSelection` と `GetText`（選択が無ければ全体）を持ちます。
- **保存と読み込み**: `SaveForImage` / `TryLoadForImage`（`<画像名>.ocr.json`）。
- **行が無ければ何もしない**: `Plan` が空の場合は描画しません。

## 3. システム要件

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| UI フレームワーク | Windows Forms（.NET 10） |
| 言語 | C# 14（.NET 10） |
| Native AOT | 対応（`IsAotCompatible=true`） |

---

## 4. インストール

```xml
<ProjectReference Include="..\..\..\EsUtil.Feature\\TextRecognition\\WinForms\src\EsUtil.Feature.TextRecognition.WinForms.csproj" />
```

必要な名前空間:

```csharp
using EsUtil.Feature.TextRecognition;          // TextRecognitionDocument など
using EsUtil.Feature.TextRecognition.Engines;  // TextRecognizerFactory（エンジンの実装）
using EsUtil.Feature.TextRecognition.WinForms;
```

---

## 5. クイックスタート

エンジンの実装（`TextRecognizerFactory`）を作り、コントロールへ渡します。

```csharp
// エンジンは 1 つだけ作って使い回す（優先順・フォールバックは EsUtil が持つ）
var factory = new TextRecognizerFactory();
var control = new TextRecognitionControl(factory);
parent.Controls.Add(control);

// 画像と、プレビュー内の画像の表示矩形を設定して認識する
control.Source = image;
control.ImageDisplayRect = imageDisplayRect;
var document = await control.RecognizeAsync(cancellationToken);

// 選択は表示座標（DIP）で行う（文字の上を押したときだけ true）
if (control.TryBeginSelection(pointerPoint))
{
    control.ExtendSelection(dragPoint);
}
var text = control.GetText();
```

`Plan` は状態が変わるたびにコントロールが作り直します（明示的に差し替えることもできます）。 計画だけを自分で解決する場合は、提示層を直接使えます。

```csharp
var presenter = new TextRecognitionPresenter { ImageDisplayRect = imageDisplayRect, Measurer = control };
presenter.SetDocument(document);
control.Plan = presenter.ResolveDrawPlan();
```

## 6. 他の UI 版との違い

4 つの UI 版で**同じ公開 API**（`Source` / `ImageDisplayRect` / `Engine` / `RecognizeAsync` / `Document` / `Selection` / `Plan` / `Appearance` / `GetText` ほか）を持ちます。

- 描画は WinForms の描画 API（GDI+）で計画の矩形を塗り、文字を描きます。 **画像はコントロールが `BackColor` の上へ描きます**（画像の外側は `BackColor` で埋めます）。 他の 3 版はホストが表示した画像の上へ重ねます。
- 文字の実寸計測は GDI+ の `MeasureCharacterRanges` で文字ごとの位置を測ります（描画と同じ、余白を持たない書式。 境界は文字の左端、末尾だけは最後の文字の右端）。
- 文字の大きさの基準は基底の `Font` です（`TextFontSize` のような専用のプロパティは持ちません。 `Font` を変えると行ごとのフォントを作り直します）。

## 7. カスタマイズ

| 変える対象 | 入口 |
| --- | --- |
| 認識エンジン | `Engine`（`Auto` / 個別指定）と `Factory`（`ITextRecognizerFactory`。 実装はホストが渡す） |
| 認識の対象の画像 | `Source` と `ImageDisplayRect`（画像の表示矩形。 DIP） |
| 認識ハイライトの見た目 | `Appearance`（`TextRecognitionAppearance`。 ハイライト色・テキスト色・枠線色・余白・角丸・枠線の太さ） |
| ログ | `Logger` と `LogPrefix`（既定 `[TextRecognition]`） |
| 画像の外側の色・文字の大きさの基準 | `BackColor`（基底の `Control.BackColor`）・`Font`（基底の `Control.Font`） |

認識の手順・選択の規則・描画計画はコアが単一所有するため、差し替え点は上の入口だけです。

## 8. ログ

`Logger` へ `ILogger` を設定すると、認識の実行と結果を記録します（既定は出力なし。 コアへ同じ設定を伝えます）。

| レベル | 記録する内容 |
| --- | --- |
| Error | 文字認識に失敗した |
| Warning | 言語が無い（利用できない理由を含む）・エンジンを利用できない・結果が得られない・エンジンで認識できない・結果を読み込めない・結果を保存できない・選択文字をコピーできない |
| Information | 結果を読み込んだ・結果を保存した |
| Debug | 認識した・認識用の画像を準備した・エンジンを飛ばした・結果に文字が無い |

接頭辞は `LogPrefix` で設定します。 ログ基盤（出力先・レベルの制御）はホストが所有します。 定義はコア（`EsUtil.Feature.TextRecognition.Core` の `TextRecognitionLogMessage`）と本 UI 層（`EsUtil.Feature.TextRecognition.WinForms` の `TextRecognitionLogMessage`。 選択文字のコピー失敗のみ）が持ちます。

ホストのログ プロバイダーと最小レベルを設定してから、コントロールへ渡します。

```csharp
using Microsoft.Extensions.Logging;

using var loggerFactory = LoggerFactory.Create(builder =>
{
    builder.SetMinimumLevel(LogLevel.Debug);
    // ホストのログ出力プロバイダーを登録する
});

control.Logger = loggerFactory.CreateLogger("MyApp");
control.LogPrefix = "[MyApp.TextRecognition]";
```

障害だけを確認するならしきい値を `Warning` または `Error`へ上げます。 原因を詳しく調べるなら短時間だけしきい値を `Debug` または `Trace`へ下げます（詳細な行を表示する診断モードです）。 診断が終わったら通常運用のレベルへ戻します。 実行中に切り替えるときはホストのプロバイダーへ動的な最小レベル（例: Serilog の `LoggingLevelSwitch`）を持たせ、既に渡したロガーを作り直さずに反映します。 `Error` と例外を記録する経路ではプロバイダーがスタックトレースを出す設定にし、ログの出力先・保持期間・個人情報のマスキングはホストが管理します。

## 9. 未対応

- 画像ビューアーの機能（パン・ズーム・回転）は持ちません（画像の表示はホストが行います。 WinForms 版を除く）。 認識結果の重ね表示に特化しています。
- 認識エンジンの実装は含みません（ホストが `Factory` を渡します。 実装は `EsUtil.Feature.TextRecognition.OneOcr` / `EsUtil.Feature.TextRecognition.RapidOcr` / `EsUtil.Feature.TextRecognition.Engines` が持ちます）。

制限事項の詳細は [`docs/SPEC_API.md`](docs/SPEC_API.md) を参照してください。

## 10. サンプルアプリケーション

`sample/` に動作確認用のサンプル アプリケーションがあります。 起動方法と確認項目は [`sample/README.md`](sample/README.md) を参照してください。

```powershell
dotnet run --project EsUtil.Feature/TextRecognition/WinForms/sample/EsUtil.Feature.TextRecognition.WinForms.Sample.csproj
```

## 11. ドキュメント

- [API リファレンス](docs/SPEC_API.md)
- [システム仕様書](docs/SPEC_System.md)
- [手動確認書](uitests_manual/SPEC_ManualTest.md)
- [文字認識の計算層と提示層](../Core/README.md)

## 12. プロジェクト構成

```text
EsUtil.Feature/TextRecognition/WinForms/
├── src/                                              # UI 層（要素の組み立てと入力の転送）
│   ├── EsUtil.Feature.TextRecognition.WinForms.csproj                  # 独立プロジェクト（Feature.TextRecognition.Core と Platform.Core を参照）
│   ├── TextRecognitionControl.cs                     # 公開 API・描画・入力の配線
│   ├── TextRecognitionTextMeasurer.cs                # 文字の実寸計測（internal）
├── docs/                                             # SPEC_API.md / SPEC_System.md
├── sample/                                           # サンプルアプリ（sample/README.md 参照）
tests/                                              # 単体テスト（ウィンドウ不要の範囲。 オフスクリーン描画の画素を検証）
└── uitests_manual/                                          # 手動確認書（SPEC_ManualTest.md）
```

## 13. テスト

`tests/`（xUnit v3 + MTP）で、ウィンドウを作らずにオフスクリーンへ描いた画素を読み取って検証します（行の位置だけが塗られること・選択の色・文字が描かれること）。

```powershell
dotnet test --project EsUtil.Feature/TextRecognition/WinForms/tests/EsUtil.Feature.TextRecognition.WinForms.Tests.csproj
```

実行手順と合否基準は [検証規約](../../../.github/検証規約.md) が定めます。

## 14. ライセンス

[MIT License](LICENSE)
