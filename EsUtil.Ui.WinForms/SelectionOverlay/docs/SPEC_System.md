# EsUtil.Ui.WinForms.SelectionOverlay システム仕様書

EsUtil.Ui.WinForms.SelectionOverlay の構造・依存・例外処理の仕様です。 公開 API は [`SPEC_API.md`](SPEC_API.md) を参照してください。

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
| 目的 | WinForms で領域選択の複合コントロール（選択矩形 + 暗転マスク + ルーペ）を提供する |
| 提供形態 | クラスライブラリ（`EsUtil.Ui.WinForms.SelectionOverlay.dll`） |
| 想定利用者 | 画像の選択・切り出しを組み込むホスト |
| 再利用性 | 上位のアプリケーションへ依存しない |

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| ターゲット | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（`Nullable` 有効・`ImplicitUsings` 有効） |
| ルート名前空間 | `EsUtil.Ui.WinForms.SelectionOverlay` |
| UI フレームワーク | .NET Windows Forms（`System.Windows.Forms.Control`） |
| テスト | tests/（xUnit v3 + MTP） |

## 3. アーキテクチャ

### 3.1 依存方向

```mermaid
flowchart TB
    UI["EsUtil.Ui.WinForms.SelectionOverlay"]
    CORE["EsUtil.Feature.SelectionOverlay.Core"]
    TM["EsUtil.Feature.Marquee.Core"]
    TL["EsUtil.Feature.Loupe.Core"]
    PC["EsUtil.Platform.Core"]
    UI --> CORE
    UI --> TM
    UI --> TL
    UI --> PC
```

- 判断・設定・状態・破線の幾何は `EsUtil.Feature.SelectionOverlay.Core` が単一所有します。
- 本コントロールは設定とモードを内包する選択矩形とルーペへ分配し、入力の受付・通知の転送・描画を担います。 破線は `SelectionOverlayGraphicsRenderer` が描画先へ描きます。
- 変換は `EsUtil.Ui.WinForms.Interop` と `EsUtil.Platform.Core` のヘルパーを使います。

### 3.2 入力から描画まで

```mermaid
sequenceDiagram
    participant H as ホスト
    participant C as SelectionOverlayControl
    participant M as MarqueeControl
    participant L as LoupeControl
    H->>C: Mode / Options / SetCoordTransform
    C->>M: Options / Appearance / IsHitTestVisible
    C->>L: Options / PositionOffset / Appearance
    M-->>C: SelectionChanged / LoupePositionMoved / ConfirmRequested
    C-->>H: ConfirmRequested / CancelRequested / LoupePositionMoved
    L-->>C: Rendered（ルーペ画像上の破線を描く）
```

## 4. コンポーネント構成

```text
EsUtil.Ui.WinForms/SelectionOverlay/
├── docs/
├── src/
│   ├── EsUtil.Ui.WinForms.SelectionOverlay.csproj
│   ├── SelectionOverlayControl.cs
│   ├── SelectionConfirmedEventArgs.cs
│   ├── LoupePositionEventArgs.cs
│   ├── SelectionOverlayGraphicsRenderer.cs
│   ├── SelectionOverlayHitTest.cs
│   └── Logging/
│       └── SelectionOverlayLogMessage.cs
├── sample/
├── tests/
└── uitests/
```

| コンポーネント | 内容 |
| --- | --- |
| `SelectionOverlayControl` | 公開コントロール。 内包コントロールの配線・設定の分配・通知の転送・描画 |
| `SelectionConfirmedEventArgs` | `ConfirmRequested` のイベント引数（選択矩形） |
| `LoupePositionEventArgs` | `LoupePositionMoved` のイベント引数（ルーペ中心） |
| `SelectionOverlayGraphicsRenderer`（内部） | ルーペ画像上の選択矩形の破線を GDI+ の描画面へ描く |
| `SelectionOverlayHitTest`（内部） | 無効状態を入力の透過として扱う規則 |
| `SelectionOverlayLogMessage`（内部） | 公開操作の例外のログ定義（接頭辞 `[SelectionOverlay]`） |
| `SelectionOverlayOptions` / `SelectionOverlayChildValues`（`EsUtil.Feature.SelectionOverlay.Core`） | 設定とモードから導出する子コントロールへの値 |
| `SelectionOverlayState` / `SelectionUsability` / `SelectionOutlineRasterizer`（`EsUtil.Feature.SelectionOverlay.Core`） | モードから導出する状態・選択の可否・破線の幾何 |
| `SelectionOverlayLabelRenderer`（`EsUtil.Feature.SelectionOverlay.Core`） | 付加情報ラベルの配置 |

## 5. 依存関係

- `EsUtil.Feature.SelectionOverlay.Core`（設定・状態・破線の幾何・付加情報ラベルの配置）
- `EsUtil.Feature.Marquee.Core`（選択矩形の設定・外観・描画計画）
- `EsUtil.Feature.Loupe.Core`（ルーペの設定・外観・描画計画）
- `EsUtil.Platform.Core`（`EsPoint` / `EsRect` / `EsSize` と `ICoordTransform` / `ICursorService` / `EsReadOnlyBitmap`）
- `EsUtil.Ui.WinForms.Interop`（画像・色・幾何の変換と計測）
- `EsUtil.Ui.WinForms.Marquee`（内包する選択矩形コントロール）
- `EsUtil.Ui.WinForms.Loupe`（内包するルーペ コントロール）
- 許可範囲の規則は [`.github/依存関係.md`](../../../.github/依存関係.md) を参照してください。

## 6. 例外処理ポリシー

- 公開操作（`SetLoupePosition` / `SetSelection` / `ClearSelection` / `RequestConfirm` / `RequestCancel` / `FocusMarquee` / `RequestRedraw`）の例外は `EsErrors.IsRecoverable` の `when` フィルターで捕捉し、`LogOperationError` で記録して再スローします。
- 内包コントロールへの読み取り・設定は例外にせず、既定値（空の矩形・可否 false）で返します。
- 共通方針は [`.github/例外処理規約.md`](../../../.github/例外処理規約.md) を参照してください。

## 7. ログ

| 定義 | 出力 |
| --- | --- |
| `EsUtil.Feature.SelectionOverlay.Core` の `SelectionOverlayLogMessage`（内部） | モード変更（Debug） |
| 本プロジェクトの `SelectionOverlayLogMessage`（内部） | 公開操作の例外（Error） |

接頭辞は `LogPrefix` で両方へ適用します（既定 `[SelectionOverlay]`）。

## 8. テスト方針

- コアの設定・状態・破線の幾何・ラベル配置は `EsUtil.Feature.SelectionOverlay.Core` のテストが検証します。
- 本プロジェクトの tests/（xUnit v3 + MTP） が UI 層の責務（設定の分配・状態の同期・イベントの転送・描画・ログ）を検証します。
- 手動確認は [`uitests/SPEC_ManualTest.md`](../uitests/SPEC_ManualTest.md) を持ちます。
