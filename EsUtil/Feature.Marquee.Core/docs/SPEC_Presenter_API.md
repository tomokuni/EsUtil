# EsUtil.Feature.Marquee.Core 提示層 API リファレンス

マーキー選択（ドラッグで矩形を選び、移動・リサイズできる操作）の見た目を定める **コントロール化を前提としない UI 非依存層**が提供する公開 API のリファレンスです。 使い方（概要・クイックスタート・カスタマイズ）は [`../README.md`](../README.md)、アーキテクチャと設計判断は [`SPEC_System.md`](SPEC_System.md) を参照してください。

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `EsUtil.Feature.Marquee`（提示・外観）](#21-esutilfeaturemarquee提示外観)
  - [2.2 `MarqueePresenter` のメンバー](#22-marqueepresenter-のメンバー)
  - [2.3 `MarqueeDrawPlan` のメンバー](#23-marqueedrawplan-のメンバー)
  - [2.4 `MarqueeAppearance` のメンバー（外観の単一値）](#24-marqueeappearance-のメンバー外観の単一値)
  - [2.5 ラベル配置の解決（`internal`。 本リファレンスには載せない）](#25-ラベル配置の解決internal-本リファレンスには載せない)
  - [2.6 `MarqueeLogMessage`（`internal`。 本リファレンスには載せない）](#26-marqueelogmessageinternal-本リファレンスには載せない)
- [3. 契約（利用者が守る・受け取る値）](#3-契約利用者が守る受け取る値)
  - [3.1 描画の呼び分け](#31-描画の呼び分け)
  - [3.2 ラベル要素（`MarqueeLabelPlacement`）](#32-ラベル要素marqueelabelplacement)
  - [3.3 付加情報ラベルの体裁](#33-付加情報ラベルの体裁)
- [4. 使用例](#4-使用例)
- [5. 制限事項](#5-制限事項)

## 1. 前提条件

- **描画は本層が行いません**。 本層は描画計画というデータを返し、描画は各 UI の描画実装が自 UI の API で行います（UI フレームワークごとの描画モデルの差は描画 API の抽象では吸収しきれないため、抽象を持ちません）。
- **本層はコントロール化を前提とした処理を提供しません**（ホイール操作・ビューポート連携・入力の解釈・組み込み先の概念は、コントロールを何かへ組み込んで初めて必要になるため UI 層が持ちます）。
- 描画計画の座標は**ローカル DIP**です（原点 (0, 0)・サイズは描画領域）。 対象 → DIP の変換はコアが済ませています。
- 実寸測定（`measureText`）は描画 API 依存のため UI 層が関数として渡します。
- 本層は外観（`MarqueeAppearance`）を単一所有します（描画にだけ必要な設定のため）。 寸法・対話パラメータはコア（`MarqueeOptions`）が単一所有します。
- **本層が単一所有する設定（外観・表示スケーリング係数）の変更は本層が記録します**（`MarqueeLogMessage`。 値を所有する主体が記録する）。 コアへ委譲するだけの値はコアが記録します（本層は記録しません）。

## 2. 公開 API

### 2.1 `EsUtil.Feature.Marquee`（提示・外観）

**公開面**（ファサード `MarqueePresenter` と、ファサードから返る・渡す型（`MarqueeDrawPlan` / `MarqueeDrawLayer` / `MarqueeAppearance` / `MarqueeLabelPlacement`））は `src/` 直下（ルート名前空間 `EsUtil.Feature.Marquee`）に属します。 **内部手順**（`internal`）は層フォルダ（`src/Presenter/`）へ置き、名前空間に層名を挟みます（`src/Presenter/Drawing/` → `EsUtil.Feature.Marquee.Presenter.Drawing`）。

| 型 | 種別 | 説明 |
| --- | --- | --- |
| `MarqueePresenter` | sealed class（`partial`） | 提示のファサード。 コアを内部に保持し、設定・環境値・入力の転送と、外観の保持、描画計画の解決を行う。 **差し替えは外観と `DrawPlanResolver` で行う**（派生はできない） |
| `MarqueeDrawPlan` | readonly record struct | 1 フレーム分の描画計画（外観・描画面・注目矩形・暗転領域・枠線矩形・内側マスク・ハンドル・マーカー・層の順序・ラベル配置）。 **UI が見る唯一の描画値** |
| `MarqueeDrawLayer` | enum | 描画層（`Decoration` / `Handles` / `Marker` / `Label`）。 **層にある ⇔ 描く値がある** |
| `MarqueeAppearance` | sealed record | **外観の単一所有者**（色・ラベルの体裁・十字マーカーの線の太さ・カーソル座標ラベルのオフセット・枠線の太さ・表示可否）。 `Default` を基点に `with` 式で部分変更する |
| `MarqueeLabelPlacement` | readonly record struct | ラベル要素の配置指示（背景矩形・内側余白・文言・フォントサイズ・色） |
| `EsUtil.Feature.Marquee.Presenter.Drawing.MarqueeTextPlacement` | `internal` readonly record struct | 描画層が UI 層へ渡すテキスト（文言・基準点・クランプ領域）。 **本層の `internal` の写像だけが使うため公開面ではない**（層フォルダの名前空間に残る） |

**`MarqueePresenter` は複数のファイルに分かれた `public sealed partial class` です**（`MarqueePresenter.cs` = ファサード本体、`DrawPlanCache` = 描画計画の 1 フレーム 1 回の保持、`DrawPlan` = 装飾矩形の計算、`LabelPlan` = 実寸 → 配置指示の写像、`LabelTexts` = 文言と基準点の生成）。 **`static class` ではありません**（ファサードの状態と外観を保持するため）。 partial のメンバー（`ResolveLabelPlacements` など）と `EsUtil.Feature.Marquee.Logging.MarqueeLogMessage` は `internal`（本層とテストのみが使う）であり、本リファレンスには載せません（内部手順は [`SPEC_System.md`](SPEC_System.md) の可視性ポリシーを参照してください）。

### 2.2 `MarqueePresenter` のメンバー

| メンバー | 説明 |
| --- | --- |
| `MarqueePresenter(IMarqueeEffects effects, MarqueeOptions? options = null, ILogger? logger = null)` | コアのファサードを内部に生成する。 `effects` は null 不可（null なら `ArgumentNullException`。 カーソル操作も効果が担う）。 `logger` は null 可（**注入するとその場で本層とコアの生成を記録する**。 後から `Logger` でも設定できる） |
| `Appearance` | 外観（`MarqueeAppearance`）。 既定は `MarqueeAppearance.Default`。 設定すると次の描画から反映される（`set`） |
| `ResolveDrawPlan(EsSize clientSize, Func<string, double, EsSize> measureText, bool isPointerOver = true)` | 1 フレーム分の描画計画を解決する（キャッシュを介さず毎回解決する）。 処理は「幾何の解決 → 装飾矩形の導出 → ラベルの文言と配置 → 層の順序」の順。 `measureText` が null なら `ArgumentNullException`。 `isPointerOver` はポインターが描画領域の上にあるかどうか（座標ラベルを描くかの判断に使う） |
| `GetDrawPlan(EsSize clientSize, Func<string, double, EsSize> measureText, bool isPointerOver = true, Func<MarqueeDrawPlan, MarqueeDrawPlan>? transform = null)` | 描画計画を取得する。 サイズとポインターの内外が同じ間は前回解決した計画を返し、1 フレーム 1 回の解決に留める。 `transform` を渡した場合は解決した計画へ適用してから保持する。 `measureText` が null なら `ArgumentNullException` |
| `InvalidateDrawPlan()` | 保持している描画計画を破棄する（次の `GetDrawPlan` で解決し直す） |
| `DisplayScaleScaling` | サイズラベルの DisplayScale 表示に使う係数（0 以下は `ClientToSourceScaling` と同値） |
| `SizeLabelOverrideProvider` | サイズラベルの文言プロバイダ（null または空文字を返す場合は自動生成） |
| `SizeLabelDisplayScalingProvider` | 表示スケールを矩形ごとに解決するプロバイダ（null の場合は `DisplayScaleScaling`） |
| `Options` | 選択の設定（寸法・対話パラメータ）。 コアへ委譲する |
| `ClientToSourceScaling` / `HighlightSourceRect` | 環境値・ホストが与える実行時状態。 コアへ委譲する |
| `Logger` | ロガー。 null は `NullLogger` へ吸収される。 **コンストラクターで未注入の場合は初回の設定時に本層とコアの生成を 1 度だけ記録する** |
| `Subscribe` | 通知（`MarqueeNotice`）の購読（`IDisposable`。 解除は `Dispose`）。 UI 層は自 UI の公開イベントへ転送する |
| `HasSelection` / `SelectionSourceRect` / `CreateSnapshot(EsPoint?)` | 状態の読み取り |
| `SetCoordTransform(ICoordTransform?)` / `ToSource(EsPoint)` / `ToDip(EsPoint)` | 座標変換（コアへ委譲） |
| `HandlePointerPressed(EsPoint, int)` / `HandlePointerMoved(EsPoint)` / `HandlePointerReleased(EsPoint)` / `TryHandleKeyDown(EsKey, EsPoint?)` / `EndNudge()` | 入力の転送（コアへ委譲） |
| `SetSelection(EsRect)` / `ClearSelection()` / `RequestConfirm()` / `RequestCancel()` | 外部操作の転送（コアへ委譲） |

### 2.3 `MarqueeDrawPlan` のメンバー

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `Appearance` | `MarqueeAppearance` | 解決に使った外観（そのまま保持する。 UI は色・フォントサイズをここから引く） |
| `ClientRect` | `EsRect` | 描画面の全体（原点 (0, 0)・描画領域のサイズ） |
| `FocusDipRect` | `EsRect?` | 注目矩形（DIP。 選択もハイライトも無い場合は null） |
| `LabelAnchor` | `EsPoint?` | ラベルの基準点（注目矩形の左上から**矩形の線幅 + 1 DIP** 内側へ寄せた点。 注目矩形が無い場合は null（サイズラベルと付加情報ラベルが同じ値を使う） |
| `OuterMaskDipRects` | `IReadOnlyList<EsRect>` | 暗転して塗る領域（注目矩形を除いた上・下・左・右。 注目矩形が無い場合は描画面の全体 1 領域）。 描くかどうかは外観の `ShowOuterMask` が決める |
| `BorderDipRects` | `IReadOnlyList<EsRect>` | 枠線の矩形（4 辺。 注目矩形が無い場合は空）。 描くかどうかは外観の `ShowBorder` が決める |
| `InnerMaskDipRect` | `EsRect?` | 注目矩形の内側マスク。 塗らない設定または注目矩形が無い場合は null |
| `Handles` | `MarqueeHandles?` | ドラッグハンドル（null は描かない） |
| `Marker` | `MarqueeMarker?` | 始点マーカー（null は描かない） |
| `Layers` | `IReadOnlyList<MarqueeDrawLayer>` | 描く層とその順序。 先頭から順に処理する。 テキストの層（`Label`）はラベルがある場合のみ末尾（常に最上位） |
| `Labels` | `MarqueeLabelPlacements` | ラベル要素の配置指示（サイズ・カーソル座標。 実寸を反映済み）。 位置を持たないラベルは null（表示可否は各指示の `IsVisible` が持つ） |
| `HasText` | `bool` | 表示が有効なラベルを持つ場合は true（外観の表示可否を適用した結果） |
| `HasDecoration` | `bool` | 装飾（暗転領域・枠線・内側マスク・枠線）のいずれかを持つ場合は true |

### 2.4 `MarqueeAppearance` のメンバー（外観の単一値）

| 分類 | メンバー | 型 | 既定値 |
| --- | --- | --- | --- |
| 色 | `DefaultBorderColor`（static readonly） | `DrawingColor` | `#FFA9A9A9`（ハンドル枠と枠線が共有する） |
| 色 | `HandleColor` | `DrawingColor` | 白（全成分 0 を指定した場合は白へ解決される） |
| 色 | `HandleBorderColor` | `DrawingColor` | `#FFA9A9A9` |
| 色 | `MarkerColor` | `DrawingColor` | 白 |
| 色 | `SizeLabelColor` / `SizeLabelBackgroundColor` | `DrawingColor` | 白 / 黒 60% |
| 色 | `CoordLabelColor` / `CoordLabelBackgroundColor` | `DrawingColor` | 白 / 黒 60% |
| 色 | `OuterMaskColor` | `DrawingColor` | 黒 50%（`#80000000`） |
| 色 | `BorderColor` | `DrawingColor` | `#FFA9A9A9` |
| 色 | `InnerMaskColor` | `DrawingColor` | 透明 |
| 体裁 | `SizeLabelFontSizeDefault` / `CoordLabelFontSizeDefault` | `double`（const） | 14.0 / 12.0 |
| 体裁 | `SizeLabelFontSize` / `CoordLabelFontSize` | `double` | 6〜48 へ補正済み。 非数は既定値 |
| 体裁 | `LabelFontSizeMin` / `LabelFontSizeMax` | `double`（const） | 6.0 / 48.0 |
| 体裁 | `LabelPadding` / `LabelPaddingDefault` | `double` | 4.0（ラベル共通の内側余白。 行送りも本値から導く） |
| 体裁 | `CoordLabelOffset` / `CoordLabelOffsetDefault` | `double` | 8.0（カーソル座標ラベルをカーソルから離すオフセット（DIP）。 0 はカーソルに重なる） |
| 体裁 | `MarkerThickness` / `MarkerThicknessDefault` | `double` | 2.0（十字マーカーの線の太さ（DIP）。 0.5〜64 へ補正済み） |
| 表示可否 | `ShowHandles` / `ShowMarker` / `ShowSizeLabel` / `ShowCoordLabel` | `bool` | `true` |
| 表示可否 | `ShowOuterMask` / `ShowBorder` | `bool` | `true` |
| 表示可否 | `ShowInnerMask` | `bool` | `false`（注目矩形の内側を塗る） |
| 太さ | `BorderThickness` | `double` | 2.0（0.5〜64 へ補正済み。 安全域はコアの `MarqueeCore.Limits` が単一所有する） |

色は UI 非依存の `System.Drawing.Color` です（各 UI の色型への変換は各 UI の描画境界で行う）。
**描画の可否は色のアルファでは決まりません**（本型の明示フラグが単一所有します）。

| 述語 | 条件 |
| --- | --- |
| `ShouldShowSizeLabel(bool hasFocusRect)` | 表示の設定が有効かつ注目矩形がある（基準点が矩形の左上であり、文言も矩形の寸法から作るため） |
| `ShouldShowCoordLabel()` | 表示の設定が有効（基準点はカーソル位置であり、位置はコアの幾何が常に持つ）。 **これに加えて、ポインターが領域の上にあり位置を受けている間だけ描く**（`MarqueeGeometry.IsPointerOver`。 位置を受ける前の原点や、領域の外へ出たあとの最後の位置を「カーソルの位置」として描くと、カーソルの無い場所へ座標が出る） |

| 変換 | 内容 |
| --- | --- |
| `OutlineOnly`（static） | 枠とハンドルだけを描く外観（外側・内側のマスク、ラベル、始点マーカーを出さない）。 選択枠の描画だけを借りるホスト（注釈の選択枠）が使う |
| `AsOutlineOnly()` | **色と枠線の太さを保ったまま**枠とハンドルだけを描く外観にする（`OutlineOnly` と同じ 5 つの表示可否を 1 か所で消す）。 「枠線を描くか」「ハンドルを描くか」は指定した値をそのまま保つ |

### 2.5 ラベル配置の解決（`internal`。 本リファレンスには載せない）

実寸 → ラベル要素の配置指示の写像（`ResolveLabelPlacements`）は本層の内部手順です（入力の `MarqueeTextPlacement` は `internal`、出力の `MarqueeLabelPlacement` は公開しています）。

### 2.6 `MarqueeLogMessage`（`internal`。 本リファレンスには載せない）

アセンブリのログ定義（生成・ロガー設定・設定の変更・外観の変更。 コアと提示層で共有する）です。 **外部公開しない**（呼び出すのは値を所有するコアと提示層だけで、ホストはロガーを設定するだけです）。 出力の方針は [`SPEC_System.md`](SPEC_System.md) の「ログ」を参照してください。

- 書式はコアの設定変更ログ（`[Marquee]`）と同じ定義を共有します（接頭辞も共通）。
- 色は `#AARRGGBB`（`DrawingColorExtensions.ToHexText`）、数値はカルチャに依存しない表記です。
- 外部公開しません（呼び出すのは値を所有する本層だけであり、ホストはロガーを設定するだけです）。

## 3. 契約（利用者が守る・受け取る値）

### 3.1 描画の呼び分け

| 描く対象 | 呼ぶ API |
| --- | --- |
| 図形（装飾・ハンドル・始点マーカー） | `MarqueeDrawPlan.Layers` の順に自 UI の描画 API を呼ぶ |
| テキスト（サイズ・カーソル座標） | `MarqueeDrawPlan.Labels`（`MarqueeLabelPlacements`。 実寸を反映済み）を要素へ写す、または自 UI の描画 API で文字として描く |
| 付加情報ラベル（操作・情報）の配置 | コントロール固有の付加情報であるため本層は関知しない（組み込み先のホストが文言と基準点を決める） |

### 3.2 ラベル要素（`MarqueeLabelPlacement`）

| 項目 | 内容 |
| --- | --- |
| `DipRect` | 要素を置く矩形（背景の大きさ = 文字の実寸 + 内側余白 × 2。 領域クランプ適用済み） |
| `PaddingX` / `PaddingY` | 要素の内側余白（外観の値。 要素の `Padding` にそのまま写す） |
| `Text` / `FontSize` / `TextColor` / `BackgroundColor` | 文言・フォントサイズ・色は外観（`MarqueeAppearance`）と本層（文言の生成）が与える（UI は判断しない） |
| 角丸 | 持たない（選択矩形のラベルは矩形である） |

### 3.3 付加情報ラベルの体裁

- 背景は基準点（`anchor`）を左上とし、文字の実寸へ内側余白（`padding`）を四方へ加えた大きさになります。
- 文字は同じ余白だけ内側へ入ります（**背景の四方の余白が等しい**）。
- 縦積みの行送りは「行の高さ + 内側余白 × 2」です（背景の下端と次の行の上端が一致します）。
- 文言・表示可否はホストが判断します（本層は文言を生成しません）。

## 4. 使用例

```csharp
using EsUtil.Feature.Marquee;

// 外観（色・フォント・枠線の太さ・表示可否）を差し替える
var appearance = MarqueeAppearance.Default with
{
    BorderColor = Color.FromArgb(0xFF, 0x33, 0x99, 0xFF),
    ShowOuterMask = false,
};

var presenter = new MarqueePresenter(effects)
{
    Appearance = appearance,
    DisplayScaleScaling = 1.0,
};

// 描画計画（UI が見る唯一の描画値）を解決する
var plan = presenter.ResolveDrawPlan(new EsSize(800, 600), MeasureText);

// UI は Layers の順に自 UI の描画 API を呼び、Labels を要素として配置する
foreach (var layer in plan.Layers) { /* Decoration → Handles → Marker → Label */ }
```

## 5. 制限事項

- 描画そのものは提供しません（描画計画というデータまでを返し、描画は各 UI が自 UI の API で行う）。
- 文字の折り返し・複数行・文字揃えは扱いません（1 行の左揃えのみ。 カーソル座標ラベルは左端・上端、サイズラベルは注目矩形の左上から枠線の幅（+ 1 DIP）だけ内側へ寄せた点）。
- 破線・クリップ・不透明度の指定は扱いません（描画計画は矩形と色までの情報を持つ）。
- ホイール操作（どの入力がズーム・パンか）は提供しません（コントロール化を前提とした処理のため UI 層が持ちます）。
