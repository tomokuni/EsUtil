# EsUtil.Feature.CropView.Core API リファレンス

`EsUtil.Feature.CropView.Core` の公開 API です（名前空間は `EsUtil.Feature.CropView`）。

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `CropViewCore`](#21-cropviewcore)
  - [2.2 `CropViewOptions`](#22-cropviewoptions)
  - [2.3 `CropViewChildValues`](#23-cropviewchildvalues)
  - [2.4 内部の型（内部）](#24-内部の型内部)
- [3. 使用例](#3-使用例)
- [4. 制限事項](#4-制限事項)

## 1. 前提条件

- **座標系**: 選択矩形・ルーペ中心は対象座標（画像のピクセル等）です。
- **単位**: オフセット・フォント サイズ・内側余白は DIP です。 色は UI 非依存の `System.Drawing.Color`（アルファを含む）です。
- **スレッド**: 設定値と計算型は不変であり、複数スレッドから同時に使えます。

## 2. 公開 API

名前空間は `EsUtil.Feature.CropView`、アセンブリ名は `EsUtil.Feature.CropView.Core` です。

### 2.1 `CropViewCore`

複合コントロールの設定・画像・内包コントロールへ適用する値を集約するファサードです。

| メンバー | 内容 |
| --- | --- |
| `Logger` / `LogPrefix` | ログの出力先と接頭辞です。 |
| `Options` / `MarqueeAppearance` / `LoupeSource` / `SourceSize` | 現在の設定・外観・ルーペ入力・元画像サイズです。 |
| `SetOptions(CropViewOptions, MarqueeAppearance)` | 設定から内包コントロールへ適用する値を解決します。 |
| `SetSource(EsReadOnlyBitmap?, EsSize)` | 画像変更時の選択・ルーペ同期計画を返します。 |

補助型 `CropViewOptions` と `CropViewChildValues` はこのファサードの入力と結果の契約であり、画像同期の判断は `CropViewCore` が所有します。

### 2.2 `CropViewOptions`

複合コントロールの設定を 1 つにまとめた不変の値（`record`）です。

| メンバー | 内容 |
| --- | --- |
| `CropViewOptions.Default` | 既定の設定です（選択矩形とルーペを使い、各内包コントロールの既定値を使う）。 |
| `AreaSelectorOptions AreaSelector` | 領域選択（選択矩形・ルーペ・ラベル・破線）の設定です。 既定は `AreaSelectorOptions.Default`。 |
| `ZoomOptions Zoom` | ズームの遷移設定です。 既定は `ZoomOptions.Default`。 |
| `bool IsSelectionEnabled` | 選択矩形（とルーペ）を使うかどうかです。 既定は true。 false の場合は画像表示のみ（ズームビュー）として動作します。 |
| `bool ShowLoupe` | ルーペを表示するかどうかです。 既定は true。 `IsSelectionEnabled` が false の間は本値によらず表示しません。 |

### 2.3 `CropViewChildValues`

設定から内包する領域選択コントロールへ適用する値を解決する不変の値（`record struct`）です。

| メンバー | 内容 |
| --- | --- |
| `AreaSelectorOptions AreaSelector` | 領域選択コントロールの設定です（`ShowLoupe` を有効可否へ合わせた結果）。 |
| `AreaSelectorMode AreaSelectorMode` | 領域選択コントロールの動作モードです（常に `AreaSelectorMode.Select`）。 |
| `bool IsAreaSelectorVisible` | 領域選択コントロールを表示するかどうかです（選択矩形を使うときのみ true）。 |
| `bool IsAreaSelectorHitTestVisible` | 領域選択コントロールが入力を受け取るかどうかです（選択矩形を使うときのみ true）。 |
| `bool IsLoupeEnabled` | ルーペを表示してよい設定かどうかです（選択矩形を使い、かつ `ShowLoupe` が true）。 |
| `static CropViewChildValues Resolve(CropViewOptions options, MarqueeAppearance marqueeAppearance)` | 設定から値を解決します。 |

### 2.4 内部の型（内部）

| 型 | 内容 |
| --- | --- |
| `CropViewState`（内部） | 設定から導出する状態（選択矩形・ルーペ・破線・カーソル座標ラベルの可否）を単一所有します。 |
| `CropViewLogMessage`（内部） | 接頭辞の定義（`[CropView]`）です。 |

## 3. 使用例

```csharp
using EsUtil.Feature.CropView;
using EsUtil.Feature.Marquee;

var options = CropViewOptions.Default with
{
    IsSelectionEnabled = false,
};
var values = CropViewChildValues.Resolve(options, MarqueeAppearance.Default);
```

## 4. 制限事項

- **描画は行いません**。 内包コントロールへ適用する値の解決までを行い、描画は領域選択コントロールと UI 層が行います。
- **座標変換を持ちません**。 座標変換は UI 層が内包するズームビューの変換から組み立てます。
- **アプリ固有の付加情報を持ちません**。 操作ラベル・情報ラベルの文言は UI 層のホストが与えます。
