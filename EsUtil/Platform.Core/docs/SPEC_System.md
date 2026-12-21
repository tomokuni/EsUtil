# EsUtil.Platform.Core システム仕様書

UI フレームワーク非依存の共通基盤の型を提供するライブラリの構造・依存・例外処理・設計判断を記載します。 公開 API は [`SPEC_API.md`](SPEC_API.md)、使い方は [`../README.md`](../README.md) を参照してください。

## 目次 <!-- omit from toc -->

- [1. システム概要](#1-システム概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
- [4. コンポーネント構成](#4-コンポーネント構成)
- [5. 例外処理ポリシー](#5-例外処理ポリシー)
- [6. ログ出力ポリシー](#6-ログ出力ポリシー)
- [7. 設計判断（UI 非依存の境界）](#7-設計判断ui-非依存の境界)
  - [7.1 ファイル入出力の実装方式](#71-ファイル入出力の実装方式)
  - [7.2 コア型の命名](#72-コア型の命名)
  - [7.3 Win32 API の宣言と WndProc のサブクラス化](#73-win32-api-の宣言と-wndproc-のサブクラス化)
    - [7.3.1 COM を生ポインターで扱う設定](#731-com-を生ポインターで扱う設定)
    - [7.3.2 D3D11 の 2 件だけを手書きする理由](#732-d3d11-の-2-件だけを手書きする理由)
  - [7.4 ルート名前空間に置くのは窓口だけにする](#74-ルート名前空間に置くのは窓口だけにする)
- [8. 依存の判定基準（本プロジェクトの存在理由）](#8-依存の判定基準本プロジェクトの存在理由)

## 1. システム概要

| 項目 | 内容 |
| --- | --- |
| 目的 | UI フレームワーク非依存の型（キーと入力・幾何・座標変換・画像・OS サービス抽象）を 1 箇所へ集約し、複数の UI 実装が同じ型と計算結果を共有できるようにする |
| 提供形態 | クラスライブラリ（`EsUtil.Platform.Core.dll`） |
| 想定利用者 | UI 実装・コントロールの層・上位のアプリ（OS サービスの Windows 実装はホストが生成して注入する） |
| 汎用性 | 特定のアプリ・UI に依存しない（このソリューション以外でもそのまま使える型だけを置く。 `Native/` 配下だけが例外） |

## 2. 技術スタック

- .NET 10 / C# 14
- 外部パッケージを参照しない（ログは呼び出し側が所有し、OS 操作は OS の API を直接呼ぶ）
- OS 標準のコーデック（WIC = `windowscodecs.dll` の COM。 `EsUtil/Platform.Core/src/Native/Win` の画像ファイル入出力のみ。 Windows 専用。 **外部パッケージは参照しない**）
- UI フレームワークは一切参照しない

## 3. アーキテクチャ

```mermaid
graph LR
  H["上位（UI 実装・アプリ・コントロール）<br/>既定実装を生成して注入する"] --> C[EsUtil.Platform.Core<br/>本プロジェクト]
```

- `EsUtil.Platform.Core` は他プロジェクトへ依存しない末端の共有ライブラリです。
- 各 UI 実装は、コア型と自身の型（例: `Avalonia.Input.Key` / `Avalonia.Point` / `IPlatformHandle`）を相互変換する Interop 層を個別に用意します（本プロジェクトは UI 型を参照しません）。
- サービス抽象（`ICaptureService` 等。 `ICursorService` / `IUserPreferenceService` を含む）とその Windows 実装（Win32）は、本プロジェクトの `EsUtil/Platform.Core/src/Native` 配下が提供します。 **実行時のプラットフォーム分岐（ファクトリ）を持たず、ホストが `EsUtil/Platform.Core/src/Native/Win` の具象を生成して抽象型として注入します**。 テストは抽象を実装したモックを注入できるため、失敗系（OS の非対応・競合）を含めて Win32 実行環境を必要としません。

## 4. コンポーネント構成

| ファイル | 内容 |
| --- | --- |
| `EsUtil/Platform.Core/src/EsInput.cs` | 入力（キーとホットキー）機能の窓口（解釈・正規化・生成。 **実装を持たず** `Input` / `Common` の型へ委譲する） |
| `EsUtil/Platform.Core/src/EsWindow.cs` | ウィンドウ（ハンドルと表示状態）機能の窓口（ハンドルの生成・状態の解釈。 実装を持たない） |
| `EsUtil/Platform.Core/src/EsCapture.cs` | キャプチャ（種別）機能の窓口（種別の解釈。 実装を持たない） |
| `EsUtil/Platform.Core/src/EsErrors.cs` | 例外の扱いの窓口（境界での捕捉可否。 実装を持たない） |
| `EsUtil/Platform.Core/src/EsCallbacks.cs` | 購読の窓口（購読の一覧の生成。 実装を持たない） |
| `EsUtil/Platform.Core/src/Input/EsKey.cs` | UI フレームワーク非依存のキー識別子（列挙型）。 `Avalonia.Input.Key` と名前集合が完全一致し、WPF / MewUI のキー型の上位互換である（往復テストが追随を強制する） |
| `EsUtil/Platform.Core/src/Window/EsWindowState.cs` | UI フレームワーク非依存のウィンドウ表示状態（列挙型）。 `Avalonia.Controls.WindowState` と同名のメンバーを持つ |
| `EsUtil/Platform.Core/src/Input/HotKeyModifiers.cs` | ホットキー修飾キーのフラグ列挙型 |
| `EsUtil/Platform.Core/src/Input/HotKeySetting.cs` | ホットキー設定の値オブジェクト（record） |
| `EsUtil/Platform.Core/src/Input/EsKeyExtensions.cs` | キーの正規化（未定義値を `None` へ寄せる拡張メソッド `Normalize`） |
| `EsUtil/Platform.Core/src/Common/EnumCanonical.cs` | 同じ値を持つ別名（重複値）を持つ列挙型の代表名による解決（各 Interop が共有する） |
| `EsUtil/Platform.Core/src/Native/ICaptureService.cs` | 画面領域キャプチャの抽象 |
| `EsUtil/Platform.Core/src/Native/ICursorService.cs` | OS カーソル操作の抽象 |
| `EsUtil/Platform.Core/src/Native/IWindowService.cs` | ネイティブウィンドウ操作の抽象（座標変換を含む） |
| `EsUtil/Platform.Core/src/Native/IElementFinder.cs` | 要素（ウィンドウ・スクリーン）検出の抽象 |
| `EsUtil/Platform.Core/src/Native/ICursorOverrideGuard.cs` | カーソル上書き抑止の抽象 |
| `EsUtil/Platform.Core/src/Native/IGlobalHotKeyService.cs` | グローバルホットキー管理の抽象 |
| `EsUtil/Platform.Core/src/Native/IClipboardService.cs` | クリップボードの読み書きの抽象 |
| `EsUtil/Platform.Core/src/Ocr/ITextRecognizer.cs` | 文字認識の抽象（利用できる言語・長辺の上限・結果の単語と位置） |
| `EsUtil/Platform.Core/src/Native/Win/WinOcrTextRecognizer.cs` | `ITextRecognizer` の Windows 実装（`Windows.Media.Ocr`。 追加のモデル・ネイティブ DLL を持たずローカルで動く） |
| `EsUtil/Platform.Core/src/Native/IMonitorDpi.cs` | 指定位置のモニターの実効 DPI 照会の抽象 |
| `EsUtil/Platform.Core/src/Native/IWindowFrameMetrics.cs` | ウィンドウの枠の太さの計測の抽象 |
| `EsUtil/Platform.Core/src/Native/IDialogService.cs` | OS のダイアログ（タスク ダイアログ・メッセージ ボックス）の抽象 |
| `EsUtil/Platform.Core/src/Native/EsDialogButton.cs` | タスク ダイアログのボタン（識別子と表題） |
| `EsUtil/Platform.Core/src/Native/EsDialogResult.cs` | メッセージ ボックスで押されたボタン（はい / いいえ / キャンセル。 閉じられた場合もキャンセル） |
| `EsUtil/Platform.Core/src/Native/IUserPreferenceService.cs` | OS のユーザー設定（ダブルクリックと見なす時間）の抽象 |
| `EsUtil/Platform.Core/src/Native/Win/WinMonitorDpi.cs` | `IMonitorDpi` の Windows 実装（4 つの UI 版が使う単一所有。 WinForms 版の `MonitorDpi` も本クラスへ委譲する） |
| `EsUtil/Platform.Core/src/Native/Win/WinWindowFrame.cs` | `IWindowFrameMetrics` の Windows 実装（枠の太さの実測。 最小サイズの計算に使う） |
| `EsUtil/Platform.Core/src/Native/Win/WinAppUserModelId.cs` | プロセスのアプリ ユーザー モデル ID の設定（タスク バーのグループ分け。 値はアプリが決める） |
| `EsUtil/Platform.Core/src/Native/Win/WinMessageBox.cs` | XAML などの初期化前に使えるエラー表示と、はい / いいえ / キャンセルの確認（起動できない理由・導入手順を利用者へ示す） |
| `EsUtil/Platform.Core/src/Native/Win/WinTaskDialog.cs` | 起動前の案内 UI（ComCtl32 v6 のタスク ダイアログ。 使えない環境では `false` を返し、呼び出し側がメッセージ ボックスへ落ちる） |
| `EsUtil/Platform.Core/src/Native/Win/WinDialogService.cs` | `IDialogService` の Windows 実装（タスク ダイアログとメッセージ ボックスを 1 つの入口にまとめる） |
| `EsUtil/Platform.Core/src/Native/Win/WinUserPreferenceService.cs` | `IUserPreferenceService` の Windows 実装（ダブルクリックと見なす時間の照会） |
| `EsUtil/Platform.Core/src/Native/Win/WinProcessDpi.cs` | プロセスの DPI 対応（Per-Monitor V2。 UI フレームワークを持たないホスト向け） |
| `EsUtil/Platform.Core/src/Native/Win/WinClipboard.cs` | `IClipboardService` の Windows 実装（DIB の生データの読み書きとテキストの読み書き、変更の検出。 開く・ロック・解放の順序を単一所有し、解放漏れを作らない） |
| `EsUtil/Platform.Core/src/Native/Win/WinClipboardImage.cs` | クリップボードとの画像（`CF_DIB`）の受け渡し（読み取り・書き込み・ファイルからの書き込み。 書き込みは他アプリが使用中のとき短い間隔で再試行する） |
| `EsUtil/Platform.Core/src/Native/Win/WinClipboardDib.cs` | `CF_DIB` の内容の解釈（32 / 24 / 16 / 8 bpp・上下反転・アルファ乗算済みへの変換）と DIB の組み立て（32bpp・圧縮なし・下から上） |
| `EsUtil/Platform.Core/src/Native/Win/WinRecycleBin.cs` | ごみ箱への移動（`SHFileOperationW`。 シェルの確認・進行・エラーのダイアログを出さない） |
| `EsUtil/Platform.Core/src/Native/Win/WinKnownFolder.cs` | 既知フォルダのパス取得（`SHGetKnownFolderPath`。 `Downloads` / `OneDrive` の名前解決） |
| `EsUtil/Platform.Core/src/Native/Win/WinFileDialog.cs` | 既定のフォルダを指定できるファイルを開くダイアログ（`IFileOpenDialog` の CsWin32 生成の COM 構造体を使う） |
| `EsUtil/Platform.Core/src/Native/Win/WinTaskbar.cs` | タスク バー（プライマリ・セカンダリ）の検索と表示・非表示（撮影の間に隠し、アクティブ化せずに戻す） |
| `EsUtil/Platform.Core/src/Native/Win/WinWindowDpi.cs` | ウィンドウの DPI と表示倍率の照会（`GetDpiForWindow`） |
| `EsUtil/Platform.Core/src/Native/Win/WinWindowDrag.cs` | 枠なしウィンドウのドラッグ開始（`ReleaseCapture` と `WM_NCLBUTTONDOWN`。 ヒットテストの定数も持つ） |
| `EsUtil/Platform.Core/src/Native/Win/WinClipboardChangeDetector.cs` | クリップボードのシーケンス番号による変更検出（UI フレームワーク・タイマーに依存しない） |
| `EsUtil/Platform.Core/src/Native/Win/WinVirtualKey.cs` | `EsKey` → Win32 仮想キーコードの変換表（`RegisterHotKey` に渡す値。 対応表に無いキーは 0） |
| `EsUtil/Platform.Core/src/Native/ElementFinderResults.cs` | 要素検出の結果（`readonly record struct`） |
| `EsUtil/Platform.Core/src/NativeMethods.txt` / `NativeMethods.json` | **CsWin32 が生成する Win32 API・定数の唯一の一覧**と、その設定（**宣言を手で書かない**。 `allowMarshaling: false` で COM を構造体として生成する） |
| `EsUtil/Platform.Core/src/AssemblyAttributes.cs` | アセンブリ全体に効く属性だけを持つ（P/Invoke の探索先を `System32` に固定する `DefaultDllImportSearchPaths`。 名前空間を持たないため `src/` 直下） |
| `EsUtil/Platform.Core/src/Native/Win/Wic/WinWicFactory.cs` | WIC の COM の生成と解放・COM の起動・画素の入出力・縮小・変換・回転の補助（**宣言は CsWin32 が生成する**） |
| `EsUtil/Platform.Core/src/Native/Win/Wic/WinWicFormats.cs` | 実行環境で書き出せる形式の一覧（OS のエンコーダーを列挙し、試し書きが通った形式だけを残す）。 一覧の 1 件は**入れ子の型 `Entry`**（コンテナ GUID・名前・拡張子）である |
| `EsUtil/Platform.Core/src/Native/Win/WinCursorService.cs` | `ICursorService` の Windows 実装 |
| `EsUtil/Platform.Core/src/Native/Win/WinWindowService.cs` | `IWindowService` の Windows 実装（座標変換を含む） |
| `EsUtil/Platform.Core/src/Native/Win/WinElementFinder.cs` | `IElementFinder` の Windows 実装 |
| `EsUtil/Platform.Core/src/Native/Win/WinCursorOverrideGuard.cs` | `ICursorOverrideGuard` の Windows 実装 |
| `EsUtil/Platform.Core/src/Native/Win/WinGlobalHotKeyService.cs` | `IGlobalHotKeyService<T>` の Windows 実装 |
| `EsUtil/Platform.Core/src/Native/Win/WinSubclass.cs` | ウィンドウ プロシージャのサブクラス化の共通部分（`SUBCLASSPROC` はアンマネージド関数ポインター。 コールバックの渡し方は §7.3.1） |
| `EsUtil/Platform.Core/src/Caching/CapacityLimitedCache.cs` | 生成にコストがかかる値をキー単位で共有する容量制限付きのキャッシュ（4 つの UI 版とコントロールが使う。 **各コントロールの `Internal/` に複製を置かない**。 破棄できる値は容量超過・`Clear` で破棄する） |
| `EsUtil/Platform.Core/src/Svg/SvgIconSource.cs` ほか `src/Svg/` | SVG アイコンの読み込み元（埋め込みリソース・フォルダー・テキスト）と解析（`XDocument`）、パス データの解析、図形の画素への展開 |
| `EsUtil/Platform.Core/src/Imaging/EsImageFileExtensions.cs` | 一覧に並べる画像ファイルの拡張子の判定（保存できる形式より広い） |
| `EsUtil/Platform.Core/src/Imaging/EsImageDrawMath.cs` | 画像の配置と切り出しの純粋計算（`ComputeUniformScale` / `ComputeDestination` / `ClipToImage` / `IsSameSize`） |
| `EsUtil/Platform.Core/src/Imaging/EsImageMagnifierSampler.cs` | 拡大画像（ルーペの 1 面）を最近傍で切り出す画素計算（`Sample`） |
| `EsUtil/Platform.Core/src/Coord/ScrollMath.cs` | スクロール範囲・ビューポートサイズの純粋計算とホイール 1 段のスクロール量（`WheelScrollUnit`） |
| `EsUtil/Platform.Core/src/Coord/DpiScaler.cs` | DIP 値を物理ピクセルへ変換する純粋計算（DPI 基準値・DPI → スケーリング・ポイント換算 `ToPoint`・描画面の実測からの係数解決 `ResolveClientScale` を含む） |
| `EsUtil/Platform.Core/src/Coord/CoordTransformExtensions.cs` | 座標変換ポート未設定（null）を等価変換として解決する |
| `EsUtil/Platform.Core/src/Coord/ICoordTransform.cs` | ローカル DIP と対象座標の変換ポート（`ToSource` / `ToDip` / `SourceArea`） |
| `EsUtil/Platform.Core/src/Coord/CoordTransform.cs` | 変換ポートの具象実装（`Func` 委譲・`Identity` / `ClientToSource`）。 **原点基準の等方スケーリングの純粋計算も単一所有する**（`MultiplyPoint` / `DividePoint` は internal） |
| `EsUtil/Platform.Core/src/Geometry/EsPoint.cs` | UI フレームワーク非依存の 2 次元座標（`readonly record struct`）。 座標ラベルの文言（`Format`）と、フレームワーク対照の操作（`WithX` / `Offset` / `DistanceTo` / `NearlyEquals` / 演算子）を提供する |
| `EsUtil/Platform.Core/src/Geometry/EsSize.cs` | UI フレームワーク非依存の 2 次元サイズ（`readonly record struct`。 領域の確定判定 `HasArea` とクランプ `ClampToArea` / `ClampOffset`。 `Constrain` / `Inflate` / `Deflate` / 四則演算） |
| `EsUtil/Platform.Core/src/Geometry/EsVector.cs` | UI フレームワーク非依存の 2 次元ベクター（`readonly record struct`。 `Length` / `LengthSquared` / `Normalize` / `Dot` / `Cross` / `Min` / `Max` / `Abs` / 四則演算） |
| `EsUtil/Platform.Core/src/Geometry/EsRect.cs` | UI フレームワーク非依存の矩形（`readonly record struct`。 枠線の内側 4 辺 `ResolveInnerEdges`（配列版 `ComputeInnerEdges`）・領域内クランプ `ClampToArea`・重なり部分 `Intersect` / `Intersects`・`Union` / `CenterRect` / `Normalize`・区間の流儀 `Interval`）。 派生メソッドは座標・サイズを差し替えても `Interval` を引き継ぐ（`CenterRect` のみ引数の流儀を使う） |
| `EsUtil/Platform.Core/src/Geometry/EsPointInt.cs` | UI フレームワーク非依存の整数座標（`EsPoint` の整数版。 丸めは `FromEsPoint` が単一所有する） |
| `EsUtil/Platform.Core/src/Geometry/EsSizeInt.cs` | UI フレームワーク非依存の整数サイズ（`EsSize` の整数版。 `IsEmpty`（0 以下）と `FromEsSize`、表示用の `ToSizeText`） |
| `EsUtil/Platform.Core/src/Geometry/EsRectIntJsonConverter.cs` | `EsRectInt` の JSON の保存形式（`X` / `Y` / `Width` / `Height` のみ。 未知のプロパティは無視し、欠落は 0）の単一所有者 |
| `EsUtil/Platform.Core/src/Geometry/EsPointJsonConverter.cs` | `EsPoint` の JSON の保存形式（`X` / `Y` のみ。 未知のプロパティは無視し、欠落は 0） |
| `EsUtil/Platform.Core/src/Geometry/EsRectJsonConverter.cs` | `EsRect` の JSON の保存形式（`X` / `Y` / `Width` / `Height` のみ。 未知のプロパティは無視し、欠落は 0） |
| `EsUtil/Platform.Core/src/Imaging/DrawingColorJsonConverter.cs` | `DrawingColor` の JSON の保存形式（`#AARRGGBB`。 解釈できない場合は透明） |
| `EsUtil/Platform.Core/src/Input/HotKeyParser.cs` | ホットキーの文字列（`"Ctrl + Shift + Q"`）の解釈（修飾キー 1 つ以上・キー名は `EnumCanonical` で解決） |
| `EsUtil/Platform.Core/src/Input/DoubleClickTracker.cs` | 続けて押された位置と時刻からダブルクリックを判定する（500 ms・4 DIP。 クリック回数を返さない UI が同じ規則を書き写さない） |
| `EsUtil/Platform.Core/src/Window/EsWindowPlacementMath.cs` | ウィンドウ配置の規則と換算（復元可否・はみ出しの補正・枠の差し引き・DIP ⇔ 画面物理ピクセル）。 **OS を呼ばない** |
| `EsUtil/Platform.Core/src/Window/MonitorScalingMath.cs` | モニターの表示倍率の解決（矩形の中心を含むモニターの倍率。 **OS を呼ばない**） |
| `EsUtil/Platform.Core/src/Imaging/ImageColorMath.cs` | 画像の平均色と暗転色のアルファ合成（**OS を呼ばない**） |
| `EsUtil/Platform.Core/src/Svg/SvgIconFile.cs` | SVG の図形から複数サイズの ICO を組み立てる（画素は `SvgPathRasterizer`、PNG の符号化は `EsImageCodec.Encode`） |
| `EsUtil/Platform.Core/src/Native/Win/WinVirtualScreen.cs` | 全モニターを包含する仮想スクリーンの矩形と、モニターごとの矩形の照会（`GetSystemMetrics` / `EnumDisplayMonitors`。 ウィンドウ表示前でも安全） |
| `EsUtil/Platform.Core/src/Capture/VirtualScreenComposition.cs` | モニター単位に撮影した画像を仮想スクリーン 1 枚へ合成する（撮影の実装を問わない。 **OS を呼ばない**） |
| `EsUtil/Platform.Core/src/Geometry/EsRectInt.cs` | UI フレームワーク非依存の整数矩形（`EsRect` の整数版。 `Contains` / `Intersects` / `Intersect` / `Union` / `Center` / `FromEsRect`） |
| `EsUtil/Platform.Core/src/Geometry/EsAxis.cs` | レイアウト計算で扱う軸（`X` / `Y`）。 軸を `bool` で指定しないための列挙型 |
| `EsUtil/Platform.Core/src/Geometry/EsRounding.cs` | 小数を整数へ丸める方法（`Truncate` / `Round` / `Ceiling`）。 丸め規則を整数型の変換へ集約するための列挙型 |
| `EsUtil/Platform.Core/src/Geometry/EsRectInterval.cs` | 矩形の幅・高さが終点を含むかどうか（`HalfOpen` / `Closed`）。 ピクセル数への変換（`+1`）の判断を `EsRect` へ集約するための列挙型 |
| `EsUtil/Platform.Core/src/Geometry/EsThickness.cs` | 4 辺の厚さ（`readonly record struct`。 `EsSize` / `EsRect` の `Inflate` / `Deflate` の引数） |
| `EsUtil/Platform.Core/src/Geometry/EsRectEdges.cs` | 矩形の 4 辺の矩形を保持する固定長コンテナ（`readonly struct`。 `EsRect.ResolveInnerEdges` の戻り値） |
| `EsUtil/Platform.Core/src/Geometry/EsMath.cs` | 幾何値の近似比較（`AreClose`）と整数への丸め（`RoundToInt`）の単一所有者（internal） |
| `EsUtil/Platform.Core/src/Window/EsPlatformHandle.cs` | UI フレームワーク非依存のネイティブウィンドウ識別子（座標・寸法ではないため `Geometry` に置かない） |
| `EsUtil/Platform.Core/src/Capture/CaptureType.cs` | UI フレームワーク非依存のキャプチャ種別（全画面 / ウィンドウ選択 / 範囲選択）。 ホストではグローバルホットキーのアクション識別子としても使う |
| `EsUtil/Platform.Core/src/Capture/CaptureMethod.cs` | 画面の取得方式（GDI / Windows.Graphics.Capture）。 既定は GDI |
| `EsUtil/Platform.Core/src/Capture/WindowsGraphicsCaptureSupport.cs` | 実行中の環境で Windows.Graphics.Capture を使えるかの判定（OS の版と API の実在）。 使えない理由の文言も単一所有する |
| `EsUtil/Platform.Core/src/Native/Win/WinGraphicsCaptureService.cs` | Windows.Graphics.Capture による画面のキャプチャ（撮影できない場合は GDI へ委譲する） |
| `EsUtil/Platform.Core/src/Native/Win/CaptureServiceFactory.cs` | 設定された方式に対応する `ICaptureService` の生成（使えない方式は GDI へ落とす） |
| `EsUtil/Platform.Core/src/Common/BoundaryCatch.cs` | 境界（アプリのイベント ハンドラー・外部 I/O・描画・UI コールバック）での例外捕捉の可否の単一所有者（`catch when` フィルターへ渡す） |
| `EsUtil/Platform.Core/src/Common/CallbackList.cs` | 値型・`EventArgs` 非派生の値（`record` 等）を通知する購読の一覧（`event` を使わずヒープ確保を避ける。 通知中の購読変更に耐える） |
| `EsUtil/Platform.Core/src/Imaging/EsBitmap.cs` | **書き換え可能**な画像（`EsReadOnlyBitmap` とは**兄弟**。 BGRA8888・Premul。 外部パッケージに依存しない。 書き込みの入口（`Pixels`・`SetPixel`・`TrySetPixel`・`Clear`・`SetReadOnly`）だけが読み取り専用の型と異なる） |
| `EsUtil/Platform.Core/src/Imaging/EsReadOnlyBitmap.cs` | **読み取り専用**の画像（画素を書き換える入口を持たない。 `EsBitmap` と対称な入口を持ち、変換の向き（`FromBitmap`）だけが異なる） |
| `EsUtil/Platform.Core/src/Imaging/EsBitmapBuffer.cs` | 画素バッファの内部型（確保・借用・共有・凍結・解放と**ファイル入出力**（`LoadFromFile` / `SaveToFile`）を単一所有する。 公開しない。 2 型の実装の共有もこの型が担う） |
| `EsUtil/Platform.Core/src/Imaging/EsBitmapOperations.cs` | 画像を変更せずに新しい画像を作る操作（切り出し・縮小・減色）の内部実装（公開面は 2 型の同じ名前のメンバーであり、切り出しの手順を単一所有する。 **寸法の判断は `EsImageCodec`**、**縮小と減色の計算は WIC** が持ち、本型は画像型への受け渡しだけを行う） |
| `EsUtil/Platform.Core/src/EsImageCodec.cs` | 画像の符号化・復号と形式の窓口（**画像型に依存しない**。 画素は `ReadOnlySpan<byte>` + 寸法 + 行幅で受け渡す。 形式の対応・縮小の寸法・保存・読み込み・縮小・減色の入口であり、画像型はここへ委譲する。 **パスの読み込みは `Imaging.EsImageFile` が単一所有する**（寸法の取得と復号でファイルを 2 回読まない）。 実装は `Native.Win.Wic` と `EsBitmapOperations` が持つ） |
| `EsUtil/Platform.Core/src/Imaging/EsPixmap.cs` | 画像の一部を指す **0 コピーの読み取りビュー**（行幅を持つ。 切り出しの複製を避ける。 元の寿命に依存しない） |
| `EsUtil/Platform.Core/src/Imaging/SafeAlignedBuffer.cs` | 整列したアンマネージド バッファの所有者（`SafeHandle`。 **解放の実装を単一所有する**。 `Dispose` 忘れはファイナライザが解放する） |
| `EsUtil/Platform.Core/src/Imaging/DrawingColorExtensions.cs` | 描画色の可視判定（アルファが 0 より大きいか）の単一所有 |

## 5. 例外処理ポリシー

本プロジェクトは値型・列挙型と純粋計算で構成されます。 例外はコアの画像の引数検証（`ArgumentNullException` / `ArgumentOutOfRangeException` / `ArgumentException`）と破棄後アクセス（`ObjectDisposedException`）のみです。

## 6. ログ出力ポリシー

**本プロジェクトはログを出力しません**（`Microsoft.Extensions.Logging.Abstractions` を参照しないため `ILogger` を扱えず、ログ定義も持ちません。 規約は [`.github/ログ規約.md`](../../../.github/ログ規約.md) §3・§6 が所有します）。

失敗は**例外または戻り値**で呼び出し側へ返し、記録は呼び出し側の層が行います（[`.github/例外処理規約.md`](../../../.github/例外処理規約.md) §2・§3）。

| 失敗の種類 | 表し方 | 例 |
| --- | --- | --- |
| OS 操作の失敗（回復できない） | `Win32Exception` を投げる（日本語のメッセージに**操作と対象**を含める） | `WinCaptureService.CaptureArea` / `WinWindowService.SetBounds` / `WinGlobalHotKeyService.Initialize` |
| 能力の有無・正常な入力の変種 | `bool` の戻り値 | `WinWindowService.TrySetCaptureExclusion`（Windows 10 バージョン 2004（ビルド 19041）未満）/ `WinGlobalHotKeyService.RegisterAll`（他のアプリとの競合）/ `ICursorService.TryGetCursorScreenPoint` / `WindowsGraphicsCaptureSupport`（撮影方式を使えるか） |
| 該当なし | 空の結果 | `WinElementFinder`（見つからない） |
| 撮影方式が使えない（回復できる） | **他の方式へ委譲する** | `WinGraphicsCaptureService`（GDI へ委譲） |
| 取得できない（撮影の前提が欠ける） | `null` | `CaptureVirtualScreen`（モニターを列挙できない。 GDI / WGC とも同じ） |

## 7. 設計判断（UI 非依存の境界）

本プロジェクトの型は、UI フレームワークの型を保持しないことを境界の条件としています。

| 判断 | 内容 |
| --- | --- |
| キーとウィンドウ状態 | `Avalonia.Input.Key` / `Avalonia.Controls.WindowState` と**メンバー名を一致**させ、名前ベースの変換で相互変換する（既存の設定ファイルをそのまま読み込める） |
| 座標・寸法 | `Avalonia.Point` / `Size` / `Vector` → `EsPoint` / `EsSize` / `EsVector` へ統一し、UI 境界で 1 行変換する |
| 色 | `System.Drawing.Color`（共有フレームワーク同梱でクロスプラットフォーム。 `System.Drawing.Common` ではない）を使い、UI の色型への変換は境界で行う |
| Skia の描画プリミティブ | Skia に依存する型（描画ポートの適合・ビットマップの相互変換・テキスト測定）は、Skia を使用する上位層が単一所有する |
| 描画の契約 | 描画計画を担う上位の層が単一所有する（本プロジェクトは参照される側であり、それらを参照しない） |
| ロガー | 本プロジェクトはロガーを扱わない（外部パッケージを参照しない）。 ログの取得と記録は呼び出し側の層が所有する |

### 7.1 ファイル入出力の実装方式

画像のファイル入出力（画像型の `Save` / `Load`）は **OS の WIC（`windowscodecs.dll` の COM）を直接呼びます**。 外部パッケージを参照せず、**プロセス全体に及ぶ副作用も持ちません**（所要の実測値は [`Result_Measurement.md`](Result_Measurement.md) が単一所有します）。

| 項目 | 内容 |
| --- | --- |
| 初期化 | 初回に `CoInitializeEx` と `CoCreateInstance`（`CLSID_WICImagingFactory`）を 1 回だけ呼ぶ。 **スレッドは増えない**（GDI+ の `GdiplusStartup` が起こす表示設定の通知スレッドに相当するものが無い） |
| 既に COM が初期化済みのプロセス | `CoInitializeEx` は `RPC_E_CHANGED_MODE`（`0x80010106`）を返すが、**成功として続行する**（実測で問題なく動作した） |
| Native AOT | **`[ComImport]` と `Marshal.GetObjectForIUnknown` は使えない**（実測: `NotSupportedException: COM Interop requires ComWrapper instance registered for marshalling.`）。 **`[GeneratedComInterface]` も vtable の位置を宣言順で決めるため取り違えやすい**（実測: 生成時は動くが、手書きの宣言は位置がずれて `0xC0000005` で落ちた）。 そのため **CsWin32 が `wincodec.h` から生成した型（関数ポインター）を使う**（`allowMarshaling: false` が必要。 実行時マーシャリングを使わない） |
| COM の解放 | **`Marshal.ReleaseComObject` / `Marshal.FinalReleaseComObject` は使えない**（実測: `NotSupportedException: COM Interop is not supported on this platform.`）。 生成された `Release()` を `try/finally` で**明示的に呼ぶ**。 **WIC にファイルを開かせない**（解放までファイルが開いたままになるため。 メモリ ストリームを使い、ファイルは `System.IO.File` が開いて閉じる） |
| エンコーダーのキャッシュ | **`WICBitmapEncoderNoCache`（2）を使う**（実測: メモリ ストリームでは `WICBitmapEncoderCacheInMemory`（0）も `WICBitmapEncoderCacheTempFile`（1）も `WINCODEC_ERR_UNSUPPORTEDOPERATION` = `0x88982F81` で初期化に失敗した） |
| EXIF の向き | デコードしたフレームの `/app1/ifd/{ushort=274}`（無ければ `/ifd/...`・`/...`）を読み、**`IWICBitmapFlipRotator` で回転してから縮小する**（縮小してから回転すると丸め誤差の入り方が変わり、WinUI 3 版の `ExifOrientationMode.RespectExifOrientation` と画素が一致しない）。 **読みに行く前に `IWICMetadataQueryReader::GetEnumerator` で先頭の階層（`/app1` など）を確かめる**（無い名前を読むと WIC が `WINCODEC_ERR_PROPERTYNOTFOUND` = `0x88982F40` を返し、生成されたラッパーが例外を投げるため。 実測: PNG の読み込みで例外 0 件） |
| 戻される画素形式 | アルファ乗算済みの BGRA（`GUID_WICPixelFormat32bppPBGRA`）を要求しても、**エンコーダーは別の形式を返す**（実測: PNG / TIFF / DDS はアルファ乗算なしの BGRA、JPEG は 24bpp の BGR、HEIF は 32bpp の BGR、JPEG XL は RGBA。 BMP だけが要求どおり）。 返された形式に合わせて並びを直してから書く |
| 書き込み時の並びの変換 | **自前で行う**（画素の複製を 1 パスで済ませるため）。 変換器（`IWICFormatConverter`）を使うこともできる（`CreateBitmapFromMemory` で画素の源を作る。 CsWin32 の生成物では Native AOT でも動作することを実測）が、その場合は 1 枚分の `IWICBitmap` が余計に要る |

**外部パッケージ（`System.Drawing.Common` 等）は参照しません**。 WIC は OS の一部であるため、配布物も追加も要りません。 形式の網羅性は [`SPEC_API.md`](SPEC_API.md) の該当節が持ちます。

### 7.2 コア型の命名

コア型には **`Es`（`EsUtil` の略）接頭辞**を付けます（`EsKey` / `EsPoint` / `EsSize` / `EsVector` / `EsRect` / `EsPointInt` / `EsSizeInt` / `EsRectInt` / `EsAxis` / `EsPlatformHandle` / `EsWindowState` / `EsBitmap`）。 **整数版の型は `Es` + 型名 + `Int`** とします。

規則（付ける理由・整数版の扱い）は [`.github/命名規約.md`](../../../.github/命名規約.md) が単一所有します。

### 7.3 Win32 API の宣言と WndProc のサブクラス化

**Win32 API の宣言は手で書きません**。 使う API は `src/NativeMethods.txt` に列挙し、**CsWin32（ソース生成）が `PInvoke` として生成**します（`Microsoft.Windows.CsWin32` は `PrivateAssets="all"` で参照し、**配布物へは入りません**）。 **`Win*` 実装は `PInvoke` を直接呼びます**（宣言を包む中間クラスを持たない。 メッセージ番号・スタイル値などのマクロも CsWin32 が生成する）。

| 項目 | 内容 |
| --- | --- |
| アーキテクチャ固有の API | `SetWindowLongPtrW` は **`NativeMethods.txt` へ `SetWindowLongPtrW` と書くだけでは生成できない**（実測: `SetWindowLongPtr` は存在せず、`SetWindowLongPtrW` は `PInvoke005`「AnyCPU 不可」）。 csproj の `<CsWin32PlatformTarget>x64</CsWin32PlatformTarget>` で `PInvoke.SetWindowLongPtr`（`nint`）が生成される（本ライブラリは IL（AnyCPU）であり、x64 / arm64 のどちらのプロセスでも動く。 生成するのは 64 ビット共通の宣言だけに固定する） |
| 手書きが残る唯一の箇所 | **`d3d11.dll` の 2 件（`D3D11CreateDevice` / `CreateDirect3D11DeviceFromDXGIDevice`）だけ**（メタデータに DLL が無いため。 §7.3.2）。 それ以外の Win32 / COM は CsWin32 が生成する（§7.3.1） |
| `CA1416` | **抑止しない**。 下限は対象フレームワーク（`net10.0-windows10.0.17763.0`）が宣言する。 **版なしの `"windows"` は下限を満たさず警告になる** |
| `LibraryImport` の引数 | CsWin32 の列挙型を引数に取る `LibraryImport` は `SYSLIB1051` で拒否される。 手書きする 2 件（§7.3.2）の引数は `IntPtr` / `int` / `uint` で受ける |
| サブクラス化 | **`SetWindowSubclass` / `DefSubclassProc` / `RemoveWindowSubclass`（comctl32）を使う**。 `SetWindowLongPtr(GWLP_WNDPROC)` は元のプロシージャを自前で保存・復元する必要があり、他のサブクラス化（ビジュアル スタイル等）と共存できない |
| comctl32 v6 の要否 | **実測: アクティベーション コンテキスト（comctl32 v6）が無いプロセスでも動作する**（`SetWindowSubclass` が TRUE を返し、サブクラス プロシージャが実際に呼ばれた）。 そのためライブラリ側でマニフェストを要求しない |
| コールバックの保持 | サブクラス プロシージャは**静的な `[UnmanagedCallersOnly]` の関数ポインター 1 本**（`WinSubclass.Procedure`）に集約し、インスタンスは `dwRefData` の文脈（`GCHandle`）で渡す（メッセージごとにデリゲートを作らない。 同上の理由で使用後に解放する）。 識別値（`uIdSubclass`）は **`WinSubclass.NextId()` が採番するプロセス全体の連番**にする（登録キーは「プロシージャと識別値の組」であり、プロシージャを全コンポーネントで共有するため、クラス内の連番では同じウィンドウへの登録が衝突する） |
| 解除 | 明示的な破棄（`Dispose`）に加え、**`WM_NCDESTROY` でも解除する**（解除しないと comctl32 がサブクラス プロシージャへの参照を保持し続ける）。 解除と同時に**文脈（`GCHandle`）を解放する**（解放しないとインスタンスが回収されない） |

#### 7.3.1 COM を生ポインターで扱う設定

**`NativeMethods.json` へ `"allowMarshaling": false` を必ず指定します**（`EsUtil/Platform.Core/src/NativeMethods.json`）。 既定の `true` では COM インターフェイスが**マネージド クラス**として生成され、生ポインターで扱えません（Native AOT では `NotSupportedException` になります）。

この設定の代償として、次の制約がコード全体に及ぶため、**COM とコールバックは次の形で書きます**。

| 項目 | 制約 | 書き方 |
| --- | --- | --- |
| `string` を受け取る補助 | 生成されない | `PCWSTR` / `Span<char>` を使う |
| デリゲートを受け取る補助 | 生成されない | `delegate* unmanaged[Stdcall]<...>` を使う |
| コールバック（`WNDENUMPROC` / `MONITORENUMPROC` / `SUBCLASSPROC`） | **関数ポインター型**になる | `[UnmanagedCallersOnly]` を付けた**静的メソッド**を渡し、インスタンスは文脈（`GCHandle`）で渡す（`WinSubclass` が代表例） |
| COM の生成・解放 | 生ポインター | `PInvoke.CoCreateInstance(..., out IWICImagingFactory* factory)` と `Release()` を `try/finally` で呼ぶ（`WinWicFactory`） |

- **設定は API 単位で切り替えられません**（行へ `CoCreateInstance(allowMarshaling=false)` のように書くと `PInvoke001` で拒否される）。 設定は 1 プロジェクトに 1 つのため、**プロジェクト全体の方針として選びます**。
- **`[ComImport]` も `[GeneratedComInterface]` も使いません**。 `[ComImport]` は Native AOT で `NotSupportedException` になります。 `[GeneratedComInterface]` は動きますが、**vtable の位置を宣言順で決める**ため、使わないメソッドを位置合わせで並べる必要があり、**取り違えると `0xC0000005` になります**。 CsWin32 の生成物は**関数ポインターの表**を持つため、この誤りを構造的に防ぎます。

#### 7.3.2 D3D11 の 2 件だけを手書きする理由

**`d3d11.dll` は Win32 メタデータに含まれない**ため、CsWin32 では生成できません。 この 2 件（`D3D11CreateDevice` / `CreateDirect3D11DeviceFromDXGIDevice`）だけを `EsUtil/Platform.Core/src/Native/Win/WinGraphicsCaptureService.cs` が `[LibraryImport]` で宣言します。

| 方法 | 実測結果 | 判定 |
| --- | --- | --- |
| **`[LibraryImport]`**（ソース生成） | 0x00000000 で成功。 `partial` な型が要る（`SYSLIB1050`） | **採用**。 宣言が型付きで残り（IntelliSense・XML doc・引数検査）、マーシャリングもソース生成される |
| `[DllImport]`（実行時マーシャリング） | 動作はするが、**`EntryPoint` を省くとメソッド名で探して `EntryPointNotFoundException`**。 実行時マーシャリングは AOT で制限がある | 使わない（AOT 互換を保証できない） |
| `NativeLibrary.GetExport` + **関数ポインター** | 0x00000000 で成功（`delegate* unmanaged[Stdcall]<...>`） | 可能だが**宣言が型として残らない**（IntelliSense・XML doc・引数検査が無い）。 引数がすべて blittable な場合だけ使える |

- **`SYSLIB1054`（`DllImport` を使うなという指摘）は .NET 10 + `IsAotCompatible` では出ません**。 それでも **AOT 互換のため `[LibraryImport]`** を使います（`DllImport` は実行時マーシャリングに依存する）。
- **引数は blittable な型で受けます**（`IntPtr` / `int` / `uint`）。 CsWin32 の列挙型を引数に取る `[LibraryImport]` は `SYSLIB1051` で拒否されるためです。
- **この 2 件以外に手書きの宣言はありません**。 増やすときは、CsWin32 で生成できない理由（DLL がメタデータに無い等）を確かめてから足します。

### 7.4 ルート名前空間に置くのは窓口だけにする

`src/` 直下には**機能の窓口**（`EsInput` / `EsWindow` / `EsCapture` / `EsErrors` / `EsCallbacks`）とアセンブリ属性だけを置きます。 機能の型（`EsKey` / `EsKeyExtensions` / `HotKeyModifiers` / `HotKeySetting` / `EsPlatformHandle` / `EsWindowState` / `CaptureType` / `BoundaryCatch` / `CallbackList<T>` / `EnumCanonical`）は機能フォルダ（`Input` / `Window` / `Capture` / `Common`）が持ちます（§4 の構成、公開面は [`SPEC_API.md`](SPEC_API.md) §1・§2.38）。 これにより、ルート名前空間の型名から「どの機能の型か」を読めます。

**`using` の扱い**: `using` は名前空間単位であるため、**型を名指しする利用側は機能の名前空間を 1 行 `using` する**必要があります（グローバル using は使いません）。 解釈・正規化・生成という**操作**は窓口で足りるため、呼び出し側は窓口へ寄せます。

窓口は**実装を持ちません**（判断の所有者を 2 つにしないため、機能の型へ委譲します）。 配置の規則は [`.github/命名規約.md`](../../../.github/命名規約.md) が単一所有します。

## 8. 依存の判定基準（本プロジェクトの存在理由）

本プロジェクトは**「このソリューション以外でもそのまま使える型」**だけを置きます（`Native/` 配下だけが例外です）。 判定は依存で機械的に行います。

| 基準 | 内容 |
| --- | --- |
| **外部 PackageReference なし** | `.NET 標準ライブラリ`（`System.*`）と **Microsoft 公式パッケージ**（`Microsoft.*`）は許容する。 それ以外の外部パッケージは**参照しない**（`.NET` 以外は Microsoft 公式のみ） |
| **UI フレームワーク非依存** | Avalonia / MewUI / WinUI / WinForms を参照しない |
| **ソリューション固有の概念を持たない** | 特定のアプリ・コントロールに固有の型は置かない（そのような型は各コントロールの層へ置く） |
| **OS 依存なし** | Win32 P/Invoke を含まない（`Native/` 配下の責務） |

**`Native/` 配下は上記の「可搬性」の基準から除外します**（Windows 限定の実装を、抽象と同じ場所で保守するための例外です）。 **Win32 の P/Invoke（`user32` / `gdi32` / `dwmapi` / `kernel32`）と OS 標準のコーデック（WIC）は `Native/` 配下だけが持ちます**（外部パッケージは参照しません）。

**画像のファイル入出力（`EsBitmap.Save` / `EsReadOnlyBitmap.Save` / `EsReadOnlyBitmap.Load` / `EsBitmap.Load`）は Windows 専用のメンバーです**（画像型のメンバーであり、実体は `EsImageCodec` と `EsUtil/Platform.Core/src/Native/Win` の `WinWicImageCodec` が担います）。 型そのものは可搬であり、これらのメンバーだけが `SupportedOSPlatform("windows")` で限定されます（非 Windows では `DllNotFoundException`。 判断の詳細は §7.1）。

**Skia に依存する型（描画ポートの適合・ビットマップの相互変換・テキスト測定）は、Skia を使用する上位層が単一所有します**。
