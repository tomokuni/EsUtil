# EsUtil.Feature.Loupe.AvaloniaUI システム仕様書

## 目次 <!-- omit from toc -->

- [1. システム概要](#1-システム概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
  - [3.1 レイヤー構造](#31-レイヤー構造)
  - [3.2 依存方向](#32-依存方向)
- [4. 例外処理ポリシー](#4-例外処理ポリシー)
  - [4.1 基本方針](#41-基本方針)
  - [4.2 本プロジェクト固有の例外処理](#42-本プロジェクト固有の例外処理)
- [5. コンポーネント図](#5-コンポーネント図)
- [6. コンポーネント一覧](#6-コンポーネント一覧)
  - [6.1 LoupeControl](#61-loupecontrol)
  - [6.2 LoupeContextPainter（描画実装）](#62-loupecontextpainter描画実装)
  - [6.3 描画責務分割](#63-描画責務分割)
  - [6.4 画像入力とピクセル抽出](#64-画像入力とピクセル抽出)
  - [6.5 切り出し領域の幾何（`EsUtil.Feature.Loupe.Core`）](#65-切り出し領域の幾何esutilfeatureloupecore)
  - [6.6 LoupeLogMessage](#66-loupelogmessage)
  - [6.7 上位AP（消費側）](#67-上位ap消費側)
  - [6.8 UI 固有の機構（コアへ移さない）](#68-ui-固有の機構コアへ移さない)
- [7. 依存ルール](#7-依存ルール)
- [8. ライフサイクル](#8-ライフサイクル)
- [9. 補正（coerce）一覧](#9-補正coerce一覧)
- [10. 設計判断](#10-設計判断)

---

## 1. システム概要

本リポジトリ（EsUtil）は、複数のデスクトップ アプリで使い回す UI 非依存の共通基盤と再利用可能なコントロールを提供するライブラリ群です（.NET 10.0 / C# 14）。

本プロジェクト（EsUtil.Feature.Loupe.AvaloniaUI）は、そのうち**ルーペ（拡大鏡）表示**を担う再利用可能なコントロールです。 元画像の指定座標を拡大表示し、十字線・枠線を合成描画します（画像外は無地）。 上位のアプリの合成コントロールのルーペ表示に使用されます。

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| **プロジェクト** | `EsUtil.Feature.Loupe.AvaloniaUI` |
| **ルート名前空間** | `EsUtil.Feature.Loupe.AvaloniaUI` |
| **言語** | C# 14（.NET 10.0） |
| **UI フレームワーク** | Avalonia UI 12.1（StyledProperty / DrawingContext / Control / IBrush） |
| **ターゲットフレームワーク** | net10.0-windows10.0.17763.0 |
| **ビルドツール** | MSBuild / .NET SDK 11.0.100 |
| **ログ** | Microsoft.Extensions.Logging（LoggerMessage ソース生成） |
| **テスト** | xUnit v3 + MTP / Avalonia ヘッドレス |
| **依存プロジェクト** | `EsUtil.Feature.Loupe.Core`（UI 非依存の計算ロジック）/ `EsUtil.Feature.Loupe.Core`（描画の手順・ラベル計画）/ `EsUtil.Platform.Core`（コア型）/ `EsUtil.Platform.AvaloniaUI`（幾何・色の変換、テキスト計測、ブラシのキャッシュ）。 製品固有のプラットフォーム層（`Platform.*`）は参照しない（[`.github/依存関係.md`](../../../../.github/依存関係.md) §4.1） |

## 3. アーキテクチャ

### 3.1 レイヤー構造

```text
公開コントロール（LoupeControl）
  → レンダリング（描画層 EsUtil.Feature.Loupe.Core の LoupePresenter。描画先は DrawingContext が適合させる）
  → Core（EsUtil.Feature.Loupe.Core: 寸法 / 数値補正 / 表示位置・サイズ / 切り出し領域と可否 / ラベル計画 / 区画数の切り上げ / 描画完了時の表示情報 / ログ定義）
```

### 3.2 依存方向

- 依存は**一方向の階層構造**（LoupeControl → EsUtil.Feature.Loupe.Core → EsUtil.Feature.Loupe.Core → EsUtil.Platform.Core）。 双方向依存・具象依存なし。
- LoupeControl は上位 AP に依存しない（再利用可能）。
- 色の境界変換（設定文字列 → コアの色型）は上位AP 側で行い、LoupeControl 内に文字列解析を持ち込まない（外観は `Appearance`（`LoupeAppearance`）として `System.Drawing.Color` で受け取る）。
- 描画計画（層の順序・装飾の矩形・ラベルの文言と配置）と外観は提示層（`EsUtil.Feature.Loupe.Core` の `LoupePresenter` / `LoupeAppearance`）が単一所有し、本コントロールは描画（`LoupeContextPainter` を `DrawingContext` へ写す）とラベル要素の配置、状態（DP）とライフサイクル（Bitmap 生成 / 解放）を担う。
- 表示可否（十字線・枠線・ラベル・ペーストボード）と枠線の太さは提示層の外観（`LoupeAppearance`）が、切り出しの可否・表示サイズの決定はコアが判定・所有し、本プロジェクトはその結果で描画する。
- 拡大元の画像は**コアの具象型（`EsReadOnlyBitmap`）**で受け取り、ホストが持つ表示用の射影は**省略可能な入力**（`DisplaySource`）として受け取る（[`../README.md`](../README.md) §5）。 画像の識別をインターフェースで行わず、未知の型から画素を取り出す仕組み（反射）も持たない。
- 再描画のバッチ化（保留中のポストを 1 件に結合する `_renderQueued`）は UI 固有の機構のため **本プロジェクトが所有する**（コアにも共有層にも置かない）。
- 描画の可否（非表示なら描画しない）と、保留中の要求の破棄は **`LoupeControl` が単一所有** する（`InvalidateVisual` の coalesce と合わせて 1 フレーム 1 回の描画になる）。
- 表示方式は子の描画層（`RenderLayer`）が窓の描画面へ直接描く方式に統一する（中間ビットマップも `Image.Source` も持たない）。
- UI 非依存のロジックは `EsUtil.Feature.Loupe.Core`（全型 `public`）へ委譲し、境界でのみコア型（`EsPoint` / `EsSize`）と Avalonia 型を相互変換する（1 行変換）。

## 4. 例外処理ポリシー

### 4.1 基本方針

- ライブラリは例外を原則伝播し、上位 AP（app）で処理する。
- UI レイヤー（app）ではユーザー操作起因の例外を各ハンドラで catch し、UI の応答性を維持する。
- ログは LoggerMessage ソース生成で出力する（機能アセンブリの定義は `EsUtil.Feature.Loupe.Logging.LoupeLogMessage`（コアと提示層で共有）、本 UI の定義は本プロジェクトの `LoupeLogMessage`）。 設定変更と画像変更は Information、再描画・位置更新は Trace、描画中に拡大元が破棄されたことは Warning、描画の例外は Warning、公開操作の例外は Error で記録する。

### 4.2 本プロジェクト固有の例外処理

- 拡大元（`Source`）の型は型で保証されるため、未対応型の判定を行わない（実行時の型チェックも反射も持たない）。
- 破棄済みの拡大元・破棄済みの表示用の射影は描画の実装が吸収する（描かない。 拡大元から描ける場合はそこから描く）。 描画中に拡大元が破棄された場合は Warning で記録する。
- 描画の経路の例外（ホストが付加情報を描くハンドラーの例外等）は `Logger` へ記録され、呼び出し元へは伝播しない（開始側が例外を観測する）。
- 自動再描画の場合は例外を観測済みとして処理し、UI スレッドを未処理例外で終了させない。
- 非同期生成は世代番号で古い結果を破棄し、解放後の破棄を防止する。

## 5. コンポーネント図

```mermaid
flowchart TB
    subgraph Host["上位AP（消費側）"]
        AP["上位AP<br/>表示条件・設定・座標変換"]
    end
    subgraph LC["EsUtil.Feature.Loupe.AvaloniaUI プロジェクト"]
        direction TB
        Ctl["LoupeControl<br/>public sealed<br/>: Panel<br/>LoupeControl.cs（コードのみ）"]
        Coh["RenderLayer<br/>private sealed class<br/>（ルーペの内容を窓の描画面へ直接描く子要素）"]
        Rdr["LoupeContextPainter<br/>internal static class<br/>（描画計画を DrawingContext へ写す描画実装）"]
        Brs["SolidColorBrushCache<br/>static class（EsUtil.Platform.AvaloniaUI の Imaging）<br/>（色 → ブラシの共有キャッシュ）"]
        Evt["LoupeRenderedEventArgs<br/>public sealed class<br/>LoupeRenderedEventArgs.cs"]
        RLog["LoupeLogMessage<br/>internal static partial class<br/>（本プロジェクト固有のログ）"]
    end
    subgraph Pres["EsUtil.Feature.Loupe.Core プロジェクト（UI 非依存の提示層）"]
        direction TB
        Pnt["LoupePresenter<br/>public sealed class<br/>（描画計画の解決と外観の保持）"]
        App["LoupeAppearance<br/>public sealed record<br/>（色・枠線の太さ・表示可否）"]
        Plan["LoupeDrawPlan<br/>public readonly record struct<br/>（1 フレーム分の描画計画）"]
        Layer["LoupeDrawLayer<br/>（層とその順序）"]
        Lay["LoupePresenter.LabelPlan<br/>（実寸 → ラベル配置の写像）"]
        ULog["LoupeLogMessage<br/>public static partial class"]
    end
    subgraph Core["EsUtil.Feature.Loupe.Core プロジェクト（UI 非依存）"]
        direction TB
        Pos["LoupeCore（公開ファサード）<br/>public sealed class（LoupeCore.cs）<br/>値型 LoupeLayout と幾何を解決する"]
        Opt["LoupeOptions<br/>public sealed record<br/>（基本サイズ・拡大率）"]
        Geo["LoupeGeometry<br/>public readonly record struct<br/>（描画面・拡大画像・切り出し領域）"]
        Coerce["LoupeCore.Limits<br/>ファサードの入れ子（数値スキーマ）"]
        CLog["LoupeLogMessage<br/>internal static partial class"]
    end

    AP -->|"IsVisible / Source(EsReadOnlyBitmap) /<br/>DisplaySource(IImage。 省略可) / CenterPoint /<br/>Options / Appearance / ClientToPixelScaling /<br/>InvalidateRender / Clear / SetCoordTransform / PositionOffset"| Ctl
    Ctl -->|"InvalidateRender / CancelAndRelease / ShouldApply"| Coh
    Ctl -->|"GetDrawPlan（実寸測定関数と差し替え関数を渡す）/ InvalidateDrawPlan / Appearance"| Pnt
    Ctl -->|"EsPoint / EsSize（境界の 1 行変換）"| Pos
    Ctl -->|"Coerce（ClientToPixelScaling）"| Coerce
    Ctl -->|"LogUpdateError（描画の例外）"| ULog
    Ctl -->|"LogUpdateError / LogSourceChanged / LogSourceDisposed（本 UI 固有）"| RLog
    Ctl -->|"Rendered（描画済み Bitmap / 描画計画）"| Evt
    Ctl -->|"Paint(context, plan, 拡大元の寸法, 表示用の射影, 拡大元)"| Rdr
    Pnt --> Plan
    Pnt --> Layer
    Pnt --> Lay
    Pnt --> App
    Pnt --> Pos
    Rdr -->|"色 → ブラシ"| Brs
    Rdr -->|"切り出し・拡大矩形"| Geo
    Plan --> Geo
    Opt --> Pos
    CLog -.->|"設定の変更ログ"| Pos
```

## 6. コンポーネント一覧

### 6.1 LoupeControl

- **分類**: 公開コントロール（`public sealed class LoupeControl : Panel`。 AXAML を持たずコードのみで子要素を構成する）
- **責務**:
  - 状態管理: 6 個の StyledProperty（`Source: EsReadOnlyBitmap?`（拡大元のコア画像） / `DisplaySource: IImage?`（表示用の射影。 省略可） / `CenterPoint` / 設定 `Options` / 外観 `Appearance` / 環境値 `ClientToPixelScaling`）
  - 座標ラベル: **コントロールがテキスト要素（`Border` + `TextBlock`）として表示する**。 文言・基準点は提示層（`EsUtil.Feature.Loupe.Core` の `LoupePresenter`（`LabelTexts` partial））が、表示可否と体裁（フォントサイズ・色・角丸）は外観（`LoupeAppearance`）が、実寸 → 配置矩形の写像は同層の `LoupePresenter`（`LabelPlan` partial） が単一所有する。 コントロールは配置フェーズ（`ArrangeOverride`）で要素を追加・更新する（ラベル要素は子の末尾に置かれ、子は親より後に描かれるため常に最上位）
    - **実寸測定は UI が行う理由**: テキストの実寸は描画 API（`FormattedText`）でしか測れないため、UI が測って `LoupePresenter`（`LabelPlan` partial）（描画層 `EsUtil.Feature.Loupe.Core`）へ渡し、返された配置を要素へ反映する
  - 表示制御: 標準プロパティ `IsVisible` で表示・非表示を指示（表示時=再描画の要求、非表示時=保留中の要求の破棄。 解放する中間ビットマップは無い）
    - 描画のモデル: **中間ビットマップを作らず、子の描画層（`RenderLayer`）が窓の描画面へ直接描く**（MewUI 版と同じモデル）。 描画の入口は `DrawLoupe` で、描画計画の解決（1 フレーム 1 回）・切り出し元の解決・`LoupeContextPainter` への委譲・`Rendered` の通知までを担う
    - 再描画のバッチ化: `Dispatcher.UIThread.Post` で複数プロパティ変更を 1 フレーム 1 回のポストへ結合し、そのジョブの先頭で拡大中心を取り直してから描画層を無効化する（描画そのものはフレームの描画フェーズで 1 回行われる）
    - 表示位置と画像の同期: 表示位置（`RenderTransform`）は `CenterPoint` の変更（入力ハンドラー）で同期に確定し、画像も同じフレームで描かれる。 アプリが描く内容であるため提示は OS が合成するカーソルより 1 フレーム遅れるが、表示位置と画像は同じフレームに載る（位置だけが遅れる状態・画像だけが遅れる状態を作らない）
    - 単位の換算: 描画計画の座標は物理ピクセル、`DrawingContext` の座標は DIP であるため、描画の直前に `1 / ClientToPixelScaling` の倍率（ピクセル → DIP）を適用する。 切り取り（`ClipToBounds`）を有効にし、内容がルーペの矩形の外へ描かれないようにする
    - 描画の例外: アプリを落とさず `LogUpdateError` で Warning 記録し、そのフレームは下地までで終える。 描画中に拡大元が破棄された場合は `LogSourceDisposed`（Warning）で記録し、画像の層を描かずに続ける
    - 表示サイズ・位置: `UpdatePosition` がコアのファサード `LoupeCore.ResolveLayout` を呼び、返された `LoupeLayout`（表示サイズと表示位置）を要素（`Width` / `Height`）と `RenderTransform` へ写すだけである（表示サイズの決定・オフセット加算・親領域内への位置の補正はコアが単一所有し、`UpdatePosition` は表示サイズの唯一の反映元になる）
    - 座標単位: `Options.RequestedSize` は DIP、描画計画へ渡す表示サイズと枠線の太さも DIP（物理ピクセルへの換算は提示層が `DpiScaler.ScaleToPixel` へ委譲する）
  - 値の補正: コアの設定値（`LoupeOptions`）は型の生成時に補正される（UI は関与しない）。 環境値の `ClientToPixelScaling` のみ `coerce` コールバックで矯正する
- **公開API**: 入力（`Source: EsReadOnlyBitmap?`（拡大元のコア画像） / `DisplaySource: IImage?`（表示用の射影。 省略可） / `CenterPoint`）/ 設定（`Options`（コアの `LoupeOptions` が単一所有する基本サイズ・拡大率。 UI は設定値を保持しない）/ 外観（`Appearance`（`LoupeAppearance`。 `System.Drawing.Color` で受け取り描画時にブラシへ変換する）））/ 環境（`ClientToPixelScaling`）/ ログ（`Logger`）/ イベント（`Rendered`・`LoupeRenderedEventArgs` で**描画先の `DrawingContext`** と描画計画（切り出し左上・拡大率・描画面のサイズ）を通知。 ホストが付加情報（線分・選択枠等）を描画 API で描ける）/ 操作（`Clear` / `InvalidateRender` / `SetCoordTransform` / `PositionOffset` / `RefreshPosition`）
- **依存**: LoupePresenter（描画計画と配置の写像）/ LoupeAppearance（`EsUtil.Feature.Loupe.Core`） / LoupeLogMessage（本プロジェクト） / LoupeContextPainter（本プロジェクト） / LoupeOptions / Loupe（`EsUtil.Feature.Loupe.Core`） / EsReadOnlyBitmap（`EsUtil.Platform.Core`） / DrawingContext（Avalonia） / Avalonia / ILogger

### 6.2 LoupeContextPainter（描画実装）

- **分類**: 内部静的クラス（`internal static class LoupeContextPainter`。 Avalonia 版の描画実装）
- **責務**: 描画計画（`LoupeDrawPlan`）を Avalonia の描画 API（`DrawingContext`）へ写す（**層の順序も描く値も計画が単一所有する**ため、本クラスは順に描く だけである）
- **可視性**: internal（描画の実装詳細。 見た目の差し替えは `LoupeControl.Appearance` / `DrawPlanResolver` / `DrawPlan` で行う）
  **描画の入口**: `LoupeContextPainter.Paint(DrawingContext context, in LoupeDrawPlan plan, EsSizeInt? sourceSize, IImage? display, EsReadOnlyBitmap? source)`（図形のみ。 **テキストは描かない**。 中心座標ラベルはコントロールが UI 要素として配置する）
- **特徴**:  描画の可否は外観（`Appearance` の `Show*`）を見て本クラスが判断する（計画は表示可否で矩形も層も消さない）。 枠線の太さの物理ピクセルへの換算と装飾の矩形の導出は**提示層が解決済み**である（本クラスは計算を持たない）。 色 → ブラシの共有は `SolidColorBrushCache` が
- **依存**: EsUtil.Feature.Loupe.Core（`LoupeDrawPlan` / `LoupeAppearance` / `LoupeDrawLayer`）/ `EsUtil.Platform.AvaloniaUI`（`SolidColorBrushCache` / `TextMeasure`）/ EsUtil.Platform.Core（画像型 / `System.Drawing.Color`）

### 6.3 描画責務分割

- 描画計画（層の順序・装飾の矩形・ラベルの文言と配置）と外観（色・枠線の太さ・表示可否）は**提示層（`EsUtil.Feature.Loupe.Core`）が単一所有**し、Avalonia 版と MewUI 版が同じ計画を共有する。
- 各 UI の描画実装（Avalonia は `LoupeContextPainter`、MewUI は `LoupeSkiaPainter`）は**計画を自 UI の描画 API へ写すだけ**である（順序の判断も描く値の算出も持たない）。
- 描画 API の抽象は持たない。 UI フレームワークをまたぐ描画の抽象は、フレームワークごとの描画モデルの差を吸収しきれないためである。
- `SolidColorBrushCache`（`EsUtil.Platform.AvaloniaUI`）: コアの色型（`System.Drawing.Color`）→ `SolidColorBrush` の変換と容量制限付きキャッシュを単一所有する。 描画実装（`LoupeContextPainter`）とラベル要素の配置（本コントロールとマーキー）が共用する。

> 十字線・枠線の矩形計算、枠線の太さの換算、拡大描画の矩形計算は提示層（`EsUtil.Feature.Loupe.Core`）が単一所有します（MewUI 版と共用）。
> 本プロジェクトは `DrawingContext` への写しと要素の配置を担います。

> **通知契約**: `LoupeRenderedEventArgs` はホストが付加情報を描くのに必要な値（描画先の `DrawingContext` ・描画計画）を通知します。 描画計画は切り出し領域の左上（`CaptureTopLeft`）・拡大率（`ZoomLevel`）・描画面のサイズを単一所有し、本引数は複製しません。 中心座標ラベルはコントロールがテキスト要素として表示するため含みません。 表示位置・表示サイズは消費側が無いため含みません（必要になればコントロールの公開プロパティから取得できます）。

### 6.4 画像入力とピクセル抽出

- 公開画像入力（拡大元）はコアの具象型 `EsReadOnlyBitmap?` とし、MewUI 版 / WinUI3 版 / WinForms 版と同じ契約にする。
- 表示用の射影は `DisplaySource`（`IImage?`。 省略可）として受け取る（[`../README.md`](../README.md) §5）。
- 拡大元の型は型で保証されるため、未対応型の判定（実行時の型チェック・反射）を持たない。
- ピクセル抽出が必要な切り出しの内部境界だけ `EsReadOnlyBitmap` を要求する（切り出し領域はコアの `LoupeGeometry.MagnifiedImage` が決める）。
- **切り出しの複製を作らない**（表示用の射影を元矩形つきで描く）: `LoupeContextPainter` は切り出し元の寸法と表示用の射影を受け取り、**画像と交差する部分だけ**を `DrawImage(image, 元矩形, 描画矩形)` で描く。 外側は描かない（ペーストボードが出る ＝ 透明で埋めた画像を貼るのと同じ見た目）ため、**毎フレームの切り出しの複製と表示用の変換が不要**になる。 射影が無い場合と、寸法が一致しない場合と、破棄済みの場合は、**0 コピーの読み取りビュー**（`ToPixmap`）を読み、表示用の画像へ変換して描く（切り出しの複製は作らない）。
- **中間ビットマップを作らない**: 描画は窓の描画面へ直接行う（描画のたびの `RenderTargetBitmap` の生成・画素の読み出し・表示用テクスチャの作り直しが無い）。 描画の範囲は子要素の矩形（`ClipToBounds`）が決める。

### 6.5 切り出し領域の幾何（`EsUtil.Feature.Loupe.Core`）

- **提供元**: `LoupeGeometry` の公開メンバー（`CaptureSize` / `CaptureTopLeft` / `CaptureCropTopLeft` / `CaptureDrawOffset` / `CaptureCenterOffset` / `MagnifiedImage`）
- **分類**: 幾何（`public readonly record struct`）の導出プロパティ
- **責務**: 切り出し領域の幾何（どこを切り出すか）を幾何の値から導出する
- **公開API**: 描画計画（`LoupeDrawPlan.MagnifiedImage`）として外部へ渡る
- **切り出しの実行は本メンバーにない**: 読み取りの範囲（`CropSourceRect`）を渡すだけで、描画実装（Avalonia は `LoupeContextPainter`）が 0 コピーのビュー（`ToPixmap`）を読んで描く（切り出しの複製を作らない）
- **依存**: `EsUtil.Platform.Core`（`EsPoint` / `EsRect` / `EsRectInt`）。 Avalonia には依存しない

### 6.6 LoupeLogMessage

- **分類**: ログ定義（`LoggerMessage` source generator。 `public static partial class`）
- **責務**: ログの書式・レベルを UI 間で揃え、定義の所有者を出力の主体ごとに分ける
- **本 UI が呼ぶ定義**: **本プロジェクトの `LoupeLogMessage`** が単一所有する（`LogSourceChanged`（Information。 設定名は本 UI が付与）/ `LogUpdateError`（Warning）/ `LogSourceDisposed`（Warning））。 拡大元画像はコントロール固有の値であり（コアのファサードは画像を保持しない）、画像の寸法の文字列化は本 UI が行う（拡大元はコアの `EsReadOnlyBitmap` であり、寸法は破棄後も得られる）
- **機能アセンブリの定義**: `EsUtil.Feature.Loupe.Logging.LoupeLogMessage`（internal。 コアと提示層で共有する）が持つ（設定値・拡大中心・外観の変更。 **設定名は値を所有する側が付与**し、UI 層は値だけを渡す）
- **依存**: Microsoft.Extensions.Logging

### 6.7 上位AP（消費側）

- 上位AP が本コントロールを参照して利用する（表示条件・設定・座標変換は上位AP 側の責務）。
- 本コントロールは上位AP の詳細（内部構造・型）に依存しない。

### 6.8 UI 固有の機構（コアへ移さない）

- `RenderLayer`: ルーペの内容を窓の描画面へ描く子要素（`Control`）。 `Panel` は `Render` をシールするため描画は子が担う。 切り取り（`ClipToBounds`）を有効にし、内容がルーペの矩形の外へ描かれないようにする。
- 拡大元の識別: 拡大元はコアの具象型（`EsReadOnlyBitmap?`）で受け取るため、**実行時の型判定・反射を持たない**（[`../README.md`](../README.md) §5）。 破棄済みの検出と切り出しの描画は `LoupeContextPainter` が吸収する。

## 7. 依存ルール

- 依存方向は**一方向の階層構造**です（層の全体像は [`../README.md`](../README.md)）。 LoupeControl（UI）→ EsUtil.Feature.Loupe.Core（提示層）→ EsUtil.Feature.Loupe.Core（コア）→ EsUtil.Platform.Core。 双方向依存・具象依存なし。
- LoupeControl は上位AP に**依存しない**（再利用可能）。
- 色の境界変換（string → IBrush）は上位AP 側で行い、LoupeControl 内に文字列解析を持ち込まない。
- 描画計画（層の順序・装飾の矩形・ラベルの文言と配置）と外観は提示層（`EsUtil.Feature.Loupe.Core` の `LoupePresenter` / `LoupeAppearance`）が単一所有し、本コントロールは描画（`LoupeContextPainter` の写し）とラベル要素の配置、状態（DP）を担う。
- UI 非依存の計算ロジック・設定・寸法・ログ定義は `EsUtil.Feature.Loupe.Core` が単一所有し、UI 側は境界でコア型へ 1 行変換して委譲する。
- **UI 層は設定値・寸法値を保持しない**（`Options`（コアの `LoupeOptions`）を 1 つ公開し、描画時に読むだけ）。 色は `Appearance`（`LoupeAppearance`）として公開し、描画実装へ渡す。
- 表示は `RenderLayer`（子要素）が窓の描画面へ直接描く方式に統一し、中間ビットマップ（`RenderTargetBitmap` / `Image.Source`）を持たない（MewUI 版と同じ）。
- 複数の依存関係プロパティを連続設定した場合、Dispatcher 上の保留中の再描画要求は `_renderQueued` により 1 件へ集約される。

## 8. ライフサイクル

```mermaid
sequenceDiagram
    participant AP as 上位AP
    participant Ctl as LoupeControl
    participant Lyr as RenderLayer（子要素が窓の描画面へ描く）
    participant Ext as LoupeGeometry（コア。切り出し領域の幾何）
    participant Rdr as LoupeContextPainter（Avalonia の描画実装）

    AP->>Ctl: IsVisible = true / Source（コア画像）/ DisplaySource（表示用の射影。 省略可）/ CenterPoint 変更
    Ctl->>Ctl: QueueRender（Dispatcher ポストで 1 回に結合）
    Ctl->>Ctl: RefreshCenterPoint（ポストしたジョブの先頭。 CenterPointProvider から拡大中心を取り直す）
    Ctl->>Lyr: InvalidateVisual（次のフレームで Render が走る）
    Lyr->>Ctl: DrawLoupe(DrawingContext)
    Ctl->>Ctl: ResolveLayout / GetDrawPlan（表示サイズと幾何・外観・層の順序・ラベル配置を解決する。 保持した計画は InvalidateDrawPlan で破棄する）
    Ctl->>Ctl: 拡大元の寸法を取得（Source?.Size。 破棄済みでも幾何は得られる）
    Ctl->>Ctl: ピクセル → DIP の倍率を適用（1 / ClientToPixelScaling）
    Ctl->>Rdr: LoupeContextPainter.Paint(DrawingContext, plan, 拡大元の寸法, 表示用の射影, 拡大元)
    Rdr->>Rdr: 切り出し矩形を画像の内側へ切り詰め、描画先の部分矩形を求める
    Rdr->>Ext: 表示用の射影が寸法一致なら DrawImage(表示用の射影, 元矩形, 描画矩形)（切り出しの複製も変換も作らない）
    Rdr->>Ext: 射影が無い・寸法が違う・破棄済みなら ToPixmap（0 コピーのビュー）を表示用の画像へ変換して描く
    Ctl->>AP: Rendered(DrawingContext, plan)（ホストが付加情報を描く）

    AP->>Ctl: IsVisible = false（または Clear）
    Ctl->>Ctl: 保留中の再描画要求を破棄（解放する中間ビットマップは無い）
```

**描画計画は 1 フレーム 1 回だけ解決します。** 配置（`ArrangeOverride`。 ラベル要素の配置に使う）と描画（本図）は同じ表示サイズを渡すため、2 回目の解決は提示層（`LoupePresenter.GetDrawPlan`）のキャッシュを返します（十字線・枠線の矩形の導出とラベルの実寸測定をやり直しません）。 キャッシュのキーは表示サイズとスケーリング係数で、それ以外の入力（拡大中心・設定・外観・`DrawPlanResolver`）の変更は `InvalidateRender` が `InvalidatePlan`（`LoupePresenter.InvalidateDrawPlan`）で破棄します。

## 9. 補正（coerce）一覧

| プロパティ | 範囲 | 補正の場所 |
| --- | --- | --- |
| `Options`（`RequestedSize` / `ZoomLevel`） | 1〜4096 / 1〜64 | **コアの `LoupeOptions`（`init` アクセサ）** |
| `ClientToPixelScaling` | 0.1〜8.0（非有限値は 1.0） | `coerce` コールバック（プロパティのメタデータ） |
| `Appearance.BorderThickness` | 1〜64 | **提示層の `LoupeAppearance`（`init` アクセサ）** |
| `Appearance.CoordLabelFontSize` / `Appearance.CoordLabelCornerRadius` | 6〜48 / 0〜64 | **提示層の `LoupeAppearance`（`init` アクセサ）** |

環境値の `ClientToPixelScaling` は `coerce` コールバックへ登録するため、バインディングなど setter を経由しない設定にも適用されます（規則はコアの `LoupeCore.Limits` が単一所有し、UI は登録するだけです）。 MewUI 版も `MewProperty.Register` の coerce コールバックで同じ契約を満たします。

設定（`Options`）の数値項目は**コアの型が生成時に補正**し、外観（`Appearance`）の数値項目は**提示層の型が生成時に補正**するため、UI 側に補正の登録を置きません（値の設定経路（オブジェクト初期化子・`with` 式・逆シリアル化・バインディング）によらず範囲内の値だけが保持されます）。

## 10. 設計判断

| 判断 | 理由 | 影響 |
| --- | --- | --- |
| 拡大元をコアの具象型（`EsReadOnlyBitmap?`）で受け取る | コントロールは画素を読んで切り出すため、読む入口を持つ型を要求する。 画像の種類を `interface` で表すと**実装の差し替え点ではないインターフェース**になる（[コーディング規約.md](../../../../.github/コーディング規約.md) §5。 権利は型で表す） | 表示境界の画像しか持たないホストは、コアの画像へ変換してから渡す（変換の責務が呼び出し側に現れる）。 4 つの UI が同じ契約になる |
| 表示用の射影を省略可能な入力（`DisplaySource`）とする | 射影は**表示にだけ**必要であり、切り出しには要らない（無くても拡大元の画素から描ける）。 ホストが既に表示へ使っている画像を渡せば、切り出しの複製も表示用の変換も作らずに済む | 射影を渡さないホストも描画は成立する。 射影の有無で描画の内容は変わらない |
| 表示用の射影は「拡大元と寸法が一致するときだけ」使う | 描画 API は元矩形を画像の座標系で解釈するため、一致しない射影は切り出す領域をずらす | 一致しない射影・破棄済みの射影は無視して拡大元から描く（DPI の違いやホストの指定漏れが誤った描画結果にならない） |
| 画像の識別に反射を使わない（`Type.GetMethod` + `Expression.Compile` を持たない） | 未知の型から画素を取り出す反射は **Native AOT を不能にする**（`IL2070` / `IL3050`。 [ビルド設定規約.md](../../../../.github/ビルド設定規約.md) 付録 A）。 抑止で消すと AOT の発行は通るが、実行時に失敗しうるコードが残る | 本プロジェクトは `PublishAot` の警告なしで発行できる（AOT 互換の解析結果が 0 件）。 判定は型が担う |
| 破棄済みの画像を描画の実装（`LoupeContextPainter`）が吸収する | 破棄の権利はホストにあり、コントロールの描画はホストの破棄と競合しうる（[例外処理規約.md](../../../../.github/例外処理規約.md) §4） | 破棄済みの拡大元は下地のみ（Warning で記録）、破棄済みの射影は無視して拡大元から描く（例外はアプリへ伝播しない） |
