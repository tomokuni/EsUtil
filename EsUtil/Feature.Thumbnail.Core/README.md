# EsUtil.Feature.Thumbnail.Core

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Thumbnail.Core.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![License](https://img.shields.io/badge/License-MIT-3DA639)

**対応 OS**: Windows 専用（`net10.0-windows10.0.17763.0`）。 Windows 10 バージョン 1809（ビルド 17763）以降

## 1. 概要

サムネイル一覧（折り返し配置・選択・可視範囲）の **UI 非依存の計算層（Core）** と、外観・影・描画計画を解決する **提示層（Presenter）** を 1 つのパッケージ（`EsUtil.Feature.Thumbnail.Core`）にまとめています。
UI フレームワークごとに「列数・行の高さ・下端揃え・当たり判定」を書き分けると、UI によって並びと操作がずれます。
本層はその規則を 1 か所に置きます。

| 何 | 型 |
| --- | --- |
| 折り返し・行の高さ・下端揃え・項目の矩形 | `ThumbnailLayout` / `ThumbnailLayoutResult` |
| 一覧の設定（余白・名前の行の高さ・影の余地） | `ThumbnailOptions` |
| 単一選択の状態 | `ThumbnailSelection` |
| 見えている項目の範囲 | `ThumbnailRange` |

**色・フォント・描画 API は持ちません**（描画にだけ必要な設定は提示層、描画 API の呼び出しは UI 層）。

## 2. 使い方

```csharp
var layout = ThumbnailLayout.Resolve(availableWidth: 800, imageWidth: 96, imageHeights);
var index = layout.IndexAt(pointerPosition);
var visible = layout.GetVisibleRange(scrollOffset, viewportHeight);
```

- 項目の枠線 = 画像 + 影の余地（`ThumbnailMetrics.SlotInset`） + 名前の行（`ThumbnailMetrics.LabelHeight`）。 枠線の幅で折り返します。
- 行の高さは **その行の最大アイテム高さ** で決め、項目は行内で **下端揃え** にします（名前の位置が揃う）。
- 利用可能な幅が未確定（0 以下）の場合は 1 列で並べます（幅の確定後に呼び直す）。

コントロールへ組み込む場合は **`ThumbnailPresenter`** を使います。

```csharp
var presenter = new ThumbnailPresenter(options, appearance) { Logger = logger };
var layout = presenter.ResolveLayout(availableWidth, imageWidth, imageHeights);
var plan = presenter.ResolveDrawPlan(layout, index, text, selectedIndex, hoveredIndex, measureText);
```

- 外観（`ThumbnailAppearance`）・影の計画（`IThumbnailShadowPlan`）・描画計画（`ThumbnailDrawPlan`）は提示層が単一所有します。
- 計算（配置・選択・可視範囲）は Core が単一所有します。

## 3. 含まれるもの

**Core**: `ThumbnailLayout` / `ThumbnailLayoutResult` / `ThumbnailOptions` / `ThumbnailSelection` / `ThumbnailRange` / `ThumbnailMetrics` / `ThumbnailTextMeasure` / `ThumbnailLabelText` / `ThumbnailImageLoader` / `ThumbnailPriority` / `ThumbnailScheduler` / `ThumbnailPlaceholder`。

**Presenter**: `ThumbnailPresenter` / `ThumbnailAppearance` / `ThumbnailDrawPlan` / `ThumbnailDrawLayer` / `ThumbnailHighlightKind` / `ThumbnailLabelPlan` / `IThumbnailShadowPlan` / `ThumbnailShadowPlan`。

## 4. 依存

`EsUtil.Platform.Core` のみ（`EsRect` / `EsPoint` / `EsSize`）。 Core と Presenter は同じアセンブリにあり、提示層からコアへの一方向だけを許可します。 規則は [`.github/依存関係.md`](../../.github/依存関係.md)。

## 5. テスト

`tests/`（xUnit v3 + MTP）。 折り返しの列数・下端揃え・当たり判定・可視範囲・縦横比の高さと、単一選択の規則（範囲外は解除・同値は通知しない）・選択のログを検証します。
手順は [`.github/検証規約.md`](../../.github/検証規約.md)。

## 6. ログ

選択の変更を記録します（既定は出力なし）。

| レベル | 出力例 |
| --- | --- |
| Debug | `[Thumbnail] 選択: -1 → 3`（選択の変更。 同じ添字の再設定では出力しない） |
| Warning | `[Thumbnail] サムネイルを読み込めませんでした: <パス>`（`ThumbnailImageLoader.Load` へロガーを渡した場合） |

`ThumbnailSelection.Logger` へ `ILogger` を設定します（null は `NullLogger`）。 接頭辞は `LogPrefix` で設定します（既定 `[Thumbnail]`）。 `ThumbnailImageLoader.Load` は静的メソッドのため、ロガーを引数で渡します（null の場合は記録しません）。

## 7. ドキュメント

- 層の帰属 … [`../README.md`](../README.md)
- 依存の許可範囲 … [`.github/依存関係.md`](../../.github/依存関係.md)
- API リファレンス（Core） … [`docs/SPEC_API.md`](docs/SPEC_API.md)
- API リファレンス（Presenter） … [`docs/SPEC_Presenter_API.md`](docs/SPEC_Presenter_API.md)
- システム仕様書（Core） … [`docs/SPEC_System.md`](docs/SPEC_System.md)
- システム仕様書（Presenter） … [`docs/SPEC_Presenter_System.md`](docs/SPEC_Presenter_System.md)

## 8. ライセンス

[MIT License](LICENSE)
