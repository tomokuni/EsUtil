# EsUtil.Feature.ZoomView.AvaloniaUI システム仕様書

EsUtil.Feature.ZoomView.AvaloniaUI の構造・依存・例外処理の仕様です。 公開 API は [`SPEC_API.md`](SPEC_API.md) を参照してください。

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
| 目的 | Avalonia UI でズーム・パン可能な画像表示ビューポートを提供する |
| 提供形態 | クラスライブラリ（`EsUtil.Feature.ZoomView.AvaloniaUI.dll`） |
| 想定利用者 | 画像のプレビュー・切り出しを組み込むホスト |
| 再利用性 | 上位のアプリケーションへ依存しない |

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| ターゲット | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（`Nullable` 有効・`ImplicitUsings` 有効） |
| ルート名前空間 | `EsUtil.Feature.ZoomView.AvaloniaUI` |
| UI フレームワーク | Avalonia 12.1（`Avalonia.Controls.Panel` / 標準 `ScrollBar`） |
| テスト | `uitests/`（xUnit v3 + MTP・Avalonia ヘッドレス）と `tests/` |

## 3. アーキテクチャ

### 3.1 依存方向

```mermaid
flowchart TB
    UI["EsUtil.Feature.ZoomView.AvaloniaUI"]
    CORE["EsUtil.Feature.ZoomView.Core"]
    PC["EsUtil.Platform.Core"]
    INTEROP["EsUtil.Platform.AvaloniaUI"]
    UI --> CORE
    UI --> PC
    UI --> INTEROP
```

- 判断・値・計算は `EsUtil.Feature.ZoomView.Core` の `ZoomViewCore` が単一所有します。
- 本コントロールは入力の受付・効果の適用・通知の転送・描画だけを担います（描画は Avalonia の標準 `Image` と `ScrollBar` を使い、内部ビューポート（`ZoomableView`）が担当する）。
- 変換は `EsUtil.Platform.AvaloniaUI` と `EsUtil.Platform.Core` のヘルパーを使います。

### 3.2 入力から描画まで

```mermaid
sequenceDiagram
    participant H as ホスト
    participant C as ZoomViewControl
    participant S as ZoomViewCore
    H->>C: ポインター・ホイール入力
    C->>S: Press / Move / ZoomByWheel など
    S-->>C: ZoomFeedback（再描画・ポインター キャプチャ）
    C->>C: 描画の要求（コアの値を描く）
    S-->>C: ZoomNotice（ZoomChanged / ViewportChanged）
    C-->>H: ZoomChanged / ViewportChanged
```

## 4. コンポーネント構成

```text
EsUtil.Feature/ZoomView/AvaloniaUI/
├── docs/
├── src/
│   ├── EsUtil.Feature.ZoomView.AvaloniaUI.csproj
│   ├── ZoomableView.cs
│   ├── ZoomViewControl.cs
│   ├── ZoomChangedEventArgs.cs
│   └── Logging/
│       └── ZoomViewLogMessage.cs（内部）
├── sample/
├── tests/
├── uitests/
└── uitests_manual/
```

| コンポーネント | 内容 |
| --- | --- |
| `ZoomViewControl` | 公開コントロール。 入力の受付・セッションへの転送・描画・公開イベントへの通知 |
| `ZoomChangedEventArgs` | `ZoomChanged` のイベント引数（4 値の `ZoomState` を保持） |
| 内部の描画補助（ZoomableView.cs / ZoomViewControl.cs） | 表示矩形・スクロールバー・入力ブリッジの UI 固有の処理 |
| `ZoomViewLogMessage`（内部） | 公開操作の例外ログ定義（接頭辞 `[ZoomView]`） |
| `ZoomViewCore`（`EsUtil.Feature.ZoomView.Core`） | 状態管理・遷移計算・通知・効果の生成 |
| `ZoomViewAppearance` / `ZoomOptions`（`EsUtil.Feature.ZoomView.Core`） | 外観と遷移設定の値 |

## 5. 依存関係

- `EsUtil.Feature.ZoomView.Core`（状態管理・遷移計算・外観）
- `EsUtil.Platform.Core`（`EsPoint` などの幾何型・`EsReadOnlyBitmap`）
- `EsUtil.Platform.AvaloniaUI`（画像・色・幾何の変換）
- 許可範囲の規則は [`.github/依存関係.md`](../../../../.github/依存関係.md) を参照してください。

## 6. 例外処理ポリシー

- 公開操作（`ZoomIn` / `ZoomOut` / `ZoomFit` / `DisplaySize` / `ResolveImageRectViewport` / `PanByWheel` / 座標変換）の例外は `EsErrors.IsRecoverable` の `when` フィルターで捕捉し、`LogOperationError` で記録して再スローします（境界の例外処理）。
- 入力や状態の誤り（画像未設定・スケール未確定）は例外にせず、既定値（空の矩形・可否 false）で返します。
- 共通方針は [`.github/例外処理規約.md`](../../../../.github/例外処理規約.md) を参照してください。

## 7. ログ

| 定義 | 出力 |
| --- | --- |
| `EsUtil.Feature.ZoomView.Core` の `ZoomViewLogMessage`（内部） | ⊖⊕ と Ctrl+ホイールのズーム前後（Information） |
| 本プロジェクトの `ZoomViewLogMessage`（内部） | 公開操作の例外（Error） |

接頭辞は `LogPrefix` で両方へ適用します（既定 `[ZoomView]`）。

## 8. テスト方針

- コアの状態遷移・計算は `EsUtil.Feature.ZoomView.Core` のテストが検証します。
- 本プロジェクトの `uitests/`（xUnit v3 + MTP・Avalonia ヘッドレス）と `tests/` が UI 層の責務（入力の反映・通知・描画・ログ）を検証します。
- 手動確認は [`uitests_manual/SPEC_ManualTest.md`](../uitests_manual/SPEC_ManualTest.md) を持ちます。
