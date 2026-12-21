# EsUtil.Feature.ZoomView.Core システム仕様書

ズーム・パン可能な画像表示ビューポートの UI 非依存の状態管理・遷移計算・外観の構造を記載します。 公開 API は [`SPEC_API.md`](SPEC_API.md)、使い方は [`../README.md`](../README.md) を参照してください。

## 目次 <!-- omit from toc -->

- [1. システム概要](#1-システム概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
  - [3.1 依存方向](#31-依存方向)
  - [3.2 処理の流れ](#32-処理の流れ)
- [4. コンポーネント構成](#4-コンポーネント構成)
- [5. 依存関係](#5-依存関係)
- [6. 例外処理ポリシー](#6-例外処理ポリシー)
- [7. 可視性ポリシー](#7-可視性ポリシー)
- [8. テスト方針](#8-テスト方針)
- [9. ログ](#9-ログ)

## 1. システム概要

| 項目 | 内容 |
| --- | --- |
| 目的 | ズーム・パンの判断・値・計算を UI から切り離し、4 つの UI 版で同じ動作を共有する |
| 提供形態 | クラスライブラリ（`EsUtil.Feature.ZoomView.Core.dll`） |
| 想定利用者 | UI 実装（`EsUtil.Ui.<UI>.ZoomView`）と、それらを組み込むホスト |
| 汎用性 | UI フレームワークに依存しない（`EsUtil.Platform.Core` の幾何型だけを使う） |

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| ターゲット | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（`Nullable` 有効・`ImplicitUsings` 有効） |
| ルート名前空間 | `EsUtil.Feature.ZoomView` |
| ログ | `Microsoft.Extensions.Logging.Abstractions`（`ZoomViewLogMessage` の LoggerMessage ソース生成） |
| テスト | xUnit v3 + MTP（`tests/`） |
| Native AOT | `IsAotCompatible=true` |

## 3. アーキテクチャ

### 3.1 依存方向

```mermaid
flowchart TB
    UI["EsUtil.Ui.<UI>.ZoomView（UI 層）"]
    CORE["EsUtil.Feature.ZoomView.Core（本アセンブリ）"]
    PC["EsUtil.Platform.Core"]
    UI --> CORE --> PC
```

- 本アセンブリは `EsUtil.Platform.Core` だけを参照します。 UI フレームワークを参照しません。
- UI 層は `ZoomViewSession` へ入力を渡し、返された `ZoomFeedback` を適用し、`ZoomNotice` を公開イベントへ転送します。

### 3.2 処理の流れ

```mermaid
sequenceDiagram
    participant UI as UI 層
    participant S as ZoomViewSession
    participant T as ZoomTransition / ZoomMath
    participant G as ZoomScrollBarGeometry
    UI->>S: SetViewport / SetSource
    S-->>UI: ZoomFeedback（再描画）
    S-->>UI: ZoomNotice（State / ImageRect）
    UI->>S: ZoomIn / ZoomByWheel / Press / Move
    S->>T: 遷移先・オフセット・座標変換の計算
    S->>G: スクロールバーの矩形計算
    S-->>UI: ZoomFeedback / ZoomNotice
```

## 4. コンポーネント構成

```text
EsUtil/Feature.ZoomView.Core/
├── docs/
├── src/
│   ├── EsUtil.Feature.ZoomView.Core.csproj
│   ├── ZoomViewSession.cs
│   ├── ZoomViewSession.Zoom.cs
│   ├── ZoomViewSession.Pan.cs
│   ├── ZoomViewSession.ScrollBar.cs
│   ├── ZoomOptions.cs
│   ├── ZoomViewAppearance.cs
│   ├── Core/Internal/
│   │   ├── ZoomTransition.cs
│   │   ├── ZoomMath.cs
│   │   ├── ZoomScrollBarGeometry.cs
│   │   └── ZoomAvailability.cs
│   ├── ZoomFeedback.cs
│   ├── ZoomNotice.cs / ZoomNoticeKind.cs
│   ├── ZoomState.cs
│   ├── ZoomScrollBar.cs
│   ├── ZoomScrollBarMetrics.cs
│   ├── ZoomWheelIntent.cs
│   └── Logging/
│       └── ZoomViewLogMessage.cs（内部）
└── tests/
```

| コンポーネント | 内容 |
| --- | --- |
| `ZoomViewSession` | 状態（ズーム率・オフセット・設定・表示条件・外観）の保持、入力の解釈、通知と効果の生成。 `Zoom` / `Pan` / `ScrollBar` の partial へ分割する |
| `ZoomTransition`（内部） | 段階ズーム・ホイール ズーム・可否判定の純粋計算 |
| `ZoomMath`（内部） | Fit 倍率・原点・オフセット・座標変換・クランプの純粋計算 |
| `ZoomScrollBarGeometry`（内部） | スクロールバーのトラック・サムの矩形とオフセット逆算 |
| `ZoomOptions` | 遷移設定の不変値と検証 |
| `ZoomViewAppearance` | 外観の不変値 |
| `ZoomFeedback` / `ZoomNotice` / `ZoomState` | UI へ返す効果・通知・状態の値 |
| `ZoomWheelIntent` | 修飾キーと回転量からホイール操作を決める値 |
| `ZoomScrollBar` / `ZoomScrollBarMetrics` | スクロールバーの矩形と標準部品へ写す同期値 |
| `ZoomViewLogMessage`（内部） | ズーム操作のログ定義（`[ZoomView]`） |

## 5. 依存関係

- 参照するプロジェクトは `EsUtil.Platform.Core` だけです。
- 参照する NuGet パッケージは `Microsoft.Extensions.Logging.Abstractions` だけです。
- 規則は [`.github/依存関係.md`](../../../.github/依存関係.md) を参照してください。

## 6. 例外処理ポリシー

| 状況 | 挙動 |
| --- | --- |
| `ZoomOptions` の範囲外・非昇順・空のレベル集合 | `ArgumentException` / `ArgumentOutOfRangeException` |
| `SetAppearance` / `ApplyConfig` への null | `ArgumentNullException` |
| 画像未設定・スケール未確定 | 例外にせず、可否を false・矩形を空・スクロール不可として返す |

共通方針は [`.github/例外処理規約.md`](../../../.github/例外処理規約.md) を参照してください。

## 7. 可視性ポリシー

- 公開面（`ZoomViewSession` / `ZoomOptions` / `ZoomViewAppearance` と値オブジェクト）は `public` です。
- 内部手順（`ZoomTransition` / `ZoomMath` / `ZoomScrollBarGeometry` / `ZoomAvailability` / `ZoomViewLogMessage`）は `internal` です。 UI 実装（4 UI）とテストへ `InternalsVisibleTo` で公開します。
- UI コントロールの描画補助（Avalonia の内部ビューポート）が `ZoomMath` の計算を使います。

## 8. テスト方針

- 純粋計算（`ZoomMath` / `ZoomTransition` / `ZoomScrollBarGeometry`）を単体で検証します。
- `ZoomViewSession` の状態遷移・通知・効果・ログを検証します。
- `ZoomOptions` / `ZoomViewAppearance` / `ZoomWheelIntent` の契約を検証します。
- UI 初期化は不要です（並列実行できます）。

## 9. ログ

`ZoomViewLogMessage`（内部・接頭辞 `[ZoomView]`）が ⊖⊕ ボタンと Ctrl+ホイールのズーム前後（Information）を記録します。 ログの有効判定は生成コードが行い、丸めはログ定義が単一所有します。
