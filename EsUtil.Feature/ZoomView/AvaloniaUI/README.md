# EsUtil.Feature.ZoomView.AvaloniaUI

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ZoomView.AvaloniaUI.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![Avalonia](https://img.shields.io/badge/UI-Avalonia-8D46D6)
![License](https://img.shields.io/badge/License-MIT-3DA639)

> プロジェクト名: `EsUtil.Feature.ZoomView.AvaloniaUI`（Avalonia UI 版）。 UI 非依存の状態管理・計算は `EsUtil.Feature.ZoomView.Core`、他の UI 版は対になるコントロール（別プロジェクト）にあります。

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

Avalonia UI 用のズーム・パン可能な画像表示ビューポートです。 判断・計算・外観は `EsUtil.Feature.ZoomView.Core` が単一所有し、本コントロールは入力の受付・効果の適用・通知の転送・描画だけを担います。

## 2. 機能一覧

- Fit 表示（画像をビューポートへ収める自動倍率）と固定倍率のズーム
- ⊖⊕ の段階ズーム（23 段階）と Ctrl+ホイールのズーム（×1.1）
- ドラッグ パン・ホイール パン（Shift 併用で横方向）・スクロールバーのドラッグ
- オーバーレイのスクロールバー（表示可否・色・太さ・余白・枠は `ZoomViewAppearance`）
- 中央寄せ／左上寄せの切替（`IsCenterAlign`）
- 実効ズーム率・Fit 状態・ズーム可否の通知（`ZoomChanged`）とビューポート変化の通知（`ViewportChanged`）
- 表示矩形と座標変換の公開（オーバーレイの追従用）
- `ILogger` によるログ（`Logger` / `LogPrefix`）

## 3. システム要件

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 対応 OS | Windows 専用。 Windows 10 バージョン 1809（ビルド 17763）以降 |
| UI フレームワーク | Avalonia 12.1 以降 |
| 言語 | C# 14（.NET 10） |
| Native AOT | 対応（`dotnet publish -p:PublishAot=true -r win-x64` で発行できます） |

## 4. インストール

```xml
<ProjectReference Include="..\EsUtil.Feature\\ZoomView\\AvaloniaUI\src\EsUtil.Feature.ZoomView.AvaloniaUI.csproj" />
```

必要な名前空間:

```csharp
using Avalonia;
using EsUtil.Feature.ZoomView;
using EsUtil.Feature.ZoomView.AvaloniaUI;
```

## 5. クイックスタート

```csharp
using Avalonia;
using EsUtil.Feature.ZoomView;
using EsUtil.Feature.ZoomView.AvaloniaUI;

var zoomView = new ZoomViewControl
{
    Source = sourceReadOnlyBitmap,
    DisplaySource = displayImage, // 表示用の射影（省略可能）
    Logger = logger,
    LogPrefix = "[ZoomView]",
};

zoomView.ZoomChanged += (_, e) =>
{
    // e.ZoomPercent / e.IsFit / e.CanZoomIn / e.CanZoomOut
};

zoomView.ZoomIn();      // 次の段階へ
zoomView.ZoomFit();     // Fit 表示へ戻す
```

## 6. 操作

| 操作 | 動作 |
| --- | --- |
| 左ドラッグ | パン（スクロールバーの上ではサムのドラッグ） |
| ホイール | パン（横回転は横方向へ） |
| Shift+ホイール | 縦回転を横パンとして扱う |
| Ctrl+ホイール | ズーム（ポインタ位置を中心にする） |
| スクロールバーのトラック押下 | サムをその位置へ移動 |
| スクロールバーのサム ドラッグ | スクロール |

## 7. 他の UI 版との違い

| 項目 | 内容 |
| --- | --- |
| 基底クラス | `Avalonia.Controls.Panel` |
| 入力元の画像の型 | コアの `EsReadOnlyBitmap`（表示用の射影は省略可能な `IImage`） |
| 描画 | Skia（`DrawingContext` と標準 `ScrollBar`） |
| テーマ | テーマはフレームワークから読む（表示テーマの切替に自動で追随する） |
| スクロールバー | Skia（`DrawingContext` と標準 `ScrollBar`） |

## 8. カスタマイズ

- **外観**: `Appearance` へ `ZoomViewAppearance` を設定します（`with` 式で部分変更できます）。
- **遷移設定**: コンストラクター `new ZoomViewControl(ZoomOptions.Default with { ... })` でズーム範囲・ホイール倍率・段階レベルを変更します。
- **ログ**: `Logger` と `LogPrefix` を設定します（接頭辞はコアのログにも適用されます）。

## 9. ログ

| レベル | 出力例 |
| --- | --- |
| Information | `[ZoomView] ズームイン: 100% → 110%` / `[ZoomView] ズームアウト: 110% → 100%`（⊖⊕ のズーム前後） / `[ZoomView] ホイールズームイン: 100% → 110%` / `[ZoomView] ホイールズームアウト: 110% → 100%` / `[ZoomView] 設定: 固定ズーム率 100% → 150%` / `[ZoomView] Fit表示: 150% → 200%` |
| Error | `[ZoomView] <操作> で例外が発生`（公開操作の例外） |

出力先とレベルの制御はホストが所有します。

## 10. 未対応

本コントロールが対象外とする操作・機能は次のとおりです（詳細は [API リファレンス](docs/SPEC_API.md) の制限事項を参照してください）。

- **画像の編集・保存**: 表示のみを行います。
- **キーボード操作**: 用意していません（ホストが公開メソッドを呼びます）。
- **画像の形式**: コアの `EsReadOnlyBitmap` を `Source` へ渡します。 表示用の射影は `DisplaySource` に `IImage` を省略可能で渡せます。

## 11. サンプルアプリケーション

```powershell
dotnet run --project EsUtil.Feature/ZoomView/AvaloniaUI/sample/EsUtil.Feature.ZoomView.AvaloniaUI.Sample.csproj
```

サンプルで確認できる内容は [sample/README.md](sample/README.md) を参照してください。

## 12. ドキュメント

- [API リファレンス](docs/SPEC_API.md)
- [システム仕様書](docs/SPEC_System.md)
- [サンプルアプリケーション](sample/README.md)
- [手動確認書](uitests_manual/SPEC_ManualTest.md)

## 13. プロジェクト構成

```text
EsUtil.Feature/ZoomView/AvaloniaUI/
├── src/
│   ├── EsUtil.Feature.ZoomView.AvaloniaUI.csproj
│   └── ZoomViewControl.cs          # 公開コントロール
├── sample/
├── tests/
├── uitests/
└── docs/
```

## 14. テスト

`EsUtil.Feature/ZoomView/AvaloniaUI/uitests`（Avalonia ヘッドレス）と `tests` にテストがあります。 実行手順と合否基準は [検証規約.md](../../../.github/検証規約.md) を参照してください。

```powershell
dotnet test --project EsUtil.Feature/ZoomView/AvaloniaUI/uitests/EsUtil.Feature.ZoomView.AvaloniaUI.UiTests.csproj
```

## 15. ライセンス

[MIT License](LICENSE)
