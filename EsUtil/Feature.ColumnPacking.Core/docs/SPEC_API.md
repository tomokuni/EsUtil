# EsUtil.Feature.ColumnPacking.Core API リファレンス

`EsUtil.Feature.ColumnPacking` は、アイテムの複数列配置を計算する Core ファサードです。

## 目次 <!-- omit from toc -->

- [1. 公開 API](#1-公開-api)
- [2. `ColumnPackingCore`](#2-columnpackingcore)
- [3. `ColumnPackingAlgorithm`](#3-columnpackingalgorithm)
- [4. 使用例](#4-使用例)

## 1. 公開 API

| 型 | 役割 |
| --- | --- |
| `ColumnPackingCore` | 計算の実体と直近の結果を保持し、幅の確定・再計画・結果取得を集約するファサード |
| `ColumnPackingAlgorithm` | 設定可能な配置アルゴリズム（`DynamicProgramming` / `Greedy` / `BinarySearch`） |
| `ColumnPackingLayoutResult` | 使用幅・最小の最大列高さ・列数・列区切り・アイテム矩形・変化の有無を返す値型 |

`ColumnPacker` と戦略・計測キャッシュ・調整値の型は実装専用のため公開しません。

## 2. `ColumnPackingCore`

| メンバー | 説明 |
| --- | --- |
| `Reset()` | 計算の実体と直近の結果を破棄する |
| `ResolveWidthLimit(double availableWidth)` | 親から提示された幅を幅の上限へ解決する。幅が確定しない場合は直前の確定幅を返す |
| `Solve(ReadOnlySpan<(double Width, double Height)> items, double availableWidth, double rowSpace, double columnSpace, int columnLimit, ColumnPackingAlgorithm method)` | アイテムと設定から配置を計算する |
| `GetLastResult()` | 直近の計算結果を返す。未計算の場合は `null` |

## 3. `ColumnPackingAlgorithm`

| 値 | 内容 |
| --- | --- |
| `DynamicProgramming` | 最適解を保証する動的計画法 |
| `Greedy` | 計算量を優先する貪欲法 |
| `BinarySearch` | 貪欲法の上限へ二分探索を行うバランス型。既定値として使用する |

## 4. 使用例

```csharp
using EsUtil.Feature.ColumnPacking;

var items = new (double Width, double Height)[]
{
    (120, 40), (120, 80), (120, 56), (120, 96),
};

var core = new ColumnPackingCore();
var result = core.Solve(
    items,
    availableWidth: 400,
    rowSpace: 8,
    columnSpace: 8,
    columnLimit: 10,
    method: ColumnPackingAlgorithm.BinarySearch);

if (result.HasChanged)
{
    _ = result.UsedWidth;
    _ = result.MinHeight;
    _ = result.ItemLayouts;
}
```
