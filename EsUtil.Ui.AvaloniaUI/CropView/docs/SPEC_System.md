# EsUtil.Ui.AvaloniaUI.CropView システム仕様書

EsUtil.Ui.AvaloniaUI.CropView の構造・依存・例外処理の仕様です。 公開 API は [`SPEC_API.md`](SPEC_API.md) を参照してください。

## 目次 <!-- omit from toc -->

- [1. システム概要](#1-システム概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
  - [3.1 依存方向](#31-依存方向)
  - [3.2 入力から描画まで](#32-入力から描画まで)
- [4. コンポーネント構成](#4-コンポーネント構成)
- [5. 依存関係](#5-依存関係)
- [6. 例外処理ポリシー](#6-例外処理ポリシー)
- [7. ログ](#7-ログ)
- [8. テスト方針](#8-テスト方針)

## 1. システム概要

| 項目 | 内容 |
| --- | --- |
| 目的 | AvaloniaUI で画像の表示と領域選択（ズームビュー + 選択矩形 + ルーペ）を提供する |
| 提供形態 | クラスライブラリ（`EsUtil.Ui.AvaloniaUI.CropView.dll`） |
| 想定利用者 | 画像の表示・領域選択を組み込むホスト |
| 再利用性 | 上位のアプリケーションへ依存しない |

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| ターゲット | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（`Nullable` 有効・`ImplicitUsings` 有効） |
| ルート名前空間 | `EsUtil.Ui.AvaloniaUI.CropView` |
| UI フレームワーク | Avalonia 12.1 以降 |
| テスト | uitests/（xUnit v3 + MTP・Avalonia ヘッドレス）と tests/ |

## 3. アーキテクチャ

### 3.1 依存方向

```mermaid
flowchart TB
    UI["EsUtil.Ui.AvaloniaUI.CropView"]
    CORE["EsUtil.Feature.CropView.Core"]
    SO["EsUtil.Feature.SelectionOverlay.Core"]
    ZOOMCORE["EsUtil.Feature.ZoomView.Core"]
    ZV["EsUtil.Ui.AvaloniaUI.ZoomView"]
    MQ["EsUtil.Ui.AvaloniaUI.Marquee"]
    LP["EsUtil.Ui.AvaloniaUI.Loupe"]
    PC["EsUtil.Platform.Core"]
    UI --> CORE
    UI --> SO
    UI --> ZOOMCORE
    UI --> ZV
    UI --> MQ
    UI --> LP
    UI --> PC
```

- 判断・設定・状態は `EsUtil.Feature.CropView.Core` と `EsUtil.Feature.SelectionOverlay.Core` が単一所有します。
- 本コントロールは設定とモードを内包する選択矩形とルーペへ分配し、ズームビューの表示変換から座標変換ポートを組み立てます。 選択矩形が受け取ったホイールは `ZoomWheelIntent` で解釈してズームビューへ転送します。
- 破線は `CropViewOutlineRenderer` が描画先へ描きます。 変換は `EsUtil.Ui.AvaloniaUI.Interop` と `EsUtil.Platform.Core` のヘルパーを使います。

### 3.2 入力から描画まで

```mermaid
sequenceDiagram
    participant H as ホスト
    participant C as CropViewControl
    participant Z as ZoomViewControl
    participant M as MarqueeControl
    participant L as LoupeControl
    H->>C: Mode / Options / Source
    C->>Z: Source / ZoomOptions / ApplyConfig
    C->>M: Options / Appearance / Visibility / IsHitTestVisible
    C->>L: Options / PositionOffset / Visibility
    Z-->>C: ViewportChanged
    C->>M: InvalidateRender / RefreshPosition
    M-->>C: SelectionChanged / LoupePositionMoved / ConfirmRequested / MouseWheel
    C->>Z: ZoomByWheel / PanByWheel
    C-->>H: ConfirmRequested / CancelRequested / LoupePositionMoved / LoupeRendered
```

## 4. コンポーネント構成

```text
EsUtil.Ui.AvaloniaUI/CropView/
├── docs/
├── src/
│   ├── EsUtil.Ui.AvaloniaUI.CropView.csproj
│   ├── CropViewControl.cs
│   ├── SelectionConfirmedEventArgs.cs
│   ├── LoupePositionEventArgs.cs
│   └── Logging/
│       └── CropViewLogMessage.cs
├── sample/
├── tests/
├── uitests/
└── docs/
```

| コンポーネント | 内容 |
| --- | --- |
| `CropViewControl` | 公開コントロール。 内包コントロールの配線・設定の分配・通知の転送・描画 |
| `SelectionConfirmedEventArgs` | `ConfirmRequested` のイベント引数（選択矩形） |
| `LoupePositionEventArgs` | `LoupePositionMoved` のイベント引数（ルーペ中心） |
| `CropViewLogMessage`（内部） | 公開操作の例外のログ定義（接頭辞 `[CropView]`） |
| `CropViewChildValues` / `CropViewState`（`EsUtil.Feature.CropView.Core`） | 設定とモードから導出する子コントロールへの値 |
| `SelectionOverlayLabelRenderer` / `SelectionOutlineRasterizer`（`EsUtil.Feature.SelectionOverlay.Core`） | 付加情報ラベルの配置と破線の幾何 |

## 5. 依存関係

- `EsUtil.Feature.CropView.Core`（設定・状態・子コントロールへの値）
- `EsUtil.Feature.SelectionOverlay.Core`（選択矩形・ルーペの複合設定・ラベル・破線の幾何）
- `EsUtil.Feature.Marquee.Core`（選択矩形の設定・外観・描画計画）
- `EsUtil.Feature.Loupe.Core`（ルーペの設定・外観・描画計画）
- `EsUtil.Feature.ZoomView.Core`（ズームの状態・遷移・外観）
- `EsUtil.Platform.Core`（`EsPoint` / `EsRect` / `EsSize` と `ICoordTransform` / `ICursorService` / `EsReadOnlyBitmap`）
- `EsUtil.Ui.AvaloniaUI.Interop`（画像・色・幾何の変換と計測）
- `EsUtil.Ui.AvaloniaUI.Marquee`（内包する選択矩形コントロール）
- `EsUtil.Ui.AvaloniaUI.Loupe`（内包するルーペ コントロール）
- `EsUtil.Ui.AvaloniaUI.ZoomView`（内包するズームビュー コントロール）
- 許可範囲の規則は [`.github/依存関係.md`](../../../.github/依存関係.md) を参照してください。

## 6. 例外処理ポリシー

- 公開操作（`SetLoupePosition` / `SetSelection` / `ClearSelection` / `RequestConfirm` / `RequestCancel` / `FocusMarquee` / `RequestRedraw`）の例外は `EsErrors.IsRecoverable` の `when` フィルターで捕捉し、`LogOperationError` で記録して再スローします。
- 内包コントロールへの読み取り・設定は例外にせず、既定値（空の矩形・可否 false）で返します。
- 共通方針は [`.github/例外処理規約.md`](../../../.github/例外処理規約.md) を参照してください。

## 7. ログ

| 定義 | 出力 |
| --- | --- |
| `EsUtil.Feature.CropView.Core` の `CropViewLogMessage`（内部） | モード変更（Debug） |
| 本プロジェクトの `CropViewLogMessage`（内部） | 公開操作の例外（Error） |

接頭辞は `LogPrefix` で両方へ適用します（既定 `[CropView]`）。

## 8. テスト方針

- コアの設定・状態・子コントロールへの値の解決は `EsUtil.Feature.CropView.Core` のテストが検証します。
- 本プロジェクトのテストが UI 層の責務（設定の分配・状態の同期・イベントの転送・描画・ログ）を検証します。
- 手動確認は [`uitests/SPEC_ManualTest.md`](../uitests/SPEC_ManualTest.md) を持ちます。
