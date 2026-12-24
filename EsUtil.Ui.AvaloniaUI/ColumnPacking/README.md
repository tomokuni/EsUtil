# EsUtil.Ui.AvaloniaUI.ColumnPacking

![NuGet](https://img.shields.io/nuget/v/EsUtil.Ui.AvaloniaUI.ColumnPacking.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![Avalonia](https://img.shields.io/badge/UI-Avalonia%20UI-8B44AC)
![License](https://img.shields.io/badge/License-MIT-3DA639)

Avalonia UI のパネルです。 子要素（および `ItemsSource` から作る要素）を**縦方向の複数列**へ並べ、最大列高さを最小化します。
配置の計算は UI 非依存の [`EsUtil.Feature.ColumnPacking.Core`](../../EsUtil/Feature.ColumnPacking.Core/README.md) が単一所有し、本パネルはその結果を要素の配置へ写すだけです。

```mermaid
flowchart LR
    P["EsUtil.Ui.AvaloniaUI.ColumnPacking<br/>（Avalonia UI のパネル）"]
    E["EsUtil.Feature.ColumnPacking.Core<br/>（配置の計算）"]
    P -->|"幅の上限を渡す"| E
    E -->|"使用幅・最大列高さ・列の区切り"| P
```

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 機能一覧](#2-機能一覧)
- [3. システム要件](#3-システム要件)
- [4. インストール](#4-インストール)
- [5. クイックスタート](#5-クイックスタート)
- [6. 描画動作](#6-描画動作)
- [7. 含まれるもの](#7-含まれるもの)
- [8. カスタマイズ](#8-カスタマイズ)
- [9. ログ](#9-ログ)
- [10. 未対応](#10-未対応)
- [11. サンプルアプリケーション](#11-サンプルアプリケーション)
- [12. ドキュメント](#12-ドキュメント)
- [13. プロジェクト構成](#13-プロジェクト構成)
- [14. テスト](#14-テスト)
- [15. ライセンス](#15-ライセンス)

## 1. 概要

- **2 種類の子**を同時に扱えます。 `ItemsSource` + `ItemTemplate` から作る要素と、XAML（またはコード）に直接書いた子要素です。 どちらを先に置くかは `IsItemsSourceFirst` で決まります。
- **列の数は `ColumnLimit` まで**。 幅の上限（親から与えられた幅）に収まるよう、列数が決まります。
- **レイアウト結果は読み取り専用のプロパティ**（`LayoutUsedWidth` / `LayoutMinHeight` / `LayoutColumnCount` / `LayoutColumnSegments`）で読めます。 バインディングで表示できます。

## 2. 機能一覧

| 機能 | 内容 |
| --- | --- |
| 複数列の配置 | 子要素を列へ並べ、最大列高さを最小化します。 |
| ItemsSource と直接の子 | 両方を同時に並べられます（順序は `IsItemsSourceFirst`）。 |
| 余白の指定 | 行間（`RowSpace`）と列間（`ColumnSpace`）を指定できます。 |
| 算法の選択 | `Algorithm` で動的計画法・貪欲法・二分探索を選べます（既定は二分探索）。 |
| 結果の公開 | 使用幅・最大列高さ・列数・列の区切りを読み取り専用のプロパティで公開します。 |
| 派生の余地 | `OnItemsSourceChangedInternal` などの仮想メソッドと、`Layout` プロパティを派生クラスへ公開します。 |

## 3. システム要件

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| UI フレームワーク | Avalonia UI 12.1.6（パッケージ参照 `Avalonia`） |
| 言語 | C# 14（.NET 10） |
| Native AOT | 対応（解析警告 0 件をビルドで検査する） |

## 4. インストール

```powershell
dotnet add package EsUtil.Ui.AvaloniaUI.ColumnPacking
```

依存する配置の計算（`EsUtil.Feature.ColumnPacking.Core`）は推移参照で解決されます。

## 5. クイックスタート

```xml
<Window
    xmlns:panel="using:EsUtil.Ui.AvaloniaUI.ColumnPacking"
    ...>
    <Window.Resources>
        <DataTemplate x:Key="ItemTemplate" x:DataType="local:SampleItem">
            <Border Height="{Binding Height}" BorderBrush="RoyalBlue" BorderThickness="1">
                <TextBlock Text="{Binding Label}" Margin="8,4" />
            </Border>
        </DataTemplate>
    </Window.Resources>

    <ScrollViewer HorizontalScrollBarVisibility="Disabled">
        <panel:ColumnPackingPanel
            ColumnLimit="4"
            RowSpace="8"
            ColumnSpace="8"
            ItemsSource="{Binding Items}"
            ItemTemplate="{StaticResource ItemTemplate}">
            <!-- ItemsSource と直接の子の両方を並べられる -->
            <Border Height="56"><TextBlock Text="直接の子" Margin="8,4" /></Border>
        </panel:ColumnPackingPanel>
    </ScrollViewer>
</Window>
```

```csharp
using EsUtil.Ui.AvaloniaUI.ColumnPacking;

// 既定は二分探索。 最適解が必要なら動的計画法を選ぶ
var panel = new ColumnPackingPanel { ColumnLimit = 4, Algorithm = ColumnPackingAlgorithm.DynamicProgramming };

// バインディングを使わない場合は、データの並びを直接渡す入口を使える
panel.ItemTemplate = template;
panel.SetItems(items);
```

## 6. 描画動作

- **要素は絶対配置**します（`ArrangeOverride` で各子の矩形を決める）。 子の仮想化は行いません（全件を要素として保持します）。
- **配置の計算は `MeasureOverride` で 1 回だけ行い**、`ArrangeOverride` はその結果を使います。
- **幅の上限が足りない場合**は列数が減り、1 列になることもあります（アイテムの幅より狭い場合）。
- **幅が確定しないパス（無限大・0 以下）**では、直前に確定した幅で計算します（親が内容を 2 通りの幅で測る場合に、レイアウトが交互に変わらないようにするため）。 幅がまだ分からない最初のパスでは 1 列として扱います。

## 7. 含まれるもの

`ColumnPackingPanel`（パネル本体）と、その基底の `DualSourceItemsPanel`（ItemsSource と直接の子の管理）、`DualSourceItemsManager`（管理の実装）。

## 8. カスタマイズ

| したいこと | 方法 |
| --- | --- |
| 余白・列数・算法を変える | `RowSpace` / `ColumnSpace` / `ColumnLimit` / `Algorithm` を設定します。 |
| レイアウト結果を表示する | `LayoutMinHeight` / `LayoutUsedWidth` / `LayoutColumnCount` / `LayoutColumnSegments` をバインディングします。 |
| 独自の表示を足す | `ColumnPackingPanel` を継承し、`Layout` を読んで表示を組み立てます（`Layout` は派生クラスだけが読める）。 |

## 9. ログ

`Logger` へ `ILogger` を設定すると、次の内容を出力します（既定は出力なし）。 接頭辞は `LogPrefix` で設定します（既定 `[ColumnPacking]`）。

| レベル | 内容 | 出力例 |
| --- | --- | --- |
| Information | **プロパティの変更**（変化した項目だけ） | `[ColumnPacking] 設定: ColumnLimit 10 → 3` |
| Debug | **生成（初期設定）** と**レイアウト結果が変化したとき**（同じ結果の繰り返しは出力しない） | `[ColumnPacking] コントロールを作成しました: ColumnLimit=3, RowSpace=8, ColumnSpace=8, Algorithm=BinarySearch` / `[ColumnPacking] レイアウト: 使用幅=268.8 最小高=576 列数=3 セグメント=[6,13,21]` |
| Trace | 項目ごとの Y 座標（レイアウト結果が変化したときだけ） | `[ColumnPacking] レイアウト項目: Y=[0, 48, 104]` |

レベルの決め方は [`.github/ログ規約.md`](../../.github/ログ規約.md) §2（生成は `Debug`、プロパティの変更は `Information`、設定以外の状態変化は `Debug`、高頻度の値は `Trace`）に従います。

## 10. 未対応

- **子の仮想化**（大量の項目をスクロールで作り直す仕組み）。
- **列の高さを指定する機能**（最大列高さは常に最小化します）。
- 詳細は [`docs/SPEC_API.md`](docs/SPEC_API.md) を参照してください。

## 11. サンプルアプリケーション

[`sample/`](sample/README.md) に、列数・余白・項目数を変えながら配置を確認できるアプリがあります。

## 12. ドキュメント

- 層の帰属 … [`../../README.md`](../../README.md)
- 依存の許可範囲 … [`../../.github/依存関係.md`](../../.github/依存関係.md)
- API リファレンス … [`docs/SPEC_API.md`](docs/SPEC_API.md)
- システム仕様書 … [`docs/SPEC_System.md`](docs/SPEC_System.md)

## 13. プロジェクト構成

```text
EsUtil.Ui.AvaloniaUI/ColumnPacking/
├── docs/
├── sample/
├── src/
├── tests/
└── uitests/
```

## 14. テスト

`tests/`（xUnit v3 + MTP）。 `DualSourceItemsManager` の状態（`IsItemsSourceFirst`・保存の有無・リセット）と、`ItemsSource` からの要素生成（`ItemsSource` または `ItemTemplate` が null の場合は空）を検証します。
パネル自身の配置は画面のランタイムを要するため、単体テストでは検証せず、サンプル アプリで確認します（手順は [`../../.github/検証規約.md`](../../.github/検証規約.md)）。

## 15. ライセンス

[MIT License](LICENSE)
