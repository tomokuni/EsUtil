# EsUtil.Ui.AvaloniaUI.CropView API リファレンス

EsUtil.Ui.AvaloniaUI.CropView の公開 API です。

## 目次 <!-- omit from toc -->

- [1. 文書概要](#1-文書概要)
- [2. 前提条件](#2-前提条件)
- [3. 公開 API](#3-公開-api)
  - [3.1 `CropViewControl`](#31-cropviewcontrol)
  - [3.2 `SelectionConfirmedEventArgs`](#32-selectionconfirmedeventargs)
  - [3.3 `LoupePositionEventArgs`](#33-loupepositioneventargs)
  - [3.4 内部の型（内部）](#34-内部の型内部)
- [4. 使用例](#4-使用例)
- [5. 制限事項](#5-制限事項)

## 1. 文書概要

| 項目 | 内容 |
| --- | --- |
| 対象 | `CropViewControl` / `SelectionConfirmedEventArgs` / `LoupePositionEventArgs` |
| プロジェクト | `EsUtil.Ui.AvaloniaUI/CropView/src/EsUtil.Ui.AvaloniaUI.CropView.csproj` |
| 名前空間 | `EsUtil.Ui.AvaloniaUI.CropView` |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| UI フレームワーク | Avalonia 12.1 以降 |
| 主要基底クラス | `Avalonia.Controls.Panel` |

## 2. 前提条件

- **座標系**: 選択矩形・ルーペ中心は対象座標（画像ピクセル等）です。 座標変換は内包するズームビューの表示変換（Fit 中央寄せを含む）から本コントロールが自動で組み立てます（ホストの座標変換ポート設定は不要です）。 イベント引数の `SelectionSourceRect` は `Avalonia.Rect`、`Position` は `Avalonia.Point` です（対象座標）。
- **単位**: オフセット・フォント サイズは DIP です。
- **拡大元画像**: `EsBitmapAdapter` を設定するとコア画像を自動で使います。 それ以外は `SetLoupeSource` で設定します。 未設定の間はルーペを表示しません。

## 3. 公開 API

### 3.1 `CropViewControl`

| メンバー | 内容 |
| --- | --- |
| `CropViewControl()` | 内包するズームビュー・選択矩形・ルーペを生成して配線します。 |
| `CropViewOptions Options { get; set; }` | 複合コントロールの設定です（既定 `CropViewOptions.Default`）。 同じ値の再設定は何もしません。 |
| `CropViewMode Mode { get; set; }` | 動作モードです（既定 `Crop`）。 `None` は画像表示のみ（ズームビュー）として動作します。 |
| `bool IsSelectionEnabled { get; set; }` | 選択矩形を使うかどうかです（`Options.IsSelectionEnabled` の読み書き）。 |
| `bool ShowLoupe { get; set; }` | ルーペを表示するかどうかです（`Options.ShowLoupe` の読み書き）。 |
| `ZoomViewControl ZoomView { get; }` | 内包するズームビューコントロールです。 |
| `MarqueeControl Marquee { get; }` | 内包する選択矩形コントロールです。 |
| `LoupeControl Loupe { get; }` | 内包するルーペコントロールです。 |
| `bool HasSelection { get; }` | 選択矩形があるかどうかです。 |
| `Avalonia.Rect SelectionSourceRect { get; }` | 現在の選択矩形（対象座標）です。 |
| `IImage? Source { get; set; }` | 表示する画像です（`EsBitmapAdapter` を設定するとコア画像をルーペへ自動設定）。 null を設定すると選択とルーペを解除します。 |
| `ZoomViewAppearance ZoomAppearance { get; set; }` | ズームビューの外観です。 |
| `bool IsCenterAlign { get; set; }` / `double ZoomPercent { get; set; }` | 中央寄せと実効ズーム率（%）です。 |
| `bool IsFit { get; }` / `bool CanZoomIn { get; }` / `bool CanZoomOut { get; }` | Fit 状態とズーム可否です。 |
| `MarqueeAppearance MarqueeAppearance { get; set; }` | 選択矩形の外観です。 モードから導出する表示可否は上書きされます。 |
| `LoupeAppearance LoupeAppearance { get; set; }` | ルーペの外観です。 |
| `Avalonia.Point? LoupeCenterPoint { get; }` | ルーペ中心（対象座標）です。 未設定時は null です。 |
| `Func<string?>? OperationTextProvider { get; set; }` | 操作ラベルの文言を与える関数です。 |
| `Func<string?>? InfoTextProvider { get; set; }` | 情報ラベルの文言を与える関数です。 |
| `Func<string?>? SizeLabelOverrideProvider { get; set; }` | サイズラベルの文言を上書きする関数です。 |
| `Func<EsRect, double>? SizeLabelDisplayScalingProvider { get; set; }` | サイズラベルの表示スケーリングを矩形ごとに解決する関数です。 |
| `double ClientToSourceScaling { get; set; }` / `double DisplayScaleScaling { get; set; }` | DPI スケーリング係数です。 |
| `double LoupeClientToPixelScaling { get; set; }` | ルーペの DIP → 物理ピクセル倍率です。 |
| `ILogger Logger { get; set; }` / `string? LogPrefix { get; set; }` | ログの出力先と接頭辞です（既定 `[CropView]`）。 |
| `event EventHandler<SelectionConfirmedEventArgs>? ConfirmRequested` | 確定要求のイベントです。 |
| `event EventHandler? CancelRequested` | キャンセル要求のイベントです。 |
| `event EventHandler<LoupePositionEventArgs>? LoupePositionMoved` | ルーペ中心の更新イベントです。 |
| `event EventHandler<LoupeRenderedEventArgs>? LoupeRendered` | ルーペ描画完了イベントです。 |
| `event EventHandler<ZoomChangedEventArgs>? ZoomChanged` | ズーム率の変更イベントです（内包するズームビューから中継）。 |
| `event EventHandler? ViewportChanged` | ビューポート変化のイベントです。 |
| `void SetSelection(Avalonia.Rect rect)` / `void ClearSelection()` | 選択矩形を設定・クリアします（成立しない寸法はクリア）。 |
| `void RequestConfirm()` / `void RequestCancel()` | 確定・キャンセルを要求します。 |
| `void FocusMarquee()` / `void RequestRedraw()` | 選択矩形へフォーカスを設定し、再描画を要求します。 |
| `void SetLoupePosition(Avalonia.Point sourcePos)` / `void ClearLoupe()` | ルーペ中心を設定し、ルーペを破棄します。 |
| `void SetLoupeSource(EsReadOnlyBitmap? source, IImage? display = null)` | ルーペの拡大元を設定します。 |
| `void ZoomIn()` / `void ZoomOut()` / `void ZoomFit()` | ズーム操作です。 |
| `void BeginPan(Avalonia.Point position)` / `void PanTo(Avalonia.Point position)` / `void EndPan()` | ドラッグのパンを転送します。 |
| `Avalonia.Point ClientToSource(Avalonia.Point clientPos)` / `Avalonia.Point SourceToClient(Avalonia.Point sourcePos)` | 表示座標と対象座標を変換します。 |

### 3.2 `SelectionConfirmedEventArgs`

| メンバー | 内容 |
| --- | --- |
| `Avalonia.Rect SelectionSourceRect { get; }` | 確定した選択矩形（対象座標）です。 |

### 3.3 `LoupePositionEventArgs`

| メンバー | 内容 |
| --- | --- |
| `Avalonia.Point Position { get; }` | ルーペ中心（対象座標）です。 |

### 3.4 内部の型（内部）

| 型 | 内容 |
| --- | --- |
| `CropViewLogMessage`（内部） | 公開操作の例外のログ定義（接頭辞 `[CropView]`）です。 |
| `CropViewOutlineRenderer`（内部） | ルーペ画像上の選択矩形の破線を描く補助です（WinForms は `CropViewGraphicsRenderer`）。 |

## 4. 使用例

```csharp
using Avalonia.Media;
using EsUtil.Feature.CropView;
using EsUtil.Ui.AvaloniaUI.CropView;

var control = new CropViewControl
{
    Mode = CropViewMode.Crop,
    Options = CropViewOptions.Default with { ShowLoupe = true },
};
control.Source = new EsBitmapAdapter(source);
control.ConfirmRequested += (_, e) => Console.WriteLine(e.SelectionSourceRect);
control.ZoomFit();
```

## 5. 制限事項

- **画像はホストが所有します**。 コントロールは画像を破棄しません。
- **スクリーン選択・ウィンドウ選択は対象外です**。 上位の複合コントロールが本コントロールを組み合わせます。
- **選択の確定後の処理はホストが行います**。 確定・キャンセルはイベントで通知します。
- **ルーペ画像上の破線は自動で描画します**。 破線の色は `Options.Overlay.SelectionRectColorA` / `SelectionRectColorB` で変更できます。
