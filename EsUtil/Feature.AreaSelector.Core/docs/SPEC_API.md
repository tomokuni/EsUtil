# EsUtil.Feature.AreaSelector.Core API リファレンス

`EsUtil.Feature.AreaSelector.Core` の公開 API です（名前空間は `EsUtil.Feature.AreaSelector`）。

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `AreaSelectorCore`](#21-areaselectorcore)
  - [2.2 `AreaSelectorOptions`](#22-areaselectoroptions)
  - [2.3 `AreaSelectorLabelOptions`](#23-areaselectorlabeloptions)
  - [2.4 `AreaSelectorMode`](#24-areaselectormode)
  - [2.5 `AreaSelectorChildValues`](#25-areaselectorchildvalues)
  - [2.6 `AreaSelectorLabelRenderer`](#26-areaselectorlabelrenderer)
  - [2.7 `MarqueeHostLabelRenderer`](#27-marqueehostlabelrenderer)
  - [2.8 内部の型（内部）](#28-内部の型内部)
- [3. 使用例](#3-使用例)
- [4. 制限事項](#4-制限事項)

## 1. 前提条件

- **座標系**: 選択矩形・ルーペ中心・切り出し領域の左上は対象座標（画像のピクセル等）です。 破線の列挙結果はルーペ画像のピクセル座標です。
- **単位**: オフセット・フォント サイズ・内側余白は DIP です。 色は UI 非依存の `System.Drawing.Color`（アルファを含む）です。
- **スレッド**: 設定値と計算型は不変であり、複数スレッドから同時に使えます。

## 2. 公開 API

名前空間は `EsUtil.Feature.AreaSelector`、アセンブリ名は `EsUtil.Feature.AreaSelector.Core` です。

### 2.1 `AreaSelectorCore`

複合コントロールの設定から内包コントロールへ適用する値と付加ラベルの配置指示を解決するファサードです。

| メンバー | 内容 |
| --- | --- |
| `ResolveChildValues(...)` | モードと外観から内包コントロールへ適用する値を解決します。 |
| `ShouldUseSelection(AreaSelectorOptions, AreaSelectorMode)` | 選択矩形を使うモードか判定します。 |
| `CanSetSelection(AreaSelectorOptions, AreaSelectorMode, EsRect)` | モードと矩形の成立可否からプログラム設定の可否を判定します。 |
| `ShouldDrawSelectionOverlay(AreaSelectorOptions, AreaSelectorMode, bool)` | 選択矩形の破線を描くか判定します。 |
| `IsLoupeVisible(AreaSelectorOptions, AreaSelectorMode, bool, bool)` | ルーペを表示するか判定します。 |
| `ShouldShowCursorCoordLabel(bool, bool)` | カーソル位置の座標ラベルを表示するか判定します。 |
| `ResolveLabelPlacements(...)` | 操作ラベルと情報ラベルの配置指示を解決します。 |
| `ResolveHostLabel(...)` | 付加情報ラベル 1 行の配置指示を解決します。 |

補助型（`AreaSelectorOptions` / `AreaSelectorChildValues` / ラベルのレンダラー）はファサードの契約として残ります。

### 2.2 `AreaSelectorOptions`

複合コントロールの設定を 1 つにまとめた不変の値（`record`）です。

| メンバー | 内容 |
| --- | --- |
| `AreaSelectorOptions.Default` | 既定の設定です。 |
| `MarqueeOptions Marquee` | 選択矩形の設定です。 既定は `MarqueeOptions.Default`。 |
| `AreaSelectorLabelOptions Labels` | 付加情報ラベルの外観です。 既定は `AreaSelectorLabelOptions.Default`。 |
| `LoupeOptions Loupe` | ルーペの設定です。 既定は `LoupeOptions.Default`。 |
| `DrawingColor SelectionRectColorA` / `SelectionRectColorB` | ルーペ画像上の選択矩形破線の 2 色です（既定は白と黒）。 |
| `double LoupeOffset` | ルーペのカーソル中心からの右下オフセット（DIP、既定 20）。 |
| `bool ShowLoupe` | 選択矩形を使うモードでルーペを表示するかどうかです（既定 true）。 false の場合は選択矩形は使えるがルーペだけ表示しません。 |

### 2.3 `AreaSelectorLabelOptions`

ホストが描く付加情報ラベル（操作ラベル・情報ラベル）の外観をまとめた不変の値（`record`）です。

| メンバー | 内容 |
| --- | --- |
| `AreaSelectorLabelOptions.Default` | 既定の外観です（表示し、既定の配色と寸法を使う）。 |
| `bool ShowOperationLabel` | 操作ラベルを表示するかどうかです（既定 true）。 |
| `double OperationFontSize` / `DrawingColor OperationColor` / `DrawingColor OperationBackgroundColor` | 操作ラベルの寸法と色です。 |
| `bool ShowInfoLabel` | 情報ラベルを表示するかどうかです（既定 true）。 |
| `double InfoFontSize` / `DrawingColor InfoColor` / `DrawingColor InfoBackgroundColor` | 情報ラベルの寸法と色です。 |

### 2.4 `AreaSelectorMode`

複合コントロールの動作モードです（`Select` / `Highlight`）。 `Select` はドラッグによる選択矩形と破線を使い、ルーペは `ShowLoupe` が true のときだけ表示します。 `Highlight` は既定領域のハイライト表示のみ（入力なし・選択矩形なし・ルーペなし）です。

### 2.5 `AreaSelectorChildValues`

設定とモードから内包コントロールへ適用する値を解決する不変の値（`record struct`）です。

| メンバー | 内容 |
| --- | --- |
| `MarqueeOptions Marquee` | 選択矩形の設定です。 |
| `MarqueeAppearance MarqueeAppearance` | 選択矩形の外観です（モードから導出するハンドルの表示可否を反映済み）。 |
| `LoupeOptions Loupe` | ルーペの設定です。 |
| `double LoupeOffset` | ルーペのオフセット（DIP）です。 |
| `bool IsHitTestVisible` | 選択矩形コントロールが入力を受け取るかどうかです。 |
| `static AreaSelectorChildValues Resolve(AreaSelectorOptions options, AreaSelectorMode mode, MarqueeAppearance marqueeAppearance)` | 設定とモードから値を解決します。 |

### 2.6 `AreaSelectorLabelRenderer`

付加情報ラベルの配置指示を解決する静的クラスです。 文言の生成はホストが行い、表示可否と縦積みの位置は本クラスが単一所有します。

| メンバー | 内容 |
| --- | --- |
| `static IReadOnlyList<MarqueeLabelPlacement> Resolve(in MarqueeDrawPlan plan, AreaSelectorLabelOptions labels, MarqueeAppearance appearance, string? operationText, string? infoText, Func<string, double, EsSize> measureText)` | 操作ラベル → 情報ラベルの順に配置指示を返します。 文言が null または空の行は返しません。 |

### 2.7 `MarqueeHostLabelRenderer`

付加情報ラベル 1 行（背景 + 文字）の体裁を解決する静的クラスです。

| メンバー | 内容 |
| --- | --- |
| `static MarqueeLabelPlacement Resolve(EsPoint anchor, string text, double fontSize, DrawingColor textColor, DrawingColor backgroundColor, double padding, Func<string, double, EsSize> measureText)` | 基準点を背景の左上に置き、背景 = 文字の実寸 + 内側余白 × 2 として配置指示を返します。 |

### 2.8 内部の型（内部）

| 型 | 内容 |
| --- | --- |
| `AreaSelectorState`（内部） | モードと設定から導出する状態（選択矩形・ルーペ・破線・カーソル座標ラベルの可否）を単一所有します。 |
| `AreaSelectorUsability`（内部） | 選択矩形として成立する寸法（幅・高さがともに正）を判定します。 |
| `AreaSelectorOutlineRasterizer`（内部） | 選択矩形の 4 辺の破線を列挙し、可視域へ絞ります。 |
| `AreaSelectorOutlineDashWalk`（内部） | 1 辺を破線の区間へ分割します（区間の端のクランプと画素座標の丸め）。 |
| `EsUtil.Platform.Core.Native.NeverHideCursorService`（公開） | カーソルを動かさず隠さないカーソル サービスです。 |
| `AreaSelectorLogMessage`（内部） | モード変更のログ定義（接頭辞 `[AreaSelector]`）です。 |

## 3. 使用例

```csharp
using EsUtil.Feature.Marquee;
using EsUtil.Feature.AreaSelector;
using EsUtil.Platform.Core.Geometry;

var options = AreaSelectorOptions.Default with { LoupeOffset = 32.0 };
var values = AreaSelectorChildValues.Resolve(options, AreaSelectorMode.Select, MarqueeAppearance.Default);
var shouldUseSelection = AreaSelectorCore.ShouldUseSelection(
    options, AreaSelectorMode.Select);
var canSetSelection = AreaSelectorCore.CanSetSelection(
    options, AreaSelectorMode.Select, new EsRect(10, 10, 20, 20));
```

## 4. 制限事項

- **描画は行いません**。 破線の列挙とラベルの配置指示までを返し、描画は UI 層が行います。
- **文言を生成しません**。 付加情報ラベルの文言はホストが与えます。
- **画面の座標変換を持ちません**。 座標変換は UI 層の座標変換ポートが担います。
