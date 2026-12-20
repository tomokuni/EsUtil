# EsUtil.Ui.AvaloniaUI.SelectionOverlay

![NuGet](https://img.shields.io/nuget/v/EsUtil.Ui.AvaloniaUI.SelectionOverlay.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![License](https://img.shields.io/badge/License-MIT-3DA639)

> プロジェクト名: `EsUtil.Ui.AvaloniaUI.SelectionOverlay`（AvaloniaUI 版）。 UI 非依存の設定・状態・破線の幾何は `EsUtil.Feature.SelectionOverlay.Core`、他の UI 版は対になるコントロール（別プロジェクト）にあります。

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 機能一覧](#2-機能一覧)
- [3. システム要件](#3-システム要件)
- [4. インストール](#4-インストール)
- [5. クイックスタート](#5-クイックスタート)
- [6. 操作](#6-操作)
- [7. 他の UI 版との違い](#7-他の-ui-版との違い)
- [8. カスタマイズ](#8-カスタマイズ)
- [9. ログ](#9-ログ)
- [10. 未対応](#10-未対応)
- [11. サンプルアプリケーション](#11-サンプルアプリケーション)
- [12. ドキュメント](#12-ドキュメント)
- [13. プロジェクト構成](#13-プロジェクト構成)
- [14. テスト](#14-テスト)
- [15. ライセンス](#15-ライセンス)

## 1. 概要

AvaloniaUI 用の領域選択の複合コントロール（選択矩形 + 暗転マスク + ルーペ）です。 選択矩形は `MarqueeControl`、拡大鏡は `LoupeControl` を内包し、設定とモードの分配・イベントの転送・ルーペ画像上の選択矩形の破線の描画を 1 箇所に集約します。 判断・計算・外観は `EsUtil.Feature.SelectionOverlay.Core` が単一所有し、本コントロールは入力の受付・効果の適用・通知の転送・描画だけを担います。

## 2. 機能一覧

- ドラッグによる選択矩形の作成・移動・リサイズ（内包する選択矩形コントロール）
- 暗転マスク・外枠・サイズラベル・座標ラベル（内包する選択矩形コントロールの外観）
- ポインター位置の拡大（内包するルーペ）と、ルーペ画像上の選択矩形の破線（2 色）
- 動作モードの切替（`Crop` / `AreaSelect` / `ScreenSelect` / `WindowSelect`）
- 操作ラベル・情報ラベルの表示（ホストが文言を与え、配置はコアが解決）
- ハイライト矩形（`HighlightSourceRect`）の表示（選択矩形より優先）
- 確定・キャンセル要求の通知（`ConfirmRequested` / `CancelRequested`）とルーペ中心の通知（`LoupePositionMoved`）
- `ILogger` によるログ（`Logger` / `LogPrefix`）

## 3. システム要件

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 対応 OS | Windows 専用。 Windows 10 バージョン 1809（ビルド 17763）以降 |
| UI フレームワーク | Avalonia 12.1 以降 |
| 言語 | C# 14（.NET 10） |
| Native AOT | 対応（`IsAotCompatible=true`） |

## 4. インストール

```xml
<ProjectReference Include="..\EsUtil.Ui.AvaloniaUI\SelectionOverlay\src\EsUtil.Ui.AvaloniaUI.SelectionOverlay.csproj" />
```

必要な名前空間:

```csharp
using EsUtil.Feature.SelectionOverlay;
using EsUtil.Ui.AvaloniaUI.SelectionOverlay;
```

## 5. クイックスタート

```csharp
using EsUtil.Feature.SelectionOverlay;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Ui.AvaloniaUI.SelectionOverlay;

var overlay = new SelectionOverlayControl();
overlay.Logger = logger;
overlay.LogPrefix = "[SelectionOverlay]";
overlay.Mode = SelectionOverlayMode.AreaSelect;
overlay.SetCoordTransform(new CoordTransform(p => p, p => p, () => new EsSize(800, 600)));
overlay.SetLoupeSource(source);
overlay.OperationTextProvider = () => "確定: Enter / キャンセル: Escape";
overlay.ConfirmRequested += (_, e) =>
{
    // e.SelectionSourceRect
};
overlay.SetLoupePosition(new EsPoint(400, 300));
```

## 6. 操作

| 操作 | 動作 |
| --- | --- |
| 選択面上の左ドラッグ | 新規選択の作成 |
| 選択矩形の内側のドラッグ | 選択矩形の移動 |
| ハンドルのドラッグ | 8 方向リサイズ |
| 矢印キー | nudge（選択矩形の移動。 マウスボタン押下中のみ有効） |
| Enter | 確定要求（選択確定後に `ConfirmRequested` を発火） |
| Escape | キャンセル要求（`CancelRequested` を発火） |

## 7. 他の UI 版との違い

| 項目 | 内容 |
| --- | --- |
| 基底クラス | `Avalonia.Controls.Panel` |
| 座標型 | イベント引数は Avalonia の `Rect` / `Point` |
| 描画 | Skia（`DrawingContext`） |
| テーマ | テーマはフレームワークから読む（表示テーマの切替に自動で追随する） |

## 8. カスタマイズ

- **設定**: `Options` へ `SelectionOverlayOptions` を設定します（`with` 式で部分変更できます）。
- **外観**: `MarqueeAppearance` と `LoupeAppearance` を設定します。
- **付加情報ラベル**: `OperationTextProvider` と `InfoTextProvider` に文言を与えます（表示可否は `Options.Labels`）。
- **ログ**: `Logger` と `LogPrefix` を設定します。

## 9. ログ

| レベル | 出力例 |
| --- | --- |
| Debug | `[SelectionOverlay] Mode: Crop`（モード変更） |
| Error | `[SelectionOverlay] <操作> で例外が発生`（公開操作の例外） |

出力先とレベルの制御はホストが所有します。

## 10. 未対応

本コントロールが対象外とする操作・機能は次のとおりです。

- **画像の生成・編集**: 拡大元画像はホストが用意します。
- **領域の切り出し**: 選択矩形の確定後の処理はホストが行います。
- **表示のズーム・スクロール**: 座標変換ポートと表示はホストが管理します。

## 11. サンプルアプリケーション

```powershell
dotnet run --project EsUtil.Ui.AvaloniaUI/SelectionOverlay/sample/EsUtil.Ui.AvaloniaUI.SelectionOverlay.Sample.csproj
```

サンプルで確認できる内容は [sample/README.md](sample/README.md) を参照してください。

## 12. ドキュメント

- [API リファレンス](docs/SPEC_API.md)
- [システム仕様書](docs/SPEC_System.md)
- [サンプルアプリケーション](sample/README.md)
- [手動確認書](uitests/SPEC_ManualTest.md)
- コア … [`EsUtil.Feature.SelectionOverlay.Core`](../../EsUtil/Feature.SelectionOverlay.Core/README.md)

## 13. プロジェクト構成

```text
EsUtil.Ui.AvaloniaUI/SelectionOverlay/
├── src/
│   ├── EsUtil.Ui.AvaloniaUI.SelectionOverlay.csproj
│   ├── SelectionOverlayControl.cs
│   ├── SelectionConfirmedEventArgs.cs
│   ├── LoupePositionEventArgs.cs
│   ├── SelectionOutlineContextRenderer.cs
│   └── Logging/
│       └── SelectionOverlayLogMessage.cs
├── sample/
├── tests/
├── uitests/
└── docs/
```

## 14. テスト

uitests/（Avalonia ヘッドレス）と tests/ にテストがあります。 実行手順と合否基準は [検証規約.md](../../.github/検証規約.md) を参照してください。

```powershell
dotnet test --project EsUtil.Ui.AvaloniaUI/SelectionOverlay/uitests/EsUtil.Ui.AvaloniaUI.SelectionOverlay.UiTests.csproj
```

## 15. ライセンス

[MIT License](LICENSE)
