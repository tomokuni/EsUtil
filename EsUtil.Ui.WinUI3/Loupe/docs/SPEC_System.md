# EsUtil.Ui.WinUI3.Loupe システム仕様書

`LoupeControl`（WinUI 3 版ルーペ）のシステム概要・アーキテクチャ・依存関係・設計判断を記載します。

## 目次 <!-- omit from toc -->

- [1. システム概要](#1-システム概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
  - [3.1 依存方向](#31-依存方向)
  - [3.2 責務の分担](#32-責務の分担)
- [4. 例外処理ポリシー](#4-例外処理ポリシー)
- [5. コンポーネント構成](#5-コンポーネント構成)
- [6. クラス図](#6-クラス図)
- [7. シーケンス図（表示）](#7-シーケンス図表示)
- [8. 設計判断](#8-設計判断)
- [9. テスト方針](#9-テスト方針)
- [10. 未実装・今後の対応](#10-未実装今後の対応)
- [11. ログ](#11-ログ)

## 1. システム概要

`EsUtil.Ui.WinUI3.Loupe` は、他の UI 版 `LoupeControl` と**同一の UI 非依存の機能アセンブリ（`EsUtil.Feature.Loupe.Core`。 コアと提示層）** を使い、
表示（XAML の要素）のみを WinUI 3（Windows App SDK）で実装したルーペ コントロールです。

コアが担う範囲（数値の安全域補正・切り出し領域の計算・表示レイアウト）は複数の UI で完全に共通であり、
本プロジェクトはその計算結果を要素として表示するだけです。
これにより **UI ごとの見た目の差を作らずに済み**、UI 追加時の再実装は要素への写像のみになります。

WinUI 3 固有の実装は次の 3 点です。

- 拡大画像は**画素を CPU で切り出して**（コアの `EsImageMagnifierSampler`）画像要素（`WriteableBitmap`）で表示し、図形とラベルも XAML の要素で置く。
- 公開プロパティを CLR プロパティとして公開し、値の補正と変更ログを setter に集約する。
- 中心座標ラベルを `Border` + `TextBlock` として置く（実寸は同じテキスト エンジンで測る）。

## 2. 技術スタック

| 区分 | 採用技術 |
| --- | --- |
| 対象フレームワーク | .NET 10（`net10.0-windows10.0.17763.0`） |
| 言語 | C# 14 |
| UI フレームワーク | WinUI 3（Windows App SDK 2.0.1 以降。 `UseWinUI` を有効にする） |
| 表示（図形・ラベル） | XAML の `Rectangle` / `Border` / `TextBlock`（表示の実装 `LoupeVisualLayer` が計画の順に置く） |
| 表示（拡大画像） | XAML の画像要素（`LoupeImageView`。 面の画素を `EsImageMagnifierSampler` で最近傍のまま切り出し、`WriteableBitmap` へ書く） |
| プロパティ | CLR プロパティ（依存関係プロパティではない。 §8 を参照） |
| ログ | `Microsoft.Extensions.Logging.Abstractions`（`LoggerMessage` ソース生成） |
| テスト | xUnit v3 + MTP（`dotnet test`。 実行可能なテスト プロジェクト） |

## 3. アーキテクチャ

### 3.1 依存方向

層の全体像（Core / Presenter / UI）は [`../README.md`](../README.md) を参照してください。

```text
UI 層（WinUI 3 の実装）
入力の受付・値の補正・通知の転送・表示の更新（XAML）
    └──> EsUtil.Feature.Loupe.Core   どう描くか（描画計画の解決と外観）
           └──> EsUtil.Feature.Loupe.Core   何を描くか + 判断（状態・値・純粋計算・幾何）
                  └──> EsUtil.Platform.Core（Es* 値型・ICoordTransform）
※ Core は Presenter / UI を参照しない（依存は UI → Presenter → Core の一方向）。
```

他の UI 版との間に依存はありません（互いを参照しません）。 共通する計算は必ず `EsUtil.Feature.Loupe.Core` を経由します。

| 依存元 | 依存先 | 依存理由 |
| --- | --- | --- |
| `EsUtil.Ui.WinUI3.Loupe` | `EsUtil.Feature.Loupe.Core` | 描画計画（層の順序・矩形・ラベルの文言と配置）と外観の解決 |
| `EsUtil.Ui.WinUI3.Loupe` | `EsUtil.Platform.Core` | コア型（`EsReadOnlyBitmap` / `EsPoint` / `EsRect` / `DpiScaler` / `ICoordTransform`） |
| `EsUtil.Ui.WinUI3.Loupe` | `EsUtil.Ui.WinUI3.Interop` | 矩形の列（`DrawList`）・ブラシのキャッシュ（`SolidColorBrushCache`）・テキスト計測（`TextMeasure`）・画像の切り出し |

### 3.2 責務の分担

| 層 | 責務 |
| --- | --- |
| `EsUtil.Feature.Loupe.Core` | 数値の安全域補正、表示レイアウト、切り出し領域の幾何（`LoupeGeometry`）、設定（`LoupeOptions`）の保持 |
| `EsUtil.Feature.Loupe.Core` | 描画計画（層の順序・装飾の矩形・ラベルの文言と配置）と外観（`LoupeAppearance`）の保持。 UI 非依存であり、UI フレームワークを参照しない |
| `EsUtil.Ui.WinUI3.Loupe` | 提示層が解決した描画計画を `LoupeVisualLayer` で要素へ写す。 公開プロパティの受付（値の補正と変更ログ）。 表示倍率の追従 |
| ホスト（利用側のアプリ） | `Source` / `CenterPoint` の設定、表示位置の決定（コアのファサード `ResolveLayout` を利用）、入力の受付 |

## 4. 例外処理ポリシー

| 状況 | 挙動 |
| --- | --- |
| 表示中に拡大元が破棄された（`ObjectDisposedException`） | 拡大画像を表示せずに戻る（取得の判定が吸収する。 [例外処理規約.md](../../../.github/例外処理規約.md) §4） |
| 描画中のその他の例外 | 記録して再送出しない（`Logger` へ Error を記録し、そのフレームの描画を中断する。 アプリは継続する） |
| 公開 API（`SetCoordTransform`）の例外 | 記録して再送出する（呼び出し側が対処できるようにする） |

共通方針（送出・捕捉・翻訳）は [例外処理規約.md](../../../.github/例外処理規約.md) §2・§3 に従います。

## 5. コンポーネント構成

| コンポーネント | 責務 | 主な型 |
| --- | --- | --- |
| コントロール | 公開プロパティの受付（値の補正と変更ログ）、描画計画の取得（キャッシュは提示層の `GetDrawPlan` が単一所有する）、描画の起動、描画完了の通知。 **自分の矩形で切り取る**（破線・十字線がルーペの外＝ウィンドウ全体へ出ないようにする） | `LoupeControl` |
| 表示の実装（内部） | 描画計画（`LoupeDrawPlan`）を要素へ写す。 層の順序は計画に従い、中心座標ラベルも置く。 **層の大きさをルーペの表示サイズへ合わせる**（`Canvas` の子は既定で 0×0 になり、拡大画像の層は自身の大きさで切り取るため、大きさを与えないと画像が 1 枚も描かれない） | `LoupeVisualLayer` |
| 描画完了の通知 | 追加描画の入力先（`AddRect` で矩形を追加する）と実際に使われた描画計画を渡す | `LoupeRenderedEventArgs` |
| ログ定義 | 拡大元画像の差し替え、描画の例外、公開 API の例外、文字計測の近似への切り替えの出力書式 | `LoupeLogMessage` |
| 表示の補助（内部） | 矩形の列、要素への反映、テキストの実寸測定、拡大画像の画素の切り出し、表示領域からの実効倍率の解決 | `LoupeShapeLayer` / `TextMeasure`（`EsUtil.Ui.WinUI3.Interop`） / `EsImageMagnifierSampler`（コア） / `LoupeImageView` / `DpiScaler.ResolveClientScale`（コア） |
| テスト | 矩形の列の検証（描画計画の写像）、変換と補助の検証、ログの出力書式、イベント引数の保持 | `LoupeShapePlanTests` ほか |

`LoupeControl` の役割:

- プロパティの変更で提示層の保持中の描画計画を破棄し（`InvalidateDrawPlan`）、描画を無効化する（設定・外観・拡大中心）。
- `Options` の変更ではレイアウトの無効化も行う（要求サイズが変わるため）。
- 表示の更新のたびに、XAML のルートの拡大率から実効倍率を求め、`ClientToPixelScaling` と提示層へ反映する（DPI の変更通知が届かない状況でも拡大画像と図形の倍率が一致する）。
- 同じ入力（表示サイズとスケーリング係数）では描画計画を再解決しない（1 更新 1 回に留める）。

## 6. クラス図

```mermaid
classDiagram
    class Canvas {
        <<Microsoft.UI.Xaml.Controls>>
    }
    class LoupeControl {
        +EsReadOnlyBitmap? Source
        +EsPoint? CenterPoint
        +LoupeOptions Options
        +LoupeAppearance Appearance
        +double ClientToPixelScaling
        +double PositionOffset
        +Func~LoupeDrawPlan,LoupeDrawPlan~? DrawPlanResolver
        +ILogger Logger
        +string? LogPrefix
        +LoupeLayout ResolveLayout(parentSize)
        +SetCoordTransform(port) void
        +InvalidateRender() void
        +Rendered~LoupeRenderedEventArgs~
        +MeasureOverride(availableSize) Size
        -ApplyVisual() void
        -ResolvePlan(displaySize) LoupeDrawPlan
        -ApplyClientPixelScaling() double
        -RaiseRendered(args) void
    }
    class LoupePresenter {
        <<EsUtil.Feature.Loupe.Core>>
        +LoupeAppearance Appearance
        +ResolveDrawPlan(clientSize, measureText) LoupeDrawPlan
        +GetDrawPlan(clientSize, measureText, transform) LoupeDrawPlan
        +InvalidateDrawPlan() void
        +ResolveLayout(parentSize) LoupeLayout
    }
    class LoupeDrawPlan {
        <<EsUtil.Feature.Loupe.Core>>
        +EsRect ClientPixelRect
        +EsRect[] CrosshairPixelRects
        +EsRect[] BorderPixelRects
        +LoupeLabelPlacement[] Labels
        +LoupeDrawLayer[] Layers
        +EsPoint? CaptureTopLeft
        +int ZoomLevel
        +ScaleDipToPixel(dip) int
    }
    class LoupeVisualLayer {
        <<Internal>>
        +Apply(plan, pixelToDip) void
        +LoupeImageView Image
        +LoupeShapeLayer OverlayLayer
    }
    class LoupeShapePlan {
        <<Internal>>
        +BuildCrosshair(plan) LoupeRectList$
        +BuildBorder(plan) LoupeRectList$
        +VisibleLabels(plan) IReadOnlyList~LoupeLabelPlacement~$
    }
    class LoupeImageView {
        <<Internal>>
        +SetSource(image) void
        +SetMagnification(..., zoomLevel, scaling) void
    }
    class LoupeShapeLayer {
        <<Internal / Canvas>>
        +Apply(list, pixelToDip) void
    }
    class LoupeRenderedEventArgs {
        <<EsUtil.Ui.WinUI3.Loupe>>
        +AddRect(x, y, width, height, argb) void
        +LoupeDrawPlan Content
    }
    Canvas <|-- LoupeControl
    LoupeControl ..> LoupePresenter : 計画の解決
    LoupeControl ..> LoupeVisualLayer : 表示の反映
    LoupeVisualLayer ..> LoupeShapePlan : 矩形の組み立て
    LoupeVisualLayer ..> LoupeImageView : 拡大画像
    LoupeVisualLayer ..> LoupeShapeLayer : 図形
    LoupePresenter ..> LoupeDrawPlan : 解決結果
    LoupeControl ..> LoupeRenderedEventArgs : 追加描画の入力先
```

## 7. シーケンス図（表示）

```mermaid
sequenceDiagram
    participant Host as ホスト
    participant Control as LoupeControl
    participant Presenter as LoupePresenter
    participant Core as LoupeCore
    participant Visual as LoupeVisualLayer

    Host->>Control: Source / CenterPoint / Options / Appearance を設定
    Control->>Presenter: 値を転送（設定・環境値・拡大中心）
    Control->>Presenter: 保持中の描画計画を破棄（InvalidateDrawPlan）
    Control->>Control: Invalidate（再描画を要求）
    Note over Control: 描画は UI スレッドの描画パスで行われる
    Control->>Control: OnPaintSurface（描画面の準備完了）
    Control->>Control: 描画面と割り当て領域から実効倍率を解決
    Control->>Presenter: GetDrawPlan(displaySize, MeasureText, DrawPlanResolver)
    Presenter->>Core: ResolveGeometry(clientSize)
    Core-->>Presenter: LoupeGeometry（描画面・切り出し・拡大画像）
    Presenter->>Presenter: DrawPlanResolver を適用（差し替えがある場合）
    Presenter-->>Control: LoupeDrawPlan（層の順序・矩形・ラベル配置）
    Control->>Visual: Apply(plan)
    Visual->>Visual: 層の順に要素へ写す（画像外 → 拡大画像 → 十字線 → 枠線 → ラベル）
    Visual-->>Control: 反映完了（例外は Logger へ記録する）
    Control->>Host: Rendered（追加描画の入力先と計画を渡す）
    Host->>Host: AddRect で矩形を追加する
```

## 8. 設計判断

| 判断 | 理由 | 影響 |
| --- | --- | --- |
| 公開プロパティを CLR プロパティにする | WinUI 3 の `DependencyProperty` は WinRT へ投影できる型だけを登録できるため、コアと描画層の型（`EsReadOnlyBitmap` / `LoupeOptions` / `LoupeAppearance`）は依存関係プロパティにできない | XAML のバインディングでは設定できない（コードビハインドから設定する）。 同値判定と補正は setter に集約する |
| 基底クラスに `Canvas` を選ぶ | 子要素の追加順がそのまま描画順になる（層の順序を計画の順に写せる） | 画像・図形・ラベルの重なりが要素の順序で決まり、描画順の判断を UI 層に持たない |
| 中心座標ラベルを要素として置く | 測定と表示を同じエンジンにすれば、背景から文字がはみ出さない | ラベルの実寸測定（`TextMeasure.Measure`）を提示層の解決へ渡し、表示も `TextBlock` で行う |
| 実効倍率を描画のたびに描画面から実測する | DPI の変更通知は追加直後のコントロールへ届かないことがある（保持値だけでは拡大画像と図形の倍率が食い違う） | `ClientToPixelScaling` はホストが明示しなくても正しい値へ追従する |
| 位置を持たない | 位置の計算（オフセット・親領域内への補正）はコアのファサードが単一所有する | ホストが `ResolveLayout` の結果で配置する（`Canvas` 等の親へ置く） |
| `MeasureOverride` で一辺 `RequestedSize` の正方形を返す | ルーペは正方形であり、要求サイズを親へ伝える | 親が余白を決める場合でも要求サイズが伝わる（配置はホストが行う） |
| 共有する変換は `EsUtil.Ui.WinUI3.Interop` を参照し、WinUI 3 固有の補助型（矩形の列の組み立てと要素への反映など）を Internal へ持つ | 型変換・ブラシのキャッシュ・テキスト計測は同一 UI の他のコントロールと共有し、重複や食い違いを作らない（[依存関係.md](../../../.github/依存関係.md) §4.1） | 共有ヘルパー（`DrawList` / `SolidColorBrushCache` / `TextMeasure` など）は `EsUtil.Ui.WinUI3.Interop` が単一所有し、`Internal` の型は `internal` とする |

## 9. テスト方針

**WinUI 3 の XAML 型はヘッドレス環境で生成できない**（実測: `new LoupeControl()` は `COMException: クラスが登録されていません (0x80040154 / REGDB_E_CLASSNOTREG)` になり、`Microsoft.UI.Xaml.Controls.Canvas` の生成に失敗する）。 そのためテストは、XAML に依存しない範囲へ絞ります。

| 検証する範囲 | 検証内容 |
| --- | --- |
| 表示（`LoupeShapePlan` / `LoupeVisualLayer`） | 層の順序、画像外の色、拡大画像の切り出しと拡大率、十字線、枠線、中心座標ラベル（背景・文字・表示可否）、追加描画の受け付け |
| 表示の補助（Internal） | テキストの実寸、矩形の列と要素への反映、無圧縮 BMP の組み立て、コアの画像のビュー、表示領域からの実効倍率 |
| ログ | 出力書式（`LoupeLogMessage`）、同値の設定で出力しないこと、接頭辞の反映 |
| 通知 | 描画完了の引数が保持する値（追加描画の入力先・計画） |

| 検証しない範囲 | 理由と代替 |
| --- | --- |
| `LoupeControl` のインスタンス（プロパティの補正・変更ログ・DPI 追従・描画計画の取得） | XAML 型の生成ができない（上記の実測）。 代替として、サンプル アプリケーション（アンパッケージの WinUI 3 アプリ）で動作を確認する |
| XAML の要素の見た目 | 要素の生成にウィンドウが必要である。 代替として、計画から組み立てた矩形の列（位置・色・順序）を「描画内容」として検証する |
| XAML の読み込みとレイアウト | XAML のコンパイルとサンプル アプリの起動で確認する |

## 10. 未実装・今後の対応

- 拡大方式（補間）の切り替えは持たない（最近傍で描く）。
- ポインター入力による拡大中心の移動は持たない（ホストが入力を受けて `CenterPoint` を設定する）。
- 印刷・画像の書き出しは持たない。
- タッチ・ペン固有の入力の扱いは持たない。

## 11. ログ

| レベル | 出力書式 | 所有者 |
| --- | --- | --- |
| Information | `[Loupe] 設定: Source {前} → {後}` | 本プロジェクトの `LoupeLogMessage` |
| Trace | `[Loupe] ジオメトリ: 表示={幅}x{高} (DIP) / 画素={一辺} / 倍率={倍率}` | 本プロジェクトの `LoupeLogMessage`（割り当てと面の対応。 DPI の解釈がずれたときの特定用） |
| Information | `[Loupe] 設定: {名前} {前} → {後}` | コア（設定値・環境値・拡大中心）と提示層（外観） |
| Warning | `[Loupe] 文字の実寸を測れませんでした: 文字数={数} 近似値を使います` | 本プロジェクトの `LoupeLogMessage`（テキストエンジンを使えない環境を検出した最初の 1 回だけ） |
| Warning | `[Loupe] 描画の更新で例外が発生` | 本プロジェクトの `LoupeLogMessage`（例外スタック付き。 描画の例外。 アプリは継続する） |
| Error | `[Loupe] {操作} で例外が発生` | 本プロジェクトの `LoupeLogMessage`（公開 API の例外） |

接頭辞は `LogPrefix` が本 UI 層・コア・提示層のログに適用し、全層のログが同じ接頭辞になります。 出力先とレベルの制御はホスト（利用側のアプリ）が所有します。
