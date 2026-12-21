# EsUtil.Feature.AreaSelector.Core システム仕様書

領域選択の複合コントロール（ドラッグ選択 + 既定領域のハイライト表示 + ルーペ）の UI 非依存の設定・状態・破線の幾何・付加情報ラベルの配置の構造を記載します。 公開 API は [`SPEC_API.md`](SPEC_API.md)、使い方は [`../README.md`](../README.md) を参照してください。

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
| 目的 | ドラッグ選択（`Select`）と既定領域のハイライト表示（`Highlight`）の 2 用途を持つ領域選択コントロールの判断・値を UI から切り離し、4 つの UI 版で同じ動作を共有する |
| 提供形態 | クラスライブラリ（`EsUtil.Feature.AreaSelector.Core.dll`） |
| 想定利用者 | UI 実装（`EsUtil.Ui.<UI>.AreaSelector`）と、それらを組み込むホスト |
| 汎用性 | UI フレームワークに依存しない（`EsUtil.Platform.Core` の幾何型と、構成部品の機能アセンブリだけを使う） |

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| ターゲット | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（`Nullable` 有効・`ImplicitUsings` 有効） |
| ルート名前空間 | `EsUtil.Feature.AreaSelector` |
| ログ | `Microsoft.Extensions.Logging.Abstractions`（`AreaSelectorLogMessage` の LoggerMessage ソース生成） |
| テスト | xUnit v3 + MTP（`tests/`） |
| Native AOT | `IsAotCompatible=true` |

## 3. アーキテクチャ

### 3.1 依存方向

```mermaid
flowchart TB
    UI["EsUtil.Ui.<UI>.AreaSelector（UI 層）"]
    CORE["EsUtil.Feature.AreaSelector.Core（本アセンブリ）"]
    MARQUEE["EsUtil.Feature.Marquee.Core"]
    LOUPE["EsUtil.Feature.Loupe.Core"]
    PC["EsUtil.Platform.Core"]
    UI --> CORE
    CORE --> MARQUEE
    CORE --> LOUPE
    CORE --> PC
```

- 本アセンブリは `EsUtil.Platform.Core` と、構成部品の `EsUtil.Feature.Marquee.Core` / `EsUtil.Feature.Loupe.Core` だけを参照します。 UI フレームワークを参照しません。
- UI 層は本アセンブリの設定・状態・破線の列挙を使い、内包する選択矩形とルーペへ値を分配します。

### 3.2 処理の流れ

```mermaid
sequenceDiagram
    participant UI as UI 層
    participant V as AreaSelectorChildValues
    participant S as AreaSelectorState
    participant R as AreaSelectorOutlineRasterizer
    UI->>V: Resolve(options, mode, appearance)
    V->>S: Resolve(mode, options)
    S-->>V: UsesSelection / IsLoupeEnabled
    V-->>UI: 子コントロールへ配る値
    UI->>R: EnumerateVisibleDashes(selection, topLeft, scale, pixelSize)
    R-->>UI: 破線の一覧
```

## 4. コンポーネント構成

```text
EsUtil/Feature.AreaSelector.Core/
├── docs/
├── src/
│   ├── EsUtil.Feature.AreaSelector.Core.csproj
│   ├── AreaSelectorOptions.cs
│   ├── AreaSelectorLabelOptions.cs
│   ├── AreaSelectorMode.cs
│   ├── AreaSelectorChildValues.cs
│   ├── Presenter/Label/
│   │   ├── AreaSelectorLabelRenderer.cs
│   │   └── MarqueeHostLabelRenderer.cs
│   ├── Core/Internal/
│   │   ├── AreaSelectorState.cs
│   │   ├── AreaSelectorUsability.cs
│   │   ├── AreaSelectorOutlineRasterizer.cs
│   │   ├── AreaSelectorOutlineDashWalk.cs
│   │   └── AreaSelectorCursorService.cs
│   └── Logging/
│       └── AreaSelectorLogMessage.cs
└── tests/
```

| コンポーネント | 内容 |
| --- | --- |
| `AreaSelectorOptions` / `AreaSelectorLabelOptions` | 設定の不変値 |
| `AreaSelectorMode` | 動作モードの列挙型（`Select` / `Highlight`） |
| `AreaSelectorChildValues` | 設定とモードから子コントロールへ配る値の解決（`ShowLoupe` を含む） |
| `AreaSelectorLabelRenderer` / `MarqueeHostLabelRenderer` | 付加情報ラベルの配置と体裁の解決 |
| `AreaSelectorState`（内部） | モードと設定から導出する状態の判定（`UsesSelection` / `IsLoupeEnabled`） |
| `AreaSelectorUsability`（内部） | 選択矩形の可否判定 |
| `AreaSelectorOutlineRasterizer`（内部） | 選択矩形の破線の列挙と可視域への絞り込み |
| `AreaSelectorOutlineDashWalk`（内部） | 1 辺の破線の区間分割と画素座標の丸め |
| `AreaSelectorCursorService`（内部） | カーソル状態を変えないカーソル サービス |
| `AreaSelectorLogMessage`（内部） | モード変更のログ定義（`[AreaSelector]`） |

## 5. 依存関係

- 参照するプロジェクトは `EsUtil.Platform.Core`・`EsUtil.Feature.Marquee.Core`・`EsUtil.Feature.Loupe.Core` です。
- 参照する NuGet パッケージは `Microsoft.Extensions.Logging.Abstractions` だけです。
- 規則は [`.github/依存関係.md`](../../../.github/依存関係.md) を参照してください。

## 6. 例外処理ポリシー

| 状況 | 挙動 |
| --- | --- |
| `AreaSelectorChildValues.Resolve` への null の外観 | `ArgumentNullException` |
| `MarqueeHostLabelRenderer.Resolve` への null の文言・測定関数 | `ArgumentNullException` |
| `AreaSelectorLabelRenderer.Resolve` への null の外観・測定関数 | `ArgumentNullException` |
| 倍率・面のサイズが 0 以下の破線の列挙 | 空の一覧を返す |

共通方針は [`.github/例外処理規約.md`](../../../.github/例外処理規約.md) を参照してください。

## 7. 可視性ポリシー

- 公開面（設定・列挙型・子コントロールへの値・ラベルの配置）は `public` です。
- 内部手順（`AreaSelectorState` / `AreaSelectorUsability` / `AreaSelectorOutlineRasterizer` / `AreaSelectorOutlineDashWalk` / `AreaSelectorCursorService` / `AreaSelectorLogMessage`）は `internal` です。 UI 実装（4 UI）・CropView の実装と Core・テストへ `InternalsVisibleTo` で公開します。

## 8. テスト方針

- 設定の契約・部分変更・等価性を検証します。
- モードから導出する状態・選択の可否・破線の幾何（区間の流儀・倍率・可視域）を検証します。
- 子コントロールへ配る値の解決と付加情報ラベルの配置を検証します。
- ログ定義の出力と接頭辞の設定を検証します。
- UI 初期化は不要です（並列実行できます）。

## 9. ログ

`AreaSelectorLogMessage`（内部・接頭辞 `[AreaSelector]`）が動作モード（`Select` / `Highlight`）の変更を Debug で記録します。 ログの有効判定は生成コードが行います。
