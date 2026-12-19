# EsUtil.Ui.WinUI3.Marquee システム仕様書

`EsUtil.Ui.WinUI3.Marquee` の構造・依存・設計判断を記載します。

## 目次 <!-- omit from toc -->

- [1. システム概要](#1-システム概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
  - [3.1 依存方向](#31-依存方向)
  - [3.2 責務の分担](#32-責務の分担)
  - [3.3 設計判断](#33-設計判断)
- [4. コンポーネント構成](#4-コンポーネント構成)
- [5. クラス図](#5-クラス図)
- [6. シーケンス図（新規選択のドラッグ）](#6-シーケンス図新規選択のドラッグ)
- [7. シーケンス図（矢印キー nudge）](#7-シーケンス図矢印キー-nudge)
- [8. 状態遷移](#8-状態遷移)
- [9. 表示フロー](#9-表示フロー)
- [10. 例外処理ポリシー](#10-例外処理ポリシー)
- [11. 実装上の注意](#11-実装上の注意)
- [12. 未実装（今後の判断）](#12-未実装今後の判断)

## 1. システム概要

画像やスクリーンの上へ重ねて使う、リサイズ可能なドラッグ矩形（マーキー）の WinUI 3 コントロールです。

**選択の計算と判断は UI 非依存の層が所有し、本コントロールは UI フレームワーク固有の仕事だけを行います。**

| 層 | プロジェクト | 本コントロールとの関係 |
| --- | --- | --- |
| 機能コア | `EsUtil.Feature.Marquee.Core` | 選択の状態機械・入力の解釈・注目矩形の決定・幾何の計算（本コントロールは判断を持ちません） |
| 提示層 | `EsUtil.Feature.Marquee.Core` | 外観（色・体裁・表示可否）と描画計画（層の順序・装飾の矩形・ラベル配置）の解決 |
| 共通基盤 | `EsUtil.Platform.Core` | コア幾何型・座標変換ポート・DPI 換算・カーソル サービス |
| 変換ブリッジ | `EsUtil.Ui.WinUI3.Interop` | 矩形の列（`DrawList`）・ブラシのキャッシュ（`SolidColorBrushCache`）・テキスト計測（`TextMeasure`） |
| UI 層 | `EsUtil.Ui.WinUI3.Marquee` | 入力の受付・効果の適用・通知の転送・描画（本プロジェクト） |

## 2. 技術スタック

| 項目 | 値 | 理由 |
| --- | --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` | WinUI 3（Windows App SDK）を使う層の割り当て（[`.github/ビルド設定規約.md`](../../../.github/ビルド設定規約.md) §5） |
| `UseWinUI` | `true` | XAML のコンパイルと WinUI 3 の参照解決を行う |
| `SupportedOSPlatformVersion` | `10.0.17763.0` | `Microsoft.UI.Input.InputSystemCursor`（カーソル形状の設定）が使える下限 |
| UI フレームワーク | Windows App SDK 2.0.1 以降（`Microsoft.WindowsAppSDK`） | WinUI 3 のコントロール基盤（`Canvas` / ポインター イベント / `XamlRoot`） |
| 表示 | WinUI 3 の XAML 要素（`Rectangle` / `Border` / `TextBlock`） | 描画計画の矩形と色をそのまま要素へ写せる |
| ログ | `Microsoft.Extensions.Logging.Abstractions` | ホストが出力先を注入できる形にする（本コントロールは定義だけを持つ） |
| P/Invoke | `DllImport`（`user32.dll`） | 画面物理座標 ↔ クライアント座標の変換と、ダブルクリックの時間の上限の取得。 安全でないコードの許可（`AllowUnsafeBlocks`）を必要としない |

**対応アーキテクチャ**: x64 / x86 / arm64。 自己完結で配置するアプリ（サンプル等）は対象アーキテクチャを明示する必要があります。

## 3. アーキテクチャ

### 3.1 依存方向

```mermaid
flowchart TB
    subgraph UI["UI 層（本プロジェクト）"]
        CTRL["MarqueeControl<br/>入力の受付・効果の適用・通知の転送"]
        PAINT["MarqueeShapePlan / MarqueeVisualLayer<br/>描画計画を要素へ写す"]
        HELP["Internal<br/>要素の並びの解決・画面座標・ダブルクリック判定 / Interop<br/>矩形の列・ブラシのキャッシュ・テキスト計測"]
    end
    UB["提示層<br/>MarqueePresenter / MarqueeAppearance"]
    CORE["機能コア<br/>MarqueeCore（状態機械・入力の解釈）"]
    PLAT["共通基盤<br/>EsPoint / EsRect / ICoordTransform / DpiScaler / ICursorService"]
    BASE["Microsoft.UI.Xaml.Controls<br/>Canvas（要素の層）"]
    XAML["WinUI 3<br/>Canvas / ポインター イベント / XamlRoot"]

    CTRL --> UB
    CTRL --> CORE
    CTRL --> PLAT
    CTRL --> PAINT
    CTRL --> HELP
    CTRL --> BASE
    PAINT --> UB
    BASE --> XAML
```

依存は常に UI 層 → 提示層 → 機能コア → 共通基盤の向きです（[`.github/依存関係.md`](../../../.github/依存関係.md)）。
本コントロールは本リポジトリ外のプロジェクトを参照しません（単独のパッケージとして配布できるようにするため）。

### 3.2 責務の分担

| 何 | 所有者 |
| --- | --- |
| 入力の解釈・状態遷移・ハンドルのヒットテスト・nudge の許可条件・確定/キャンセルの判断 | 機能コア（`EsUtil.Feature.Marquee.Core`） |
| 外観（色・フォントサイズ・枠線の太さ・表示可否）・描画計画（層の順序・装飾の矩形・ラベル配置） | 提示層（`EsUtil.Feature.Marquee.Core`） |
| 入力の受付・効果の適用・通知の転送・描画・カーソル形状の写像・画面座標の変換 | 本コントロール |
| 描画計画を要素へ写すこと（判断しない） | `MarqueeShapePlan` / `MarqueeVisualLayer` |

**本コントロールは描画計画を解決しません**（`MarqueePresenter.ResolveDrawPlan` が返した値を写すだけです）。
**表示可否（`Show*`）は描画側が判断します**（計画は可否で値を消さないため、ホストは止めた項目の値も使えます）。

### 3.3 設計判断

| 判断 | 理由 |
| --- | --- |
| `Canvas` を基底クラスにする | 子要素の追加順がそのまま描画順になり、層の順序を計画の順に写せる。 描画ライブラリを持たない |
| ラベルも要素として置く | 測定と表示を同じエンジン（WinUI 3 のテキスト レイアウト）に揃える。 別のエンジンで測ると背景から文字がはみ出しうる |
| 表示倍率を XAML のルートから取る | モニター間の移動で倍率が変わっても枠線・ハンドル・マーカーの画面上の大きさを保つ。 未確定（非数・0 以下）の値は `DpiScaler.NormalizeScaling` で基準値へ寄せる |
| ダブルクリックを OS の設定値で判定する | WinUI 3 のポインター イベントはクリック数を報告しない。 固定値をコントロールが決めると OS の設定と食い違う |
| 画面座標の変換だけを Win32 に委ねる | XAML のルートは表示倍率とコンテンツ内の相対座標までしか与えない（nudge でカーソルを動かすには画面物理座標が要る） |
| `DllImport` を使う（`LibraryImport` ではなく） | `LibraryImport` は安全でないコードの許可（`AllowUnsafeBlocks`）を要求する。 3 つの Win32 API のためにプロジェクト全体で許可しない |
| 共有する変換・描画のヘルパーは `EsUtil.Ui.WinUI3.Interop` を参照し、WinUI 3 固有の補助だけを `Internal` へ置く | 型変換・ブラシのキャッシュ・テキスト計測は同一 UI の他のコントロールと共有し、重複を作らない（[`.github/依存関係.md`](../../../.github/依存関係.md) §4.1） |

## 4. コンポーネント構成

```text
EsUtil.Ui.WinUI3/Marquee/
    README.md
    docs/
        SPEC_API.md
        SPEC_System.md
    sample/
        app.manifest
        App.xaml
        App.xaml.cs
        MainWindow.cs
        Imaging/
            TestImageFactory.cs
        Presentation/
            GuideMarqueePlan.cs
    src/
        EsUtil.Ui.WinUI3.Marquee.csproj
        MarqueeControl.cs
        MarqueeControl.Input.cs
        MarqueeControl.Visual.cs
        MarqueeLogMessage.cs
        MarqueePointEventArgs.cs
        MarqueeRenderedEventArgs.cs
        SelectionRectEventArgs.cs
        Internal/
            MarqueeShapeLayer.cs
            MarqueeShapePlan.cs
            MarqueeVisualLayer.cs
            OverlayText.cs
    tests/
        EsUtil.Ui.WinUI3.Marquee.Tests.csproj
        RecordingLogger.cs
        MarqueeLogMessage.Tests.cs
```

## 5. クラス図

```mermaid
classDiagram
    class MarqueeControl {
        +Options
        +Appearance
        +HighlightSourceRect
        +ClientToSourceScaling
        +DrawPlanResolver
        +Logger
        +SetCoordTransform()
        +SetSelection()
        +ClearSelection()
        +RequestConfirm()
        +RequestCancel()
        +InvalidateRender()
        +RequestRedraw()
    }
    class MarqueeControl_Input {
        <<partial>>
        ポインター・キー・フォーカス
        カーソル形状・画面座標
    }
    class MarqueeControl_Visual {
        <<partial>>
        描画・フレーム解決
        表示倍率の追従
    }
    class MarqueeShapePlan {
        <<internal>>
        +Build(plan, rects, labels)$
    }
    class MarqueeVisualLayer {
        <<internal>>
        +Apply(plan)
        +ApplyOverlay(list)
    }
    class MarqueeLogMessage {
        <<internal>>
        +Prefix
        +LogOperationError()
        +LogUpdateError()
        +LogMeasureFallback()
    }
    class MarqueePresenter {
        +ResolveDrawPlan()
        +HandlePointerPressed()/HandlePointerMoved()/HandlePointerReleased()
        +HandleKeyDown()
        +Subscribe()
    }
    class MarqueeEffectsBase {
        <<abstract>>
        +RequestFocus()
        +RequestRedraw()
        +SetCursorShape()
        +SetPointerCapture()
        +ToScreenPoint()
    }
    class MarqueeDrawPlan {
        <<record struct>>
        +Layers
        +Labels
    }
    class MarqueeAppearance {
        <<record>>
        +Show*
        +色・太さ
    }
    class Canvas {
        <<基底クラス>>
        <<Microsoft.UI.Xaml.Controls>>
    }
    Canvas <|-- MarqueeControl
    MarqueeControl --> MarqueePresenter
    MarqueeControl --> MarqueeVisualLayer
    MarqueeVisualLayer --> MarqueeShapePlan
    MarqueeControl --> MarqueeLogMessage
    MarqueeControl ..> MarqueeDrawPlan
    MarqueeControl ..> MarqueeAppearance
    MarqueePresenter --> MarqueeDrawPlan
    MarqueePresenter --> MarqueeEffectsBase
```

| ファイル | 型 | 可視性 | 役割 |
| --- | --- | --- | --- |
| `MarqueeControl.cs` | `MarqueeControl` | `public` | 公開 API（プロパティ・イベント・メソッド）と通知の転送、コアが要求する効果の適用 |
| `MarqueeControl.Input.cs` | `MarqueeControl`（partial） | `public` | ポインター・キー・フォーカスの処理、カーソル形状、画面座標の変換 |
| `MarqueeControl.Visual.cs` | `MarqueeControl`（partial） | `public` | 描画（`OnPaintSurface`）、フレームの解決、表示倍率の追従 |
| `MarqueeShapePlan.cs` | `MarqueeShapePlan` | `internal` | 描画計画（図形の層とラベル）を矩形と配置指示の列へ写す |
| `MarqueeVisualLayer.cs` | `MarqueeVisualLayer` | `internal` | 矩形を `Rectangle` へ、ラベルを `Border` + `TextBlock` へ反映する |
| `MarqueeLogMessage.cs` | `MarqueeLogMessage` | `internal` | ログ定義（接頭辞・操作の例外・描画の例外・文字計測の近似への切り替え） |
| `MarqueeRenderedEventArgs.cs` | `MarqueeRenderedEventArgs` | `public` | 表示完了の通知（追加描画の入力先と描画内容） |
| `MarqueePointEventArgs.cs` | `MarqueePointEventArgs` | `public` | 座標の通知（対象座標とスナップショット） |
| `SelectionRectEventArgs.cs` | `SelectionRectEventArgs` | `public` | 矩形の通知（対象座標とスナップショット） |

## 6. シーケンス図（新規選択のドラッグ）

```mermaid
sequenceDiagram
    participant Host as ホスト（アプリ）
    participant UI as MarqueeControl
    participant Core as MarqueeCore
    participant Presenter as MarqueePresenter

    Host->>UI: SetCoordTransform(port)
    UI->>Core: SetCoordTransform(port)
    Note over UI: ポインター押下（左ボタン）
    UI->>UI: クリック数を数える（OS の設定値と押下位置）
    UI->>Core: HandlePointerPressed(対象座標, クリック数)
    Core-->>UI: 効果（フォーカス・再描画・キャプチャ・カーソル）
    UI->>UI: Focus() / InvalidateRender() / CapturePointer()
    UI->>Presenter: ResolveDrawPlan(描画領域, 実寸測定)
    Presenter-->>UI: 描画計画（層・矩形・ラベル）
    UI->>UI: MarqueeVisualLayer.Apply（図形とラベル）
    Note over UI: ポインター移動（ドラッグ）
    UI->>Core: HandlePointerMoved(対象座標)
    Core-->>UI: 効果（再描画）＋ 通知（SelectionChanged）
    UI-->>Host: SelectionChanged（対象座標の矩形）
    Note over UI: ポインター解放
    UI->>Core: HandlePointerReleased(対象座標)
    Core-->>UI: 効果（再描画・キャプチャ解放）
    UI-->>Host: SelectionCompleted（対象座標の矩形）
```

## 7. シーケンス図（矢印キー nudge）

```mermaid
sequenceDiagram
    participant User as 利用者
    participant UI as MarqueeControl
    participant Core as MarqueeCore
    participant Cursor as ICursorService

    Note over UI: フォーカスあり（IsTabStop）
    User->>UI: 矢印キー
    UI->>UI: カーソル位置を取得（画面物理 → 対象座標）
    UI->>Core: HandleKeyDown(キー, カーソル位置)
    Core-->>UI: 効果（カーソル非表示・実カーソル移動・再描画）
    UI->>Cursor: ShowCursor(false) / TrySetCursorScreenPoint(...)
    UI->>UI: InvalidateRender()
    Note over UI: 十字マーカーが描画計画に載る
    Note over UI: フォーカス喪失
    UI->>Core: EndNudge()
    Core-->>UI: 効果（カーソル再表示）
```

## 8. 状態遷移

状態機械は機能コアが所有します（`MarqueeState` / `MarqueeSession`）。 本コントロールは状態を持ちません。

| 状態 | 契機 | 本コントロールの仕事 |
| --- | --- | --- |
| 待機 | 初期状態・確定・キャンセル後 | 追従位置の取り直し（`TryGetCurrentLoupePosition`）とポインター移動の通知 |
| 新規選択のドラッグ | 左押下（ハンドルにヒットしない） | 押下・移動・解放の座標を対象座標へ変換して通知 |
| リサイズ・移動 | 左押下（ハンドルにヒット） | 同上（カーソル形状の写像はコアの指示に従う） |
| nudge | 矢印キー（選択あり・許可条件を満たす） | カーソルの非表示と実カーソルの移動、再描画 |
| 確定済み | Enter・内側のダブルクリック | 通知の転送（選択はコアがクリアする） |

## 9. 表示フロー

```mermaid
flowchart TB
    A["InvalidateRender()"] --> B["InvalidateFrame()（保持している計画を破棄）"]
    C --> D["ApplyVisual()"]
    D --> E["計画の解決（要素の幅を基準。 同じ入力では再解決しない）"]
    E --> I["MarqueeVisualLayer.Apply（図形・ハンドル・マーカー・ラベル）"]
    I --> K["Rendered を発火（ホスト固有の矩形を追加する機会）"]
```

**描画計画は 1 更新 1 回だけ解決します**（同じ基準サイズの間は保持した値をそのまま使います）。
状態が変わると `InvalidateFrame()` が破棄し、次の更新で最新の状態を反映します。

## 10. 例外処理ポリシー

共通の方針は [`.github/例外処理規約.md`](../../../.github/例外処理規約.md) に従います。 本コントロール固有の扱いだけを次に示します。

| 状況 | 扱い |
| --- | --- |
| 公開ファサードの操作（`SetCoordTransform` / `SetSelection` / `ClearSelection` / `RequestCancel` / `RequestConfirm`）で下位の層が例外を投げた | `BoundaryCatch.IsRecoverable` で判定して `MarqueeLogMessage.LogOperationError` へ記録し、`throw` で呼び出し側へ伝搬します（スタックトレースは `throw;` で保つ） |
| 描画の更新で例外が発生した | 境界として捕捉して `MarqueeLogMessage.LogUpdateError` へ記録し、次回の更新まで描画を打ち切ります（アプリは継続します） |
| 文字の実寸をテキストエンジンで測れなかった | 近似値へ切り替え、最初の 1 回だけ `MarqueeLogMessage.LogMeasureFallback` へ Warning で記録します（アプリは継続します） |
| 画面座標の変換に失敗した（ウィンドウ未特定・`ScreenToClient` の失敗） | 例外にせず、等価変換（入力をそのまま使う）か `false` を返します |
| カーソル位置を取得できない | `TryGetCurrentLoupePosition` が `false` を返し、nudge の基点を記録しません |
| 倍率が未確定（非数・`0` 以下） | `DpiScaler.NormalizeScaling` で基準値へ寄せます（描画は続行します） |
| 引数が `null`（計画等） | `ArgumentNullException` を投げます（呼び出し側の実装誤り） |

**引数の検証は `try` の外に置きます**（プログラミング エラーは捕捉の対象外です）。

## 11. 実装上の注意

| 注意 | 理由 |
| --- | --- |
| 要素は反映のたびに作り直さない | `RectShapeLayer` が件数が足りないときだけ要素を追加し、余った要素は隠す（パンのたびに数百の要素を割り当てない） |
| 背景をコントロールが塗らない | 下の画像を透かすため透明のままにする（背景を持たない要素は入力を受け取れないため、透明のブラシだけ与える） |
| ポインターは押下時に記録する | `CapturePointer` はポインター オブジェクトを要求するため、コアからの要求時に渡せるよう保持する |
| `KeyDown` / `PointerPressed` はイベントを購読する | WinUI 3 の `UIElement` は `OnPointerPressed` 等の `protected override` の入口を持たない |
| ポインターの進入・退出を自前で覚える | `UIElement` は「ポインターが上にあるか」を公開しない（追従位置の取り直しの条件に使う） |
| ラベルの内側余白を配置指示から取る | 背景は「文字の実寸 + 内側余白 × 2」であり、文字の原点は余白の分だけ内側になる |
| 表示倍率を XAML のルートの変化で追従させる | モニター間の移動で倍率が変わっても、枠線・ハンドルの画面上の大きさを保つ |
| 内部ヘルパーの実装を 1 箇所に集約する | 同じ変換（色・座標・測定）を各所へ書くと、片方だけ直して食い違う |

## 12. 未実装（今後の判断）

| 項目 | 状況 |
| --- | --- |
| コントロール本体の自動テスト | XAML のランタイム初期化（`Application` と `DispatcherQueue`）を必要とするため、テスト ホストでは生成できない。 入力経路はサンプルでの手動確認に委ねている |
| ビューポート（スクロール・ズーム）の自動連携 | ホストが変化を検知して `InvalidateRender()` を呼ぶ前提としている（他 UI 版も同じ分担） |
| タッチ・ペン入力の最適化 | 左ボタン相当の入力として扱う（ヒット テスト半径は `Options.HandleHitRadius` で調整できる） |
| 高コントラスト テーマへの追従 | 配色はホストが `Appearance` で与える（XAML のテーマ資源には追従しない） |
