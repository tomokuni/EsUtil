# EsUtil.Feature.CropView.AvaloniaUI

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.CropView.AvaloniaUI.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![Avalonia](https://img.shields.io/badge/UI-Avalonia-8D46D6)
![License](https://img.shields.io/badge/License-MIT-3DA639)

> プロジェクト名: `EsUtil.Feature.CropView.AvaloniaUI`（AvaloniaUI 版）。 UI 非依存の設定・状態は `EsUtil.Feature.CropView.Core`、他の UI 版は対になるコントロール（別プロジェクト）にあります。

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

AvaloniaUI 用の複合コントロール（ズームビュー + 領域選択コントロールの薄い複合）です。 下から `ZoomViewControl`（画像の表示・ズーム・パン）→ `AreaSelectorControl`（選択矩形・暗転マスク・ルーペ・ラベル・破線）の順に重ね、座標変換・イベント・ホイール転送の結線だけを 1 箇所に集約します。 描画と設定の解決は領域選択コントロールが単一所有します。 上位のスクリーン選択・ウィンドウ選択は含みません（`IsSelectionEnabled` を false にすると画像表示のみのズームビューとして動きます）。

## 2. 機能一覧

- 画像の表示・Fit 表示・段階ズーム・Ctrl+ホイールのズーム・ドラッグ／ホイールのパン（内包するズームビュー）
- ドラッグによる選択矩形の作成・移動・リサイズ（内包する領域選択コントロールの選択矩形）
- ポインター位置の拡大と、ルーペ画像上の選択矩形の破線（2 色）（内包する領域選択コントロール）
- 選択矩形を使うかどうか（`IsSelectionEnabled`）とルーペを表示するかどうか（`ShowLoupe`）の切替
- 選択矩形を使わない間は画像表示のみ（ズームビュー）として動作し、ポインター・ホイールをズームビューが直接受け取る
- ズームビューの表示変換から組み立てた座標変換の自動設定（ホストの座標変換ポート設定は不要）
- 操作ラベル・情報ラベルの表示（ホストが文言を与え、配置はコアが解決）
- 確定・キャンセル要求の通知とルーペ中心・描画完了の通知
- 内包コントロール（`ZoomView` / `Marquee` / `Loupe`）と主要プロパティ・メソッドの公開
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
<ProjectReference Include="..\EsUtil.Feature\\CropView\\AvaloniaUI\src\EsUtil.Feature.CropView.AvaloniaUI.csproj" />
```

必要な名前空間:

```csharp
using EsUtil.Feature.CropView;
using EsUtil.Feature.CropView.AvaloniaUI;
```

## 5. クイックスタート

```csharp
using Avalonia.Media;
using EsUtil.Feature.CropView;
using EsUtil.Feature.CropView.AvaloniaUI;

var view = new CropViewControl
{

    Logger = logger,
    LogPrefix = "[CropView]",
};
view.Source = sourceReadOnlyBitmap;
view.DisplaySource = displayImage; // 表示用の射影（省略可能）
view.ConfirmRequested += (_, e) =>
{
    // e.SelectionSourceRect
};
view.ZoomFit();
```

## 6. 操作

| 操作 | 動作 |
| --- | --- |
| 左ドラッグ（選択面上） | 選択矩形の作成・移動・リサイズ（内包する選択矩形） |
| 画像のドラッグ（選択を使わない間） | パン（内包するズームビュー） |
| ホイール | 選択中はズームビューへ転送（Ctrl 併用でズーム、それ以外はパン）。 選択を使わない間はズームビューが直接扱う |
| Ctrl+ホイール | ポインター位置を中心にズーム |
| Shift+ホイール | 横方向のパン |
| Enter / Escape | 確定要求 / キャンセル要求（選択矩形が入力を受け取る間） |
| 矢印キー | 選択矩形の nudge（`FocusMarquee` 後） |

## 7. 他の UI 版との違い

| 項目 | 内容 |
| --- | --- |
| 基底クラス | `Avalonia.Controls.Panel` |
| 画像の型（`Source`） | コアの `EsReadOnlyBitmap`（表示用の射影は省略可能な `IImage`） |
| 座標型 | コアの `EsRect` / `EsPoint`（対象座標） |
| 描画 | Skia（`DrawingContext`） |

## 8. カスタマイズ

- **設定**: `Options` へ `CropViewOptions` を設定します（`with` 式で部分変更できます）。
- **表示スイッチ**: `IsSelectionEnabled` / `ShowLoupe` で選択矩形とルーペの表示を切り替えます。
- **外観**: `MarqueeAppearance` / `LoupeAppearance` / `ZoomAppearance` を設定します。
- **付加情報ラベル**: `OperationTextProvider` と `InfoTextProvider` に文言を与えます（表示可否は `Options.AreaSelector.Labels`）。
- **内包コントロール**: `ZoomView` / `AreaSelector` / `Marquee` / `Loupe` を直接参照できます。
- **ログ**: `Logger` と `LogPrefix` を設定します。

## 9. ログ

| レベル | 出力例 |
| --- | --- |
| Error | `[CropView] <操作> で例外が発生`（公開操作の例外） |

出力先とレベルの制御はホストが所有します。

## 10. 未対応

本コントロールが対象外とする操作・機能は次のとおりです（詳細は [API リファレンス](docs/SPEC_API.md) の制限事項を参照してください）。

- **スクリーン選択・ウィンドウ選択**: 含みません（上位の複合コントロールが担います）。
- **画像の生成・編集**: 表示する画像はホストが用意します。
- **選択確定後の切り出し**: 処理はホストが行います。

## 11. サンプルアプリケーション

```powershell
dotnet run --project EsUtil.Feature/CropView/AvaloniaUI/sample/EsUtil.Feature.CropView.AvaloniaUI.Sample.csproj
```

サンプルで確認できる内容は [sample/README.md](sample/README.md) を参照してください。

## 12. ドキュメント

- [API リファレンス](docs/SPEC_API.md)
- [システム仕様書](docs/SPEC_System.md)
- [サンプルアプリケーション](sample/README.md)
- [手動確認書](uitests_manual/SPEC_ManualTest.md)
- コア … [`EsUtil.Feature.CropView.Core`](../Core/README.md)

## 13. プロジェクト構成

```text
EsUtil.Feature/CropView/AvaloniaUI/
├── src/
│   ├── EsUtil.Feature.CropView.AvaloniaUI.csproj
│   ├── CropViewControl.cs
│   ├── SelectionConfirmedEventArgs.cs
│   ├── LoupePositionEventArgs.cs
│   └── Logging/
│       └── CropViewLogMessage.cs
├── sample/
├── tests/
├── uitests/
└── docs/
```

## 14. テスト

`uitests/`（Avalonia ヘッドレス）と `tests/` にテストがあります。 実行手順と合否基準は [検証規約.md](../../../.github/検証規約.md) を参照してください。

## 15. ライセンス

[MIT License](LICENSE)
