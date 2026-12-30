# EsUtil.Feature.ZoomView.AvaloniaUI API リファレンス

EsUtil.Feature.ZoomView.AvaloniaUI の公開 API です。

## 目次 <!-- omit from toc -->

- [1. 文書概要](#1-文書概要)
- [2. 前提条件](#2-前提条件)
- [3. 公開 API](#3-公開-api)
  - [3.1 `ZoomViewControl`](#31-zoomviewcontrol)
  - [3.2 `ZoomChangedEventArgs`](#32-zoomchangedeventargs)
- [4. 使用例](#4-使用例)
- [5. 制限事項](#5-制限事項)

## 1. 文書概要

| 項目 | 内容 |
| --- | --- |
| 対象 | `ZoomViewControl` / `ZoomChangedEventArgs` |
| プロジェクト | `EsUtil.Feature/ZoomView/AvaloniaUI/src/EsUtil.Feature.ZoomView.AvaloniaUI.csproj` |
| 名前空間 | `EsUtil.Feature.ZoomView.AvaloniaUI` |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| UI フレームワーク | Avalonia UI |
| 主要基底クラス | `Avalonia.Controls.Panel` |

## 2. 前提条件

- **座標系**: 入力座標と表示矩形はコントロールのローカル DIP です。 画像内座標は元画像ピクセルで、`ClientToDisplayedSource` / `DisplayedSourceToClient` で相互変換します。
- **拡大元画像**: `Source` にはコアの読み取り専用画像 `EsReadOnlyBitmap?` を渡します。
- **表示用の射影**: `DisplaySource` には `Avalonia.Media.IImage?` を省略可能で渡します。 拡大元と寸法が一致するときだけ使われます。 未指定のときは拡大元から表示用の射影を作ります。
- **ズーム率**: パーセント（100 = 等倍）。 `ZoomPercent` の setter は 0 より大きい値だけを受け付け、`ZoomOptions` の範囲へクランプします。 Fit へ戻すには `ZoomFit()` を使います。

## 3. 公開 API

### 3.1 `ZoomViewControl`

| メンバー | 内容 |
| --- | --- |
| `ZoomViewControl()` | 既定の設定で生成します。 |
| `ZoomViewControl(ZoomOptions? config)` | 遷移設定を指定して生成します。 null の場合は既定値を使用します。 |
| `ILogger Logger { get; set; }` | ログの出力先です。 null の場合は出力しません。 |
| `string? LogPrefix { get; set; }` | ログの接頭辞です（既定 `[ZoomView]`）。 |
| `event EventHandler<ZoomChangedEventArgs>? ZoomChanged` | 実効ズーム率・Fit 状態・可否の変化を通知します。 |
| `event EventHandler? ViewportChanged` | パン・ズーム・サイズ変更などのビューポート変化を通知します。 |
| `EsReadOnlyBitmap? Source` | 拡大元の画像です。 null の場合は何も表示しません。 設定すると Fit 表示へリセットします。 |
| `IImage? DisplaySource` | 表示用の射影です。 省略可能で、拡大元と寸法が一致するときだけ使います。 |
| `bool IsCenterAlign { get; set; }` | 画像がビューポートより小さい軸を中央寄せします（既定 true）。 |
| `double ClientToPixelScaling { get; set; }` | 表示 DIP を物理ピクセルへ変換する倍率です（通常は自動更新）。 |
| `ZoomViewAppearance Appearance { get; set; }` | 外観（下地・スクロールバー）です。 |
| `double ZoomPercent { get; set; }` | 実効ズーム率（%）です。 setter は 0 以下を無視します。 |
| `bool IsFit { get; }` | Fit 表示中かどうかです。 |
| `bool CanZoomIn { get; }` / `bool CanZoomOut { get; }` | ズームイン・ズームアウトの可否です。 |
| `EsSize DisplaySize { get; }` | 画像の表示サイズを返します。 |
| ``EsRect ResolveImageRectViewport()`` | 画像の表示矩形を返します。 |
| ``EsPoint ClientToDisplayedSource(EsPoint viewportPos)`` / ``EsPoint DisplayedSourceToClient(EsPoint contentPos)`` | 画像表示矩形の原点基準で座標変換します。 |
| ``PanByWheel(EsVector delta, EsAxis axis)`` | ホイールの回転量でパンします。 |
| ``ZoomByWheel(ZoomDirection direction, EsPoint? pointerPosition = null)`` | ホイールによるズームを適用します。 |
| ``BeginPan(EsPoint position)`` / ``PanTo(EsPoint position)`` / ``EndPan()`` | 重ねた要素から転送されたドラッグ パンを操作します。 |
| `ZoomIn()` / `ZoomOut()` / `ZoomFit()` | 段階ズームと Fit 表示を行います。 |

その他の公開メンバー: `SurroundRenderer` はなし。

### 3.2 `ZoomChangedEventArgs`

| メンバー | 内容 |
| --- | --- |
| `ZoomState State { get; }` | 通知時点のズーム状態です。 |
| `double ZoomPercent { get; }` | 実効ズーム率（%）です。 |
| `bool IsFit { get; }` | Fit 表示中かどうかです。 |
| `bool CanZoomIn { get; }` / `bool CanZoomOut { get; }` | ズームの可否です。 |

## 4. 使用例

```csharp
using EsUtil.Feature.ZoomView.AvaloniaUI;
using EsUtil.Feature.ZoomView;

var control = new ZoomViewControl();
control.Source = sourceReadOnlyBitmap;
control.DisplaySource = displayImage; // 省略可能
control.Logger = logger;
control.ZoomChanged += (_, e) => Console.WriteLine(e.ZoomPercent);
control.ZoomIn();
control.ZoomFit();
```

## 5. 制限事項

- **画像はホストが所有します**。 コントロールは破棄しません（破棄後に描画した場合は描きません）。
- **キーボード操作は持ちません**。 ズームとパンはポインター入力と公開メソッドで行います。
- **中間ビットマップを持ちません**。 描画は毎回表示矩形へ直接行います。
