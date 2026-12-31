# EsUtil.Feature.AreaSelector.AvaloniaUI API リファレンス

EsUtil.Feature.AreaSelector.AvaloniaUI の公開 API です。

## 目次 <!-- omit from toc -->

- [1. 文書概要](#1-文書概要)
- [2. 前提条件](#2-前提条件)
- [3. 公開 API](#3-公開-api)
  - [3.1 `AreaSelectorControl`](#31-areaselectorcontrol)
  - [3.2 `SelectionConfirmedEventArgs`](#32-selectionconfirmedeventargs)
  - [3.3 `LoupePositionEventArgs`](#33-loupepositioneventargs)
  - [3.4 内部の型（内部）](#34-内部の型内部)
- [4. 使用例](#4-使用例)
- [5. 制限事項](#5-制限事項)

## 1. 文書概要

| 項目 | 内容 |
| --- | --- |
| 対象 | `AreaSelectorControl` / `SelectionConfirmedEventArgs` / `LoupePositionEventArgs` |
| プロジェクト | `EsUtil.Feature/AreaSelector/AvaloniaUI/src/EsUtil.Feature.AreaSelector.AvaloniaUI.csproj` |
| 名前空間 | `EsUtil.Feature.AreaSelector.AvaloniaUI` |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| UI フレームワーク | Avalonia 12.1 以降 |
| 主要基底クラス | `Avalonia.Controls.Panel` |

## 2. 前提条件

- **座標系**: 選択矩形・ルーペ中心・ハイライト矩形は対象座標です。 対象 ↔ ローカル DIP の変換は `SetCoordTransform` で与えます（未設定時は `ClientToSourceScaling` による倍率）。 イベント引数の `SelectionSourceRect` は `EsRect`、`Position` は `EsPoint` です（対象座標）。
- **単位**: オフセット・フォント サイズは DIP です。
- **拡大元画像**: `SetLoupeSource` に `EsReadOnlyBitmap` を渡します。 未設定の間はルーペを表示しません。

## 3. 公開 API

### 3.1 `AreaSelectorControl`

| メンバー | 内容 |
| --- | --- |
| `AreaSelectorControl()` | 内包する選択矩形とルーペを生成して配線します。 |
| `AreaSelectorOptions Options { get; set; }` | 複合コントロールの設定です（既定 `AreaSelectorOptions.Default`）。 `ShowLoupe` で `Select` のときのルーペの表示可否を切り替えます。 同じ値の再設定は何もしません。 |
| `AreaSelectorMode Mode { get; set; }` | 動作モードです（既定 `Select`）。 `Select` はドラッグ選択 + ルーペ（`ShowLoupe` が true のとき）、`Highlight` は既定領域のハイライト表示のみです。 `Highlight` へ切り替えると既存の選択矩形をクリアします。 |
| `bool HasSelection { get; }` | 選択矩形があるかどうかです。 |
| `EsRect SelectionSourceRect { get; }` | 現在の選択矩形（対象座標）です。 |
| `EsRect? HighlightSourceRect { get; set; }` | ハイライト矩形（対象座標）です。 null は表示しないことを意味します。 |
| `bool ShowOuterMask { get; }` | 暗転マスクを描くかどうかです。 |
| `EsPoint? LoupeCenterPoint { get; }` | ルーペ中心（対象座標）です。 未設定時は null です。 |
| `EsReadOnlyBitmap? LoupeSource { get; }` | ルーペの拡大元画像です。 |
| `IImage? LoupeDisplaySource { get; }` | ルーペの表示用射影です。 |
| `bool IsLoupeVisible { get; }` | ルーペを表示中かどうかです。 |
| `MarqueeAppearance MarqueeAppearance { get; set; }` | 選択矩形コントロールの外観です。 モードから導出する表示可否は上書きされます。 |
| `LoupeAppearance LoupeAppearance { get; set; }` | ルーペの外観です。 |
| `Func<string?>? OperationTextProvider { get; set; }` | 操作ラベルの文言を与える関数です。 |
| `Func<string?>? InfoTextProvider { get; set; }` | 情報ラベルの文言を与える関数です。 |
| `Func<string?>? SizeLabelOverrideProvider { get; set; }` | サイズラベルの文言を上書きする関数です。 |
| `Func<EsRect, double>? SizeLabelDisplayScalingProvider { get; set; }` | サイズラベルの表示スケーリングを矩形ごとに解決する関数です。 |
| `double ClientToSourceScaling { get; set; }` / `double DisplayScaleScaling { get; set; }` | DPI スケーリング係数です。 |
| `double LoupeClientToPixelScaling { get; set; }` | ルーペの DIP → 物理ピクセル倍率です。 |
| `ILogger Logger { get; set; }` | ログの出力先です。 null は出力なしです。 内包するコントロールへ伝搬します。 |
| `string? LogPrefix { get; set; }` | ログの接頭辞です（既定 `[AreaSelector]`）。 |
| `event EventHandler<SelectionConfirmedEventArgs>? ConfirmRequested` | 確定要求のイベントです。 |
| `event EventHandler? CancelRequested` | キャンセル要求のイベントです。 |
| `event EventHandler<LoupePositionEventArgs>? LoupePositionMoved` | ルーペ中心の更新イベントです。 |
| `event EventHandler? MarqueeRendered` | 選択矩形（暗転マスクを含む）の描画が完了したことを通知します。 |
| `event EventHandler<LoupeRenderedEventArgs>? LoupeRendered` | ルーペ描画完了イベントです。 |
| `void SetCoordTransform(ICoordTransform? port)` | 座標変換ポートを内包コントロールへ設定します。 |
| `void SetLoupePosition(EsPoint sourcePos)` | ルーペの中心位置（対象座標）を設定して表示を開始します。 |
| `void SetLoupeSource(EsReadOnlyBitmap? source, IImage? display = null)` | 拡大元画像と表示用の射影（Avalonia の `IImage`）を設定します。 |
| `void ClearLoupe()` | ルーペを非表示にして拡大元画像と中心を解放します。 |
| `void SetSelection(EsRect rect)` | 選択矩形をプログラム的に設定します（成立しない寸法は選択解除）。 `Highlight` モードでは選択を設定せず、現在の選択状態をクリアします。 |
| `void ClearSelection()` | 選択状態をクリアします。 |
| `void RequestConfirm()` / `void RequestCancel()` | 確定・キャンセルを要求します（Enter / Escape 相当）。 |
| `void FocusMarquee()` | 選択矩形コントロールへフォーカスを設定します。 |
| `void InvalidateRender()` | 選択オーバーレイの再描画を要求します。 |
| `void NotifyViewportChanged()` | 表示の変化へ追従させます。 |

### 3.2 `SelectionConfirmedEventArgs`

| メンバー | 内容 |
| --- | --- |
| `EsRect SelectionSourceRect { get; }` | 確定した選択矩形（対象座標）です。 |

### 3.3 `LoupePositionEventArgs`

| メンバー | 内容 |
| --- | --- |
| `EsPoint Position { get; }` | ルーペ中心（対象座標）です。 |

### 3.4 内部の型（内部）

| 型 | 内容 |
| --- | --- |
| `AreaSelectorOutlineContextRenderer`（内部） | ルーペ画像上の選択矩形の破線を描画コンテキストへ描く |
| `AreaSelectorLogMessage`（内部） | 公開操作の例外のログ定義（接頭辞 `[AreaSelector]`） |

## 4. 使用例

```csharp
using EsUtil.Feature.AreaSelector;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Feature.AreaSelector.AvaloniaUI;

var overlay = new AreaSelectorControl
{
    Mode = AreaSelectorMode.Select,
    Options = AreaSelectorOptions.Default with { LoupeOffset = 24.0 },
};
overlay.SetCoordTransform(new CoordTransform(p => p, p => p, () => new EsSize(800, 600)));
overlay.SetLoupeSource(source);
overlay.ConfirmRequested += (_, e) => Console.WriteLine(e.SelectionSourceRect);
```

## 5. 制限事項

- **画像はホストが所有します**。 コントロールは拡大元画像を破棄しません。
- **描画の枠はホストが用意します**。 本コントロールは暗転マスク・選択矩形・ルーペ・破線・付加情報ラベルだけを描きます。
- **選択の確定後の処理はホストが行います**。 確定・キャンセルはイベントで通知します。
