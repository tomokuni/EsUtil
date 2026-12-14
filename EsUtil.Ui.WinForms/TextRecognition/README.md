# EsUtil.Ui.WinForms.TextRecognition

![NuGet](https://img.shields.io/nuget/v/EsUtil.Ui.WinForms.TextRecognition.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![UI](https://img.shields.io/badge/UI-WinForms-8D46D6)
![License](https://img.shields.io/badge/License-MIT-3DA639)

> プロジェクト名: `EsUtil.Ui.WinForms.TextRecognition`（WinForms 版）。 認識の手順・結果・描画計画は `EsUtil.Feature.TextRecognition.Core` が持ちます。

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 機能一覧](#2-機能一覧)
- [3. 使い方](#3-使い方)
- [4. 他の UI 版との違い](#4-他の-ui-版との違い)
- [5. テスト](#5-テスト)
- [6. ドキュメント](#6-ドキュメント)
- [7. サンプル](#7-サンプル)
- [8. ライセンス](#8-ライセンス)

---

## 1. 概要

画像を**文字認識し、その結果を画像の上の同じ位置へ重ねて表示**する WinForms 用のコントロールです。
**認識の手順**（言語の選択・拡大・行の組み立て）は `EsUtil.Feature.TextRecognition.Core` の `TextRecognitionCore` が、
**選択の範囲・描画計画**は同じアセンブリの `TextRecognitionPresenter` が単一所有します。
本コントロールは**描画 API への写像と入力の転送だけ**を行います（判断・計算・文言を持ちません）。

- **画像の位置以外を覆いません**（全面を半透明で覆うと画像が灰色になるため。 重ねるのは行の下地と文字だけです）。
- **エンジンの実装を作りません**（`Factory`（`ITextRecognizerFactory`）をホストが渡します。 実装は `EsUtil.Feature.TextRecognition.Engines` の `TextRecognizerFactory` です）。
- **マウスとキーをコントロールが受け取ります**（ドラッグとダブルクリックで文字を選び、選択ハイライト上の右クリックメニューとCtrl+Cで選択文字をコピーします）。 公開メソッド（`BeginSelection` / `ExtendSelection` / `SelectWordAt` / `CopySelectedTextAsync`）から操作することもできます。

---

## 2. 機能一覧

- **認識**: `Source`（認識する画像）と `ImageDisplayRect`（画像の表示矩形）を設定し、`RecognizeAsync` を呼びます。 結果は `Document` に入ります。
- **描画計画の表示**: `Plan`（`TextRecognitionDrawPlan`）の行の下地・選択・枠線・文字を表示します（**並べる順序は描画計画が定めます**）。
- **外観の指定**: `Appearance`（`TextRecognitionAppearance`）で色・枠線の太さを指定します（既定は `TextRecognitionAppearance.Default`）。
- **角丸ハイライトと透明度**: 認識ハイライトを角丸で描き、ハイライト色・テキスト色のアルファ値で透明度を指定します。
- **文字の選択とコピー**: マウスのドラッグとダブルクリックで選び、複数行の選択にも対応し、Ctrl+Cまたは選択ハイライト上のコンテキストメニューの「コピー」で選択文字をコピーします。
- **文字を読める形で置く**: 行の領域の内側へ、計画の `TextX` / `TextY` から描きます（位置はコアが実測して決めるため、UI 側で中央へ寄せません）。 コントロール自身が `ITextRecognitionTextMeasurer` を実装します（描画と同じ書式で測るため、選択の範囲と文字が一致します）。 **書式は余白を持たない `StringFormat.GenericTypographic` を基にします**（既定の書式は文字の前後に 1/6 em の余白を入れ、描いた文字と測った境界が同時にずれます）。 **境界 `i` は文字 `i` の左端、末尾だけは最後の文字の右端**です（左端をそのまま境界にすると 1 文字ぶん手前になり、選択が 1 文字ずれます。 実測 2026-12-09）。
- **選択と文字列**: `Selection` / `BeginSelection` / `ExtendSelection` / `SelectWordAt` / `SelectAll` / `ClearSelection` と `GetText`（選択が無ければ全体）を持ちます。
- **保存と読み込み**: `SaveForImage` / `TryLoadForImage`（`<画像名>.ocr.json`）。
- **行が無ければ何もしない**: `Plan` が空の場合は描画しません。

---

## 3. 使い方

エンジンの実装（`TextRecognizerFactory`）を作り、コントロールへ渡します。

```csharp
using EsUtil.Feature.TextRecognition;
using EsUtil.Feature.TextRecognition.Engines;
using EsUtil.Ui.WinForms.TextRecognition;

// エンジンは 1 つだけ作って使い回す（優先順・フォールバックは EsUtil が持つ）
var factory = new TextRecognizerFactory();
var control = new TextRecognitionControl(factory);
host.Children(control);   // 親の Controls へ追加する

// 画像と、プレビュー内の画像の表示矩形を設定して認識する
control.Source = image;
control.ImageDisplayRect = imageDisplayRect;
var document = await control.RecognizeAsync(cancellationToken);

// 選択は表示座標（DIP）で行う（文字の上を押したときだけ true）
if (control.BeginSelection(pointerPoint))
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

---

## 4. 他の UI 版との違い

4 つの UI 版で**同じ公開 API**（`Source` / `ImageDisplayRect` / `Engine` / `RecognizeAsync` / `Document` / `Selection` / `Plan` / `Appearance` / `GetText` ほか）を持ちます。 違いは描画 API と、画像を自分で描くか（WinForms は描く。 他はホストが描く）だけです。

---

## 5. テスト

`tests/` の xUnit v4 + MTP で、実際に描いた画素を読み取って検証します（行の位置だけが塗られること・選択の色・文字が描かれること）。

```powershell
dotnet test --project EsUtil.Ui.WinForms/TextRecognition/tests/EsUtil.Ui.WinForms.TextRecognition.Tests.csproj
```

---

## 6. ドキュメント

- [API リファレンス](docs/SPEC_API.md)
- [システム仕様書](docs/SPEC_System.md)
- [手動確認書](uitests/SPEC_ManualTest.md)
- [文字認識の計算層と提示層](../../EsUtil/Feature.TextRecognition.Core/README.md)

---

## 7. サンプル

動作確認用のサンプルは `sample/` にあります（サンプル共通の `SampleKit` を使う）。 確認の項目は [`uitests/SPEC_ManualTest.md`](uitests/SPEC_ManualTest.md) が所有します。

## 8. ライセンス

[MIT License](LICENSE)
