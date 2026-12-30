# EsUtil.Platform.WinForms

![NuGet](https://img.shields.io/nuget/v/EsUtil.Platform.WinForms.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![WinForms](https://img.shields.io/badge/UI-WinForms-512BD4)
![License](https://img.shields.io/badge/License-MIT-3DA639)

**対応 OS**: Windows 10 バージョン 1809（ビルド 17763）以降

## 1. 概要

Windows Forms と EsUtil の型（キー・幾何・色・ウィンドウ状態・画像）を相互変換する**ブリッジ**です。
UI フレームワーク非依存の値型と抽象は `EsUtil.Platform.Core` が、OS の操作はその Native 実装が担います。
本アセンブリは **UI 側の型との境界だけ**を持ちます（変換の規則と UI 固有の描画）。

## 2. 主な API

| 何 | 型 |
| --- | --- |
| `EsKeyInterop` | `EsKey` ↔ `System.Windows.Forms.Keys`（名前で解決し、未定義値は `None`） |
| `EsGeometryInterop` | `EsPoint` / `EsSize` / `EsRect` と整数版 ↔ `System.Drawing` の幾何型 |
| `EsWindowStateInterop` | `EsWindowState` ↔ `FormWindowState` |
| `Coord.ScreenConverter` | コントロールのローカル DIP ↔ 画面物理ピクセル |
| `EsPlatformHandleInterop` | `EsPlatformHandle` ↔ WinForms のウィンドウ ハンドル |
| `MonitorDpi` | モニター単位の DPI を照会する（`GetDpiForMonitor`） |
| `EsWindowPlacementMath`（コア） | 設定の物理ピクセル ↔ WinForms の DIP の換算 |
| `Imaging.EsBitmapDrawingInterop` / `Imaging.DrawingBitmapLease` | コアの画像 ↔ `System.Drawing.Bitmap`。 同一ソースの GDI+ ビットマップはリースで共有し、リースが0になった時点で解放する |
| `Imaging.ImageView` | 画像を描く表示ビュー（`Control` + `OnPaint`） |
| `Imaging.ImageRenderer` | コアの画像を GDI+ で描く |
| `Imaging.GdiFill` / `GdiText` / `GdiLabel` | GDI+ の塗り（角丸の輪郭を含む）・文字（表示倍率を適用した測定・描画を含む）・ラベル |
| `SvgPathInterop` | SVG の図形（コアの解析結果）→ `GraphicsPath` |
| `EsImageDrawMath`（コア） | 配置と切り出しの矩形の純粋計算 |
| `EsImageDrawMode`（コア） | 配置の仕方（`Fill` / `Uniform`） |

一覧は [`docs/SPEC_API.md`](docs/SPEC_API.md) を参照してください。

## 3. 使い方

```csharp
var view = new ImageView { Mode = EsImageDrawMode.Uniform };
view.Source = EsReadOnlyBitmap.Load(path);
var key = System.Windows.Forms.Keys.A.ToEsKey();
```

## 4. 依存

`EsUtil.Platform.Core` と （`UseWindowsForms`。 追加のパッケージ参照は無し） を参照します。 規則は [`.github/依存関係.md`](../../.github/依存関係.md)。

## 5. テスト

`tests/`（xUnit v3 + MTP）。 変換の往復・未定義値の扱い・配置の計算・描画の計画を検証します。 手動確認の項目は `uitests_manual/SPEC_ManualTest.md` が持ちます。
検証の手順は [`.github/検証規約.md`](../../.github/検証規約.md)。

## 6. ドキュメント

- API リファレンス … [`docs/SPEC_API.md`](docs/SPEC_API.md)
- システム仕様書 … [`docs/SPEC_System.md`](docs/SPEC_System.md)
- 層の帰属 … [`../../ARCHITECTURE.md`](../../ARCHITECTURE.md)

## 7. ライセンス

[MIT License](LICENSE)
