# EsUtil.Feature.AreaSelector.Core

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.AreaSelector.Core.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![License](https://img.shields.io/badge/License-MIT-3DA639)

**対応 OS**: Windows 専用（`net10.0-windows10.0.17763.0`）。 Windows 10 バージョン 1809（ビルド 17763）以降

領域選択の複合コントロール（ドラッグ選択 + 既定領域のハイライト表示 + ルーペ）の **UI 非依存の設定・状態・破線の幾何・付加情報ラベルの配置**を提供する機能アセンブリです。 名前空間は `EsUtil.Feature.AreaSelector`、アセンブリ名は `EsUtil.Feature.AreaSelector.Core` です。

## 1. 概要

内包する選択矩形（`EsUtil.Feature.Marquee.Core`）とルーペ（`EsUtil.Feature.Loupe.Core`）の設定・外観を 1 つの値へまとめ、モード（`AreaSelectorMode`: `Select` = マーキー ドラッグ選択 + ルーペ / `Highlight` = 既定領域のハイライト表示のみ）と `ShowLoupe` から導出する可否と、ルーペ画像上へ描く選択矩形の破線の幾何を単一所有します。 UI 層（`EsUtil.Ui.<UI>.AreaSelector`）は設定とモードを内包コントロールへ分配し、入力の受付と通知の転送、描画だけを担います。

- **設定の単一値**: 選択矩形・ルーペ・選択矩形破線・付加情報ラベルの外観を `AreaSelectorOptions` がまとめて保持します。
- **モードと設定から導出する状態**: `AreaSelectorCore` の公開判定が「選択矩形を使うモードか（`Select`）」「プログラム設定が成立するか」「ルーペを表示してよいか（`Select` かつ `ShowLoupe`）」「破線・カーソル座標ラベルを出すか」を判定します。
- **子コントロールへ配る値**: `AreaSelectorChildValues` が設定とモードから内包コントロールへ適用する値を解決します。
- **選択矩形の破線**: `AreaSelectorOutlineRasterizer` が選択矩形の 4 辺を 2 色の破線（1 ピクセル厚の矩形）として列挙し、可視域へ絞ります。
- **付加情報ラベル**: `AreaSelectorLabelRenderer` と `MarqueeHostLabelRenderer` が、ホストが与えた操作・情報ラベルの文言の配置と体裁を解決します。

## 2. 使い方

```csharp
using EsUtil.Feature.AreaSelector;
using EsUtil.Platform.Core.Geometry;
using DrawingColor = System.Drawing.Color;

var options = AreaSelectorOptions.Default with
{
    LoupeOffset = 24.0,
    SelectionRectColorA = DrawingColor.White,
    SelectionRectColorB = DrawingColor.Black,
    Labels = AreaSelectorLabelOptions.Default with { ShowOperationLabel = false },
};

var mode = AreaSelectorMode.Select;
var values = AreaSelectorChildValues.Resolve(options, mode, EsUtil.Feature.Marquee.MarqueeAppearance.Default);

var shouldUseSelection = AreaSelectorCore.ShouldUseSelection(options, mode);
var canSetSelection = AreaSelectorCore.CanSetSelection(
    options, mode, new EsRect(10, 10, 20, 20));
var isLoupeVisible = AreaSelectorCore.IsLoupeVisible(
    options, mode, hasSource: true, hasCenter: true);
```

### 2.1 モードの切り替え

```csharp
AreaSelectorMode mode = AreaSelectorMode.Select; // Select / Highlight
var options = AreaSelectorOptions.Default;
var shouldUseSelection = AreaSelectorCore.ShouldUseSelection(options, mode);
var isLoupeVisible = AreaSelectorCore.IsLoupeVisible(
    options, mode, hasSource: true, hasCenter: true);
```

## 3. 含まれるもの

`AreaSelectorOptions` / `AreaSelectorLabelOptions`（設定）、`AreaSelectorMode`（列挙型）、`AreaSelectorChildValues`（子コントロールへ配る値）、`AreaSelectorLabelRenderer` / `MarqueeHostLabelRenderer`（付加情報ラベルの配置）、内部の `AreaSelectorState` / `AreaSelectorUsability` / `AreaSelectorOutlineRasterizer` / `AreaSelectorOutlineDashWalk` / `AreaSelectorLogMessage`。

## 4. 依存

`EsUtil.Platform.Core`・`EsUtil.Feature.Marquee.Core`・`EsUtil.Feature.Loupe.Core` と `Microsoft.Extensions.Logging.Abstractions`。 UI フレームワークへ依存しません。 規則は [`.github/依存関係.md`](../../.github/依存関係.md)。

## 5. 対応フレームワーク

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（.NET 10） |
| Native AOT | 対応（`IsAotCompatible=true`） |

## 6. テスト

`tests/`（xUnit v3 + MTP）。 設定の契約・モードと設定から導出される状態・選択の可否・破線の幾何・子コントロールへの値の解決・付加情報ラベルの配置・ログ定義を検証します。 手順は [`.github/検証規約.md`](../../.github/検証規約.md)。

## 7. ドキュメント

- API リファレンス … [`docs/SPEC_API.md`](docs/SPEC_API.md)
- システム仕様書 … [`docs/SPEC_System.md`](docs/SPEC_System.md)
- UI コントロール … [`EsUtil.Ui.AvaloniaUI/AreaSelector/README.md`](../../EsUtil.Ui.AvaloniaUI/AreaSelector/README.md)

## 8. ライセンス

[MIT License](LICENSE)
