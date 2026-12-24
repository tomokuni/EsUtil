# EsUtil.Feature.ColumnPacking.Core システム仕様書

複数のアイテムを複数の列へ並べ、最大列高さを最小化する計算層の内部仕様です。

## 目次 <!-- omit from toc -->

- [1. システム概要](#1-システム概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
  - [3.1 依存方向](#31-依存方向)
  - [3.2 データフロー](#32-データフロー)
- [4. コンポーネント構成](#4-コンポーネント構成)
- [5. 依存関係](#5-依存関係)
- [6. 例外処理ポリシー](#6-例外処理ポリシー)
- [7. テスト方針](#7-テスト方針)
- [8. 設計判断](#8-設計判断)

## 1. システム概要

「アイテムの並びを変えずに、列の数と各列の区切りを決める」問題を解きます。 目的関数は**最大列高さの最小化**です（列の高さが揃うほど、一覧の下にできる余白が小さくなります）。

入力はアイテムの（幅, 高さ）・余白・列数の上限・幅の上限であり、出力は使った幅・最大列高さ・列ごとの範囲・アイテムごとの矩形です。 描画は行いません。

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（拡張メンバー `extension` ブロック、`field` キーワード、コレクション式） |
| テスト | xUnit v3 + MTP（`tests/`） |
| ログ | なし（計算層のため。 呼び出し側が結果を記録する） |
| Native AOT | `IsAotCompatible=true`（解析警告 0 件をビルドで検査） |

## 3. アーキテクチャ

### 3.1 依存方向

```mermaid
flowchart TB
    API["公開面<br/>ColumnPackingCore / ColumnPackingAlgorithm / ColumnPackingLayoutResult"]
    EXT["内部実装<br/>ColumnPacker / Strategy / Cache"]
    FACT["戦略の生成<br/>LayoutStrategyFactory"]
    STRAT["戦略<br/>DP / Greedy / BinarySearch"]
    CACHE["計測のキャッシュ<br/>ColumnMetricsCache"]
    HELP["検証と計算の補助<br/>Helper"]
    EXT --> API
    API --> FACT
    FACT --> STRAT
    STRAT --> CACHE
    STRAT --> HELP
    API --> CACHE
```

依存は上から下への一方向です。 公開面は `ColumnPackingCore` と契約型だけが `public` で、`ColumnPacker`・戦略・キャッシュ・調整値は `internal` です。

### 3.2 データフロー

```mermaid
sequenceDiagram
    participant H as 利用者
    participant E as ColumnPackingCore
    participant F as LayoutStrategyFactory
    participant S as 戦略（DP / Greedy / BinarySearch）
    participant C as ColumnMetricsCache
    H->>E: Solve(items, availableWidth, algorithm)
    E->>E: 引数の検証（正の値）
    alt 幅の上限が最も広いアイテム + 余白より小さい
        E->>E: 単列配置で解く
    else それ以外
        E->>F: GetStrategy()
        F->>F: CurrentMethod に応じた戦略を返す（キャッシュ）
        E->>S: Solve(widthLimit)
        S->>C: 列の範囲ごとの幅・高さ（キャッシュ）
        S-->>E: StrategyResult（使用幅・最大列高さ・列の区切り）
        E->>E: 結果を検証する
    end
    E-->>H: (UsedWidth, MinHeight)
```

## 4. コンポーネント構成

```text
EsUtil/Feature.ColumnPacking.Core/
├── docs/
├── src/
│   ├── EsUtil/Feature.ColumnPacking.Core/src/ColumnPackingCore.cs
│   ├── EsUtil/Feature.ColumnPacking.Core/src/ColumnPackingAlgorithm.cs
│   ├── EsUtil/Feature.ColumnPacking.Core/src/ColumnPackingLayoutResult.cs
│   ├── EsUtil/Feature.ColumnPacking.Core/src/Core/Internal/ColumnPacker.cs（内部）
│   ├── EsUtil/Feature.ColumnPacking.Core/src/Core/Internal/ColumnPackerExtensions.cs（内部）
│   └── EsUtil/Feature.ColumnPacking.Core/src/Core/
└── tests/
```

| コンポーネント | 所在 | 内容 |
| --- | --- | --- |
| 公開面 | `EsUtil/Feature.ColumnPacking.Core/src/ColumnPackingCore.cs` | 計算の実体と直近の結果を保持し、幅とレイアウトを解決する |
| 公開契約 | `EsUtil/Feature.ColumnPacking.Core/src/ColumnPackingAlgorithm.cs` / `ColumnPackingLayoutResult.cs` | 算法と計算結果の値 |
| 内部実装 | `EsUtil/Feature.ColumnPacking.Core/src/Core/Internal/ColumnPacker.cs` | アイテム・余白・戦略・調整値と補足情報 |
| 内部拡張 | `EsUtil/Feature.ColumnPacking.Core/src/Core/Internal/ColumnPackerExtensions.cs` | テスト・内部から使う状態参照と一回限りの算法切り替え |
| 戦略の生成 | `EsUtil/Feature.ColumnPacking.Core/src/Core/Internal/LayoutStrategyFactory.cs` | 算法ごとの戦略を生成し、キャッシュする |
| 戦略 | `EsUtil/Feature.ColumnPacking.Core/src/Core/Internal/*LayoutStrategy.cs` | 動的計画法・貪欲法・二分探索 |
| 計測のキャッシュ | `EsUtil/Feature.ColumnPacking.Core/src/Core/Internal/ColumnMetricsCache.cs` | 列の範囲ごとの幅・高さを保持する |
| 値の型 | `EsUtil/Feature.ColumnPacking.Core/src/Core/Internal/` | `Size` / `Space` / `ColumnSegment` / `StrategyResult` |
| 検証と補助 | `EsUtil/Feature.ColumnPacking.Core/src/Core/Internal/Helper.cs` | 引数の検証・結果の検証 |

## 5. 依存関係

- **EsUtil のパッケージを参照しません**（最下層と同じ扱い）。 外部の NuGet パッケージも参照しません。
- **利用側**: [`EsUtil.Ui.WinUI3.ColumnPacking`](../../../EsUtil.Ui.WinUI3/ColumnPacking/README.md) が本パッケージを参照します（同じ計算を UI ごとに書き直さないため）。
- 許可範囲の規則は [`.github/依存関係.md`](../../../.github/依存関係.md)。

## 6. 例外処理ポリシー

| 状況 | 例外 |
| --- | --- |
| 幅の上限が 0 以下・NaN・無限大 | `ArgumentException` |
| アイテムの高さが負・NaN | `ArgumentException` |
| 列数の上限が 1 未満 | `ArgumentException` |
| 二分探索の調整値が範囲外 | `ArgumentOutOfRangeException` |
| 計算結果が幅の上限を超える・単列配置より高い | `InvalidOperationException`（実装の誤りを示す） |

計算の失敗は**例外で知らせます**（既定値へ黙って置き換えません）。 呼び出し側は入力の検証をしてから呼びます。

## 7. テスト方針

- **算法ごとの性質**を検証します（動的計画法の結果が貪欲法以下であること、二分探索が貪欲法と動的計画法の間に入ること）。
- **境界値**（アイテム 0 件・1 件・幅の上限が最小・列数の上限 1・高さ 0）を検証します。
- **例外**（不正な引数・不正な調整値）を検証します。
- **キャッシュ**（同じ範囲を 2 回計測しても結果が変わらないこと）を検証します。
- 計測用のプログラムは、CI では実行しない `[Fact(Skip = ...)]` として持っています。

## 8. 設計判断

- **描画 API を持たない**: 位置と大きさを数値で返すため、どの UI のパネルからも同じ結果になります。 描画の都合（要素の生成・仮想化）は UI 側の関心事です。
- **算法を差し替えられる**: アイテム数と必要な精度で計算量を選べるようにしています（最適解が必要なら動的計画法、速度が必要なら貪欲法）。
- **キャッシュをインスタンスが持つ**: 列の範囲ごとの計測は同じ解の中で何度も参照されるため、解の間だけ保持します（アイテムは不変であり、インスタンスの寿命だけ保持する）。
- **名前空間は `EsUtil.Feature.ColumnPacking`、アセンブリ名は `EsUtil.Feature.ColumnPacking.Core`**: 型名（`ColumnPacker`）をそのままパッケージ名にすると名前空間のセグメントと一致し、配下から型を参照できなくなる（`MA0049`。 `CS0118`）。 そのためパッケージ名は機能名、型名は実装の名前にしています。 層の接尾辞 `.Core` はアセンブリ名だけに付け、名前空間には付けません（`EsUtil.Feature.Loupe.Core` と同じ）。
