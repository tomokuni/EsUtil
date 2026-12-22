# EsUtil.Feature.ZoomView.Core

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ZoomView.Core.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![License](https://img.shields.io/badge/License-MIT-3DA639)

**対応 OS**: Windows 専用（`net10.0-windows10.0.17763.0`）。 Windows 10 バージョン 1809（ビルド 17763）以降

ズーム・パン可能な画像表示ビューポートの **UI 非依存の状態管理・遷移計算・外観**を提供する機能アセンブリです。 名前空間は `EsUtil.Feature.ZoomView`、アセンブリ名は `EsUtil.Feature.ZoomView.Core` です。

## 1. 概要

画像の表示状態（実効ズーム率・Fit 状態・パン位置・スクロールバー・外観）を保持し、入力に対する判断を単一の状態管理クラス（`ZoomViewSession`）へ集約します。 UI 層（`EsUtil.Ui.<UI>.ZoomView`）は入力イベントを変換してセッションへ渡し、返された効果を適用するだけです。

- **Fit 表示と固定倍率**: 内部ズーム率 0 を Fit（ビューポートへ収まる自動倍率）として扱い、実効ズーム率を導出します。
- **段階ズームとホイール ズーム**: ⊖⊕ の 23 段階遷移と Ctrl+ホイールの ×1.1 遷移を計算します（`ZoomOptions` でカスタマイズ可能）。
- **パンと座標変換**: grab 方式のドラッグ パン・ホイール パン・クランプ・ビューポート座標⇔元画像座標の変換を提供します。
- **スクロールバー**: 水平・垂直のトラックとサムの矩形と、標準スクロールバー部品へ写す同期値を計算します。
- **外観**: 下地色・スクロールバーの色・太さ・余白・枠を 1 つの不変値（`ZoomViewAppearance`）で保持します。

## 2. 使い方

```csharp
using EsUtil.Feature.ZoomView;
using EsUtil.Platform.Core.Geometry;

var session = new ZoomViewSession();
session.SetViewport(new EsSize(800, 600));
session.SetSource(hasSource: true, new EsSize(3200, 2400));

// Fit 表示から 1 段階ズームインする
session.ZoomIn();

// Ctrl+ホイール相当（指定位置をズーム中心にする）
session.ZoomByWheel(ZoomDirection.In, new EsPoint(400, 300));

// 表示矩形（ビューポート座標）を取得し、オーバーレイの位置決めに使う
var rect = session.ImageRect;
```

### 2.1 通知の受け取り

```csharp
using var subscription = session.Subscribe(notice =>
{
    if (notice.Kind == ZoomNoticeKind.ZoomChanged)
    {
        var state = notice.State;
        // state.ZoomPercent / state.IsFit / state.CanZoomIn / state.CanZoomOut
    }
});
```

### 2.2 外観の変更

```csharp
session.SetAppearance(ZoomViewAppearance.Default with
{
    BackgroundColor = System.Drawing.Color.FromArgb(255, 32, 32, 32),
    ShowScrollBars = true,
    ScrollBarThickness = 6.0,
});
```

## 3. 含まれるもの

`ZoomViewSession`（状態管理）、`ZoomOptions`（遷移設定）、`ZoomViewAppearance`（外観）、`ZoomFeedback` / `ZoomNotice` / `ZoomState` / `ZoomScrollBar` / `ZoomScrollBarMetrics` / `ZoomWheelIntent`（値オブジェクト）。

## 4. 依存

`EsUtil.Platform.Core` と `Microsoft.Extensions.Logging.Abstractions`。 UI フレームワークへ依存しません。 規則は [`.github/依存関係.md`](../../.github/依存関係.md)。

## 5. 対応フレームワーク

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（.NET 10） |
| Native AOT | 対応（`IsAotCompatible=true`） |

## 6. テスト

`tests/`（xUnit v3 + MTP）。 状態遷移・ズーム遷移・幾何計算・スクロールバーの幾何・外観・ホイール入力の解釈を検証します。 手順は [`.github/検証規約.md`](../../.github/検証規約.md)。

## 7. ドキュメント

- API リファレンス … [`docs/SPEC_API.md`](docs/SPEC_API.md)
- システム仕様書 … [`docs/SPEC_System.md`](docs/SPEC_System.md)
- UI コントロール … [`EsUtil.Ui.AvaloniaUI/ZoomView/README.md`](../../EsUtil.Ui.AvaloniaUI/ZoomView/README.md)

## 8. ライセンス

[MIT License](LICENSE)
