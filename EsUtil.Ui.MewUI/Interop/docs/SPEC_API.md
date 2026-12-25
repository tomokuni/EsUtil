# EsUtil.Ui.MewUI.Interop API リファレンス

MewUI と EsUtil の型の相互変換が提供する公開 API です。 使い方は [../README.md](../README.md)、構造と設計判断は [SPEC_System.md](SPEC_System.md) を参照してください。

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 ルート名前空間 `EsUtil.Ui.MewUI.Interop`](#21-ルート名前空間-esutiluimewuiinterop)
  - [2.2 部分名前空間](#22-部分名前空間)
- [3. 制限事項](#3-制限事項)
- [4. 例外](#4-例外)
- [5. 使用例](#5-使用例)

## 1. 前提条件

- 対象フレームワークは `net10.0-windows10.0.17763.0` です（バージョンの範囲はプロジェクト ファイルが持つ）。
- UI フレームワーク非依存の値型（`EsKey` / `EsPoint` / `EsRect` / `EsReadOnlyBitmap` など）は `EsUtil.Platform.Core` が提供します。
- 変換は**拡張メソッド**として提供します（`using EsUtil.Ui.MewUI.Interop;` で使えます）。
- 単位は **DIP** です（物理ピクセルを扱う API は名前で区別します）。

## 2. 公開 API

### 2.1 ルート名前空間 `EsUtil.Ui.MewUI.Interop`

| 型 | 内容 |
| --- | --- |
| `EsKeyInterop` | `EsKey` ↔ `Aprillz.MewUI.Key` |
| `EsGeometryInterop` | `EsPoint` / `EsSize` / `EsRect` と整数版 ↔ MewUI の幾何型 |
| `ColorInterop` | `System.Drawing.Color` ↔ MewUI の色型（`ToMewUIColor` / `ToDrawingColor` / `ToPackedArgb`） |
| `EsWindowStateInterop` | `EsWindowState` ↔ MewUI のウィンドウ状態 |
| `EsPlatformHandleInterop` | `EsPlatformHandle` ↔ MewUI のウィンドウ ハンドル |
| `EsWindowPlacementMath`（コア） | 設定の物理ピクセル ↔ MewUI の DIP の換算 |

### 2.2 部分名前空間

| 型 | 内容 |
| --- | --- |
| `Coord.ScreenConverter` | ウィンドウのローカル DIP ↔ 画面物理ピクセル（`LocalDipToScreen(Window, EsPoint)` / `ScreenToLocalDip(Window, EsPointInt)`） |
| `Imaging.ImageView` | 画像を描く表示ビュー（`Control` + `OnRender`） |
| `Imaging.ImageRenderer` | `EsReadOnlyBitmap` を描く層 |
| `Imaging.ImageRenderPlan` | 描画の計画（元矩形・先矩形。 internal） |
| `Imaging.ImageBinding` | コアの画像を `IImage` として保持し、切り出し矩形を描画先の矩形へ描く（表示用の射影を渡せる。 `Draw`） |
| `Imaging.MewFill` | MewUI の描画 API で矩形・角丸矩形を単色で塗る（`FillRect` / `FillRects` / `FillRoundRect`） |
| `Imaging.MewText` | MewUI の描画 API で 1 行の文字を描く（`Draw`） |
| `EsImageDrawMath`（コア） | 配置と切り出しの矩形の純粋計算 |
| `EsImageDrawMode`（コア） | 配置の仕方（`Fill` / `Uniform`） |
| `Imaging.TextMeasure` | 文字列の実寸（MewUI のテキスト エンジン） |

## 3. 制限事項

- **テキスト計測と文字の描画はグラフィックス バックエンドの登録が前提です**（未登録では例外）。
- **GDI バックエンドの表面はアルファを保持しません**。 透過の確認はテストで行いません。

## 4. 例外

- 引数の null は `ArgumentNullException`。
- 未定義のキーは `None` を返します（例外にしません）。
- グラフィックス バックエンドが未登録の場合は、MewUI が投げる例外をそのまま伝えます。

## 5. 使用例

```csharp
using EsUtil.Platform.Core.Geometry;
using EsUtil.Ui.MewUI.Interop;

EsPoint point = new Aprillz.MewUI.Point(10, 20).ToEsPoint();
Aprillz.MewUI.Point back = point.ToMewUIPoint();
Aprillz.MewUI.Drawing.Color color = System.Drawing.Color.Red.ToMewUIColor();
```
