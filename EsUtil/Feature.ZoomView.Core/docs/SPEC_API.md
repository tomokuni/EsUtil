# EsUtil.Feature.ZoomView.Core API リファレンス

`EsUtil.Feature.ZoomView.Core` の公開 API です（名前空間は `EsUtil.Feature.ZoomView`）。

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `ZoomViewCore`](#21-zoomviewcore)
  - [2.2 `ZoomOptions`](#22-zoomoptions)
  - [2.3 `ZoomViewAppearance`](#23-zoomviewappearance)
  - [2.4 値オブジェクト・列挙型](#24-値オブジェクト列挙型)
- [3. 使用例](#3-使用例)
- [4. 制限事項](#4-制限事項)

## 1. 前提条件

- **座標系**: ビューポート座標（DIP）とコンテンツ座標（元画像ピクセル）を分けて扱います。
- **単位**: サイズ・オフセット・スクロールバーの寸法は DIP です。
- **ズーム率**: パーセント（100 = 等倍）。 内部ズーム率の 0 は Fit（自動）を表します。
- **スレッド**: 1 つの `ZoomViewCore` を複数スレッドから同時に使わないでください。

## 2. 公開 API

名前空間は `EsUtil.Feature.ZoomView`、アセンブリ名は `EsUtil.Feature.ZoomView.Core` です。

### 2.1 `ZoomViewCore`

ズーム率・オフセット・設定・表示条件を保持し、入力の解釈と判断を集約する状態管理クラスです。

| メンバー | 内容 |
| --- | --- |
| `ZoomViewCore(ZoomOptions? config = null)` | 遷移設定を渡して生成します。 null の場合は `ZoomOptions.Default` です。 |
| `ILogger Logger { get; set; }` | ログの出力先です。 null の場合は出力しません。 |
| `string? LogPrefix { get; set; }` | ログの接頭辞です。 null または空白で既定値（`[ZoomView]`）へ戻します。 |
| `IDisposable Subscribe(Action<ZoomNotice> notify)` | ズームとビューポートの通知を購読します。 |
| `ZoomViewAppearance Appearance { get; }` | 現在の外観です。 |
| `EsSize ViewportSize { get; }` | ビューポートのサイズ（DIP）です。 |
| `bool IsCenterAlign { get; }` | 中央寄せの設定です。 |
| `double InternalZoomPercent { get; }` | 内部ズーム率（%）です。 0 は Fit です。 |
| `bool IsFit { get; }` | Fit 表示中かどうかです。 |
| `double Scale { get; }` | 内部ズーム率から算出した倍率です。 Fit 中は 0 です。 |
| `double FitZoomPercent { get; }` | Fit 表示時の実効倍率（%）です。 |
| `double EffectiveScale { get; }` | 現在の表示に使う実効スケールです。 |
| `double ZoomPercent { get; }` | 現在の実効ズーム率（%）です。 0 にはなりません。 |
| `EsVector Offset { get; }` | 現在のパン位置（コンテンツ座標）です。 |
| `bool CanZoomIn { get; }` / `bool CanZoomOut { get; }` | ズームイン・ズームアウトの可否です。 |
| `ZoomState CurrentState { get; }` | 通知に使う現在のズーム状態です。 |
| `EsSize DisplaySize { get; }` | 画像の表示サイズ（ビューポート座標）です。 |
| `EsPoint ImageOrigin { get; }` | 画像表示矩形の原点（ビューポート座標）です。 |
| `EsRect ImageRect { get; }` | 画像の表示矩形（ビューポート座標）です。 |
| `bool IsPanning { get; }` / `bool IsDraggingScrollBar { get; }` | パン中・スクロールバーのドラッグ中かどうかです。 |
| `ZoomFeedback SetZoom(double zoomPercent, EsPoint? center = null)` | ズーム率を設定します（0 以下は Fit）。 ズーム中心のコンテンツ座標を維持します。 |
| `ZoomFeedback SetFixedZoom(double zoomPercent)` | 実効ズーム率を固定倍率として設定します（0 以下は無視し、範囲へクランプします）。 |
| `ZoomFeedback ZoomIn()` / `ZoomFeedback ZoomOut()` | ⊖⊕ の段階レベルへ移動します。 移動先がなければ何もしません。 |
| `ZoomFeedback ZoomFit()` | Fit 表示へ戻します。 |
| `ZoomFeedback ZoomByWheel(ZoomDirection direction, EsPoint? pointerPosition = null)` | Ctrl+ホイールのズームを適用します。 |
| `ZoomFeedback SetSource(EsSize sourceSize)` | 画像の設定を反映し、Fit 表示へリセットします。 |
| `ZoomFeedback SetViewport(EsSize viewportSize)` | ビューポートのサイズを反映します。 |
| `ZoomFeedback SetCenterAlign(ZoomAlignment alignment)` | 中央寄せ／左上寄せを反映します。 |
| `ZoomFeedback SetAppearance(ZoomViewAppearance appearance)` | 外観を反映します。 |
| `ZoomFeedback ApplyConfig(ZoomOptions config)` | ズーム遷移の設定を反映します。 |
| `ZoomFeedback SetOffset(EsVector offset)` | パン位置を設定します（範囲へクランプします）。 |
| `ZoomFeedback PanBy(EsVector delta)` | 指定量だけパンします。 |
| `ZoomFeedback PanByWheel(EsVector delta, EsAxis axis)` | ホイールの回転量でパンします。 |
| `ZoomFeedback Press(EsPoint position)` | ドラッグ パンを開始します。 |
| `ZoomFeedback Move(EsPoint position)` | ドラッグ中のポインター位置を反映します。 |
| `ZoomFeedback Release()` | ドラッグ パンを終了します。 |
| `EsPoint ClientToSource(EsPoint viewportPos)` / `EsPoint ClientToDisplayedSource(EsPoint viewportPos)` / `EsPoint DisplayedSourceToClient(EsPoint contentPos)` | 座標変換です。 |
| `(ZoomScrollBar? Horizontal, ZoomScrollBar? Vertical) CurrentScrollBars()` | 現在のスクロールバーの配置を返します。 |
| `ZoomScrollBarMetrics ScrollMetrics(bool vertical)` | 指定軸のスクロールバー同期値を返します。 |
| `bool TryBeginScrollBarDrag(EsPoint position)` | スクロールバーのドラッグを開始します（開始した場合は true）。 |
| `ZoomFeedback UpdateScrollBarDrag(EsPoint position)` | スクロールバーのドラッグを反映します。 |
| `ZoomFeedback ReleaseScrollBarDrag()` | スクロールバーのドラッグを終了します。 |

### 2.2 `ZoomOptions`

ズーム遷移の設定（不変値）です。

| メンバー | 内容 |
| --- | --- |
| `ZoomOptions()` | 既定値で生成します。 |
| `ZoomOptions(double minZoom, double maxZoom, double wheelFactor, IReadOnlyList<double> buttonZoomLevels)` | すべての値を検証付きで指定します。 |
| `ZoomOptions.Default` | 既定の設定です（10〜500%・×1.1・23 段階）。 |
| `double MinZoom` / `double MaxZoom` / `double WheelFactor` / `IReadOnlyList<double> ButtonZoomLevels` | 各設定値です。 |
| `ZoomOptions With(double? minZoom = null, double? maxZoom = null, double? wheelFactor = null, IReadOnlyList<double>? buttonZoomLevels = null)` | 一部を差し替えた検証済みの新しい値を返します。 |

### 2.3 `ZoomViewAppearance`

ズームビューの外観（下地・スクロールバー）をまとめた不変値です（`record`）。

| メンバー | 内容 |
| --- | --- |
| `Default` | 既定の外観です。 |
| `BackgroundColor` | 画像が無い部分の下地色です。 |
| `ShowScrollBars` | スクロールバーを表示するかどうかです。 |
| `ScrollBarThickness` / `ScrollBarMargin` | スクロールバーの太さ・余白（DIP）です。 |
| `ScrollBarColor` | サムの色です。 |
| `ScrollBarTrackColor` / `HasScrollBarTrack` | トラックの色と描画可否です。 |
| `ScrollBarBorderColor` / `ScrollBarBorderThickness` / `HasScrollBarBorder` | 枠の色・太さと描画可否です。 |
| `FitInset` | Fit 計算で画像の周囲に確保する余白（DIP）です。 左上寄せでは画像の左上もこの余白だけ内側へ置きます。 |
| `DefaultScrollBarThickness` / `DefaultScrollBarMargin` / `DefaultScrollBarBorderThickness` | 既定値の定数です。 |

### 2.4 値オブジェクト・列挙型

| 型 | 内容 |
| --- | --- |
| `ZoomState` | 実効ズーム率・Fit 状態・ズーム可否をまとめた値です。 |
| `ZoomNoticeKind` | 通知の種別（`ZoomChanged` / `ViewportChanged`）です。 |
| `ZoomNotice` | 通知の種別と通知時点の値（`State` / `ImageRect`）です。 |
| `ZoomFeedback` | セッションから UI 層へ返す効果（`ShouldRedraw` / `ShouldCapturePointer` / `ShouldReleasePointer`）です。 |
| `ZoomWheelIntent` | ホイール入力の割り当て（ズーム／パン）です。 `Resolve` で決めます。 |
| `ZoomDirection` | ホイールのズーム方向（`In` / `Out`）です。 |
| `ZoomWheelAction` | ホイール操作の割り当て（`Pan` / `Zoom`）です。 |
| `ZoomWheelModifiers` | ホイール修飾キー（`Control` / `Shift`）です。 |
| `ZoomAlignment` | ビューポートより小さい軸の配置（`Start` / `Center`）です。 |
| `ZoomScrollBar` | スクロールバー 1 本のトラックとサムの矩形です。 `ResolveBorderRects(borderThickness)` がトラックの内側に置く上・下・左・右の枠矩形を返します。 |
| `ZoomScrollBar.ResolveBorderRects(borderThickness)` | トラックの内側に置く上・下・左・右の枠矩形を求めます（太さが 0 以下またはトラックが収まらない場合は空配列）。 |
| `ZoomScrollBarMetrics` | 標準スクロールバー部品へ写す最大オフセット・表示範囲・可否です。 |

## 3. 使用例

```csharp
using EsUtil.Feature.ZoomView;
using EsUtil.Platform.Core.Geometry;

var session = new ZoomViewCore(ZoomOptions.Default with { WheelFactor = 1.25 });
session.Subscribe(notice => Console.WriteLine($"Zoom={notice.State.ZoomPercent:0.#}%"));
session.SetViewport(new EsSize(800, 600));
session.SetSource(new EsSize(2000, 1500));
session.ZoomIn();
session.PanByWheel(new EsVector(0, 1), EsAxis.Y);
```

## 4. 制限事項

- **スレッド**: 1 つのインスタンスを同時に使えません。
- **画像**: セッションは画像のサイズだけを保持し、画素には触れません（描画は UI 層が行います）。
- **座標変換の補正**: `ClientToSource` は画像表示矩形の原点補正を含みません。 中央寄せを含む場合は `ClientToDisplayedSource` を使用します。
