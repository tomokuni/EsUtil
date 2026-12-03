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

文字認識（OCR）の結果を**画像の上の同じ位置へ重ねて表示**する WinForms 用のコントロールです。
描画する内容（行の位置・文字の大きさ・選択の矩形・色）は `EsUtil.Feature.TextRecognition.Core` の描画計画と外観が単一所有し、
本コントロールは**矩形を塗り・文字を描くだけ**です（判断・計算・文言を持ちません）。

- **画像の位置以外を覆いません**（全面を半透明で覆うと画像が灰色になるため。 重ねるのは行の下地と文字だけです）。
- **入力を受け取りません**（重ねた文字の選択・パンの操作はホストが行います）。

---

## 2. 機能一覧

- **描画計画の表示**: `Plan`（`TextRecognitionDrawPlan`）の行の下地・選択・枠線・文字を表示します（**並べる順序は描画計画が定めます**）。
- **外観の指定**: `Appearance`（`TextRecognitionAppearance`）で色・枠線の太さを指定します（既定は `TextRecognitionAppearance.Default`）。
- **文字を読める形で置く**: 行の領域の内側へ、計画の `TextX` / `TextY` から描きます（位置はコアが実測して決めるため、UI 側で中央へ寄せません）。 コントロール自身が `ITextRecognitionTextMeasurer` を実装します（描画と同じ仕組みで測るため、選択の範囲と文字が一致します）。
- **行が無ければ何もしない**: `Plan` が空の場合は描画しません。

---

## 3. 使い方

**画像も自分で描きます**: WinForms のコントロールは下の兄弟コントロールと合成できないため、`Source`（画像）と
`SourceBounds`（画像の表示矩形）を設定すると、自分の面へ画像を描いてから重ねます。

```csharp
using EsUtil.Feature.TextRecognition;
using EsUtil.Ui.WinForms.TextRecognition;

var presenter = new TextRecognitionPresenter();
var overlay = new TextRecognitionOverlayControl
{
    Dock = DockStyle.Fill,
    Appearance = presenter.Appearance,
    BackgroundColor = AppStyles.ImageAreaBackground, // 画像の外側を埋める色
    BaseFont = AppStyles.UiFont,                     // 文字の大きさの基準
    Source = previewImage,                           // 画像を自分で描く
};
canvas.Controls.Add(overlay);
overlay.BringToFront();

// プレビュー内の画像の表示矩形と選択の範囲から計画を解決する（計画の計算は EsUtil が所有する）
overlay.SourceBounds = imageDisplayRect;
overlay.Plan = presenter.ResolveDrawPlan(document, imageDisplayRect, selection, overlay);
```

---

## 4. 他の UI 版との違い

| プロパティ | 既定 | 内容 |
| --- | --- | --- |
| `Source` | `null` | 画像を自分で描く場合に設定する（WinForms は下のコントロールと合成できないため）。 |
| `SourceBounds` | `null` | 画像の表示矩形（DIP）。 `Source` と組で使う。 |
| `BackgroundColor` | `SystemColors.Control` | 画像の外側を埋める色（コントロールは透明にできない）。 |
| `BaseFont` | `Control.DefaultFont` | 文字の大きさの基準にするフォント。 |

**他の UI 版との違い**: 他の 3 版はホストが画像を描くため `Source` / `SourceBounds` / `BackgroundColor` / `BaseFont` を持ちません（`Plan` と `Appearance` だけです）。

---

## 5. テスト

`tests/` の xUnit v3 で、実際に描いた画素を読み取って検証します（行の位置だけが塗られること・選択の色・文字が描かれること）。

```powershell
dotnet test EsUtil.Ui.WinForms/TextRecognition/tests/EsUtil.Ui.WinForms.TextRecognition.Tests.csproj
```

---

## 6. ドキュメント

- [API リファレンス](docs/SPEC_API.md)
- [システム仕様書](docs/SPEC_System.md)
- [手動確認書](docs/SPEC_ManualTest.md)
- [文字認識の計算層と提示層](../../EsUtil/Feature.TextRecognition.Core/README.md)

---

## 7. サンプル

動作確認用のサンプルは `sample/` にあります（サンプル共通の `SampleKit` を使う）。 確認の項目は [`docs/SPEC_ManualTest.md`](docs/SPEC_ManualTest.md) が所有します。

## 8. ライセンス

[MIT License](LICENSE)
