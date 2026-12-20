# EsUtil.Feature.SelectionOverlay.Core API リファレンス

`EsUtil.Feature.SelectionOverlay.Core` の公開 API です（名前空間は `EsUtil.Feature.SelectionOverlay`）。

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `SelectionOverlayOptions`](#21-selectionoverlayoptions)
  - [2.2 `SelectionOverlayLabelOptions`](#22-selectionoverlaylabeloptions)
  - [2.3 `SelectionOverlayMode`](#23-selectionoverlaymode)
  - [2.4 `SelectionOverlayChildValues`](#24-selectionoverlaychildvalues)
  - [2.5 `SelectionOverlayLabelRenderer`](#25-selectionoverlaylabelrenderer)
  - [2.6 `MarqueeHostLabelRenderer`](#26-marqueehostlabelrenderer)
  - [2.7 内部の型（内部）](#27-内部の型内部)
- [3. 使用例](#3-使用例)
- [4. 制限事項](#4-制限事項)

## 1. 前提条件

- **座標系**: 選択矩形・ルーペ中心・切り出し領域の左上は対象座標（画像のピクセル等）です。 破線の列挙結果はルーペ画像のピクセル座標です。
- **単位**: オフセット・フォント サイズ・内側余白は DIP です。 色は UI 非依存の `System.Drawing.Color`（アルファを含む）です。
- **スレッド**: 設定値と計算型は不変であり、複数スレッドから同時に使えます。

## 2. 公開 API

名前空間は `EsUtil.Feature.SelectionOverlay`、アセンブリ名は `EsUtil.Feature.SelectionOverlay.Core` です。

### 2.1 `SelectionOverlayOptions`

複合コントロールの設定を 1 つにまとめた不変の値（`record`）です。

| メンバー | 内容 |
| --- | --- |
| `SelectionOverlayOptions.Default` | 既定の設定です。 |
| `MarqueeOptions Marquee` | 選択矩形の設定です。 既定は `MarqueeOptions.Default`。 |
| `SelectionOverlayLabelOptions Labels` | 付加情報ラベルの外観です。 既定は `SelectionOverlayLabelOptions.Default`。 |
| `LoupeOptions Loupe` | ルーペの設定です。 既定は `LoupeOptions.Default`。 |
| `DrawingColor SelectionRectColorA` / `SelectionRectColorB` | ルーペ画像上の選択矩形破線の 2 色です（既定は白と黒）。 |
| `double LoupeOffset` | ルーペのカーソル中心からの右下オフセット（DIP、既定 20）。 |

### 2.2 `SelectionOverlayLabelOptions`

ホストが描く付加情報ラベル（操作ラベル・情報ラベル）の外観をまとめた不変の値（`record`）です。

| メンバー | 内容 |
| --- | --- |
| `SelectionOverlayLabelOptions.Default` | 既定の外観です（表示し、既定の配色と寸法を使う）。 |
| `bool ShowOperationLabel` | 操作ラベルを表示するかどうかです（既定 true）。 |
| `double OperationFontSize` / `DrawingColor OperationColor` / `DrawingColor OperationBackgroundColor` | 操作ラベルの寸法と色です。 |
| `bool ShowInfoLabel` | 情報ラベルを表示するかどうかです（既定 true）。 |
| `double InfoFontSize` / `DrawingColor InfoColor` / `DrawingColor InfoBackgroundColor` | 情報ラベルの寸法と色です。 |

### 2.3 `SelectionOverlayMode`

複合コントロールの動作モードです（`Crop` / `AreaSelect` / `ScreenSelect` / `WindowSelect`）。 `Crop` と `AreaSelect` は選択矩形・ルーペ・破線を使い、`ScreenSelect` と `WindowSelect` は暗転マスクとハイライトだけを使います。

### 2.4 `SelectionOverlayChildValues`

設定とモードから内包コントロールへ適用する値を解決する不変の値（`record struct`）です。

| メンバー | 内容 |
| --- | --- |
| `MarqueeOptions Marquee` | 選択矩形の設定です。 |
| `MarqueeAppearance MarqueeAppearance` | 選択矩形の外観です（モードから導出するハンドルの表示可否を反映済み）。 |
| `LoupeOptions Loupe` | ルーペの設定です。 |
| `double LoupeOffset` | ルーペのオフセット（DIP）です。 |
| `bool IsHitTestVisible` | 選択矩形コントロールが入力を受け取るかどうかです。 |
| `static SelectionOverlayChildValues Resolve(SelectionOverlayOptions options, SelectionOverlayMode mode, MarqueeAppearance marqueeAppearance)` | 設定とモードから値を解決します。 |

### 2.5 `SelectionOverlayLabelRenderer`

付加情報ラベルの配置指示を解決する静的クラスです。 文言の生成はホストが行い、表示可否と縦積みの位置は本クラスが単一所有します。

| メンバー | 内容 |
| --- | --- |
| `static IReadOnlyList<MarqueeLabelPlacement> Resolve(in MarqueeDrawPlan plan, SelectionOverlayLabelOptions labels, MarqueeAppearance appearance, string? operationText, string? infoText, Func<string, double, EsSize> measureText)` | 操作ラベル → 情報ラベルの順に配置指示を返します。 文言が null または空の行は返しません。 |

### 2.6 `MarqueeHostLabelRenderer`

付加情報ラベル 1 行（背景 + 文字）の体裁を解決する静的クラスです。

| メンバー | 内容 |
| --- | --- |
| `static MarqueeLabelPlacement Resolve(EsPoint anchor, string text, double fontSize, DrawingColor textColor, DrawingColor backgroundColor, double padding, Func<string, double, EsSize> measureText)` | 基準点を背景の左上に置き、背景 = 文字の実寸 + 内側余白 × 2 として配置指示を返します。 |

### 2.7 内部の型（内部）

| 型 | 内容 |
| --- | --- |
| `SelectionOverlayState`（内部） | モードから導出する状態（選択矩形・ルーペ・破線・カーソル座標ラベルの可否）を単一所有します。 |
| `SelectionUsability`（内部） | 選択矩形として成立する寸法（幅・高さがともに正）を判定します。 |
| `SelectionOutlineRasterizer`（内部） | 選択矩形の 4 辺の破線を列挙し、可視域へ絞ります。 |
| `SelectionOutlineDashWalk`（内部） | 1 辺を破線の区間へ分割します（区間の端のクランプと画素座標の丸め）。 |
| `SelectionOverlayCursorService`（内部） | カーソルを動かさず隠さないカーソル サービスです。 |
| `SelectionOverlayLogMessage`（内部） | モード変更のログ定義（接頭辞 `[SelectionOverlay]`）です。 |

## 3. 使用例

```csharp
using EsUtil.Feature.Marquee;
using EsUtil.Feature.SelectionOverlay;
using EsUtil.Platform.Core.Geometry;

var options = SelectionOverlayOptions.Default with { LoupeOffset = 32.0 };
var values = SelectionOverlayChildValues.Resolve(options, SelectionOverlayMode.Crop, MarqueeAppearance.Default);

var dashes = SelectionOutlineRasterizer.EnumerateVisibleDashes(
    new EsRect(10, 10, 20, 20), new EsPoint(0, 0), 4.0, 200);
```

## 4. 制限事項

- **描画は行いません**。 破線の列挙とラベルの配置指示までを返し、描画は UI 層が行います。
- **文言を生成しません**。 付加情報ラベルの文言はホストが与えます。
- **画面の座標変換を持ちません**。 座標変換は UI 層の座標変換ポートが担います。
