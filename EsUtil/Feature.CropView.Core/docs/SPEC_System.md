# EsUtil.Feature.CropView.Core システム仕様書

画像の表示と領域選択（選択矩形 + ルーペ + ズームビュー）を組み合わせる複合コントロールの UI 非依存の設定・状態・子コントロールへの値の解決の構造を記載します。 公開 API は [`SPEC_API.md`](SPEC_API.md)、使い方は [`../README.md`](../README.md) を参照してください。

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
| 目的 | 画像表示（ズームビュー）・選択矩形・ルーペを組み合わせた複合コントロールの判断・値を UI から切り離し、4 つの UI 版で同じ動作を共有する |
| 提供形態 | クラスライブラリ（`EsUtil.Feature.CropView.Core.dll`） |
| 想定利用者 | UI 実装（`EsUtil.Ui.<UI>.CropView`）と、それらを組み込むホスト |
| 汎用性 | UI フレームワークに依存しない（`EsUtil.Platform.Core` の幾何型と、構成部品の機能アセンブリだけを使う） |

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| ターゲット | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（`Nullable` 有効・`ImplicitUsings` 有効） |
| ルート名前空間 | `EsUtil.Feature.CropView` |
| ログ | `Microsoft.Extensions.Logging.Abstractions`（`CropViewLogMessage` の LoggerMessage ソース生成） |
| テスト | xUnit v3 + MTP（`tests/`） |
| Native AOT | `IsAotCompatible=true` |

## 3. アーキテクチャ

### 3.1 依存方向

```mermaid
flowchart TB
    UI["EsUtil.Ui.<UI>.CropView（UI 層）"]
    CORE["EsUtil.Feature.CropView.Core（本アセンブリ）"]
    SO["EsUtil.Feature.SelectionOverlay.Core"]
    MARQUEE["EsUtil.Feature.Marquee.Core"]
    LOUPE["EsUtil.Feature.Loupe.Core"]
    ZOOM["EsUtil.Feature.ZoomView.Core"]
    PC["EsUtil.Platform.Core"]
    UI --> CORE
    CORE --> SO
    CORE --> MARQUEE
    CORE --> LOUPE
    CORE --> ZOOM
    CORE --> PC
```

- 本アセンブリは `EsUtil.Platform.Core` と、構成部品の `EsUtil.Feature.Marquee.Core` / `EsUtil.Feature.Loupe.Core` / `EsUtil.Feature.SelectionOverlay.Core` / `EsUtil.Feature.ZoomView.Core` を参照します。 UI フレームワークを参照しません。
- UI 層は本アセンブリの設定・状態を使い、内包するズームビュー・選択矩形・ルーペへ値を分配します。

### 3.2 処理の流れ

```mermaid
sequenceDiagram
    participant UI as UI 層
    participant V as CropViewChildValues
    participant S as CropViewState
    participant O as SelectionOverlayChildValues
    UI->>V: Resolve(options, mode, appearance)
    V->>S: Resolve(mode, options)
    S-->>V: UsesSelection / IsLoupeEnabled
    V->>O: Resolve(options.Overlay, selectionMode, appearance)
    O-->>V: Marquee / MarqueeAppearance / Loupe / LoupeOffset
    V-->>UI: 子コントロールへ配る値
```

## 4. コンポーネント構成

```text
EsUtil/Feature.CropView.Core/
├── docs/
├── src/
│   ├── EsUtil.Feature.CropView.Core.csproj
│   ├── CropViewOptions.cs
│   ├── CropViewMode.cs
│   ├── CropViewChildValues.cs
│   ├── Core/Internal/
│   │   └── CropViewState.cs
│   └── Logging/
│       └── CropViewLogMessage.cs
└── tests/
```

| コンポーネント | 内容 |
| --- | --- |
| `CropViewOptions` | 設定の不変値（内包コントロールの設定と表示スイッチ） |
| `CropViewMode` | 動作モードの列挙型（None / Crop / AreaSelect） |
| `CropViewChildValues` | 設定とモードから子コントロールへ配る値の解決 |
| `CropViewState`（内部） | モードと設定から導出する状態の判定 |
| `CropViewLogMessage`（内部） | モード変更のログ定義（`[CropView]`） |

## 5. 依存関係

- 参照するプロジェクトは `EsUtil.Platform.Core`・`EsUtil.Feature.Marquee.Core`・`EsUtil.Feature.Loupe.Core`・`EsUtil.Feature.SelectionOverlay.Core`・`EsUtil.Feature.ZoomView.Core` です。
- 参照する NuGet パッケージは `Microsoft.Extensions.Logging.Abstractions` だけです。
- 規則は [`.github/依存関係.md`](../../../.github/依存関係.md) を参照してください。

## 6. 例外処理ポリシー

| 状況 | 挙動 |
| --- | --- |
| `CropViewChildValues.Resolve` への null の設定・外観 | `ArgumentNullException` |
| `CropViewState.Resolve` への null の設定 | `ArgumentNullException` |

共通方針は [`.github/例外処理規約.md`](../../../.github/例外処理規約.md) を参照してください。

## 7. 可視性ポリシー

- 公開面（設定・列挙型・子コントロールへの値）は `public` です。
- 内部手順（`CropViewState` / `CropViewLogMessage`）は `internal` です。 UI 実装（4 UI）とテストへ `InternalsVisibleTo` で公開します。

## 8. テスト方針

- 設定の契約・partial 変更・等価性を検証します。
- モードと設定から導出する状態（選択矩形・ルーペ・破線・座標ラベルの可否）を検証します。
- 子コントロールへ配る値の解決を検証します。
- ログ定義の出力と接頭辞の設定を検証します。
- UI 初期化は不要です（並列実行できます）。

## 9. ログ

`CropViewLogMessage`（内部・接頭辞 `[CropView]`）が動作モードの変更を Debug で記録します。 ログの有効判定は生成コードが行います。
