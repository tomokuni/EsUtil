# EsUtil.Feature.CropView.Core

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.CropView.Core.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![License](https://img.shields.io/badge/License-MIT-3DA639)

**対応 OS**: Windows 専用（`net10.0-windows10.0.17763.0`）。 Windows 10 バージョン 1809（ビルド 17763）以降

画像の表示と領域選択（ズームビュー + 領域選択コントロールの薄い複合）を組み合わせる複合コントロールの **UI 非依存の設定・状態・内包コントロールへの値の解決**を提供する機能アセンブリです。 名前空間は `EsUtil.Feature.CropView`、アセンブリ名は `EsUtil.Feature.CropView.Core` です。

## 1. 概要

ZoomView と AreaSelector を結線する複合コントロールの設定を 1 つの値へまとめ、表示スイッチ（`IsSelectionEnabled` / `ShowLoupe`）から導出する可否を単一所有します。 UI 層（`EsUtil.Ui.<UI>.CropView`）は設定を内包する領域選択コントロール（とズームビュー）へ分配し、座標変換・イベント・ホイール転送の結線だけを担います。

- **設定の単一値**: 領域選択・ズームの遷移設定と表示スイッチを `CropViewOptions` がまとめて保持します。
- **設定から導出する状態**: `CropViewState` が「選択矩形とルーペを使うか」「ルーペを表示するか」「カーソル座標ラベルを出すか」を判定します。
- **内包コントロールへ配る値**: `CropViewChildValues` が設定から内包する領域選択コントロールへ適用する値を解決します。
- **再利用**: 選択矩形・ルーペ・ラベルの設定は `EsUtil.Feature.AreaSelector.Core` の型と解決結果を再利用します（描画は持たない）。

## 2. 使い方

```csharp
using EsUtil.Feature.CropView;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.AreaSelector;

var options = CropViewOptions.Default with
{
    IsSelectionEnabled = true,
    ShowLoupe = true,
    AreaSelector = AreaSelectorOptions.Default with { LoupeOffset = 24.0 },
};

var values = CropViewChildValues.Resolve(options, MarqueeAppearance.Default);
```

### 2.1 表示スイッチの切り替え

```csharp
var state = CropViewState.Resolve(CropViewOptions.Default);
// state.UsesSelection / state.IsLoupeEnabled / state.IsLoupeVisible(hasSource, hasCenter) / state.ShouldDrawSelectionOverlay(hasSelection)
```

## 3. 含まれるもの

`CropViewOptions`（設定）、`CropViewChildValues`（内包コントロールへ配る値）、内部の `CropViewState`（状態の判定）と `CropViewLogMessage`（接頭辞の定義）。

## 4. 依存

`EsUtil.Platform.Core`・`EsUtil.Feature.Marquee.Core`・`EsUtil.Feature.Loupe.Core`・`EsUtil.Feature.AreaSelector.Core`・`EsUtil.Feature.ZoomView.Core` と `Microsoft.Extensions.Logging.Abstractions`。 UI フレームワークへ依存しません。 規則は [`.github/依存関係.md`](../../.github/依存関係.md)。

## 5. 対応フレームワーク

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（.NET 10） |
| Native AOT | 対応（`IsAotCompatible=true`） |

## 6. テスト

`tests/`（xUnit v3 + MTP）。 設定の契約・設定から導出される状態・内包コントロールへの値の解決・接頭辞の定義を検証します。 手順は [`.github/検証規約.md`](../../.github/検証規約.md)。

## 7. ドキュメント

- API リファレンス … [`docs/SPEC_API.md`](docs/SPEC_API.md)
- システム仕様書 … [`docs/SPEC_System.md`](docs/SPEC_System.md)
- UI コントロール … [`EsUtil.Ui.AvaloniaUI/CropView/README.md`](../../EsUtil.Ui.AvaloniaUI/CropView/README.md)

## 8. ライセンス

[MIT License](LICENSE)
