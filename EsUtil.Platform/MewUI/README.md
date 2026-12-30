# EsUtil.Platform.MewUI

![NuGet](https://img.shields.io/nuget/v/EsUtil.Platform.MewUI.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![MewUI](https://img.shields.io/badge/UI-MewUI-00BFFF)
![License](https://img.shields.io/badge/License-MIT-3DA639)

**対応 OS**: Windows 専用（`net10.0-windows10.0.17763.0`）。 Windows 10 バージョン 1809（ビルド 17763）以降

## 1. 概要

MewUI と EsUtil の型（キー・幾何・色・ウィンドウ状態・画像）を相互変換する**ブリッジ**です。
UI フレームワーク非依存の値型と抽象は `EsUtil.Platform.Core` が、OS の操作はその Native 実装が担います。
本アセンブリは **UI 側の型との境界だけ**を持ちます（変換の規則と UI 固有の描画）。

## 2. 主な API

| 何 | 型 |
| --- | --- |
| `EsKeyInterop` | `EsKey` ↔ `Aprillz.MewUI.Key`（名前で解決し、未定義値は `None`） |
| `EsGeometryInterop` | `EsPoint` / `EsSize` / `EsRect` と整数版 ↔ MewUI の幾何型 |
| `ColorInterop` | `System.Drawing.Color` ↔ MewUI の色型 |
| `EsWindowStateInterop` | `EsWindowState` ↔ MewUI のウィンドウ状態 |
| `EsPlatformHandleInterop` | `EsPlatformHandle` ↔ MewUI のウィンドウ ハンドル |
| `Coord.ScreenConverter` | ウィンドウのローカル DIP ↔ 画面物理ピクセル |
| `EsWindowPlacementMath`（コア） | 設定の物理ピクセル ↔ MewUI の DIP の換算 |
| `Imaging.ImageView` | 画像を描く表示ビュー（`Control` + `OnRender`） |
| `Imaging.ImageRenderer` | `EsReadOnlyBitmap` を描く層（変換は元画像の変更時だけ） |
| `Imaging.ImageRenderPlan` | 描画の計画（元矩形・先矩形）の純粋計算 |
| `Imaging.ImageBinding` | コアの画像を MewUI の `IImage` として保持し、切り出し矩形を描画先へ描く |
| `Imaging.MewFill` | 矩形・角丸矩形を単色で塗る |
| `Imaging.MewText` | 1 行の文字を描く（折り返しは扱わない） |
| `EsImageDrawMath`（コア） | 配置と切り出しの矩形の純粋計算 |
| `EsImageDrawMode`（コア） | 配置の仕方（`Fill` / `Uniform`） |
| `Imaging.TextMeasure` | MewUI のテキスト エンジンで実寸を測る |

一覧は [`docs/SPEC_API.md`](docs/SPEC_API.md) を参照してください。

## 3. 使い方

```csharp
var view = new ImageView { Mode = EsImageDrawMode.Uniform };
view.Source = EsReadOnlyBitmap.Load(path, 320);
var key = Aprillz.MewUI.Key.A.ToEsKey();
```

## 4. 依存

`EsUtil.Platform.Core` と `Aprillz.MewUI.Core`（0.23.0 固定） を参照します。 規則は [`.github/依存関係.md`](../../.github/依存関係.md)。

- 描画バックエンド（Direct2D / GDI）はアプリが選びます。 本アセンブリは `IGraphicsContext` だけを使います。
- テキスト計測と文字の描画はグラフィックス バックエンドの登録が前提です（未登録では例外）。 テストは GDI バックエンドを登録します。

## 5. テスト

`tests/`（xUnit v3 + MTP）。 変換の往復・未定義値の扱い・配置の計算・描画の計画を検証します。 手動確認の項目は `uitests_manual/SPEC_ManualTest.md` が持ちます。
検証の手順は [`.github/検証規約.md`](../../.github/検証規約.md)。

## 6. ドキュメント

- API リファレンス … [`docs/SPEC_API.md`](docs/SPEC_API.md)
- システム仕様書 … [`docs/SPEC_System.md`](docs/SPEC_System.md)
- 層の帰属 … [`../../ARCHITECTURE.md`](../../ARCHITECTURE.md)

## 7. ライセンス

[MIT License](LICENSE)
