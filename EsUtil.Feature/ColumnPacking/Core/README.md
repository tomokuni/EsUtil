# EsUtil.Feature.ColumnPacking.Core

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ColumnPacking.Core.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![License](https://img.shields.io/badge/License-MIT-3DA639)

**対応 OS**: Windows 専用（`net10.0-windows10.0.17763.0`）。 Windows 10 バージョン 1809（ビルド 17763）以降

複数のアイテムを複数の列へ並べ、**最大列高さを最小化**する UI 非依存のレイアウト計算ライブラリです。
名前空間は `EsUtil.Feature.ColumnPacking`、アセンブリ名は `EsUtil.Feature.ColumnPacking.Core` です（層の接尾辞はアセンブリ名だけに付けます）。
アイテムの高さがばらつく一覧（カード・サムネイル・タグなど）を縦方向の列へ詰めるときに使います。

## 1. 概要

- **入力**: アイテムの（幅, 高さ）の一覧、行間・列間の余白、列数の上限、使用可能な幅の上限。
- **出力**: 実際に使った幅（`UsedWidth`）と、最小化された最大列高さ（`MinHeight`）。 加えて、列ごとの範囲と、アイテムごとの位置・大きさを取得できます。
- **算法は 3 つ**（`ColumnPackingAlgorithm`）。 動的計画法（最適解を保証）・貪欲法（高速）・二分探索（バランス型）。 既定は二分探索です。

UI には依存しません（描画 API も描画の抽象も持ちません）。 位置と大きさは数値として返すため、どの UI のパネルからも同じ結果になります。

## 2. 使い方

```csharp
using EsUtil.Feature.ColumnPacking;

// アイテムの（幅, 高さ）。 高さがばらついてよい
var items = new (double Width, double Height)[]
{
    (120, 40), (120, 80), (120, 56), (120, 96),
};

// 行間・列間の余白と、列数の上限（10 列まで）
var core = new ColumnPackingCore();
var result = core.Solve(
    items,
    availableWidth: 400.0,
    rowSpace: 8.0,
    columnSpace: 8.0,
    columnLimit: 10,
    method: ColumnPackingAlgorithm.BinarySearch);

// 列ごとの範囲（アイテムの添字の範囲）と、アイテムごとの矩形
var segments = result.SegmentsText;
var layouts = result.ItemLayouts;
```

### 2.1 算法を指定して 1 回だけ解く

```csharp
using EsUtil.Feature.ColumnPacking;

// 呼び出しの間だけ算法を切り替える（呼び出し後は元の算法へ戻る）
var result = core.Solve(
    items,
    availableWidth: 400.0,
    rowSpace: 8.0,
    columnSpace: 8.0,
    columnLimit: 10,
    method: ColumnPackingAlgorithm.Greedy);
```

## 3. 含まれるもの

`ColumnPackingCore`（ファサード）、`ColumnPackingAlgorithm`（算法）、`ColumnPackingLayoutResult`（計算結果）。

## 4. 依存

なし（EsUtil のパッケージも NuGet パッケージも参照しません）。 規則は [`.github/依存関係.md`](../../../.github/依存関係.md)。

## 5. 対応フレームワーク

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（.NET 10） |
| Native AOT | 対応（`IsAotCompatible=true`。 Native AOT の解析警告がないことをビルドで検査する） |

## 6. テスト

`tests/`（xUnit v3 + MTP）。 算法ごとの最適性（動的計画法が最小の最大列高さを返すこと）・貪欲法と二分探索の品質・境界値（アイテム 0 件・1 件・幅の上限が最小・列数の上限 1）・不正な引数の例外・キャッシュの再計算を検証します。
手順は [`.github/検証規約.md`](../../../.github/検証規約.md)。

## 7. ドキュメント

- 層の帰属 … [`../README.md`](../../../EsUtil/README.md)
- 依存の許可範囲 … [`.github/依存関係.md`](../../../.github/依存関係.md)
- API リファレンス … [`docs/SPEC_API.md`](docs/SPEC_API.md)
- システム仕様書 … [`docs/SPEC_System.md`](docs/SPEC_System.md)

## 8. ライセンス

[MIT License](LICENSE)
