# EsUtil.Platform.Core API リファレンス

UI フレームワーク非依存の共有ライブラリが提供する公開 API のリファレンスです。 使い方（概要・クイックスタート・カスタマイズ）は [`../README.md`](../README.md)、アーキテクチャと設計判断は [`SPEC_System.md`](SPEC_System.md) を参照してください。

## 目次 <!-- omit from toc -->

- [1. 名前空間と型](#1-名前空間と型)
- [2. 公開 API](#2-公開-api)
  - [2.1 `EsKey`（enum）](#21-eskeyenum)
  - [2.2 `EnumCanonical`（static class）](#22-enumcanonicalstatic-class)
  - [2.3 `EsKeyExtensions`（static class）](#23-eskeyextensionsstatic-class)
  - [2.4 `EsWindowState`（enum）](#24-eswindowstateenum)
  - [2.5 `CaptureType`（enum）](#25-capturetypeenum)
  - [2.6 `HotKeyModifiers`（`[Flags]` enum）](#26-hotkeymodifiersflags-enum)
  - [2.7 `HotKeySetting`（record）](#27-hotkeysettingrecord)
  - [2.8 `Coord.ScrollMath`（static class）](#28-coordscrollmathstatic-class)
  - [2.9 `Coord.DpiScaler`（static class）](#29-coorddpiscalerstatic-class)
  - [2.10 `Geometry.EsAxis`（enum）](#210-geometryesaxisenum)
  - [2.11 `Geometry.EsRounding`（enum）](#211-geometryesroundingenum)
  - [2.12 `Geometry.EsRectInterval`（enum）](#212-geometryesrectintervalenum)
  - [2.13 `Imaging.DrawingColorExtensions`（static class）](#213-imagingdrawingcolorextensionsstatic-class)
  - [2.14 `Geometry.EsPoint`（readonly record struct）](#214-geometryespointreadonly-record-struct)
  - [2.15 `Geometry.EsSize` / `Geometry.EsVector` / `Geometry.EsRect`（readonly record struct）](#215-geometryessize--geometryesvector--geometryesrectreadonly-record-struct)
  - [2.16 `Geometry.EsPointInt` / `Geometry.EsSizeInt` / `Geometry.EsRectInt`（readonly record struct）](#216-geometryespointint--geometryessizeint--geometryesrectintreadonly-record-struct)
  - [2.17 `Geometry.EsThickness`（readonly record struct）](#217-geometryesthicknessreadonly-record-struct)
  - [2.18 `Geometry.EsRectEdges`（readonly struct）](#218-geometryesrectedgesreadonly-struct)
  - [2.19 各フレームワークの操作との対照](#219-各フレームワークの操作との対照)
  - [2.20 `EsPlatformHandle`（readonly record struct）](#220-esplatformhandlereadonly-record-struct)
  - [2.21 `Native.ICaptureService`（interface）](#221-nativeicaptureserviceinterface)
  - [2.22 `Native.ICursorService`（interface）](#222-nativeicursorserviceinterface)
  - [2.23 `Native.IWindowService`（interface）](#223-nativeiwindowserviceinterface)
  - [2.24 `Native.IElementFinder`（interface）](#224-nativeielementfinderinterface)
  - [2.25 `Native.ICursorOverrideGuard`（interface : IDisposable）](#225-nativeicursoroverrideguardinterface--idisposable)
  - [2.26 `Native.IGlobalHotKeyService<T>`（interface : IDisposable）](#226-nativeiglobalhotkeyservicetinterface--idisposable)
  - [2.27 `Native.IClipboardService`（interface）](#227-nativeiclipboardserviceinterface)
  - [2.28 `Native.IMonitorDpi`（interface）](#228-nativeimonitordpiinterface)
  - [2.29 `Native.IWindowFrameMetrics`（interface）](#229-nativeiwindowframemetricsinterface)
  - [2.30 `Native.IDialogService`（interface）](#230-nativeidialogserviceinterface)
  - [2.31 `Native.EsDialogButton`（readonly record struct）](#231-nativeesdialogbuttonreadonly-record-struct)
  - [2.32 `Native.EsDialogResult`（enum）](#232-nativeesdialogresultenum)
  - [2.33 `Native.ElementFinderResults`（readonly record struct）](#233-nativeelementfinderresultsreadonly-record-struct)
  - [2.34 `Native.Win.*`（Windows 実装）](#234-nativewinwindows-実装)
  - [2.35 `Coord.ICoordTransform`（interface）](#235-coordicoordtransforminterface)
  - [2.36 `Coord.CoordTransform`（sealed class : ICoordTransform）](#236-coordcoordtransformsealed-class--icoordtransform)
  - [2.37 `Imaging.EsReadOnlyBitmap`（sealed class : IDisposable） / `Imaging.EsBitmap`（sealed class : IDisposable） / `Imaging.EsPixmap`（sealed class : IDisposable）](#237-imagingesreadonlybitmapsealed-class--idisposable--imagingesbitmapsealed-class--idisposable--imagingespixmapsealed-class--idisposable)
  - [2.38 画像のファイル入出力（`Save` / `Load`）](#238-画像のファイル入出力save--load)
  - [2.39 画像型の設計上の判断（兄弟と借用を選んだ理由）](#239-画像型の設計上の判断兄弟と借用を選んだ理由)
  - [2.40 `Native.Win.SystemWindowCommands`（静的クラス）](#240-nativewinsystemwindowcommands静的クラス)
  - [2.41 `Caching.CapacityLimitedCache<TKey, TValue>`（sealed class）](#241-cachingcapacitylimitedcachetkey-tvaluesealed-class)
  - [2.42 `Svg.SvgIconSource`（sealed class） / `Svg.SvgIcon`（record struct）](#242-svgsvgiconsourcesealed-class--svgsvgiconrecord-struct)
  - [2.43 `Imaging.EsImageFileExtensions`（static class）](#243-imagingesimagefileextensionsstatic-class)
  - [2.44 `EsImageCodec`（static class）](#244-esimagecodecstatic-class)
  - [2.45 機能の窓口](#245-機能の窓口)
  - [2.46 `Input.HotKeyParser`（static class）](#246-inputhotkeyparserstatic-class)
  - [2.47 `Window.EsWindowPlacementMath`（static class）](#247-windoweswindowplacementmathstatic-class)
  - [2.48 `Geometry.EsRectIntJsonConverter`（sealed class : `JsonConverter<EsRectInt>`）](#248-geometryesrectintjsonconvertersealed-class--jsonconverteresrectint)
  - [2.49 `Native.Win.WinVirtualScreen`（static class）](#249-nativewinwinvirtualscreenstatic-class)
  - [2.50 `Palette`（色名と色文字列）](#250-palette色名と色文字列)
  - [2.51 `Native.Win.WinClipboard`（sealed class : IClipboardService）](#251-nativewinwinclipboardsealed-class--iclipboardservice)
  - [2.52 `Imaging.EsImageFile`（sealed class : `IDisposable`）](#252-imagingesimagefilesealed-class--idisposable)
  - [2.53 `Common.NumberText`（static class）](#253-commonnumbertextstatic-class)
  - [2.54 `Native.IUserPreferenceService`（interface）](#254-nativeiuserpreferenceserviceinterface)
  - [2.55 `Native.Win.WinUserPreferenceService`（sealed class : `IUserPreferenceService`）](#255-nativewinwinuserpreferenceservicesealed-class--iuserpreferenceservice)
  - [2.56 `Native.Win.WinTaskDialog`（static class）](#256-nativewinwintaskdialogstatic-class)
  - [2.57 `Native.Win.WinDialogService`（sealed class : IDialogService）](#257-nativewinwindialogservicesealed-class--idialogservice)
  - [2.58 `Native.Win.WinProcessDpi`（static class）](#258-nativewinwinprocessdpistatic-class)
  - [2.59 `Capture.CaptureMethod`（enum）](#259-capturecapturemethodenum)
  - [2.60 `Capture.WindowsGraphicsCaptureSupport`（static class）](#260-capturewindowsgraphicscapturesupportstatic-class)
  - [2.61 `Native.Win.WinGraphicsCaptureService`（sealed class : `ICaptureService`）](#261-nativewinwingraphicscaptureservicesealed-class--icaptureservice)
  - [2.62 `Native.Win.CaptureServiceFactory`（static class）](#262-nativewincaptureservicefactorystatic-class)
  - [2.63 `Native.Win.WinMonitorWorkArea`（static class）](#263-nativewinwinmonitorworkareastatic-class)
  - [2.64 `Input.DoubleClickTracker`（sealed class）](#264-inputdoubleclicktrackersealed-class)
  - [2.65 `Ocr.*`（文字認識の抽象）](#265-ocr文字認識の抽象)
  - [2.66 `Native.Win.WinOcrTextRecognizer`（sealed class : `IOcrEngine`）](#266-nativewinwinocrtextrecognizersealed-class--iocrengine)
  - [2.67 保存形式の JSON コンバーター](#267-保存形式の-json-コンバーター)
  - [2.68 `Imaging.EsImageDrawMath`（static class）](#268-imagingesimagedrawmathstatic-class)
  - [2.69 `Imaging.EsImageMagnifierSampler`（static class）](#269-imagingesimagemagnifiersamplerstatic-class)
  - [2.70 `Native.Win.WinClipboardImage`（static class）](#270-nativewinwinclipboardimagestatic-class)
  - [2.71 `Native.Win.WinRecycleBin`（static class）](#271-nativewinwinrecyclebinstatic-class)
  - [2.72 `Native.Win.WinKnownFolder`（static class）](#272-nativewinwinknownfolderstatic-class)
  - [2.73 `Native.Win.WinFileDialog`（static class）](#273-nativewinwinfiledialogstatic-class)
  - [2.74 `Native.Win.WinTaskbar`（static class）](#274-nativewinwintaskbarstatic-class)
  - [2.75 `Native.Win.WinWindowDpi`（static class）](#275-nativewinwinwindowdpistatic-class)
  - [2.76 `Native.Win.WinWindowDrag`（static class）](#276-nativewinwinwindowdragstatic-class)
  - [2.77 `Native.Win.WinClipboardChangeDetector`（sealed class）](#277-nativewinwinclipboardchangedetectorsealed-class)
  - [2.78 `Imaging.ImageColorMath`（static class）](#278-imagingimagecolormathstatic-class)
  - [2.79 `Window.MonitorScalingMath`（static class）](#279-windowmonitorscalingmathstatic-class)
  - [2.80 `Svg.SvgIconFile`（static class）](#280-svgsvgiconfilestatic-class)
  - [2.81 `Common.DebounceTimer`（sealed class : IDisposable）](#281-commondebouncetimersealed-class--idisposable)
  - [2.82 `Native.NeverHideCursorService`（sealed class : ICursorService）](#282-nativeneverhidecursorservicesealed-class--icursorservice)
  - [2.83 `Native.IClipboardChangeMonitor`（interface : IDisposable）](#283-nativeiclipboardchangemonitorinterface--idisposable)
  - [2.84 `Native.Win.PollingClipboardChangeMonitor`（sealed class : IClipboardChangeMonitor）](#284-nativewinpollingclipboardchangemonitorsealed-class--iclipboardchangemonitor)
  - [2.85 `Native.Win.WinTaskbarScope`（sealed class : IDisposable）](#285-nativewinwintaskbarscopesealed-class--idisposable)
  - [2.86 `EsCapture.AwaitVirtualScreenAsync`（static method）](#286-escaptureawaitvirtualscreenasyncstatic-method)
  - [2.87 `Capture.CaptureOwnerScope` / `Capture.ICaptureOwnerWindow`](#287-capturecaptureownerscope--captureicaptureownerwindow)
  - [2.88 `Common.TextNormalization`（static class）](#288-commontextnormalizationstatic-class)
  - [2.89 `Imaging.BmpStreamBuilder`（static class）](#289-imagingbmpstreambuilderstatic-class)
- [3. 使用例](#3-使用例)
  - [3.1 幾何と座標変換](#31-幾何と座標変換)
  - [3.2 OS サービスの注入（上位のアプリ）](#32-os-サービスの注入上位のアプリ)
  - [3.3 ログの取得と記録](#33-ログの取得と記録)
  - [3.4 ピクセルコンテナ](#34-ピクセルコンテナ)
- [4. 制限事項](#4-制限事項)

## 1. 名前空間と型

| 名前空間 | 型 | 用途 |
| --- | --- | --- |
| `EsUtil.Platform.Core` | `EsInput` / `EsWindow` / `EsCapture` / `EsColor` / `EsErrors` / `EsCallbacks` / `EsImageCodec` | 機能フォルダの窓口（利用側が `using EsUtil.Platform.Core;` だけで解釈・正規化・生成を行えるようにする。 実装は持たず機能の型へ委譲する） |
| `.Input` | `EsKey` / `EsKeyExtensions` / `HotKeyModifiers` / `HotKeySetting` / `HotKeyParser` / `DoubleClickTracker` | キーとホットキー（正規化・文字列の解釈を含む）と、クリック回数を返さない UI 向けのダブルクリックの判定 |
| `.Window` | `EsPlatformHandle` / `EsWindowState` / `EsWindowPlacementMath` | ネイティブ ハンドル・表示状態・ウィンドウ配置の規則（復元可否・はみ出しの補正・DIP ⇔ 物理ピクセル） |
| `.Capture` | `CaptureType` / `CaptureMethod` / `WindowsGraphicsCaptureSupport` / `CaptureOwnerScope` / `ICaptureOwnerWindow` | キャプチャ種別・画面の取得方式・Windows.Graphics.Capture を実行中の環境で使えるかの判定・オーナーウィンドウの退避と復帰 |
| `.Common` | `BoundaryCatch` / `CallbackList<T>` / `DebounceTimer` / `EnumCanonical` / `NumberText` / `TextNormalization` | 機能に閉じない小さな基盤（境界の判定・購読の一覧・連続要求の遅延実行・別名を持つ列挙の解決・数値の自然な表記・改行表記の正規化） |
| `.Geometry` | `EsPoint` / `EsSize` / `EsVector` / `EsRect` とその整数版、`EsThickness` / `EsRounding` / `EsRectInterval` / `EsAxis` / `EsRectIntJsonConverter` / `EsPointJsonConverter` / `EsRectJsonConverter` | DIP 相当の幾何値型と領域の規則、幾何値の JSON の保存形式 |
| `.Coord` | `ICoordTransform` / `CoordTransform` / `ScrollMath` / `DpiScaler` / `CoordTransformExtensions` | 座標系の変換ポートとスクロール・DPI・ポイント換算の純粋計算（OS を呼ばない） |
| `.Imaging` | `EsReadOnlyBitmap` / `EsBitmap` / `EsPixmap` / `BmpStreamBuilder` / `DrawingColorExtensions` / `EsImageSaveOptions` / `EsImageFileFormat` / `EsImageScalingMode` / `EsDitherMode` / `EsImageFileExtensions` / `EsImageDrawMath` / `EsImageMagnifierSampler` / `DrawingColorJsonConverter` | 読み取り専用・書き換え可能な画像と 0 コピーのビュー、無圧縮 BMP のバイト列、保存の指定、縮小と減色の品質、描画色の判定と JSON の保存形式、画像の配置と切り出しの計算、拡大画像の画素の切り出し、一覧に並べる画像の拡張子の判定 |
| `.Palette` | `ColorNames` / `ColorEntry` / `ColorString` / `ColorValidation` / `ColorValidationState` / `ColorSortMode` / `ColorTextFormat` | 色名（Windows 標準）の表と色名 ⇔ 色の相互参照、色文字列（色名・16 進・不透明度 %）の解析と整形、入力の妥当性、一覧の並び順、入力欄の表記 |
| `.Ocr` | `ITextRecognizer` / `IOcrEngine` / `OcrAvailabilityCache` / `TextRecognitionAvailability` / `TextRecognitionLanguage` / `TextRecognitionResult` / `TextRecognitionLine` / `TextRecognitionWord` | 文字認識の抽象（利用できる言語・長辺の上限・結果の単語と位置）。 エンジン固有の識別名・表示名・再測定と可用性キャッシュも持つ。 位置は画像ピクセル |
| `.Native`（カーソル・クリップボード） | `ICursorService` / `NeverHideCursorService` / `IClipboardService` / `IClipboardChangeMonitor` / `ICursorClipper` | OS サービスの抽象と、カーソルを動かさず隠さないラップ・クリップボード変更監視の抽象。 実装は `Native.Win.*` |
| `.Caching` | `CapacityLimitedCache<TKey, TValue>` | 生成にコストがかかる値をキー単位で共有する容量制限付きのキャッシュ（汎用の単一所有者。 UI コントロールは複製せず本型を使う） |
| `.Svg` | `SvgIconSource` / `SvgIcon` / `SvgPathParser` / `SvgPathFigure` / `SvgPathSegment` / `SvgPathRasterizer` | SVG アイコンの読み込み元・解析結果・パス データの解析・図形の画素への展開 |
| `.Native.Win.Wic` | `WinWicFactory`（COM の生成・解放・画素の入出力）/ `WinWicFormats`（OS のエンコーダーから作る形式の一覧）/ `WinWicImageCodec`（符号化・復号） | WIC（windowscodecs）の実装 |
| `.Native.Win` | `WinCaptureService` / `WinGraphicsCaptureService` / `CaptureServiceFactory` / `WinCursorService` / `PollingClipboardChangeMonitor` / `WinWindowService` / `WinElementFinder` / `WinCursorOverrideGuard` / `WinGlobalHotKeyService<T>` / `WinClipboard` / `WinClipboardImage` / `WinRecycleBin` / `WinKnownFolder` / `WinFileDialog` / `WinMonitorDpi` / `WinMonitorWorkArea` / `WinWindowFrame` / `WinDialogService` / `WinTaskDialog` / `WinMessageBox` / `WinVirtualScreen` / `WinAppUserModelId` / `WinVirtualKey` / `WinUserPreferenceService` / `WinProcessDpi` / `WinOcrTextRecognizer` / `WinTaskbarScope` / `SystemWindowCommands` / `WinSystemMenu` | 上記抽象の Windows 実装（ホストが生成して注入する）と、ウィンドウの標準メニューから実行する操作・起動前の案内 UI・状態を持たない補助（静的クラス） |

可視性は public のみを記載します（`internal` は [`SPEC_System.md`](SPEC_System.md) の可視性ポリシーを参照）。

## 2. 公開 API

公開型を 1 型 1 節で記載します。 型名の接頭辞は名前空間を表します（`Coord.` / `Geometry.` / `Imaging.` / `Native.` / `Input.` / `Window.` / `Capture.` / `Common.` を省略した型はルート名前空間）。
ルート名前空間（`EsUtil.Platform.Core`）は**機能の窓口だけ**を持ちます。 型そのものを名指しする利用側は、その機能の名前空間を `using` します（例: `using EsUtil.Platform.Core.Input;`）。

### 2.1 `EsKey`（enum）

UI フレームワーク非依存のキー識別子。 **メンバー集合と名前は `Avalonia.Input.Key` と完全に一致**し、ホットキー設定の文字列表現・JSON シリアライズ（`JsonStringEnumConverter` 使用時）の互換性を保ちます。

- **他のキー体系とは上位互換の関係**です。 `System.Windows.Input.Key`（.NET / WPF）と `Aprillz.MewUI.Key` は本型の**部分集合**です。
- `Windows.System.VirtualKey`（WinUI 3 が使う WinRT 射影）は**名前が別体系**で、記号キー（`Oem*`）とメディア キー（`Volume*` / `Media*` / `Launch*`）を持たず、キー以外（マウス ボタン・ゲームパッド）が混在するため、本型の基盤にはしません。
- **Avalonia 側には同じ値を持つ別名があります**（`Return` / `Enter`、`CapsLock` / `Capital`、`OemTilde` / `Oem3` 等）。 本型は値の指定が無い（連番）ため**重複を持ちません**。 別名の同一性は保てないため、**変換の契約は「キーの値が保たれる」**とします（**代表名へ正規化**され、どの名前が代表かは .NET が保証しません）。 なお順方向（本型 → Avalonia）では 2 つの別名が**同じ値へ衝突**するため、Avalonia 側から元の名前は復元できません。
- **各 UI 実装は自身のキー型との相互変換を Interop 層で提供**します（名前ベース。 未定義値は `None`）。 Win32 の仮想キーコードへの変換は `Native.Win.WinVirtualKey.KeyToWin32VirtualKey` が単一所有します（未対応のキーは `0` = 登録できない値）。
- **`Avalonia.Input.Key` への追随は往復テストが強制**します（実装側の Interop テスト。 双方向の名前集合一致・往復・未定義値）。

### 2.2 `EnumCanonical`（static class）

同じ値を持つ別名（重複値）を許す列挙型の「代表名」による解決を提供します。 列挙型が同じ値を持つ複数の名前を持つ場合、.NET は「値から名前を引くときにどれを返すか」を保証しないため（`Avalonia.Input.Key` には同じ値を持つ別名がある）、フレームワークをまたぐ写像は**名前で解決して正規化された結果を使う**方針をここへ単一所有します。

| メンバー | 説明 |
| --- | --- |
| `TryParse<TSource, TTarget>(TSource source, out TTarget target)` → `bool` | 別名を持つ可能性のある列挙値を、**代表名**で別の列挙型へ解決する（未定義値と名前が一致しない値は false。 同じ値の別名は同じ結果へ正規化される） |
| `TryParse<TTarget>(string name, out TTarget target)` → `bool` | 名前から列挙値を解決する（数値文字列は拒否し、**失敗時は `target` を `default` に戻す**） |

- **未定義値の検出は `Enum.IsDefined` が担う**（`Enum.TryParse` は数値文字列を受理するため、名前解決の成否だけでは検出できない）。
- 各 UI 実装の Interop 層は本クラスを使う（同じ手順を各所に書かない）。 文字列の解釈を伴う窓口（`EsInput.TryParseKey` / `EsWindow.TryParseState` / `EsCapture.TryParseType`）は本クラスへ委譲する。

### 2.3 `EsKeyExtensions`（static class）

`EsKey` の正規化を提供します。

| メンバー | 説明 |
| --- | --- |
| `Normalize(this EsKey key)` → `EsKey` | キーを正規化する（**未定義値を `EsKey.None` へ寄せる**。 定義済みの値はそのまま返す。 冪等） |

- **文字列から解釈した直後に通す**ことを意図します（`Enum.TryParse` は数値文字列を受理するため、列挙に無い値がキーとして通り、登録時の仮想キーコード変換で失敗する）。
- 「値の有無」と「`None` キー」の区別が必要な場合は `Enum.IsDefined` を併用します。

### 2.4 `EsWindowState`（enum）

UI フレームワーク非依存のウィンドウ表示状態。 `Avalonia.Controls.WindowState` と同一のメンバー名（`Normal` / `Minimized` / `Maximized` / `FullScreen`）を持ち、設定ファイルの JSON シリアライズ（`JsonStringEnumConverter` 使用時）の互換性を保ちます。

### 2.5 `CaptureType`（enum）

キャプチャの開始方法を表します。

| メンバー | 説明 |
| --- | --- |
| `ScreenSelect` | 全画面（カーソル位置のスクリーンを対象） |
| `WindowSelect` | ウィンドウ選択（カーソル位置の最前面ウィンドウを対象） |
| `AreaSelect` | 範囲選択（ドラッグで任意矩形） |

UI フレームワーク非依存のキャプチャ種別。 上位のライブラリとホストが共有します。 ホストではグローバルホットキーのアクション識別子（`IGlobalHotKeyService<CaptureType>`）としても使用します。

### 2.6 `HotKeyModifiers`（`[Flags]` enum）

| メンバー | 値 | 説明 |
| --- | --- | --- |
| `None` | `0x0` | 修飾キーなし |
| `Alt` | `0x1` | Alt キー |
| `Control` | `0x2` | Ctrl キー |
| `Shift` | `0x4` | Shift キー |
| `Windows` | `0x8` | Windows キー |

値は Win32 `RegisterHotKey` の `MOD_*` 定数と一致します。

### 2.7 `HotKeySetting`（record）

```csharp
public sealed record HotKeySetting(HotKeyModifiers Modifiers, EsKey Key)
{
    public override string ToString();
}
```

- `ToString()`: "Ctrl + Shift + Q" のようなユーザー可読な文字列を返す。 数字キー（`D0`〜`D9`）・記号キー（`OemMinus` 等）は対応する記号で表示する。
- レコード型のため、`Modifiers` と `Key` が一致すれば等価。

### 2.8 `Coord.ScrollMath`（static class）

- `MaxOffset(double sourceSize, double viewportSize, double scale)`: スクロール範囲の最大オフセットを返す。
- `ViewportSize(double viewportSize, double scale)`: コンテンツ座標での表示範囲を返す。
- スクロールバー計算で共用する（スクロール位置の上限を 1 箇所へ集約するため）。

### 2.9 `Coord.DpiScaler`（static class）

- `StandardDpi`: DIP（デバイス非依存ピクセル）の基準 DPI（`96.0` = 1 ピクセル = 1 DIP）。 スケーリング係数の算出と、DIP を 1:1 で描く描画先の DPI が共用する。
- `StandardScaling`: スケーリング係数の基準値（`1.0` = DIP と物理ピクセルが 1:1）。 係数が未確定のときに使う値。
- `ToScaling(double dpi)`: DPI をスケーリング係数（表示 DIP → 物理ピクセル）へ換算する（`StandardDpi` を 1.0 とする倍率）。
- `ToDpi(double scaling)`: スケーリング係数を DPI へ戻す（`ToScaling` の逆変換。 無効な係数は `StandardDpi`）。 描画先から得た係数を文字の組み立てへ渡す DPI にする場面で共用する。
- `IsValidScaling(double scaling)`: スケーリング係数が有効（描画・変換に使える）かどうかを判定する。 **有限の正の値のみ有効**とし、0 以下と非数（NaN / 無限大）は無効とする（乗算で座標が整数の上限へ溢れてウィンドウが壊れるのを防ぐ）。
- `NormalizeScaling(double scaling)`: スケーリング係数を有効値へ正規化する（無効な値は `StandardScaling`）。
- `ScaleToPixel(int/double dipValue, double scaling)`: DIP 値を物理ピクセルへ変換（切り上げ・最低 1。 浮動小数誤差を吸収）。
- `ToDip(int/double physical, double scaling)`: 物理ピクセルを DIP へ変換（`ScaleToPixel` の逆変換。 **丸め・最低値の規則は適用しない**）。 ウィンドウの位置・サイズを物理ピクセルから DIP へ戻す場面（全モニタの包含矩形をウィンドウへ適用する等）で共用する。
- `ToDip(EsSize physicalSize, double scaling)`: 物理ピクセルのサイズを DIP のサイズへ変換する（成分ごとの換算を上記 `ToDip` へ委譲する）。 コア型同士の換算を UI 側で組み立てないための入口。
- `ToPoint(double dip)`: DIP の長さをポイント（1/72 インチ）へ換算する（`dip × 72 / 96`。 DPI スケーリングは掛けない）。 WinForms（GDI+）のフォント サイズはポイントで指定するため、外観（DIP）との換算比を各所へ書かずに済む。
- `ResolveClientScale(double clientPixels, double clientDip, double fallback)`: 描画面の実サイズと表示領域（DIP）の比から、描画に使う係数を解決する（表示領域が未確定なら `fallback`）。 各 UI コントロールは `internal` の複製を持たず本メソッドを使う。
- 表示サイズ・枠線の太さの物理ピクセル換算と、ウィンドウの位置・サイズの換算で共用する。

### 2.10 `Geometry.EsAxis`（enum）

レイアウト計算で扱う軸（`X` = 幅 / `Y` = 高さ）です。 軸を `bool` で渡すと `true` が横か縦か読めなくなるため、列挙型で指定します。

### 2.11 `Geometry.EsRounding`（enum）

小数を整数へ丸める方法（`Truncate` = 0 の方向へ切り捨て / `Round` = 最も近い整数（0.5 は 0 から遠い方）/ `Ceiling` = 正の方向へ切り上げ）です。 `bool` で「切り捨てか四捨五入か」を指定すると呼び出し側で意味が読めないため列挙型にし、丸め規則は整数型の `FromEsXxx(..., EsRounding)` へ集約します。

### 2.12 `Geometry.EsRectInterval`（enum）

矩形の幅・高さが**終点を含むかどうか**（区間の流儀）を表します。 同じ「幅 10」でも、始点のピクセルから 10 個を含むのか（`HalfOpen`）、終点のピクセルを含めて 11 個になるのか（`Closed`）で実際のピクセル数が変わります。 `bool` で受け渡すと意味が読めないため列挙型にし、ピクセル数へ変換するときの `+1` の判断を `EsRect.Interval` が単一所有します（下流の層は再判定しません）。

| メンバー | 意味 |
| --- | --- |
| `HalfOpen` | 始点を含み終点を含まない（幅 = ピクセル数。 既定） |
| `Closed` | 始点と終点の両方を含む（幅 = ピクセル数 − 1） |

**使い分け**: ドラッグで作る矩形は「始点から終点まで（両端を含む）」を意図するため `Closed`、OS の検出結果（`RECT` 等）は終点を含まないピクセル数のため `HalfOpen` として扱います。

### 2.13 `Imaging.DrawingColorExtensions`（static class）

描画色の判定を提供する拡張メソッドです。

| 種別 | メンバー | シグネチャ | 説明 |
| --- | --- | --- | --- |
| 拡張メソッド | `IsVisible` | `static bool IsVisible(this DrawingColor color)` | アルファが 0 より大きい場合に true（**アルファ 0 は「描かない」**を意味する） |
| 拡張メソッド | `ToPackedArgb` | `static uint ToPackedArgb(this DrawingColor color)` | `0xAARRGGBB` の 32 ビット値（UI の描画 API が受け取る形式。 基底の `Color.ToArgb()` は `int` を返すため名前を分ける） |
| 静的メソッド | `FromPackedArgb` | `static DrawingColor FromPackedArgb(uint argb)` | `0xAARRGGBB` の 32 ビット値からアルファ・赤・緑・青へ戻す（各成分のビットシフトを 1 か所へ集約する） |
| 拡張メソッド | `ToHexText` / `TryParseHexText` | `string ToHexText(this DrawingColor color)` / `bool TryParseHexText(string? text, out DrawingColor color)` | 設定へ保存する色文字列（`#AARRGGBB`）の整形と解釈 |

```csharp
// ホストの色設定をコアの明示フラグへ写す（色を指定しない = 描かない）
ShowOuterMask = settings.OuterMaskColor!.Value.IsVisible(),
```

描画の可否は**描画にだけ必要な設定を所有する上位層の外観の明示フラグ**が単一所有します。 本メソッドは「ホストの色設定（省略可能な色）をフラグへ写す」場面で使います（`color.A > 0` を各所に書くと、同じ意味の判定が散らばる）。

### 2.14 `Geometry.EsPoint`（readonly record struct）

```csharp
public readonly record struct EsPoint(double X, double Y);
```

UI フレームワーク非依存の 2 次元座標。 各 UI 実装は、自身の座標型との相互変換を Interop 層で提供します。

座標ラベルの文言は `Format(int decimals = 0)` が単一所有します（`(x, y)` 形式。 `decimals` で小数点以下の桁数を 0〜15 から指定し、既定は 0 = 整数へ丸め）。 `ToString()` はレコードの診断表現のままです（デバッガー・ログ・テストの失敗表示から小数を消さないため）。

```csharp
// カーソル座標ラベル（マーキー）・中心座標ラベル（ルーペ）が同じ書式を共用する
var text = mousePosition.Format();      // "(123, 456)"
var precise = mousePosition.Format(2);  // "(123.40, 456.70)"
```

`EsPoint` は座標の操作を一式提供します（`Zero` / `IsEmpty` / `WithX` / `WithY` / `Offset` / `DistanceTo` / `NearlyEquals` / `ToEsVector` / `FromTuple` / `ToTuple` / 演算子 `+ - * /`（単項 `-` を含む））。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `Zero` | `static readonly EsPoint Zero` | 原点（0, 0） |
| `IsEmpty` | `bool IsEmpty { get; }` | X・Y とも 0（`Zero` と同じ判定） |
| `WithX` / `WithY` | `EsPoint WithX(double x)` / `EsPoint WithY(double y)` | 指定した成分だけを差し替えた座標 |
| `Offset` | `EsPoint Offset(double dx, double dy)` | 指定量だけ平行移動した座標（ベクターでの移動は `p + v` を使う） |
| `ClampToArea` / `ClampTo` | `EsPoint ClampToArea(EsSize area)` / `EsPoint ClampTo(EsRect area)` | 原点を基準の領域または指定矩形の内側へ座標を収める |
| `DistanceTo` | `double DistanceTo(EsPoint other)` | 相手までのユークリッド距離（常に 0 以上） |
| `NearlyEquals` | `bool NearlyEquals(EsPoint other)` | 許容誤差（既定 1e-9。 相対誤差も見る）の範囲で等しいか |
| `ToEsVector` | `EsVector ToEsVector()` | 成分をそのまま引き継いだベクター |
| `FromTuple` / `ToTuple` | `static EsPoint FromTuple((double X, double Y) value)` / `(double X, double Y) ToTuple()` | タプルとの相互変換 |
| 演算子 | `+`（座標同士 / ベクター）・`-`（座標同士は `EsVector` を返す / ベクター）・単項 `-`・`* /`（係数は左右とも可） | `(a + v)` は並行移動、`(a - b)` は差分ベクター |

タプルへの分解（`var (x, y) = point;`）はレコードの自動生成が提供します（同じシグネチャを手書きすると二重定義になるため追加しません）。

### 2.15 `Geometry.EsSize` / `Geometry.EsVector` / `Geometry.EsRect`（readonly record struct）

```csharp
public readonly record struct EsSize(double Width, double Height);
public readonly record struct EsVector(double X, double Y);
public readonly record struct EsRect(double X, double Y, double Width, double Height, EsRectInterval Interval = EsRectInterval.HalfOpen);
```

UI フレームワーク非依存のサイズ・ベクター・矩形。 各 UI 実装は、自身のサイズ型・ベクター型・矩形型との相互変換を Interop 層で提供します。

`EsRect` は `Right`（`X + Width`）・`Bottom`（`Y + Height`）・`IsEmpty`（幅または高さが 0 以下）に加え、コントロールに依存しない 2 つの規則を単一所有します（各コアが個別に書くと同じ意味の式が散らばり、片方だけ端の扱いを変えると同じ矩形から違う結果になる）。

`EsRect.Interval` は**幅・高さが終点を含むかどうか**（`Geometry.EsRectInterval`）を値として持ちます。 幅の意味は変えず（`Width = |終点 − 始点|`）、ピクセル数へ変換するときの `+1` の判断だけを本値が単一所有します（下流の層は再判定しません）。 既定は `HalfOpen`（幅 = ピクセル数）です。

**区間の流儀を引き継ぐメソッド**: `WithX` / `WithY` / `WithWidth` / `WithHeight` / `WithPosition` / `WithSize` / `Offset` / `Inflate` / `Deflate` / `Normalize` / `ClampToArea` / `Intersect` / `Union` は `Interval` を保ったまま幾何だけを差し替えます。 `CenterRect(rect)` はサイズを引き継ぐ相手（引数）の流儀を使います。 `FromLTRB` / `FromPoints` / `FromRectInt` / `FromTuple` は流儀を引数に取らないため `HalfOpen` を返します（流儀を指定する場合は `WithInterval` を続けて呼ぶ）。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `ResolveInnerEdges` | `EsRectEdges ResolveInnerEdges(double thickness)` | 上・下・左・右の辺の矩形（4 個）をヒープ確保なしで返す。 左右の高さは負にならず 0 にクランプする。 太さの下限正規化は行わない（用途で異なるため呼び出し側が行う） |
| `ClampToArea` | `EsRect ClampToArea(EsSize area)` | 四隅を領域（左上を原点・指定サイズ）内へ個別にクランプし、その包絡矩形を返す（負の辺は 0） |
| `Intersect` | `EsRect Intersect(EsRect other)` | 2 つの矩形の重なり部分を返す（重なりが無い場合は空。 幅・高さは負にならない） |

```csharp
// 選択矩形の枠線と拡大表示の枠線が同じ式を共用する
var edges = hole.ResolveInnerEdges(Math.Max(0.5, borderThickness));
```

`EsSize` は「レイアウト前の領域（幅・高さが 0）ではクランプしない」という規則を単一所有します（各コア・各 UI が書くと、同じ意味の述語が散らばり、片方だけが要素を勝手に動かす）。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `HasArea` | `bool HasArea { get; }` | 幅・高さとも 0 より大きい場合に true（レイアウト前・親未接続の領域は false） |
| `ClampToArea` | `double ClampToArea(double size)` | サイズを領域の最小辺へクランプする。 領域が未確定の場合はクランプしない |
| `ClampOffset` | `double ClampOffset(double offset, double size, EsAxis axis)` | 1 軸分の位置を `0〜領域の長さ − サイズ` へクランプする（対象の軸の長さが 0 以下ならクランプしない。 対象が収まらない場合は 0） |

`EsSize` はさらにサイズの操作を提供します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `Zero` / `Infinity` | `static readonly EsSize Zero` / `static readonly EsSize Infinity` | 幅・高さとも 0 / とも正の無限大（上限なし） |
| `AspectRatio` | `double AspectRatio { get; }` | 幅 ÷ 高さ |
| `WithWidth` / `WithHeight` | `EsSize WithWidth(double width)` / `EsSize WithHeight(double height)` | 指定した成分だけを差し替えたサイズ |
| `Constrain` | `EsSize Constrain(EsSize constraint)` | 成分ごとに小さい方を採る（上限の適用） |
| `Inflate` / `Deflate` | `EsSize Inflate(EsThickness thickness)` / `EsSize Deflate(EsThickness thickness)` | 4 辺の厚さ分だけ拡大 / 縮小（`Deflate` は 0 でクランプ） |
| `NearlyEquals` | `bool NearlyEquals(EsSize other)` | 許容誤差の範囲で等しいか |
| `FromTuple` / `ToTuple` | `static EsSize FromTuple((double Width, double Height) value)` / `(double Width, double Height) ToTuple()` | タプルとの相互変換 |
| 演算子 | `+` / `-`（サイズ同士）・`* /`（係数）・`*`（`EsVector` と成分ごと）・`/`（サイズ同士は `EsVector` を返す） | 成分ごとの計算。 サイズ同士の除算は比をベクターで返す（縦横比の差を求める） |

`EsRect` は矩形の操作を一式提供します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `Empty` | `static readonly EsRect Empty` | 全て 0 の矩形（流儀は `HalfOpen`） |
| `Size` | `EsSize Size { get; }` | 幅・高さをそのまま引き継いだサイズ |
| `IsClosedInterval` | `bool IsClosedInterval { get; }` | 閉区間（`Interval == EsRectInterval.Closed`）かどうか |
| `WithInterval` | `EsRect WithInterval(EsRectInterval interval)` | 座標・幅・高さを保ったまま区間の流儀だけを差し替える |
| `FromLTRB` | `static EsRect FromLTRB(double left, double top, double right, double bottom)` | 左・上・右・下の座標から生成（右が左より小さければ負の幅） |
| `FromPoints` | `static EsRect FromPoints(EsPoint topLeft, EsPoint bottomRight)` | 2 つの対角点から生成 |
| `FromRectInt` | `static EsRect FromRectInt(EsRectInt rect)` | 整数矩形から生成 |
| `WithX` 〜 `WithSize` | `EsRect WithX(double x)` / `WithY` / `WithWidth` / `WithHeight` / `WithPosition(EsPoint)` / `WithSize(EsSize)` | 指定した成分だけを差し替えた矩形 |
| `Offset` | `EsRect Offset(double dx, double dy)` | 位置だけを平行移動（幅・高さは不変） |
| `Inflate` | `EsRect Inflate(double dx, double dy)` / `EsRect Inflate(EsThickness thickness)` | 4 辺を広げる（左上は移動し、幅・高さは 2 倍量 / 左右・上下の合計を加える） |
| `Deflate` | `EsRect Deflate(EsThickness thickness)` | 4 辺を狭める（負のサイズもそのまま返す。 クランプは `Normalize` を使う） |
| `Normalize` | `EsRect Normalize()` | 幅・高さを正にする（非数を含む場合は `Empty`） |
| `ContainsExclusive` | `bool ContainsExclusive(EsPoint point)` | 右端・下端を含まない判定（MewUI・WinUI3 の `Contains` と同じ半開区間） |
| `Contains` | `bool Contains(EsRect rect)` | 別の矩形を完全に含むか（左右端・上下端を含む） |
| `Intersects` | `bool Intersects(EsRect other)` | 重なりがあるか（接触のみは false） |
| `Union` | `EsRect Union(EsRect other)` / `EsRect Union(EsPoint point)` | 両者 / 点を包含する最小の矩形（空の矩形は相手を返す） |
| `CenterRect` | `EsRect CenterRect(EsRect rect)` | 指定した矩形を本矩形の中央へ配置した矩形 |
| `NearlyEquals` | `bool NearlyEquals(EsRect other)` | 全ての成分が許容誤差の範囲で等しいか |
| `ToEsRectInt` | `EsRectInt ToEsRectInt(EsRounding rounding = EsRounding.Round)` | 整数矩形への変換（成分ごとに丸める） |
| `ResolveInnerEdges` | `EsRectEdges ResolveInnerEdges(double thickness)` | 4 辺の矩形をヒープ確保なしで返す（描画計画の解決で使う） |
| `FromTuple` / `ToTuple` | `static EsRect FromTuple((double X, double Y, double Width, double Height) value)` / `(double X, double Y, double Width, double Height) ToTuple()` | タプルとの相互変換（流儀は対象外。 `FromTuple` は `HalfOpen`） |
| `Deconstruct` | `void Deconstruct(out double x, out double y, out double width, out double height)` | 幾何の 4 成分へ分解する（流儀を含む 5 成分版はレコードの自動生成が提供） |

**名前を付けなかったもの**: `Left` / `Top` / `Position` は `X` / `Y` / `TopLeft` と同値のため設けません（同じ内容の別名を増やさない）。 `Translate(EsVector)` は `Offset` と同内容のため設けません（ベクターで移す場合は `rect.Offset(v.X, v.Y)`）。

### 2.16 `Geometry.EsPointInt` / `Geometry.EsSizeInt` / `Geometry.EsRectInt`（readonly record struct）

```csharp
public readonly record struct EsPointInt(int X, int Y);
public readonly record struct EsSizeInt(int Width, int Height);
public readonly record struct EsRectInt(int X, int Y, int Width, int Height);
```

`EsPoint` / `EsSize` / `EsRect` の**整数版**（画面物理ピクセル座標・画像ピクセル座標とその矩形・寸法に使用する）。 `EsRectInt` は `Right` / `Bottom` / `TopLeft` / `TopRight` / `BottomLeft` / `BottomRight` / `Center` / `Size` を提供し、`Contains(EsPointInt)`・`Contains(EsRectInt)`（半開区間）・`Intersects`・`Intersect`・`Union(EsRectInt)`・`Union(EsPointInt)` を持ちます。 `TopLeft` は矩形の原点（画像の原点等）を座標の手組みなしで取り出すために使います。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `EsPointInt.ToEsPoint` | `EsPoint ToEsPoint()` | 小数を扱う `EsPoint` への変換（UI が成分を書き写さない） |
| `EsPointInt.FromEsPoint` | `static EsPointInt FromEsPoint(EsPoint point, EsRounding rounding = EsRounding.Round)` | 小数座標から生成（丸め規則を `EsMath.RoundToInt` が単一所有。 `Point.Truncate` / `Round` / `Ceiling` に対応） |
| `EsSizeInt.ToEsSize` / `FromEsSize` | `EsSize ToEsSize()` / `static EsSizeInt FromEsSize(EsSize size, EsRounding rounding = EsRounding.Round)` | 整数の寸法との相互変換（丸め規則は同じ） |
| `EsRectInt.FromEsRect` | `static EsRectInt FromEsRect(EsRect rect, EsRounding rounding = EsRounding.Round)` | 小数矩形から生成（X・Y・幅・高さを個別に丸める。 四隅を丸めて差を取る規則ではない） |
| `EsRectInt.ToEsRect` | `EsRect ToEsRect()` | 小数矩形への変換 |
| `EsRectInt.Empty` / `EsPointInt.Zero` / `EsSizeInt.Zero` | `static readonly` | 全て 0 の値 |
| `IsEmpty` | `bool IsEmpty { get; }` | 幅（または高さ）が 0 以下か。 点は X・Y とも 0 か |
| `FromLTRB` / `FromPoints` | `static EsRectInt FromLTRB(int left, int top, int right, int bottom)` / `FromPoints(EsPointInt topLeft, EsPointInt bottomRight)` | 整数矩形の生成（`Rectangle.FromLTRB` に対応） |
| `WithX` 〜 `WithHeight` | `EsRectInt WithX(int x)` / `WithY` / `WithWidth` / `WithHeight` | 指定した成分だけを差し替えた矩形 |
| `Offset` / `Inflate` | `EsRectInt Offset(int dx, int dy)` / `EsRectInt Inflate(int dx, int dy)` | 位置の平行移動 / 4 辺を広げる（`Rectangle.Offset` / `Inflate` に対応） |
| `ClampToArea` | `EsRectInt ClampToArea(EsSizeInt area)` | 整数矩形を領域の交差部分へ収める |
| `Offset` / `WithX` 〜 | `EsPointInt Offset(int dx, int dy)` / `WithX` / `WithY` | 点の平行移動と成分の差し替え |
| `EsPointInt.ClampToArea` / `ClampTo` | `EsPointInt ClampToArea(EsSizeInt area)` / `EsPointInt ClampTo(EsRectInt area)` | 整数座標を領域または整数矩形の内側へ収める |
| `WithWidth` / `WithHeight` | `EsSizeInt WithWidth(int width)` / `WithHeight(int height)` | サイズの成分の差し替え |
| 演算子 | `+` / `-`（点・サイズの成分ごと） | 整数の加減算（オーバーフローは .NET の既定どおり） |
| `FromTuple` / `ToTuple` | `static Xxx FromTuple((...))` / `(...) ToTuple()` | タプルとの相互変換（全 3 型） |
| EsSizeInt.ToSizeText | `string ToSizeText()` | 「幅x高さ」形式の表示用文字列（例: `1920x1080`）。 ログ・ステータス表示の書式を単一所有し、画像型（`EsBitmap` / `EsReadOnlyBitmap` / `EsPixmap`）は本メソッドへ委譲する |

矩形の辺を破線へ分割する処理は `Geometry.EsPixelDashWalk` と `Geometry.EsPixelDashSpan` が単一所有します。 `EsPixelDashWalk.ForEach(from, to, dashed, dashLength, gapLength, sink)` は水平・垂直・固定座標・通し番号を含む区間を通知し、負方向へ向かう辺と退化した辺は通知しません。 `EsPixelDashSpan` は `Horizontal` / `From` / `To` / `FixedCoord` / `Index` を持つ区間の値です。 画素座標の丸めは `EsPointInt.FromEsPoint` が所有します（`0.5` は切り上げ）。 破線の刻みを機能ごとに複製しないため、領域選択・外部矩形の重ね表示・ルーペ画像のオーバーレイが同じ区間列を使います。

### 2.17 `Geometry.EsThickness`（readonly record struct）

```csharp
public readonly record struct EsThickness(double Left, double Top, double Right, double Bottom);
```

UI フレームワーク非依存の 4 辺の厚さ（Avalonia / MewUI の `Thickness` に対応）。 `new EsThickness(double uniform)`（全辺同値）・`Horizontal`（左 + 右）・`Vertical`（上 + 下）・`FromTuple` / `ToTuple` を提供し、`EsSize` / `EsRect` の `Inflate` / `Deflate` の引数になります。

### 2.18 `Geometry.EsRectEdges`（readonly struct）

4 辺（上・下・左・右）の矩形を保持する固定長コンテナです。 `EsRect.ResolveInnerEdges` の戻り値であり、1 回あたり 4 要素の配列を確保する `IReadOnlyList<EsRect>` の代替として、毎フレーム呼ばれる描画計画の解決で使います。 `Count`（= 4）・プロパティ（`Top` / `Bottom` / `Left` / `Right`）・インデクサ（0〜3、範囲外は `ArgumentOutOfRangeException`）・`ToArray` を提供します。 **`IReadOnlyList<T>` を実装しません**（値型をインターフェース経由で扱うとボックス化するため）。

### 2.19 各フレームワークの操作との対照

コアの幾何値型は、UI フレームワーク非依存のまま .NET 標準（`System.Drawing.Primitives` / `System.Numerics`）・WinUI3（`Windows.Foundation`）・Avalonia・MewUI の操作を写して提供します（UI 型そのものは参照しません）。

| 操作 | .NET 標準 | WinUI3 | Avalonia | MewUI | 本ライブラリ |
| --- | --- | --- | --- | --- | --- |
| タプル生成 / 分解 | – | – | 分解のみ | – | `FromTuple` / `ToTuple`（分解はレコードの自動生成） |
| `WithX` / `WithY` 等 | – | – | 点・サイズ・ベクター・矩形 | 点・サイズ・矩形 | 全型 |
| `IsEmpty` | 点 = (0,0) / サイズ = (0,0) | サイズ = (0,0) / 矩形 = 幅 0 または高さ 0 | 矩形は内部のみ | サイズ = (0,0) / 矩形 = 幅 0 または高さ 0 | 点 = `IsEmpty`（原点）/ サイズ・矩形 = `IsEmpty`（**0 以下 = 面積なし**）。 「ちょうど 0」の判定は `HasArea` と併用する |
| `Contains`（点） | 閉区間 | 半開区間 | 閉区間 | 半開区間 | `Contains`（閉区間。 現行互換）と `ContainsExclusive`（半開区間） |
| `Intersect`（非交差時） | `Empty` | `Empty` | `default` | 空の矩形 | 左上座標を保った空の矩形（現行互換） |
| `Union` | 矩形のみ | 矩形 / 点 | 矩形のみ | 矩形のみ | 矩形と点の両方 |
| 平行移動 | `Offset` | – | `Translate(Vector)` | `Offset` | `Offset(double, double)`（単一実装。 `Translate` は設けない） |
| 拡大縮小 | `Inflate` | – | `Inflate` / `Deflate`（`Thickness`） | `Inflate` / `Deflate`（`Thickness`） | `EsRect.Inflate` / `Deflate`（`EsThickness` を受ける版を含む）・`EsSize.Inflate` / `Deflate` |
| 整数丸め | `Point` / `Size` / `Rectangle` の `Ceiling` / `Round` / `Truncate` | – | – | – | `EsRounding` を渡す `FromEsXxx` に集約（`EsMath.RoundToInt` が単一所有） |
| 浮動小数の近似比較 | – | – | `NearlyEquals` | – | `NearlyEquals`（`EsMath.AreClose` が単一所有） |
| ベクターの長さ | `Vector2.Length` / `LengthSquared` | –（単純なベクター型なし） | `Length` / `SquaredLength` | `Length` / `LengthSquared` | `Length` / `LengthSquared` |
| 負のサイズ | 保持 | 保持 | 保持 | **生成時に 0 へクランプ** | 保持（`EsSize.Deflate` と `EsRect.Normalize` のみ正へ正規化） |

**WinUI3** は本ソリューションに参照アセンブリが無いため、相互変換（Interop）ではなく操作の対照のみを提供します。

### 2.20 `EsPlatformHandle`（readonly record struct）

```csharp
public readonly record struct EsPlatformHandle(nint Handle, string? Descriptor = null);
```

ネイティブウィンドウ識別子（Win32: HWND 等）。 `IsValid`（ハンドル値が 0 以外か）を提供します。 座標・寸法ではないためルート名前空間（`EsUtil.Platform.Core`）にあります。

### 2.21 `Native.ICaptureService`（interface）

画面領域のキャプチャを抽象化します。 公開 API は UI フレームワーク非依存の型のみを使用します。 **ネイティブ実装を指す抽象は `EsUtil.Platform.Core.Native` 名前空間（`Native/`）に置きます**（値型・幾何はルート〜`Geometry` / `Imaging` / `Coord`）。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `CaptureArea` | `EsBitmap CaptureArea(EsRectInt bounds)` | 指定画面領域（画面物理座標）をキャプチャ。 幅・高さが 0 以下なら `ArgumentOutOfRangeException`、取得に失敗したら `Win32Exception`（**生成した画像を所有するのは呼び出し側**） |
| `CaptureVirtualScreen` | `EsBitmap? CaptureVirtualScreen(out EsPointInt origin)` | 仮想スクリーン全体を、**モニター単位のキャプチャを 1 枚に合成**して取得。 **`null` は「モニターを列挙できない」の 1 つの意味だけを表す** |

**`CaptureArea` が null を返さない理由**: 取得できないと撮影を成立させられないためです。 失敗は例外にして**対象領域**と Win32 のエラー コードを残します（記録は呼び出し側が行います）。

**仮想スクリーンはモニター単位で撮って合成します**: 撮影の実装（GDI / Windows.Graphics.Capture）は `CaptureArea` だけを持ち、`CaptureVirtualScreen` は**モニターごとに撮った画像を貼り付ける**だけです（合成は `Capture.VirtualScreenComposition`（internal）が単一所有する）。 これにより、**撮影方式が変わっても仮想スクリーンの手順は同じ**になり、モニターを跨ぐ領域でも WGC を使えます。 モニターが矩形状に並んでいない場合、モニターの無い領域は透明のままになります。

### 2.22 `Native.ICursorService`（interface）

OS 依存のカーソル操作を抽象化します（UI フレームワーク標準で代替可能な機能は含めません）。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `TryGetCursorScreenPoint` | `bool TryGetCursorScreenPoint(out EsPointInt point)` | 現在のカーソル位置を画面物理座標で取得。 失敗したら **`false`**（`point` は既定値。 **原点を入れない**） |
| `TrySetCursorScreenPoint` | `bool TrySetCursorScreenPoint(EsPointInt point)` | カーソルを画面物理座標へ移動。 失敗したら `false` |
| `ShowCursor` | `void ShowCursor(bool show)` | マウスポインターの表示/非表示を切替（Win32 は成否を返さないため戻り値なし） |

**`GetCursorScreenPoint` が原点を返さない理由**: 原点は画面の左上という**有効な座標**であるため、失敗を原点で表すと呼び出し側が「左上へ移動する」という誤った操作を行います（失敗が座標として意味を持ってしまいます）。

### 2.23 `Native.IWindowService`（interface）

ネイティブウィンドウ操作を抽象化します。 ウィンドウは `EsPlatformHandle` で識別します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `HideFromTaskSwitcher` | `void HideFromTaskSwitcher(EsPlatformHandle handle)` | タスクバー / Alt+Tab 非表示。 取得または設定に失敗したら `Win32Exception` |
| `TrySetCaptureExclusion` | `bool TrySetCaptureExclusion(EsPlatformHandle handle, bool exclude)` | キャプチャ除外 / 解除。 **能力の有無**（Windows 10 バージョン 2004（ビルド 19041）未満は `false`） |
| `SetBounds` | `void SetBounds(EsPlatformHandle handle, EsRectInt bounds)` | 位置・サイズを画面物理ピクセルで指定（全モニターを跨ぐ配置に使う）。 設定できなければ `Win32Exception` |
| `CloseWindowForRecovery` | `void CloseWindowForRecovery(EsPlatformHandle handle)` | 最前面解除・非表示・クローズ（UI ハング時の退避）。 **ベストエフォート**（1 つ失敗しても残りを実行し、失敗を報告しない） |
| `TryClientToScreen` | `bool TryClientToScreen(EsPlatformHandle handle, EsPointInt clientPoint, out EsPointInt screenPoint)` | クライアント座標 → 画面物理座標。 識別子が未設定・変換できない場合は `false`（`screenPoint` は**入力と同じ値**） |
| `TryScreenToClient` | `bool TryScreenToClient(EsPlatformHandle handle, EsPointInt screenPoint, out EsPointInt clientPoint)` | 画面物理座標 → クライアント座標。 失敗時の扱いは `TryClientToScreen` と同じ |

**`TrySetCaptureExclusion` が例外にしない理由**: Windows 10 バージョン 2004（ビルド 19041）未満では OS が対応せず**写り込むだけで撮影は成立する**ためです（1 件の非対応で撮影を中止させません）。

**座標変換が本インターフェイスにある理由**: UI フレームワークが画面物理座標を公開しない場合（WinUI 3 の XAML は表示倍率とコンテンツ内の相対座標までしか与えない）に、nudge のカーソル移動で画面座標が必要になるためです。 **失敗を原点で表さない**ために入力値をそのまま返します。

### 2.24 `Native.IElementFinder`（interface）

指定位置の要素（ウィンドウ・スクリーン）検出を抽象化します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `FindWindowUnderCursor` | `ElementFinderResults FindWindowUnderCursor(EsPointInt screenPoint)` | 指定位置の最前面ウィンドウを検出 |
| `FindScreenUnderCursor` | `ElementFinderResults FindScreenUnderCursor(EsPointInt screenPoint)` | 指定位置が含まれるスクリーンを検出 |
| `GetScreens` | `IReadOnlyList<ElementFinderResults> GetScreens()` | 全スクリーン一覧 |
| `GetWindows` | `IReadOnlyList<ElementFinderResults> GetWindows()` | 全ウィンドウ一覧 |

### 2.25 `Native.ICursorOverrideGuard`（interface : IDisposable）

選択操作中のカーソル上書き抑止を抽象化します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `IsAttached` | `bool IsAttached { get; }` | 抑止がアタッチ済みか（**`Attach` の成否もこの値で判別する**） |
| `Attach` | `void Attach(EsPlatformHandle handle)` | 指定ウィンドウに抑止をアタッチ（差し替えに失敗した場合は `IsAttached` が false のまま。 例外にしない — 抑止できないだけで選択操作は成立する） |
| `Dispose` | `void Dispose()` | 抑止を解除 |

### 2.26 `Native.IGlobalHotKeyService<T>`（interface : IDisposable）

グローバルホットキーの登録・解除・アクション配信を抽象化します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `Initialize` | `void Initialize(IntPtr hWnd)` | ウィンドウハンドルを設定しフックを設定。 差し替えに失敗したら `Win32Exception`（押下を検出できないため） |
| `RegisterAll` | `IReadOnlyList<(T Action, HotKeySetting Setting)> RegisterAll(IReadOnlyList<(T Action, HotKeySetting Setting)> registrations)` | ホットキーとアクションの対応を登録し、**登録できなかった組を返す**（他のアプリとの競合は正常な入力の変種。 1 件の競合でアプリを止めない） |
| `UnregisterAll` | `void UnregisterAll()` | 全ホットキーを解除（後始末であるため失敗を報告しない） |
| `Subscribe` | `IDisposable Subscribe(Action<T> onPressed)` | ホットキー押下の購読（値型の通知は `event` を使わない）。 解除は戻り値の `Dispose` |

### 2.27 `Native.IClipboardService`（interface）

クリップボードの内容の読み書きを抽象化します。 開く・ロックする・解放する・閉じる順序は実装の内側に閉じ、呼び出し側には可否だけを返します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `SequenceNumber` | `uint SequenceNumber { get; }` | 内容が変わるたびに増える番号（変更の検出用。 クリップボードを開かずに取得できる） |
| `TryReadDib` | `bool TryReadDib(uint format, Action<IntPtr> read)` | DIB（`CF_DIB` = 8 など）の先頭ポインターを処理へ渡す。 戻るまでロックしたままにする |
| `TryReadText` | `bool TryReadText(out string? text)` | テキスト（`CF_UNICODETEXT`）を読む |
| `TryWriteText` | `bool TryWriteText(string text)` | 既存の内容を消してからテキストを書く |

**失敗を例外にしない理由**: 他のアプリが使用中で開けない場合・内容が無い場合は `false` を返します（選択操作や監視は続行できます）。 **抽象にする理由**: 「他アプリが使用中」「ロックできない」は実機でしか再現できず、テストでは差し替えが必要です。 **DIB の書き込み**（`TryWriteDib`）はインターフェイスには含めず、`WinClipboard` の静的メソッドが持ちます（[`2.51`](#251-nativewinwinclipboardsealed-class--iclipboardservice)）。 画像としての読み書きは [`2.70`](#270-nativewinwinclipboardimagestatic-class) を使います。

### 2.28 `Native.IMonitorDpi`（interface）

指定位置のモニターの実効 DPI の照会を抽象化します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `GetEffectiveDpi` | `uint? GetEffectiveDpi(EsPointInt screenPoint)` | 位置を含むモニターの実効 DPI（96 = 100%）。 照会できない場合は `null` |

**抽象にする理由**: DPI はモニター構成に依存し、テストでは 100% と 150% が混在する環境を作れません。 差し替えにより、倍率の換算（最小サイズ・ラベルの表示倍率）を任意の倍率で検証できます。

### 2.29 `Native.IWindowFrameMetrics`（interface）

ウィンドウの外寸とクライアント領域の差（枠の太さ）の計測を抽象化します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `GetSize` | `(int Width, int Height) GetSize(EsPlatformHandle handle)` | 枠の幅と高さ（画面物理ピクセル）。 測れない場合は `Win32Exception` |

**抽象にする理由**: 枠の太さはテーマ・DPI で変わるため、値ごとの「外寸へ足す計算」をテストで確かめられるようにします。

### 2.30 `Native.IDialogService`（interface）

OS のダイアログ（案内 UI）を抽象化します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `TryShowTaskDialog` | `bool TryShowTaskDialog(string windowTitle, string mainInstruction, string content, IReadOnlyList<EsDialogButton> buttons, int defaultButtonId, Func<string, bool>? hyperlinkHandler, out int selectedButtonId)` | タスク ダイアログを表示。 使えない環境では `false`（`selectedButtonId` は `defaultButtonId`）。 **閉じられた場合（×・Esc）は押されたボタンの識別子ではない値**になるため、呼び出し側は既知の識別子以外を「閉じられた」として扱う（既定のボタンへ読み替えない） |
| `ShowYesNoCancel` | `EsDialogResult ShowYesNoCancel(string caption, string text)` | 警告のメッセージ ボックス（はい / いいえ / キャンセル）。 タスク ダイアログを使えない環境の代替 |
| `ShowError` | `void ShowError(string caption, string text)` | エラーのメッセージ ボックス（選択では分岐しない） |

**抽象にする理由**: 案内 UI は利用者の選択で分岐するため、抽象がないと**選択の組み合わせを UI なしで検証できません**。 差し替えにより、3 択の写像と「タスク ダイアログを使えない環境」へのフォールバックを両方検証できます。

### 2.31 `Native.EsDialogButton`（readonly record struct）

```csharp
public readonly record struct EsDialogButton(int Id, string Text);
```

タスク ダイアログのボタン。 `Id` は押されたときに返す識別子（**0 以外**）、`Text` は表題です。 閉じられた場合は識別子ではなく OS のキャンセル相当の値（`IDCANCEL`）が返るため、呼び出し側は**一覧に無い値を「閉じられた」として扱います**。

### 2.32 `Native.EsDialogResult`（enum）

| 値 | 意味 |
| --- | --- |
| `Yes` / `No` | 押されたボタン |
| `Cancel` | 「キャンセル」を押した場合と、閉じられた場合（×・Esc）。 **メッセージ ボックスは両者を区別しない** |

### 2.33 `Native.ElementFinderResults`（readonly record struct）

```csharp
public readonly record struct ElementFinderResults(
    EsRectInt Bounds,
    bool IsDetected,
    string? Title = null,
    EsPlatformHandle? Handle = null,
    string? ClassName = null);
```

要素検出の結果。 座標は入力と同じ画面物理座標で統一されます。

### 2.34 `Native.Win.*`（Windows 実装）

上記抽象の Windows 実装です（`EsUtil.Platform.Core.Native.Win`）。 **実行時のプラットフォーム分岐（ファクトリ）は持たず、ホストが生成して抽象型として注入します**。 テストは同じ抽象を実装したモックを注入するため、Win32 環境を必要としません。

| クラス | 実装する抽象 |
| --- | --- |
| `WinCaptureService` | `ICaptureService`（ロガーを持たない） |
| `WinCursorService` | `ICursorService`（ロガーを持たない） |
| `WinWindowService` | `IWindowService`（ロガーを持たない） |
| `WinElementFinder` | `IElementFinder`（ロガーを持たない） |
| `WinCursorOverrideGuard` | `ICursorOverrideGuard`（ロガーを持たない） |
| `WinGlobalHotKeyService<T>` | `IGlobalHotKeyService<T>`（`T : notnull`。 ロガーを持たない） |
| `WinClipboard` | `IClipboardService`（ロガーを持たない） |
| `WinMonitorDpi` | `IMonitorDpi`（ロガーを持たない） |
| `WinWindowFrame` | `IWindowFrameMetrics`（ロガーを持たない） |
| `WinDialogService` | `IDialogService`（ロガーを持たない。 タスク ダイアログとメッセージ ボックスを 1 つの入口にまとめる） |

`Native.Win.Win*`（internal）の実装が OS の API（`user32` / `gdi32` / `dwmapi` / `kernel32` / WIC）の P/Invoke と COM の宣言を集約します。 **本プロジェクトはログを出力しません**（`ILogger` を扱わないため。 失敗は例外または戻り値で返し、記録は呼び出し側が行います）。

### 2.35 `Coord.ICoordTransform`（interface）

ローカル DIP と対象座標の双方向変換ポート。 座標はコア幾何型で扱います。 軸はこの 1 つだけであり、DIP とデバイスピクセルの換算は `DpiScaler` が単一所有します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `ToSource` | `EsPoint ToSource(EsPoint dip)` | ローカル DIP 座標 → 対象座標 |
| `ToDip` | `EsPoint ToDip(EsPoint source)` | 対象座標 → ローカル DIP 座標 |
| `SourceArea` | `EsSize? SourceArea { get; }` | 対象座標の境界（null = 無制限） |

### 2.36 `Coord.CoordTransform`（sealed class : ICoordTransform）

`Func` 委譲による変換ポートを提供します。 倍率の向きは 1 通り（対象座標 / ローカル DIP）だけです。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `Identity` | `static ICoordTransform Identity { get; }` | 等価変換（ローカル DIP = 対象座標・境界なし）の既定ポート |
| `ClientToSource` | `static ICoordTransform ClientToSource(Func<double> sourcePerDip, Func<EsSize?>? sourceArea = null)` | 対象 = ローカル DIP × `sourcePerDip`（呼び出し毎評価。 倍率は 対象座標 / ローカル DIP。 0 以下は 1.0 扱い。 境界を省略すると無制限） |
| コンストラクタ | `CoordTransform(Func<EsPoint, EsPoint> toSource, Func<EsPoint, EsPoint> toDip, Func<EsSize?> sourceArea)` | 変換関数を直接注入（軸は利用側が定義） |

### 2.37 `Imaging.EsReadOnlyBitmap`（sealed class : IDisposable） / `Imaging.EsBitmap`（sealed class : IDisposable） / `Imaging.EsPixmap`（sealed class : IDisposable）

読み取り専用の画像・書き換え可能な画像・**0 コピーの読み取りビュー**の 3 型です。 **読み取り専用と書き換え可能は兄弟**（互いに派生せず、**暗黙の変換もキャストもできません**）。 読み取り専用の型は画素を書き換える入口を持たないため、**受け取った側が誤って書き換えることがコンパイル時に決まります**（実行時の判定に頼りません）。 **外部パッケージへ依存しません**。

| 型 | 役割 | 書き込みの入口 |
| --- | --- | --- |
| `EsReadOnlyBitmap` | **読み取り専用**の画像（画像を**受け取る・保持する**側） | **無し**（持たないことが型で決まる） |
| `EsBitmap` | **書き換え可能**な画像（画像を**作る・書き込む**側） | `Pixels` / `SetPixel` / `TrySetPixel` / `Clear` / `SetReadOnly` |
| `EsPixmap` | 画像の一部を指す **0 コピーの読み取りビュー**（切り出しの複製を避ける） | **無し**（読み取り専用のビュー） |

**兄弟にする理由（継承にしない）**: 継承にすると**未凍結の画素を読み取り専用として暗黙に渡せてしまいます**（upcast は無料のため）。 受け取った側は「内容が変わらない」ことを前提にしますが、渡した側が書き続ければ画素は変わり、**約束が静かに破れます**。 兄弟ならその経路が型で消え、読み取り専用として渡すには **`FromBitmap`（凍結済みなら 0 コピー・未凍結なら複製）** を通すしかありません。 代償は**無料の upcast が無いこと**であり、`FromBitmap` を 1 回呼ぶ必要があります。

**型が保証すること／保証しないこと（重要）**: 読み取り専用の型は「**この型では書けない**」ことを保証し、「**内容が変わらない**」ことは保証しません。 この 2 つは別の保証であり、**型で保証できるのは前者だけ**です。 後者を得る入口が `EsReadOnlyBitmap.FromBitmap` です。

| 保証 | 何を守るか | 誰が守るか | 手段 |
| --- | --- | --- | --- |
| **この型では書けない** | 受け取った側（呼び出し先）が画素を書き換えない | **コンパイラ** | 読み取り専用の型に書き込みの入口が無い（`EsReadOnlyBitmap` に `SetPixel` 等が存在しない） |
| **内容が変わらない** | 受け取った側が読んだ画素が後から変わらない | **実行時** | `EsReadOnlyBitmap.FromBitmap` を通す（**凍結済みなら 0 コピーで共有・未凍結なら複製**） |

- **前者は 1 つの型では得られません**: 型が 1 つだけだと、受け取った側が「書かない」ことを**コンパイラは何も見ていない**ため、守っているかどうかは実装を読むまで分かりません（実行時のフラグで止めても、凍結前に書かれた分は静かに通ります）。 受け取る公開 API が多数あるため、**入口で保証できる**ことの価値が大きいと判断しています。
- **後者は型では得られません**（C# は upcast を検出できないため）: 書き換え可能な参照を手放していない限り、別の箇所から書けます。 したがって**相手へ渡す入口は `FromBitmap` です**。

**相手へ渡す入口は `EsReadOnlyBitmap.FromBitmap`**: 元の凍結状態で動作を分けます（凍結済みなら共有し、未凍結なら複製します）。

| 元の状態 | 動作 | 費用 | 何が保証されるか |
| --- | --- | --- | --- |
| 凍結済み（`IsReadOnly`） | **0 コピーで共有** | 無し（複製しない） | 誰も書けないため内容が変わらない |
| 未凍結 | **複製** | 画素数に比例 | 元の書き込みが届かない（元は書き換え可能なまま凍結されない) |

- **「その場で読むだけ」なら複製は不要です**: 保存・切り出し・縮小のように**読んでいる間に書き手がいない**用途は、書き換え可能な画像をそのまま渡せます（`Save` / `Crop` / `Resize` / `ReduceColors` は両方の型のオーバーロードを持つため、書き換え可能な画像でも複製も凍結も不要です。 §2.37）。 `FromBitmap` が要るのは**保持する・後で読む**場合です。
- **凍結してから渡せば 0 コピーで内容の安定も得られます**: 書き終えた時点で書き換え可能な型の `SetReadOnly` を呼ぶと、`FromBitmap` は共有だけを行います（凍結は画素領域の共有状態に効くため、同じ領域を指す実体はどれも書けなくなります）。
- **無条件に凍結する入口（読み取り専用として渡すと元が書けなくなる方法）は採用しません**: 渡した先で元の画像が書けなくなると、その後の編集（オーバーレイの追加等）ができません。 凍結は**書き終えた時点**で明示的に行います。

**画素ビューの名前（無印が書き込み可能・`ReadOnly` 付きが読み取り専用）**: `EsBitmap.Pixels` は `Span<byte>`（書き込み可能）、`EsReadOnlyBitmap.ReadOnlyPixels` は `ReadOnlySpan<byte>`（読み取り専用）です。 無印を書き込み可能なビューにするのは、**書き換え可能な型では書き込みが本題**であるためです（`Memory<T>` に対する `Span<T>` と同じ関係）。 読み取り専用のビューは**どちらの型にも同じ名前で置く**ため、**名前と返る型が一致します**（同じ名前で型だけが変わる取り違えが起きません）。

**読み取り専用であって不変ではない**: 本型が保証するのは「**この実体からは書けない**」ことであり、「内容が決して変わらない」ことではありません（上記「型が保証すること／保証しないこと」）。 書き換え可能な画像を**暗黙に**読み取り専用として渡すことはできません（兄弟のため型が違います）が、**借用した画素**（`InstallPixels`）は所有者が書き換えれば変わります。 **内容を固定したい場合は `EsReadOnlyBitmap.FromBitmap` / `ToPixmap` を使います**（`FromBitmap` は凍結済みなら 0 コピーで共有、未凍結なら複製）。

**凍結（`SetReadOnly` / `IsReadOnly`）が覆う範囲**: 凍結は「**その実体の画素領域**」に効きます。 覆う範囲と覆わない範囲を分けて整理します（覆わない範囲は**呼び出し側の責務**です）。

| 操作 | 凍結後の可否 | 備考 |
| --- | --- | --- |
| `Pixels`（書き込み可能なビュー）の**取得** | **例外**（`InvalidOperationException`） | 取得の時点で拒否する |
| `SetPixel` / `TrySetPixel` / `Clear` | **例外** | 更新系の入口はすべて拒否する |
| `ReadOnlyPixels` / `GetPixel` / `Width` 等の読み取り | 可能 | 凍結は読み取りを妨げない |
| 凍結の**前に取得したビュー**（`Span`） | 書ける | 取得時にしか判定できない（`Span` は raw なビューであり、取得後に無効化できない）。 Skia の `GetPixels` / `GetPixelSpan` も同じ |
| `Copy` / `Create` / `CreateFilled` / `Load` / `InstallPixels` / `FromPixelCopy` / `ToPixmap` | 可能 | **新しい実体（またはビュー）を作る入口**であり、凍結した実体の画素は変わらない |
| **同じメモリを `InstallPixels` で借用した別の実体** | 書ける | **凍結を迂回できる**（凍結は実体の画素領域ごとであり、生のメモリは呼び出し側のもの） |

- **「同じメモリの別実体」を作らないのが規則です**: 同じ画素を書き換えたい場合は `EsBitmap.FromReadOnlyBitmap`（複製）を使います。 借用（`InstallPixels`）は**外部が確保したメモリ**（他フレームワークのビットマップ・アンマネージドの領域）を渡すための入口であり、**本ライブラリの画像のアドレスを渡し直す用途には使いません**（凍結も読み取り専用の約束も迂回できてしまうため）。

**凍結（`SetReadOnly` / `IsReadOnly`）**: `SetReadOnly` を呼ぶと、以後の書き込みの入口（`Pixels` / `SetPixel` / `TrySetPixel` / `Clear`）が `InvalidOperationException` を投げます。 読み取り専用の型の `IsReadOnly` は常に true（書き込みの入口が無いため）、書き換え可能な型は凍結の状態を返します。

- **凍結後の書き込みを例外にする理由**: 不変を宣言するだけでは、同じ画素を指す実体の書き込みを防げない場合があります。 本ライブラリは型（書き込みの入口が無い）と実行時（凍結後の**取得**を拒否）の二重で守ります。
- **「読み取り専用として渡す」と「凍結する」を分ける理由**: 渡すだけで凍結すると、生成した画像へ切り出し・保存を呼んだ後に書き続けられなくなります。 凍結は**書き終えた時点**で明示的に行います。

**共有と寿命（参照を数える）**: 同じ画素を指す複数の実体は、バッファの `SafeHandle` に参照を 1 つ取って解放します。 したがって**先に元を破棄しても画素は有効なまま**であり、最後の 1 つが解放します（二重 `Dispose` でも 2 回目は解放しません）。

- **`Copy` はどちらの型でも独立した画素を作ります**: 複製の費用は**画素数に比例**します（大きい画像ほど高くつきます）。 名前を `Clone` にしない理由は、`Clone` が「安い複製」を期待させるためです（**同じ名前が型によって逆の費用を意味する**取り違えを避けます。 Skia も `SKBitmap.Copy` が複製で、共有は `SKImage.FromBitmap` と名前が別です）。
- **0 コピーの共有は名前を分けます**: 書き換え可能な画像を凍結して共有する場合は `EsReadOnlyBitmap.FromBitmap`（凍結済みなら 0 コピー）、切り出しを複製せずに読む場合は `EsReadOnlyBitmap.ToPixmap` を使います。

**借用と複製を名前で分けます**: 画素を既に持っている場合（他フレームワークのビットマップ・アンマネージドの領域・共有メモリ）は、複製の有無を名前で選べます。

| 入口 | 複製 | 用途 |
| --- | --- | --- |
| `EsReadOnlyBitmap.InstallPixels(w, h, pixels, release = null)` | **しない**（借用） | 既にある画素を読むだけの場面 |
| `EsReadOnlyBitmap.FromPixelCopy(w, h, pixels)` | **する** | 元の画素が後で変わってよい場面 |
| `EsBitmap.InstallPixels(w, h, pixels, release = null)` | **しない**（借用） | 既にある画素を書き換える場面 |

- **`release` は解放のコールバック**です（借用した領域を破棄時に解放したい場合に渡します。 渡さない場合は呼び出し側が自分のタイミングで解放します）。 **解放の実装は `SafeBorrowedBuffer` が単一所有する**ため、`Dispose` でも GC でも 1 回だけ呼ばれます。
- **行パディングがある領域は借用できません**: 画素は連続した 1 本の領域として公開するため、ストライドは `幅 × 4` に限ります（それ以外は `ArgumentException`）。
- **借用中は内容の不変を保証しません**: 借用は「その時点の画素を読む（書く）」入口であり、所有者が書き換えれば内容は変わります（読み取り専用の約束は「この実体からは書けない」ことだけです）。

**変換は向きごとに 1 つです**: 読み取り専用 → 書き換え可能 は `EsBitmap.FromReadOnlyBitmap`（**常に複製**。 共有したまま書き換えると元の画素が変わるため）、書き換え可能 → 読み取り専用 は `EsReadOnlyBitmap.FromBitmap`（**凍結済みなら 0 コピー・未凍結なら複製**）です。 **兄弟であるため無料の upcast はありません**（未凍結の画素が「変わらない」ものとして渡ることを型で防ぐための代償です）。

**型の比較表（対称。 書き込みに関するものだけが書き換え可能な型にあります）**:

| 種別 | メンバー | `EsReadOnlyBitmap` | `EsBitmap` | 説明 |
| --- | --- | --- | --- | --- |
| 定数 | `BytesPerPixel` | あり | あり | 1 ピクセルあたりのバイト数（4。 定義は内部のバッファ型が単一所有） |
| プロパティ | `Width` / `Height` | あり | あり | 幅 / 高さ（ピクセル） |
| プロパティ | `Size` | あり | あり | 幅・高さ（`EsSizeInt`） |
| プロパティ | `Stride` | あり | あり | 1 ラインあたりバイト数（常に 幅 × 4。 パディングなし） |
| プロパティ | `ReadOnlyPixels` | あり | あり | 読み取り専用ビュー（`ReadOnlySpan<byte>`。 コピーしない。 破棄後は `ObjectDisposedException`） |
| プロパティ | `IsDisposed` | あり | あり | 破棄済みか |
| プロパティ | `IsReadOnly` | あり（**常に true**） | あり（凍結の状態） | この実体から書けないか |
| プロパティ | **`Pixels`** | **なし** | **あり** | **書き込み可能なビュー**（`Span<byte>`。 凍結後は `InvalidOperationException`） |
| ピクセル | `GetPixel` | あり | あり | 画素の取得（`(byte B, byte G, byte e, byte A)` / `Color`）。 範囲外は `ArgumentOutOfRangeException` |
| ピクセル | **`SetPixel`** | **なし** | **あり** | **画素の設定**（範囲外は `ArgumentOutOfRangeException`） |
| ピクセル | **`TrySetPixel`** | **なし** | **あり** | **画素の設定**（**範囲外は `false`**。 端をはみ出す矩形を描く用途） |
| ピクセル | **`Clear`** | **なし** | **あり** | **全ピクセルを指定色で塗りつぶす** |
| その他 | **`SetReadOnly`** | **なし** | **あり** | **凍結する**（以後の書き込みの入口が `InvalidOperationException`。 画素領域の共有状態に効く） |
| その他 | `ToSizeText` | あり | あり | 寸法を `幅x高さ` 形式で返す（書式は本面が単一所有） |
| その他 | `ThrowIfDisposed` | あり | あり | 破棄済みなら `ObjectDisposedException` を送出 |
| その他 | `Dispose` | あり | あり | 画素領域の解放（冪等） |
| 複製 | `Copy` | あり（`EsReadOnlyBitmap`） | あり（`EsBitmap`） | **独立した画素**の複製（費用は画素数に比例） |
| 操作 | `Crop`（2 版） | あり（`EsBitmap`） | あり（`EsBitmap`） | 指定矩形を切り出す（**ソース範囲外は透明で埋める**。 実装は内部の 1 か所） |
| 操作 | `Resize` | あり（`EsBitmap`） | あり（`EsBitmap`） | 長辺を上限へ収める（**拡大は未サポート**。 縮小の方法 `EsImageScalingMode` で速度と画質を選ぶ） |
| 操作 | `ReduceColors` | あり（`EsBitmap`） | あり（`EsBitmap`） | 指定の色数へ減色する（パレット化。 **不可逆**。 `EsDitherMode` を選ぶ。 **Windows 専用**） |
| ビュー | `ToPixmap` | あり（`EsPixmap`） | あり（`EsPixmap`） | **0 コピーの読み取りビュー**（行幅は元のストライドのまま。 矩形は画像の内側であること） |
| ファイル | `Save`（2 版） | あり | あり | ファイルへ保存する（**形式は拡張子が決める**。 2 型とも同じ手順。 Windows 専用） |
| static | `SupportedFileExtensions` | あり | あり | 保存に使える拡張子（Windows 専用） |
| static | `Load` | あり（`EsReadOnlyBitmap`） | あり（`EsBitmap`） | ファイルから読み込む（中間バッファを作らない） |
| static | `Create`（4 版） | あり（`EsReadOnlyBitmap`） | あり（`EsBitmap`） | 指定サイズの画像（全ピクセル透明 / 指定色。 0 埋めする） |
| static | `CreateFilled` | あり（`EsReadOnlyBitmap`） | あり（`EsBitmap`） | 確保と**充填**を 1 回で行う（相互変換が使う） |
| static | `InstallPixels` | あり（`EsReadOnlyBitmap`） | あり（`EsBitmap`） | 呼び出し側の画素を**借用**する（複製しない） |
| static | `FromPixelCopy` | あり（`EsReadOnlyBitmap`） | あり（`EsBitmap`） | `ReadOnlySpan<byte>` から**複製**する |
| static | `FromBitmap` | あり（`EsReadOnlyBitmap`） | なし | 書き換え可能 → 読み取り専用（**凍結済みなら 0 コピー・未凍結なら複製**） |
| static | `FromReadOnlyBitmap` | なし | あり（`EsBitmap`） | 読み取り専用 → 書き換え可能（**常に複製**） |
| static | `FromPixmap` | あり（`EsReadOnlyBitmap`） | あり（`EsBitmap`） | ビュー → 画像（**常に複製**。 ビューの行幅を考慮して行ごとに写す） |

- **対称の規則**: 2 つの型は**同じ名前・同じ意味のメンバー**を持ちます（`なし` は書き込み不可能であることを表します）。 **書き込みに関するものだけ**（`Pixels` / `SetPixel` / `TrySetPixel` / `Clear` / `SetReadOnly`）が書き換え可能な型にあります。 **メンバーの並び順も同一**であり、書き込みのメンバーを足す位置だけが違います（並び順の規則は [`.github/コーディング規約.md`](../../../.github/コーディング規約.md) §5 の「メンバーの並び順」が単一所有します）。
- **変換の向きだけは型ごとに 1 つです**: `FromBitmap`（読み取り専用の型）と `FromReadOnlyBitmap`（書き換え可能な型）は、それぞれ「もう一方の型から自分を作る」入口です。 **役割は同じではありません**（前者は凍結状態で 0 コピーと複製を選び、後者は常に複製します）。
- **読み取り専用の型にも `Create` を置く理由**: 相互変換とテストが**どちらの権利の画像も作る**ためです（片方だけ別の書き方になると、変換を読むたびに「なぜ違うのか」を調べることになります）。 透明の画像は読み取り専用では書き込めないため用途は限られますが、`Create(w, h, color)` と `CreateFilled` はそのまま使えます。
- **`CreateFilled` と `InstallPixels` は引数以外も違います**（どちらも「画素を持つ画像を作る」入口ですが、役割が別です）:

| 観点 | `CreateFilled` | `InstallPixels` |
| --- | --- | --- |
| 所有権 | **自分が確保して所有する**（`Dispose` で解放。 GC でも解放される） | **借りるだけ**（解放しない。 `release` は破棄時に 1 回だけ呼ぶ通知） |
| メモリ | 内部で確保する（64 バイト整列） | 呼び出し側が確保済みの領域を指す |
| 初期化 | **充填コールバックで全領域を書く**（0 埋めを省く） | 既にある内容を**そのまま使う** |
| 失敗時 | 充填が例外なら確保した領域を解放する | 引数の検証のみ（外部の領域に触れない） |
| 費用 | 確保 + 充填 | ほぼ 0（**ゼロコピー**） |
| 用途 | 相互変換（他ライブラリの画素をコピーして取り込む） | 既に確保された画素を複製せずに扱う（Skia の `SKBitmap.InstallPixels` と同じ） |

**`EsPixmap`（0 コピーの読み取りビュー）のメンバー**:

| 種別 | メンバー | シグネチャ | 説明 |
| --- | --- | --- | --- |
| プロパティ | `Width` / `Height` | `int` | ビューの幅 / 高さ（ピクセル） |
| プロパティ | `Size` | `EsSizeInt` | ビューの幅・高さ（ピクセル） |
| プロパティ | `Stride` | `int` | **元画像のストライドのまま**（`幅 × 4` より大きい場合がある。 名前を画像と同じ `Stride` にするのは「1 ラインあたりのバイト数」が同じ概念であるため） |
| プロパティ | `ReadOnlyPixels` | `ReadOnlySpan<byte>` | 先頭から `Stride × Height` バイトのビュー（**行の余白を含む**） |
| ピクセル | `GetPixel` | `(byte B, byte G, byte e, byte A) GetPixel(int x, int y)` / `Color GetPixel(EsPointInt point)` | 画素の取得（**行幅を考慮する**。 ビューの左上が 0, 0）。 範囲外は `ArgumentOutOfRangeException` |
| 操作 | `Resize` | `EsBitmap Resize(int maxSize, EsImageScalingMode mode = WicFant)` | ビューを縮小した画像を作る（**切り出しの実体化を挟まない**） |
| 操作 | `ReduceColors` | `EsBitmap ReduceColors(int colorCount, EsDitherMode dither = None)` | ビューを減色した画像を作る（**切り出しの実体化を挟まない**。 **Windows 専用**） |
| ビュー | `ToPixmap` | `EsPixmap ToPixmap(EsRectInt rect)` | ビューの一部をさらに 0 コピーで切り出す |
| その他 | `ToSizeText` | `string ToSizeText()` | 寸法を `幅x高さ` 形式で返す |
| その他 | `IsDisposed` / `ThrowIfDisposed` / `Dispose` | `bool` / `void` / `void` | 破棄状態の判定と、元の画素への参照の返却（**画素は破棄しない**。 冪等） |

- **生成しない（入口は `EsReadOnlyBitmap.ToPixmap` / `EsBitmap.ToPixmap`）**: ビューは画像の一部を指すため、画素を持つ型から作ります。
- **書き込みの入口を持ちません**: 元の画素を書き換える場合は `EsBitmap.FromReadOnlyBitmap` で複製するか、元の書き換え可能な画像を使います。
- **操作（縮小・減色）を持つ理由**: ビューは**画素の読み取りだけ**を要する操作の対象になれます。 先に画像から切り出すと**実体化の複製**（行コピーと透明パディング）を払いますが、ビューをそのまま渡せばその分が要りません（縮小は実体化の複製が費用の大半を占めるため差が大きく、減色は計算が主であるため差が小さい）。 新しい画像を作る操作であり、ビュー自体は変更しません。
- **保存は持ちません**: 保存は画素をエンコードへ渡すため、行の余白を扱える符号化が必要です（現在のエンコーダーは密な領域を前提とするため、`FromPixmap` で画像にしてから `Save` を呼びます）。
- **寿命**: ビューは元の画素の参照を 1 つ持つため、**先に元を破棄しても読めます**（ただし元の内容の変化は見えます）。
- **画像にする場合**: `EsBitmap.FromPixmap` / `EsReadOnlyBitmap.FromPixmap`（**常に複製**）を使います。 `FromPixelCopy` に `ReadOnlyPixels` をそのまま渡すと**長さが合わず** `ArgumentException` になります（行の余白を含むため）。
- **ビューを渡せる相手**: コアの操作（`Crop` / `Resize` / `ReduceColors`）は**行幅を受け取る**ため、**行の余白を含むビューをそのまま渡せます**（実装は行単位に読み書きし、余白の画素を結果へ混ぜません。 実際に余白付きのソースで結果が変わらないことをテストで固定しています）。 外部の走査へ渡す場合は**行幅を一緒に渡してください**（密であることを前提にした走査は余白を画素として扱います）。
**画像を変更せずに新しい画像を作る操作（`Crop` / `Resize` / `ReduceColors`）と保存（`Save`）**:

**2 型が同じ名前のメンバー**として持ちます（実装は内部の 1 か所であり、型の違いは書き込みの入口だけです）。

| メンバー | シグネチャ（`EsReadOnlyBitmap` と `EsBitmap` の同じ形） | 説明 |
| --- | --- | --- |
| `Crop` | `EsBitmap Crop(int x, int y, int width, int height)` / `EsBitmap Crop(EsRectInt rect)` | 指定矩形を切り出す（**ソース範囲外は透明で埋める**。 位置関係は保たれる。 0 初期化は行わない） |
| `Resize` | `EsBitmap Resize(int maxSize, EsImageScalingMode mode = WicFant)` | 長辺を `maxSize` へ収める（**拡大は未サポート**。 速度と画質は `EsImageScalingMode`（WIC 5 種 + 自前 3 種）で選ぶ。 **Windows 専用**） |
| `ReduceColors` | `EsBitmap ReduceColors(int colorCount, EsDitherMode dither = None)` | 指定の色数へ減色する（パレット化。 **不可逆**。 ディザを選ぶ。 **Windows 専用**） |
| `Save` | `void Save(string filePath)` / `void Save(string filePath, EsImageSaveOptions options)` | ファイルへ保存する（[2.38](#238-画像のファイル入出力save--load)） |

- **同じ実装を 2 型のメンバーとして公開します（拡張メソッドにしません）**: 実装は内部の 1 か所（`EsBitmapBuffer` / `EsBitmapOperations` / `EsImageCodec`）に置き、公開の入口は**両方の型のメンバー**にします。 拡張メソッドにすると、**同じ操作が型の外へ 2 組並び**、型自身の能力（`Copy` / `GetPixel` / `Load` 等）と置き場所が分かれます（IntelliSense でも 1 か所にまとまりません）。 **共通の面（interface）は作りません**（復活させると、書き換え可能な画像を読み取り専用の面として**保持・後読みできる経路**ができ、兄弟にした理由（[2.39](#239-画像型の設計上の判断兄弟と借用を選んだ理由)）が崩れます）。
  - **代償**: 宣言が型ごとに必要です（**実装は 1 つのまま**）。 それぞれの型の `Crop` / `Resize` / `ReduceColors` / `Save` は内部の実装へ転送するだけであり、規則の記述（備考）は読み取り専用側（`EsReadOnlyBitmap`）が単一所有します。
- **縮小の方法は `EsImageScalingMode` が選びます**: `Wic` で始まる 5 つは `IWICBitmapScaler`（WIC）が、`Es` で始まる 3 つは**本ライブラリ**が計算します。 減色は `IWICPalette`（中央値分割）と `IWICFormatConverter`（8bpp）が行い、**本ライブラリは減色の計算を持ちません**（読み込み・保存と同じ実装を使うため、経路によって画素が変わりません）。 減色の比較の記録は §2.38 を参照してください。
- **減色の所要は元画像の画素数に比例します**: パレットの生成（中央値分割）と画素の割り当ては WIC が行い、**途中で打ち切る入口はありません**（打ち切ると色数が指定どおりになりません）。 所要の。 **縮小にも時間の上限を設けていません**（反復も収束も無い 1 回の走査であり、途中で打ち切ると画像の一部が書かれないまま返るため。 費用は寸法から予測できます）。
- **書き換え可能な画像を渡しても凍結しません**: 画素を読むだけの操作であるためです（`Save` / `Crop` / `Resize` / `ReduceColors` の後も書き続けられます）。 0 コピーで安定した内容を渡したい場合は、書き終えた時点で `SetReadOnly` を呼びます。
- **戻り値は書き換え可能な画像**です（生成した側が所有し、破棄します）。 読み取り専用で足りる場合は `Copy`（複製）または `ToPixmap`（0 コピーのビュー）を使います。
- **切り出しは 2 通りあります**: 画像の外側を含み**透明で埋めたい**場合は `Crop`（複製）、**内側だけ**を複製せずに読みたい場合は `ToPixmap`（0 コピーのビュー）です。

**他フレームワークの画像型との比較（一次資料で確認）**:

| 観点 | 本ライブラリ | Skia（`SKImage` / `SKBitmap`） | Avalonia | WinUI 3（WinAppSDK） | Win2D（`CanvasBitmap`） | System.Drawing |
| --- | --- | --- | --- | --- | --- | --- |
| 読み取り専用の表し方 | **兄弟**（互いに派生しない） | **兄弟型**（共通の親は `SKObject` のみ） | **継承**（`WriteableBitmap : Bitmap`） | **継承**（`WriteableBitmap : BitmapSource`）＋**単一型**（`SoftwareBitmap` はロックモードで切替） | 単一型（読み書き両方） | **継承**（`Bitmap : Image`） |
| 不変の表明 | `SetReadOnly()` / `IsReadOnly`（**凍結後の「取得」は例外**） | `SetImmutable()` / `IsImmutable`（宣言のみで強制しない実装がある） | 無し（`Bitmap` に書き込みの入口は無いが「不変」の表明ではない） | 型（`BitmapSource`） | 無し | 無し |
| ピクセルへの書き込み | `Pixels`（`Span<byte>`） | `SKBitmap.GetPixelSpan()` | `Lock()` → `ILockedFramebuffer`（**借用のオブジェクト**） | `WriteableBitmap.PixelBuffer`（`IBuffer`。 直接は書けない） | `SetPixelBytes`（**常に複製**） | `LockBits` |
| 外部メモリの借用の入口 | `InstallPixels`（両方の型に同じ名前）。 複製は `FromPixelCopy` と**名前で区別** | `InstallPixels`（複製の `FromPixelCopy` と**名前で区別**） | `WriteableBitmap(PixelFormat, AlphaFormat, IntPtr, …)` | `SoftwareBitmap.LockBuffer()` → `BitmapBuffer` → `CreateReference()`（`IDisposable` の連鎖） | 無し | `Bitmap(IntPtr, …)` |
| 読み取り専用 → 書き換え可能 | **複製**（費用は画素数に比例） | 複製（`SKBitmap.FromImage` は複製。 凍結済みなら逆向きの共有が 0 コピー） | 複製（静的変換も無く、`WriteableBitmap` を作って `CopyPixels`） | **即時の複製**（`CreateCopyFromBuffer` / `Convert`。 メソッド名が複製を明示） | 複製 | 複製（`Clone`） |
| 生ポインタの公開 | 無し（`ReadOnlyPixels` / `Pixels` を `fixed` で取る） | 有り（`GetPixels()`） | 有り（`ILockedFramebuffer.Address`） | 無し | 無し（`byte[]` のみ） | 有り（`Scan0`） |
| 0 コピーの切り出し | `ToPixmap`（**0 コピー**。 行幅は元のストライドのまま。 縮小・減色の対象にもなる） | `SKBitmap.ExtractSubset`（**複製しないビュー**。 縮小の `SKBitmap.ScalePixels` / `SKPixmap.ScalePixels` も併存する）/ `SKImage.Subset`（複製） | `CroppedBitmap`（**複製しない射影**だが**元の破棄で無効**） | 無し | 無し | `Clone(部分矩形)` は複製 / `Clone(全域)` はビュー（実体化は複製） |
| ピクセル形式の自由度 | **連続 BGRA8888・Premul に固定**（借用も連続のみ） | 任意の `RowBytes`・多数の `ColorType` / `AlphaType` | 数種 | 多数 | 多数 | 多数 |
| 破棄 | `IDisposable`（両方の型） | `SKObject : IDisposable` | `IDisposable`（`Bitmap` が宣言） | `SoftwareBitmap : IClosable`（表示型は GC） | `IDisposable` | `Image : IDisposable` |

- **出典**: SkiaSharp / Avalonia / System.Drawing / WinUI 3 / Win2D は各フレームワークのクラスリファレンスと公開 API を参照します。
- **借用と複製を名前で分ける点は Skia と同じです（優劣ではなく一致）**: `InstallPixels`（借用）/ `FromPixelCopy`（複製）という名前にしており（**両方の型で同じ名前**）、Skia の付け方と一致します。 **描画を担う上位の層は、読み取り専用の画像を非所有ビュー（複製なし）として描画 API へ渡します**（`ToPixmap` と同じ性質の入口です）。
- **読み取り専用の表し方は Skia と同じです（兄弟型）**: 本ライブラリも互いに派生しない 2 型にし、変換は `FromBitmap` / `FromReadOnlyBitmap` の 2 つだけです（Skia は `SKImage.FromBitmap` / `SKBitmap.FromImage`）。 **兄弟にした理由**は §2.39 を参照（継承だと未凍結の画素を読み取り専用として暗黙に渡せてしまうため）。
- **遅延コピー（読み取り専用の画像と画素を共有し、最初の書き込みで複製する仕組み）は持ちません**: 本ライブラリの書き換え可能な画像は寸法と色から生成し、`EsBitmap.FromReadOnlyBitmap` は画素を複製します。 0 コピーの共有は凍結と `FromBitmap`（凍結済みなら共有・未凍結なら複製）で得られるため、書き込み可能なビューを渡す入口（`Pixels`）と組み合わせると**いつ複製されたか分からない隠れた確保**になります（[2.39](#239-画像型の設計上の判断兄弟と借用を選んだ理由)）。
- **凍結は Skia の `SetImmutable` と同じ役割ですが、実行時に強制します**: 不変を宣言するだけでは、共有先の画素が変わる実装があり得ます。本ライブラリは凍結後の**取得**を拒否します（凍結の前に取得したビューは残ります）。
- **借用の入口を公開する点は WinUI 3 / Win2D と違います**: 借用は**借用先の寿命に依存する契約**を増やします（Avalonia の表示用のビューは元の破棄で無効化されます）が、複製の費用（画素数に比例）を避ける手段として有効なため、**名前で複製と区別したうえで公開します**。
- **書き込みの期間は型で表しません**: Avalonia の `Lock()` は借用オブジェクトの寿命で「借用している間」を表しますが、本ライブラリは `Pixels`（`Span<byte>`）を返します。 `Span` は `ref struct` のため**フィールドに保持できません**が、ローカルに置いたまま破棄すれば不正な書き込みになる点は Avalonia と同じです（借用中の破棄を型で防ぐ手段は、調査したどのフレームワークにもありません）。
- **Skia の `SKImage` が持つ能力（遅延デコード・GPU テクスチャ・ゼロコピーの部分ビュー）は持ちません**: Skia の `SKImage` は符号化データのまま寸法だけを持つことができ（画素を読み出さない）、`SKBitmap.Decode` は画素を全て読み込みます。 本ライブラリの画像は**常に CPU 上のフル バッファ**であり、2 型の違いは権利の表明だけです（メモリと速度は同一）。 遅延デコードが要る場面は、読み込みを遅らせる側（呼び出し側）で行います。

**速度と画質の傾向（数値なしの結論。 実測値は [`Result_Measurement.md`](Result_Measurement.md) が単一所有します）**:

- **切り出しは画素を複製しない経路と複製する経路に分かれます**。 複製しない経路は `ToPixmap` を使い、複製する切り出しは行ごとのコピーを行います。
- **縮小は WIC のスケーラーと本ライブラリのスケーラーから選べます**。 補間方式の所要と画質は [`Result_Measurement.md`](Result_Measurement.md) が単一所有します。
- **縮小で追加の立方畳み込み段階は設けません**。 拡大には対応しません。
- **費用の内訳は順に「中間画像を作らないこと」「色形式を変換しないこと」「補間の支持幅」**です。 縮小は WIC のスケーラーへ直接渡すため、コア側では中間画像も画素形式の変換も作りません。
- **`EsPixmap`（0 コピーのビュー）は、大きな画像の一部だけを対象にする場合に有利**です（**縮小は実体化の複製が費用の大半**であるため差が大きく、**減色は計算が支配的**であるため差は小さい）。 `GetPixel` は行幅を持つ分だけ画像型より遅くなりますが、**切り出しの複製が要りません**。
- **同じ操作の速さは型で変わりません**（`Crop` / `Resize` / `ReduceColors` / `Save` は同じ内部実装へ転送するため）。 差が出るのは**入口の有無**と**複製するか共有するか**だけです。

### 2.38 画像のファイル入出力（`Save` / `Load`）

コアの画像のファイル保存・読み込みです。 **公開面は画像型のメンバー（`Load` は静的・`Save` はインスタンス。 2 型が同じ名前を持ちます）**であり、画像型は画素と寸法を渡して **`EsImageCodec`**（§2.44）へ委譲します。 WIC（`windowscodecs.dll` の COM）を呼ぶ実装は `EsUtil.Platform/Core/src/Native/Win/Wic/WinWicImageCodec.cs` の `internal` クラスが単一所有します。 **Windows 専用**です。

| 型 | メンバー | シグネチャ | 説明 |
| --- | --- | --- | --- |
| `EsReadOnlyBitmap` / `EsBitmap` | `Save` | `void Save(string filePath)` | 画像をファイルへ保存する（**形式は拡張子が決める**。 2 型が同じ手順で保存する） |
| `EsReadOnlyBitmap` / `EsBitmap` | `Save` | `void Save(string filePath, EsImageSaveOptions options)` | 保存の形式とオプションを指定して保存する（**形式の指定は拡張子より優先され、拡張子が無ければ補完する**。 下記） |
| `EsReadOnlyBitmap` / `EsBitmap` | `SupportedFileExtensions` | `static IReadOnlyList<string> SupportedFileExtensions { get; }` | 保存に使える拡張子（**実行環境で書き出せる形式だけ**。 一覧は OS のエンコーダーから作り、試し書きが通った形式に限る） |
| `EsReadOnlyBitmap` | `Load` | `static EsReadOnlyBitmap Load(string filePath)` | ファイルから**読み取り専用の**画像を読み込む（形式は内容から判別する。 所有権は呼び出し側へ移る） |
| `EsBitmap` | `Load` | `static EsBitmap Load(string filePath)` | ファイルから**書き換え可能な**画像として読み込む（所有権は呼び出し側へ移る） |
| `EsReadOnlyBitmap` | `Load` | `static EsReadOnlyBitmap Load(string filePath, int maxSize)` | ファイルから**読み取り専用の**画像を**長辺が `maxSize` を超えないように縮小して**読み込む（WIC のスケーラーでデコードしながら縮小する。 0 以下は元の寸法。 拡大はしない） |
| `EsImageFileFormat` | （enum） | `Bmp` / `Png` / `Jpeg` / `Gif` / `Tiff` / `JpegXr` / `Heif` / `JpegXl` | 保存する形式（WIC のエンコーダーと 1 対 1。 通常は拡張子で足りるため、拡張子が無い場合と拡張子と違う形式で書きたい場合だけ使う） |
| `EsBitmap` | `Load` | `static EsBitmap Load(string filePath, int maxSize)` | ファイルから**書き換え可能な**画像として縮小して読み込む（`maxSize` の意味は読み取り専用の版と同じ） |
| `EsImageSaveOptions` | `Format` | `EsImageFileFormat? Format { get; init; }` | 保存する形式（`null` は拡張子が決める。 指定した場合は**拡張子より優先**し、拡張子が無ければ補完する） |
| `EsImageSaveOptions` | `IgnoreFormatMismatch` | `bool IgnoreFormatMismatch { get; init; }` | 拡張子と `Format` の食い違いを無視するか（既定 false = 例外）。 不変の `readonly record struct` であり、部分更新は `with` 式で行う |
| `EsImageSaveOptions` | `JpegQuality` | `int? JpegQuality { get; init; }` | JPEG と JPEG XR の品質（0〜100。 `null` は指定しない = WIC の既定） |
| `EsImageSaveOptions` | `ColorCount` | `int? ColorCount { get; init; }` | 減色（パレット化）して残す色数（2〜256。 `null` は減色しない。 **パレットを持てる形式でだけ使える**） |
| `EsImageSaveOptions` | `Dither` | `EsDitherMode? Dither { get; init; }` | 減色のディザ（`null` は `EsDitherMode.None`。 **減色する場合だけ指定できる**） |
| `EsImageScalingMode` | （enum） | `WicNearestNeighbor` / `WicLinear` / `WicCubic` / `WicFant`（既定）/ `WicHighQualityCubic` / `EsNearestNeighbor` / `EsBilinear` / `EsBox` | **縮小**の方法。 `Wic*` は WIC（読み込み経路と同じ実装）、`Es*` は本ライブラリの計算（速いが読み込み経路とは画素が違う） |
| `EsDitherMode` | （enum） | `None` / `ErrorDiffusion` | 減色のディザ（誤差拡散。 既定は `None` = ファイルが最も小さい） |

- **`Save` は 2 型のメンバーです（拡張メソッドにしません）**: 保存は**ピクセルを読むだけ**であり、書き換えの権利も要らないため実装は内部の 1 か所に置きますが、公開の入口は**両方の型のメンバー**にします（`Load` と同じ型にファイル入出力が並び、型自身の能力として IntelliSense に現れます。 置き場所の規則は §2.37）。 **保存は凍結しません**（書き換え可能な画像を保存した後も書き続けられます）。
- **保存に使える形式の一覧は画像型が公開します**: 形式を決める規則の単一所有は `EsReadOnlyBitmap.SupportedFileExtensions`（`EsBitmap` も同じ値を公開）であり、保存の実装がそこを参照します（一覧は型の能力であり、特定の実体を要さないため）。

- **`Load` は具体型の静的メソッドに置きます**: 戻したい型（読み取り専用 / 書き換え可能）を**呼び出し側が名指す**必要があるためです（静的メソッドは戻り値の型を共変にできないため、`EsReadOnlyBitmap.Load` と `EsBitmap.Load` の 2 つが要ります）。 書き換えが要る場合は `EsBitmap.Load` を使ってください（`EsReadOnlyBitmap.Load` の結果を `EsBitmap.FromReadOnlyBitmap` で複製すると、2 回目の複製が無駄になります）。 つまりファイル入出力の見え方は「**読むときは型を名指す（`Load`）／書くときはどちらの型でも同じ（`Save`）**」です。
- **`Save` / `Crop` / `Resize` / `ReduceColors` は画像型のメンバーです**: 実装は内部の 1 か所（`Save` は `EsBitmapBuffer.SaveToFile`、寸法の判断と入口は `EsImageCodec`、縮小の計算は `EsBitmapOperations`、減色は WIC）に置き、公開の入口は両方の型のメンバーです（規則と理由は §2.37）。 型の外に並ぶ操作は無く、`Copy` / `ToPixmap` と同じ「型自身の能力」として読めます。
- **実装は `internal` に隠します**: 形式の判別（拡張子 → エンコーダー）・WIC の呼び出し・状態値の例外化は 1 か所（「`WinWicImageCodec`」）が単一所有し、公開面（`EsImageCodec` と画像型の `Save` / `Load` / `SupportedFileExtensions`）はそこへ委譲するだけです。
- **実装の入出力は画像型を知りません**: 符号化は受け取ったピクセル バイト列を書き（`EncodeToFile`）、復号は**画像の生成処理を受け取ってデコード結果をその領域へ直接書きます**（`DecodeFromFile<T>`）。 コーデックが画像型（`EsBitmap` 等）を名指ししないため、画像型が要るのは公開面だけになります。 **中間バッファも追加のコピーも作りません**（デコード結果を画像の領域へそのまま書きます。 中間バッファを挟む方式に対して**読み込みで有利**であり、保存は両方式とも同じです）。
- **形式は既定では拡張子が決めます**: `Save` は拡張子から形式を選びます（形式の一覧は `SupportedFileExtensions` と同じく OS から作ります）。 大文字・小文字は区別しません。
- **形式を明示する入口を持ちます（拡張子の補完を含む）**: `EsImageSaveOptions.Format` を指定すると形式が優先されます。 指定しなかった場合は拡張子が形式を決めます。

  | `Format` | 拡張子 | `IgnoreFormatMismatch` | 結果 |
  | --- | --- | --- | --- |
  | 未指定 | 対応形式 | — | 拡張子の形式で保存する |
  | 未指定 | 無い・未対応 | — | `NotSupportedException` |
  | 指定 | 無い | — | **形式の標準拡張子を補完して保存**する（`shot` + `Png` → `shot.png`） |
  | 指定 | 一致 | — | そのまま保存する |
  | 指定 | 不一致 | false | `ArgumentException`（**ファイルは作りません**） |
  | 指定 | 不一致 | true | **指定形式で**与えられたファイル名へ保存する（拡張子と中身が食い違う） |
  | 指定 | 未対応 | false | `NotSupportedException`（拡張子が対応形式でない場合と同じ） |
  | 指定 | 未対応 | true | 指定形式で与えられたファイル名へ保存する |

- **補完に使う拡張子は形式ごとに 1 つに固定します**（`.bmp` / `.png` / `.jpg` / `.gif` / `.tif` / `.jxr` / `.heic` / `.jxl`）。 別名（`.jpeg` / `.tiff` / `.wdp` / `.heif` など）は受け付けますが補完には使いません（同じ形式に 2 つの候補があると、呼び出し側が保存先を予測できないため。 **OS が申告する並びは保証されない**ので、その先頭を補完に使わない）。
  - **食い違いを既定で例外にする理由**: どちらが呼び出し側の意図か読めないためです。 例外にしないと、拡張子を直し忘れたまま別形式で保存され、**拡張子と中身が食い違ったファイルが黙ってできます**。 `IgnoreFormatMismatch` は「承知の上で食い違わせる」ことを明示する入口です。
  - **どちらの値も COM の起動より前に判定します**（拒否される呼び出しは WIC を起動しません）。
- **未対応の拡張子は例外にします**: PNG 等へ黙って差し替えると、呼び出し側が意図した形式と違うファイルができて気付かないためです（`NotSupportedException`。 対応形式の単一所有は `EsReadOnlyBitmap.SupportedFileExtensions`）。
- **保存のオプションを指定できます**: `Save(string, EsImageSaveOptions)` は指定した値だけを WIC のエンコーダー オプション（`IPropertyBag2` の `ImageQuality`。 減色は自前の計算）として渡します。

  - **`JpegQuality` は値が大きいほど画質が良くファイルも大きくなります**（0〜100。 変化の乏しい画像では差が出ません）。
  - **既定は明示した品質と一致しません**: 品質を指定しない場合は **WIC の既定**が使われるため、「既定のまま」と「品質 75 を明示」は別物です。 調整しない場合は `Save(string)` を使ってください。
  - **単色の画像では効きません**: 変化の乏しい画像はどの品質でも同じように圧縮されます。

  ファイル サイズと復号した画素の比較結果は [`Result_Measurement.md`](Result_Measurement.md) を参照してください。
- **公開するオプションは品質だけにします**: WIC の JPEG / JPEG XR エンコーダーは `IPropertyBag2` の `ImageQuality`（0.0〜1.0 の実数）で品質を受け取ります。 公開面は 0〜100 の整数 1 つに留めます（**効果が確認できた値だけを公開する**方針。 [`.github/コーディング規約.md`](../../../.github/コーディング規約.md) の YAGNI）。

- **オプションの値は形式ごとに検証します**: 使えない形式へ設定すると `NotSupportedException`、JPEG の品質が 0〜100 の範囲外なら `ArgumentOutOfRangeException`、**減色しない保存（`ColorCount` が `null` かつ GIF 以外）へ `Dither` を設定すると `InvalidOperationException`** です（黙って無視すると「設定したのに効かない」ことに気付かないため。 また上限へ丸めると、呼び出し側が指定した値と実際の出力が食い違います）。 検証は **COM の起動より前**に行うため、拒否された呼び出しは WIC を起動しません。
- **形式の網羅性は OS に委ねます**: 固定の一覧を持たず、`IWICImagingFactory::CreateComponentEnumerator` で登録済みのエンコーダーを列挙してコンテナ GUID と拡張子を受け取ります。 そのうえで **8x8 の試し書きが通った形式だけ**を `SupportedFileExtensions` に残します（列挙に現れても本ライブラリの画素から書けない組み合わせがあるため）。 **コーデック拡張（Store アプリ）が入っていない環境では、その形式は一覧から外れます**（保存時に `NotSupportedException`）。 WebP は**デコーダーは OS にあるがエンコーダーが無い**ため一覧に入りません（読み込みは可能）。
- **減色（パレット化）を指定できます**: `EsImageSaveOptions.ColorCount` を指定すると、保存の前に
  `EsReadOnlyBitmap.ReduceColors`（`ReduceColors(int, EsDitherMode)`。 両方の型が同じ名前のメンバーを持ちます）と同じ計算で減色し、**8bpp のインデックス カラー（パレット付き）として**書きます。 **`Dither` はこの計算へそのまま渡します**（段階の意味は `EsImageQuality` / `EsDitherMode` の備考が単一所有します。 減色しない保存へ指定すると `InvalidOperationException` です）。

  - **32bpp のまま減色しても意味がありません**: WIC のエンコーダーは 32bpp の入力をパレット画像にしません
    （減色の効果は圧縮率の向上だけであり、BMP では 1 バイトも減りません）。 **8bpp のインデックス カラーとして渡すと
    パレット画像になります**。
  - **BMP の圧縮方式は公開しません**（WIC の BMP エンコーダーへ圧縮の指定を渡していないため、常に無圧縮です）。 減色した BMP も無圧縮のままです。
  - **GIF は指定が無くても常に量子化して書きます**: GIF はパレットが必須の形式です。 自前の量子化は透明な画素を透明なパレットの色へ割り当てるため**透過が保たれ**ます（結果は [`Result_Measurement.md`](Result_Measurement.md) を参照）。
- **減色を受け付けない形式へ指定すると例外になります**（`NotSupportedException`）。 可否は**エンコーダーの返答で決まります**（8bpp のインデックス カラーを要求して、`SetPixelFormat` が別の形式を返したら書けません）。
  - **透過の扱い**: **形式ごとに保存できるアルファが違います**。 減色はアルファも色の一部として扱うため（4 段階に量子化）、**透明な画素は透明なパレットの色へ寄ります**。

    | 形式 | 減色しない場合 | 減色した場合 | 理由 |
    | --- | --- | --- | --- |
    | PNG | **8 ビットのアルファを完全に保存**（色の種類 6 = RGBA。 デコードし直しても画素のアルファが一致する） | **パレットのアルファを保存**（`tRNS` を書く。 アルファの段階はそのまま残る） | PNG はパレットごとのアルファ（`tRNS`）を持てる |
    | GIF | **完全透明を保存**（GIF は常に自前の量子化で書く。 下記） | **完全透明を保存**（透明の色番号を書く。 半透明は不透明になる） | GIF は 1 ビットの透過しか持てない |
    | BMP | アルファを**保存しない** | 同左（パレットのアルファも無視される） | BMP はアルファを持てない |
    | JPEG | アルファを**保存しない** | 減色を指定できない | JPEG はアルファを持てない |

    - **減色しない PNG は透過を保ちます**（デコードし直しても画素のアルファが一致します）。 減色した場合も `tRNS` により**保たれます**。
    - **GIF は指定が無くても自前の量子化で書きます**: GIF はパレットが必須であり、32bpp のまま渡すと透過を保てません。 自前の量子化は透明な画素を透明なパレットの色へ割り当てるため透過が保たれます（読み戻しても円の外のアルファは 0）。 **副次的にファイルが小さく画質も良くなります**。
    - **半透明は減色で 4 段階へ量子化されます**（0〜63 / 64〜127 / 128〜191 / 192〜255。 段階の境界の値はそのまま残り、中間の値は段階の平均になります）。 **RGBA を平均するため、半透明の色は元の値とわずかに違います**（透明と不透明は完全に一致します）。
    - **切り出しのパディング（透明）を持つ画像も減色できます**（32x32 の画像から 48x48 を切り出して 8 色へ減色しても、PNG / GIF とも透明の画素はそのまま残る）。
  - **ディザは既定では行いません**: ディザはパレットの色を交互に置くため保存のファイルが**大きくなります**。 本ライブラリはファイル サイズを下げる目的で減色するため、`EsDitherMode.ErrorDiffusion` を明示された場合だけ行います（**減色だけの場合よりファイルは大きくなります**。 **平坦な色の画像は変化しません**。 縞が消えるかどうかの判断は `EsDitherMode` の備考が単一所有します）。
  - **減色したファイルはどの形式でも 32bpp のままより小さくなります**（**減少量は形式と内容で決まります**: 写真風の PNG で最も大きく減り、次にスクリーンショット風の PNG、無圧縮の BMP、元から量子化されている GIF の順に小さくなります）。 減色した結果も `Load` で読み戻せます（BMP は画素が**完全一致**します）。 実測値は [`Result_Measurement.md`](Result_Measurement.md) を参照してください。
  - **外部ライブラリ・外部ツールとの関係（数値なしの結論）**:

    - **減色は OS の WIC で行います**（外部ツールも外部ライブラリも要しません）。 パレットは中央値分割、割り当ては最近傍（ディザは誤差拡散）です。 画面キャプチャ風の画像では画素が完全に一致し、写真風の画像でも実用の範囲に収まります（所要と PSNR は [`Result_Measurement.md`](Result_Measurement.md) が単一所有します）。
    - **ファイル サイズが最小なのは OptiPNG**（WIC よりわずかに小さい）であり、**減色の画質が最も良いのは pngquant** です。 どちらも外部実行ファイルを要します。
    - したがって本ライブラリは **「OS の API だけで完結し、サイズと画質が実用の範囲に入る」** 点を採ります。
    - 所要・サイズ・色差の実測値は [`Result_Measurement.md`](Result_Measurement.md) を参照してください。
    - **外部ライブラリの候補と制約**: **SixLabors.ImageSharp** は減色・ディザ・PNG 圧縮レベル・
      **BMP 8bpp パレット出力**まで備えますが、**v4 はライセンス キーが無いとビルドが失敗し**（`error : No Six Labors license found`）、ビルドが通る v3 系は**既知の脆弱性**を持ちます。
      **Magick.NET-Q8** は Apache 2.0 系でライセンスと脆弱性に問題がありませんが**ネイティブを同梱**し、本実装より遅く大きい。
      **SkiaSharp（導入済み）は減色の API を持ちません**（`SKPngEncoderOptions`（`FilterFlags` / `ZLibLevel`）・
      `SKJpegEncoderOptions`（`Quality` / `Downsample` / `AlphaOption`）・`SKWebpEncoderOptions`（`Compression` / `Quality`）だけ）。
      **NetVips** は pngquant と同じ libimagequant を積みますが**ネイティブが LGPL** です。
  - **減色を既定にしない理由**: 減色は**不可逆**であり、既定の `Save` の「見た目を変えずに書き出す」期待と衝突します。
    また効果は形式と内容に強く依存します（写真風の画像ほど小さくなります）。 明示した場合だけ行います。
- **エンコード・デコードは WIC（`windowscodecs.dll` の COM）を直接呼びます**（宣言は CsWin32 が `wincodec.h` から生成します（`EsUtil.Platform/Core/src/NativeMethods.txt`）。 呼び出しの補助（生成・解放・画素の入出力）は `EsUtil.Platform/Core/src/Native/Win/Wic/WinWicFactory.cs`、形式の一覧は `WinWicFormats.cs`、符号化・復号は `WinWicImageCodec.cs` が単一所有し、入口は `EsImageCodec.cs` です）。 **外部パッケージを参照しません**（Windows に標準で入る OS コンポーネントだけを使います）。
- **本機能は Windows 専用です**: WIC は Windows にのみ存在します。 公開メンバー（`Save` / `Load` / `SupportedFileExtensions`）は `SupportedOSPlatform("windows")` で限定します。 本ソリューションは Windows デスクトップ専用アプリのため実害はありません（コアは可搬な層ですが、`EsUtil.Platform/Core/src/Native` だけが Windows に依存します）。
- **COM の宣言は CsWin32 が生成します（vtable を手で並べません）**: 生成された型は vtable を**関数ポインターの表**として持つため、**メソッドの位置を数え間違えません**。 生成には `allowMarshaling: false`（`EsUtil.Platform/Core/src/NativeMethods.json`）が必要です（既定のモードでは COM インターフェイスが**マネージド クラス**として生成され、ポインターで扱えません）。 この設定では `string` を受け取る補助が消えるため、`PCWSTR` / `Span<char>` を使います。
- **COM の初期化は `WinWicFactory` が単一所有します**（プロセスで 1 回だけ `CoInitializeEx` を呼び、`CLSID_WICImagingFactory` を都度生成します）。 **`RPC_E_CHANGED_MODE`（`0x80010106`）は成功として扱います**。 **プロセス全体に及ぶ副作用はありません**（スレッドは増えず、解放されない参照カウントも取りません）。
- **初期化を前倒しする公開 API は持ちません**: 初期化は `WinWicFactory`（`internal`）が単一所有するため、ホストからは呼べません。 初期化のコストは最初の `Save` / `Load` が負担します。
- **`[ComImport]` も `[GeneratedComInterface]` も使いません**: `[ComImport]` は Native AOT で `NotSupportedException` になります。 `[GeneratedComInterface]` は動きますが、**vtable の位置を宣言順で決める**ため、使わないメソッドを位置合わせで並べる必要があり、**取り違えると `0xC0000005` になります**。 CsWin32 の生成物はこの誤りを構造的に防ぎます。
- **COM の解放は明示します（GC に任せません）**: Native AOT では `Marshal.ReleaseComObject` / `Marshal.FinalReleaseComObject` が使えないため、生成された `Release()` を `try/finally` で呼びます（GC 任せにすると解放の時期を読めない）。 **WIC にファイルを開かせません**（`IWICStream::InitializeFromFilename` を使うと解放までファイルが開いたままになるため）。 読み書きは**メモリ ストリーム**（`CreateStreamOnHGlobal`）で行い、ファイルは `System.IO.File` が開いて閉じます。
- **エンコーダーのキャッシュは `NoCache` を使います**: メモリ ストリームでは `WICBitmapEncoderCacheInMemory`（0）も `WICBitmapEncoderCacheTempFile`（1）も `WINCODEC_ERR_UNSUPPORTEDOPERATION`（`0x88982F81`）で初期化に失敗し、`WICBitmapEncoderNoCache`（2）だけが成功します（列挙値は `wincodec.h` の定義どおり）。
- **形式の一覧は OS から取ります（固定の一覧を持ちません）**: `IWICImagingFactory::CreateComponentEnumerator`（`WICEncoder`）で登録済みのエンコーダーを列挙し、**コンテナ GUID と拡張子を OS から受け取ります**。 そのうえで **8x8 の試し書きが通った形式だけ**を一覧へ残します（列挙に現れても、本ライブラリの画素（BGRA8888）から書けない組み合わせがあるため）。 結果は初回のアクセスで 1 度だけ調べます。 **パレットを要求する形式は、エンコーダーへの問い合わせ（`IWICBitmapFrameEncode::SetPixelFormat` が返す形式）で見分けてからインデックス カラーで試します**。 **形式ごとの対応を固定の一覧で持ちません**（OS とコーデック拡張で変わるため）。
- **エンコーダーが返した画素形式に合わせて並びを直します**: アルファ乗算済みの BGRA（`GUID_WICPixelFormat32bppPBGRA`）を要求しても、PNG / TIFF / DDS はアルファ乗算なしの BGRA、JPEG は 24bpp の BGR、HEIF は 32bpp の BGR、JPEG XL は RGBA を返します。 エンコーダーは形式を変換しないため、**返された形式に合わせてから書きます**（BMP だけは要求どおりなのでコピーを作りません）。
- **本機能はプロセス全体に及ぶ副作用を持ちません**: GDI+ の `GdiplusStartup` が起こす「バックグラウンド スレッド +1」「解放されない参照カウント」「初回の遅延」は **WIC では起きません**。 判断の記録は [`SPEC_System.md`](SPEC_System.md) §7.1 を参照してください。
- **Native AOT**: 本機能は CsWin32 の生成物（関数ポインター）だけを使い、**実行時マーシャリングを使いません**。
- **HEIF は 8x8 未満の画像を書けません**: 8x8 以上は往復できますが、8x7 / 8x6 / 4x4 は保存自体は成功するものの**読み戻すと `0x80070057`** になります（HEVC の最小の符号化単位）。 読めないファイルを作らないため、保存の前に `NotSupportedException` にします。
- **JPEG XR と HEIF のピクセル形式は形式ごとに解決します**: JPEG XR は `32bppPBGRA` を受け付けます（往復の誤差は非可逆の範囲。 可逆の指定は公開していません）。 HEIF のエンコーダーは `32bppBGR`（アルファ無し）を要求するため、**透過は失われます**（`32bppPBGRA` を要求すると `SetPixelFormat` が `32bppBGR` を返す）。 並びの変換は自前の 1 パスで行います（画素の複製を WIC の変換器へ回すと 1 枚分の `IWICBitmap` が余計に要るため）。

- **速度**: 本ライブラリは WIC だけを使います（読み込み・保存の所要は [`Result_Measurement.md`](Result_Measurement.md) が単一所有します）。

- **保存したファイルの大きさ**: JPEG の品質と減色の指定が効きます（形式ごとの大きさは [`Result_Measurement.md`](Result_Measurement.md) が単一所有します）。

  - **可逆形式（BMP / PNG / TIFF）は往復の誤差が 0** です（画素は完全に一致します）。 テストが往復の一致を検証しています。
  - **JPEG は非可逆**です（品質を上げるほど誤差が減り、ファイルが大きくなります）。
  - **GIF は 2 値の透過**しか持てません（完全透明は残り、半透明は不透明になります）。 PNG は 8 ビットのアルファを保ちます。
  - 形式ごとの圧縮効率・パレット生成の差は画像の内容と API 側の実装に依存するため、**数値は画像によって変わります**。

- **制限**: JPEG / BMP / HEIF はアルファ（透明度）を保存できません（形式の仕様、またはエンコーダーがアルファ無しの画素形式を要求するため。 透過を保つ場合は PNG / TIFF / JPEG XR を選ぶこと）。 `Load` は**縮小読み込みをしません**（元の寸法でデコードする）。 小さく表示するだけの用途は **`Load(string, int)`** を使う（WIC のスケーラーでデコードしながら縮小するため、原寸のバッファを確保しない）。 `Resize` は原寸でデコードしてから縮小するため、原寸のバッファが一時的に必要になる。
- **例外**: `Load` は存在しない・画像として解釈できないファイルで `ArgumentException` を投げます（WIC はどちらも同じ状態値を返すため区別しません）。 エンコード・デコードの失敗は `Win32Exception`（WIC の HRESULT を保持）で通知します。

### 2.39 画像型の設計上の判断（兄弟と借用を選んだ理由）

画像型の設計上の判断と、その理由です。 **実装を変えるときに同じ検討を繰り返さないため**に残します。

**1. 権利は具象型 2 つで表します（面（interface）を作りません）**: 読み取り専用と書き換え可能の違いは**権利の表明**であり、実装の差し替え点ではないため、一般的なインターフェイスの意味とは役割が違います。

- 境界の受け口を 1 つに見せるためだけに面を作ると、**型の数を増やす利益より、使い分けを覚える費用の方が大きくなります**（画素を自前で持つ実装は想定していません）。
- 受け取る型を具象型にしても「受け取った側は書けない」は保たれます（読み取り専用の型で受けるため）。 キャストを避ける必要がある場面（保存・切り出し・縮小・減色）は、**両方の型が同じ名前のメンバーを持つ**形で解決しています（実装は内部の 1 か所。 §2.37）。
- 破棄状態（`IsDisposed`）の判定も**型ごとに揃います**（コアの実体そのものを見れば足ります）。

**2. `EsBitmap` と `EsReadOnlyBitmap` は互いに派生しません（兄弟）**: 継承にすると**未凍結の画素を読み取り専用として暗黙に渡せます**（upcast が無料のため）。 受け取った側は「内容が変わらない」ことを前提にしますが、渡した側が書き続ければ画素は変わり、**約束が静かに破れます**。 兄弟ならその経路が型で消え、渡すには `FromBitmap`（凍結状態で 0 コピー / 複製を選ぶ）を通すしかありません。 継承を選ぶ理由（切り出し・縮小・保存へ渡すたびに型が合わない）は、この安全性に劣ります（Skia 自身が兄弟型で成立しています。 `SKImage` と `SKBitmap` は兄弟で、共有は `SKImage.FromBitmap` が凍結状態で判断します）。 代償は無料の upcast が無いことです（`FromBitmap` を 1 回呼ぶ）。

- **同じ種類の誤りを繰り返さないための規則**: API を変える前に、**参照実装（Skia）の規則を先に確かめる**（実装の摩擦だけを見て規則の一致を確かめないと、「摩擦が少ないが保証が弱い」構造を選んでしまいます）。

- **兄弟型でも利点（同じ実体を 2 つの型で見せない）は失われません**: 書き換え可能な画像を読み取り専用として渡すと、相手は書き込みの入口を持ちません。 同じ実体を書き換え可能な側が変える可能性は残りますが、それは**凍結**（`SetReadOnly`）で明示的に止められます（兄弟型では「書き換え可能な側の書き込みが読み取り専用側の画素を変える」ことすら型では防げず、実体の共有を避けるしかありません）。

**3. 遅延コピー（copy on write）を持ちません**: 読み取り専用の画像から書き換え可能な画像を作るときに**バッファを共有し、最初の書き込みでだけ複製する**仕組みです。

- **本番で必要になる場面がありません**: 画像から書き換え可能な画像を作るのはテストだけで、本番は寸法と色で生成します。
- **調査したどのフレームワークも遅延コピーを持ちません**（Skia / Avalonia / System.Drawing / WinUI 3）。 遅延複製が実務で成功しているのは「値のように頻繁にコピーされ、生のバッファを外へ渡さない型」であり、書き込み可能なビューを渡す API と組み合わせると、**いつ複製されたか分からない隠れた確保**になります（`Pixels` を取った瞬間に全領域コピーが走りうる）。
- **0 コピーの共有は凍結で得られます**: 読み取り専用の型（書き込みの入口が無い）＋ `SetReadOnly` で、共有しても内容が変わらないことを保証できます。

**4. 借用（`InstallPixels`）を公開します**: 他フレームワークのビットマップ・アンマネージドの領域・共有メモリを複製せずに扱う入口です。

- **複製（`FromPixelCopy`）と名前で区別します**（Skia と同じ付け方）。 複製の費用は**画素数に比例する**ため、既に画素がある場合に払う理由がない場面があります。
- **借用先の寿命に依存する契約が増える**という代償は受け入れています（Avalonia の表示用のビューは元の破棄で無効化されます）。 代償を減らすため、解放のコールバック（`release`）を任意で受け取り、**解放の経路は `SafeBorrowedBuffer` の 1 か所**に保っています。 WinUI 3 / Win2D は借用の入口を公開しませんが、本ライブラリは汎用のライブラリであり、**複製を避ける手段が要る場面が想定される**ため公開します。

**5. 凍結（`SetReadOnly`）で書き込みを止めます**: Skia の `SetImmutable` と同じ役割ですが、**凍結後の取得を例外にします**（Skia の凍結は宣言のみであり、凍結後も `SetPixel` / `GetPixelSpan` / `Erase` で書けて、`InstallPixels` はフラグを false に戻します）。 **限界は 1 つだけ**です: 凍結の前に取得したビュー（`Span`）は残ります（取得時にしか判定できません。 Skia も同じ）。 **凍結は画素領域の共有状態に効かせます**（実体ごとに持つと、共有した実体を通した凍結が他の実体へ届かず「凍結したのに書ける」状態が残るため）。 型で保証できるのは「この型では書けない」ことだけであり、「内容が変わらない」ことは凍結状態に応じた入口（`EsReadOnlyBitmap.FromBitmap`）で得ます（Skia も凍結していない `SKBitmap` からは複製し、凍結済みなら共有します）。

- **「読み取り専用として渡す」と「凍結する」を分けています**: 渡すだけで凍結すると、生成した画像へ切り出し・保存を呼んだ後に書き続けられません。 凍結は書き終えた時点で明示的に行います。

**6. 画素ビューの名前を `Memory<T>` に合わせます**: 書き換え可能な型の無印（`Pixels`）を `Span<byte>`（書き込み可能）、読み取り専用のビューを `ReadOnlyPixels` にします。

- **書き換え可能な型では書き込みが本題**であり、無印が書き込み可能である方が名前と役割が一致します（`Memory<T>` に対する `Span<T>` と同じ関係）。
- 読み取り専用のビューは**どちらの型にも同じ名前で置く**ため、**名前と返る型が一致します**（同じ名前で型だけが変わる取り違えが起きません）。

**7. 複製は `Copy`、共有は `FromBitmap` / `ToPixmap` と名前で分けます**: 複製は費用が名前から読める **`Copy`**（どちらの型でも独立した画素）、共有は **`FromBitmap`**（凍結済みの画像）と **`ToPixmap`**（読み取りビュー）に分けます。 `Clone` は「安い複製」を期待させる名前であり、**同じ名前が型によって逆の費用を意味する**取り違えを生むため使いません（Skia も `SKBitmap.Copy` が複製で、共有は `SKImage.FromBitmap` と名前が別です）。

**8. 0 コピーの切り出しビュー（`EsPixmap`）を持ちます**: 他フレームワークも**ビューと複製の両方**を持っています（Skia の `SKBitmap.ExtractSubset` は元と双方向に書き込みが伝わるビュー（行幅は元のまま）であり、`SKImage.Subset` は複製です）。 `Crop` は複製であるため、**読み取り専用のビュー**を `EsReadOnlyBitmap.ToPixmap(rect)` として持ちます。 ビューは行幅を持つため（元のストライドを保つ）、`ReadOnlyPixels` は行の余白を含み、画素は `GetPixel` で読みます。 **範囲は元画像の内側に限ります**（ビューは透明で埋められないため。 外側を含む切り出しは `Crop`）。 元の寿命に依存せず（参照を 1 つ持つ）、**先に元を破棄しても読めます**。

**9. 任意のストライド・ピクセル形式は受け入れません**: Skia の画像は任意の `RowBytes` と多数の `ColorType` / `AlphaType` を表せますが、本ライブラリは**連続した BGRA8888（アルファ乗算済み）に固定**しています。 理由は (1) 相互変換と画素処理（切り出し・縮小・減色・保存）が**ストライドを計算せずに 1 本の連続した領域として扱える**こと、(2) 扱う画像（画面キャプチャ・GDI+ のデコード結果）がどれもこの形式に揃うことです。 **借用（`InstallPixels`）も連続した領域に限ります**（行パディングがある領域は `ArgumentException`）。 任意形式が要る場面は、**取り込む時点で変換**します。

**10. 座標が範囲外の場合は `ArgumentOutOfRangeException`** を投げます。 `IndexOutOfRangeException` はランタイムが予約した例外であり、送出を禁じるアナライザー（`CA2201` / `MA0012`）があるため使いません（`System.Drawing.Bitmap.GetPixel` も `ArgumentOutOfRangeException` を投げます）。 **判定を入れる理由**: 境界を跨いだ座標はバッファの内側に落ちるため、判定しないと隣の行の画素が静かに変わります。

### 2.40 `Native.Win.SystemWindowCommands`（静的クラス）

ウィンドウの標準メニュー（左上のアイコンの押下で出す）から実行する操作です。 移動・サイズ変更は OS のモードへ入ります（アプリ側でマウス追従を実装しません）。

| メンバー | 内容 |
| --- | --- |
| `TryBeginMove(EsPlatformHandle)` | ウィンドウの移動を開始する（`WM_SYSCOMMAND` / `SC_MOVE`） |
| `TryBeginSize(EsPlatformHandle)` | ウィンドウのサイズ変更を開始する（`WM_SYSCOMMAND` / `SC_SIZE`） |
| `TryRestore(EsPlatformHandle)` | ウィンドウを通常状態へ戻す（`WM_SYSCOMMAND` / `SC_RESTORE`） |
| `TryMinimize(EsPlatformHandle)` | ウィンドウを最小化する（`WM_SYSCOMMAND` / `SC_MINIMIZE`） |
| `TryMaximize(EsPlatformHandle)` | ウィンドウを最大化する（`WM_SYSCOMMAND` / `SC_MAXIMIZE`） |
| `TryClose(EsPlatformHandle)` | ウィンドウを閉じる（`WM_SYSCOMMAND` / `SC_CLOSE`） |

**失敗しても例外にしない**（コマンドを送れなかった場合は `false`）。 操作できない状態でもウィンドウは動作し続けます。

`Native.Win.WinSystemMenu.TryShow(EsPlatformHandle, EsPointInt?)` は標準システムメニューを表示し、選択された操作を実行します。表示位置を省略した場合はカーソル位置を使います。無効なハンドルまたはメニュー取得に失敗した場合は `false` を返します。

### 2.41 `Caching.CapacityLimitedCache<TKey, TValue>`（sealed class）

生成にコストがかかる値をキー単位で共有する容量制限付きのキャッシュ（Flyweight・スレッド安全）です。 **容量管理を本型が単一所有**するため、利用側は同じ処理を書きません。

| メンバー | 内容 |
| --- | --- |
| `CapacityLimitedCache(Func<TKey, TValue> factory, int capacity = 128, IEqualityComparer<TKey>? comparer = null)` | 値を生成する関数・最大保持数・キーの比較を指定する |
| `GetOrAdd(TKey key)` | 未登録なら生成して登録する（**生成はロックの外**。 上限に達していたら最も長く使われていない値を 1 件だけ退避する） |
| `TryGetValue(TKey key, out TValue value)` | 生成せずに取得する（一覧の「生成済みだけをその場で表示する」用途） |
| `Capacity` / `Count` / `Clear()` | 最大保持数（設定可）・保持数・全消去 |

- **上限は設定できます**（一覧が表示する件数のように、呼び出しのたびに決まる上限があるため）。
- **`IDisposable` の値は破棄してから消します**（画素や GDI ハンドルを残さない）。 生成の競合で捨てる値も同様です。
- **`EsUtil.Platform.Core` に置く理由**: アプリ固有の知識が無く、4 つの UI 版とコントロールから使えるためです（アプリ層に置くとコントロールから参照できません）。

### 2.42 `Svg.SvgIconSource`（sealed class） / `Svg.SvgIcon`（record struct）

SVG アイコンの**読み込み元**を表し、解析結果を共有します。 読み込み元は 3 通りです。

| 読み込み元 | キー |
| --- | --- |
| `FromEmbeddedResource(Assembly, string namePrefix)` | 前置きを除いたリソース名 |
| `FromDirectory(string directory)` | ファイル名（読み込みのたびに走査する） |
| `FromText(string svg)` | 任意（テキストは 1 件だけ） |

| メンバー | 内容 |
| --- | --- |
| `Load(string key)` | `SvgIcon`（viewBox・パス データ・塗りの色）を返す。 読めない場合は空のアイコン |
| `TryLoad(string key, out SvgIcon icon)` | 成否を返す |
| `EnumerateKeys()` | キーの一覧 |

- **XML の解釈は `System.Xml.Linq.XDocument` を使います**（要素の入れ子・属性の順序・実体参照の扱いを自前で持たない）。 パス データ（`d` 属性）の解釈は `Svg.SvgPathParser` が担います。
- **`SvgPathParser.Parse(string? data)`** は `SvgPathFigure` の列を返します（直線 `M` / `L` / `H` / `V`、曲線 `C` / `S` / `Q` / `T`、閉じる `Z`。 **2 次ベジェ（`Q` / `T`）は等価な 3 次ベジェへ変換**して返し、未対応のコマンドは空の列）。
- **`SvgPathRasterizer.Rasterize(IReadOnlyList<SvgPathFigure>, int size, uint argb)`** は図形を `size` × `size` の BGRA8888 画素へ展開します（図形の外接矩形を一辺いっぱいへ内接させる）。 変換は `SvgPathFitMath.Resolve` が単一所有します。
- **`SvgPathFitMath.Resolve(EsRect bounds, int size)`** は外接矩形の縦横比を保って一辺 `size` の枠へ内接させる変換（`SvgPathFit`。 `Scale` / `OffsetX` / `OffsetY`）を返します。 拡大率は縦横の小さい方で、余白は均等に割り付けます。 適用順は「拡大してから平行移動」（`x' = x * Scale + OffsetX`）です。 退化した矩形（幅・高さが 0 以下）または `size` が 0 以下の場合は `null`。 各 UI が自前の描画 API（ジオメトリの変形・GDI+ の変換など）でアイコンを描くときにも同じ変換を使います。
- **解析結果を UI 非依存の形で返す理由**: 各 UI 版は自分の描画 API へ写すだけであり、解析を UI 版へ複製すると片方だけ直したときにアイコンの形がずれます。 **SVG のパス構文を解釈する .NET 標準の API は無い**ため、パス データの解析だけは自前で持ちます（`System.Drawing.Drawing2D` は外部パッケージかつ Windows 限定、WPF の `Geometry.Parse` は UI 依存）。

### 2.43 `Imaging.EsImageFileExtensions`（static class）

一覧に並べる画像ファイルの拡張子の判定です（**保存できる形式より広い**: `.webp` は一覧に並べるが本ライブラリでは保存しない）。

| メンバー | 内容 |
| --- | --- |
| `All` | 先頭のドットを含む拡張子の集合（`.png` / `.jpg` / `.jpeg` / `.bmp` / `.gif` / `.tiff` / `.tif` / `.webp` / `.jxr` / `.wdp` / `.heic` / `.heif` / `.jxl`） |
| `IsImageFile(string path)` | 拡張子だけを見て判定する（大文字・小文字を区別しない） |

### 2.44 `EsImageCodec`（static class）

画像の**符号化・復号と形式の窓口**です（Windows の WIC を汎用に扱います）。 **画像型に依存しません**: 画素は `ReadOnlySpan<byte>`（BGRA8888・アルファ乗算済み）+ 寸法 + 行幅で受け渡すため、`EsBitmap` を作らずに他の UI のビットマップ（`Avalonia.Media.Imaging.WriteableBitmap` など）の画素をそのまま渡せます。 画像型（`EsReadOnlyBitmap` / `EsBitmap` / `EsPixmap`）の `Save` / `Load` / `Resize` / `ReduceColors` / `SupportedFileExtensions` も**本クラスへ委譲**します（同じ実装を 2 つ持たない）。

| メンバー | 内容 | WIC を使う |
| --- | --- | --- |
| `SaveExtensions` | 実行環境で書き出せる形式の拡張子（小文字・先頭のドットを含む）。 保存先の選択肢にそのまま使える | はい |
| `ListableExtensions` / `IsImageFile(string)` | 一覧に並べる拡張子（保存できない形式も含む。 判定は `Imaging.EsImageFileExtensions`） | いいえ |
| `TryParseFormat(string?, out EsImageFileFormat)` | 拡張子または形式の名前の解釈（解釈できなかった場合は `Png`） | いいえ |
| `GetExtension(EsImageFileFormat)` / `GetDisplayName(EsImageFileFormat)` | 形式の代表の拡張子（`.jpg`）と表示名（`JPEG XR`） | いいえ |
| `GetResizedSize(EsSizeInt, int)` | 縦横比を保ち長辺を上限へ揃えた寸法（切り捨て丸め・拡大は `NotSupportedException`） | いいえ |
| `Decode(ReadOnlySpan<byte>, int)` | 復号して密な画素と寸法を返す（`maxSize` で長辺を上限へ縮小する） | はい |
| `Decode(ReadOnlySpan<byte>, int, Span<byte>)` | 呼び出し側の領域へ直接書く（画素を複製しない） | はい |
| `ReadSize(ReadOnlySpan<byte>, int)` | 画素を読まずに寸法だけを返す（確保の前に使う） | はい |
| `Save(ReadOnlySpan<byte>, EsSizeInt, [int stride,] string, EsImageSaveOptions)` | ファイルへ保存する（拡張子が形式を決める） | はい |
| `Encode(ReadOnlySpan<byte>, EsSizeInt, EsImageFileFormat)` | 画素を指定形式の画像バイト列へ符号化する（ファイルへは書かない。 ICO に同封する PNG などに使う。 既定は PNG） | はい |
| `Resize(ReadOnlySpan<byte>, EsSizeInt, int, int, EsImageScalingMode)` | 縮小した画素と寸法を返す（拡大は未サポート。 方法は `EsImageScalingMode` が選ぶ） | はい |
| `ReduceColors(ReadOnlySpan<byte>, EsSizeInt, int, int, EsDitherMode)` | 指定の色数へ減色した画素を返す（保存と同じパレット） | はい |

- **画素の形式は 1 つに固定します**（BGRA8888・アルファ乗算済み・行は上が先頭・行幅は `幅 × 4` 以上）: 形式を引数にすると、呼び出し側が変換の有無を毎回判断することになり、取り違えが起きるためです。
- **画素を複製しません**: 復号は呼び出し側が確保した領域へ直接書きます（寸法は `ReadSize` で先に求めます。 確保を含む `Decode` も確保は 1 回だけです）。 行幅が密でない画素を `Save` へ渡した場合だけ、WIC のエンコーダーへ渡す前に 1 回複製します。
- **パスから読む場合は `Imaging.EsImageFile`（§2.52）を使います**: 本クラスは**内容（`ReadOnlySpan<byte>`）を受ける面だけ**を持ちます。 パスの面を別に持つと、寸法の取得と復号で**同じファイルを 2 回読む**経路ができます。
- **静止画だけを扱います**（アニメーション GIF の各フレーム・メタデータの書き込み・色空間の変換は対象外）。
- **静的クラスである理由**: 保持する状態が無く（WIC のファクトリは呼び出しごとに生成して解放します）、4 つの UI 版へ DI を持ち込まないためです。
- **生データの型を作りません**（`EsPixels` のような型を公開しない）: 画素の受け渡しは `ReadOnlySpan<byte>` と寸法・行幅で足り、型を増やすと画像型との変換が増えるためです。
- **Windows App SDK のクラスを写していません**（`SoftwareBitmap` / `BitmapDecoder` / `BitmapEncoder`）: あちらは WinRT の型を返すため、WIC の結果を WinRT へ包む層が要ります（本ライブラリは 4 UI 共通の基盤であり、WinRT と Avalonia / MewUI のどちらにも依存できません）。
- **形式の一覧は実行環境から作ります**: `SaveExtensions` は OS のエンコーダーを列挙し、実際に試し書きできた形式だけを返します（コーデック拡張が入っていない環境では `.heic` / `.jxl` が現れません）。

### 2.45 機能の窓口

ルート名前空間（`EsUtil.Platform.Core`）が持つ**窓口**です。 実装は持たず、機能フォルダの型へ委譲します（判断の所有者は型の側だけです）。 利用側は `using EsUtil.Platform.Core;` だけでこれらの操作を使えます。

| 窓口 | メンバー | 委譲先 |
| --- | --- | --- |
| `EsInput` | `TryParseKey(string, out EsKey)` / `NormalizeKey(EsKey)` / `TryParseHotKey(string?, out HotKeySetting)` / `CreateHotKey(HotKeyModifiers, EsKey)` / `NoHotKey` | `Input.EsKey` / `Input.EsKeyExtensions` / `Input.HotKeyParser` / `Input.HotKeySetting` / `Common.EnumCanonical` |
| `EsWindow` | `FromHandle(nint, string?)` / `TryParseState(string, out EsWindowState)` | `Window.EsPlatformHandle` / `Window.EsWindowState` / `Common.EnumCanonical` |
| `EsCapture` | `TryParseType(string, out CaptureType)` / `AwaitVirtualScreenAsync(Task<EsBitmap?>, TimeSpan)` | `Capture.CaptureType` / `Common.EnumCanonical` / `Imaging.EsBitmap` |
| `EsErrors` | `IsRecoverable(Exception)` | `Common.BoundaryCatch` |
| `EsCallbacks` | `Create<T>()` | `Common.CallbackList<T>` |
| `EsImageCodec` | `SaveExtensions` / `Decode` / `Save` / `Resize` / `ReduceColors` / `GetExtension` ほか（詳細は §2.44） | `Native.Win.Wic.WinWicImageCodec` / `Imaging.EsImageFileFormatExtensions` / `Imaging.EsBitmapOperations` |

`TryParse*` は**数値文字列を受理しません**（列挙に無い値を弾く。 判断は `EnumCanonical` が単一所有し、失敗時は `out` を `default` に戻します）。 型そのものを名指しする利用側は、その機能の名前空間を `using` します。

**窓口は「操作の入口」である**（型そのものではなく、解釈・正規化・生成を行う）。 境界の包括捕捉は `EsErrors.IsRecoverable`、ホットキーの解釈と生成は `EsInput`、購読の一覧は `EsCallbacks` を使います。

### 2.46 `Input.HotKeyParser`（static class）

ホットキーの文字列表現（例: `"Ctrl + Shift + Q"`）を解釈します。 設定画面の入力解釈を 4 つの UI 版が共有します。

| メンバー | 内容 |
| --- | --- |
| `TryParse(string? text, out HotKeySetting setting)` | `+` 区切りで修飾キーとキーを解釈する（大文字小文字を区別しない）。 **修飾キーが 1 つ以上必要**。 キー名の解決は `EnumCanonical.TryParse` へ委譲する（数値文字列を受理しない） |

修飾キーの名前は `Ctrl` / `Control` / `Shift` / `Alt` / `Win` / `Windows` です。 未知の修飾キーは無視され、修飾キーが 1 つも残らなければ失敗します。

### 2.47 `Window.EsWindowPlacementMath`（static class）

ウィンドウの位置・サイズの規則と DIP ⇔ 画面物理ピクセルの換算（**純粋計算**。 OS を呼びません）。 4 つの UI 版と設定の単位（画面物理ピクセル）を単一所有します。

| 区分 | メンバー |
| --- | --- |
| 換算 | `ToPhysicalPixelPoint(EsPoint, double)` / `ToPhysicalPixelSize(EsSize, double)` / `ToPhysicalLength(double, double)` / `ToDipPoint(EsPointInt, double)` / `ToDipLength(int, double)` |
| 枠の差し引き | `ToClientLength(double outerDip, int framePixels, double scale)` / `ToClientLength(int outerPixels, int framePixels, double scale)` / `ToOuterPhysicalLength(double clientDip, int framePixels, double scale)` |
| 復元の規則 | `MinimumVisibleSize`（64） / `IsUsable(EsRectInt?)` / `CanRestore(EsRectInt?, EsRectInt)` / `ToRestorableState(EsWindowState)` / `ClampToVisibleArea(EsRectInt, EsRectInt)` / `ClampToVisibleAreaOrOrigin(EsPoint, EsSize, EsRect)` |

**復元しない 3 つの場合**: 幅・高さが 0 以下（壊れた設定）／表示領域との重なりが 64 ピクセル未満（画面外で起動して操作できない）／保存値が最小化（見えないまま起動する）。 仮想スクリーンの照会は `Native.Win.WinVirtualScreen` が担います（本型は OS を呼びません）。 2 つの補正は規則が異なります: `ClampToVisibleArea` は常に表示領域の内側へ収め（はみ出し分を詰める）、`ClampToVisibleAreaOrOrigin` は**少しでも重なれば**はみ出し分だけを詰め、**まったく重ならなければ**原点（0, 0）へ戻します。

### 2.48 `Geometry.EsRectIntJsonConverter`（sealed class : `JsonConverter<EsRectInt>`）

`EsRectInt` の JSON の保存形式（`X` / `Y` / `Width` / `Height` のみ）を単一所有します。 `EsRectInt` は読み取り専用プロパティを持つため既定のシリアライザーでは往復できません。 未知のプロパティは無視し、欠落したプロパティは 0 として読みます（**既存の設定ファイルをそのまま読める**）。 `System.Text.Json` は共有フレームワークに含まれるため外部パッケージは増えません。

### 2.49 `Native.Win.WinVirtualScreen`（static class）

全モニターを包含する仮想スクリーンの矩形（画面物理ピクセル）を `GetSystemMetrics` で照会します。 `DisplayArea.FindAll()` を使わないのは、ウィンドウの表示前に列挙すると WinRT の射影で起動できないためです。 プライマリ モニタが原点にない場合は負値を返します（仮想スクリーンの座標そのもの）。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `Bounds` | `EsRectInt`（取得のみ） | 全モニターを包含する矩形。 取得できない場合は空の矩形 |
| `Monitors` | `IReadOnlyList<EsRectInt>`（取得のみ） | **モニターごとの矩形**（`EnumDisplayMonitors`）。 並び順は OS の列挙順。 モニター単位で撮影する実装と要素検出が共有する |

### 2.50 `Palette`（色名と色文字列）

色を選ばせるコントロール（`EsUtil.Feature.ColorSelector.*`）と設定ファイルが共有する、**色名の表**と**色文字列の解釈**です。

| 型 | 用途 |
| --- | --- |
| `ColorNames`（static class） | 色名（Windows 標準の `System.Drawing.KnownColor`。 システム色は除く）→ 色 の表と、色 → 色名 の逆引き（`TryGet` / `IsDefined` / `FindName` / `ByName`） |
| `RepresentativeColorPalette`（static class） | 代表色 112 色の固定一覧（`All` は `Rows` を先頭から連結したもの。 `Rows` は色相の系統ごとの 12 行（無彩色 8 色、赤、橙、茶、ベージュ、黄、黄緑、緑、青緑、水色、青、藍、紫、桃（各 8 色）。 同じ系統は濃い色から薄い色））と、代表色の日本語名 ⇔ 色の相互参照（`TryGet` / `IsDefined` / `FindName`） |
| `ColorEntry`（record） | 一覧の 1 件（`Name` / `Color`）。 色名順（`All`）と色相順（`AllByHue`）を持ち、`GetSorted(ColorSortMode)` で選ぶ |
| `ColorSortMode`（enum） | 並び順（`ByName` / `ByHue`） |
| `ColorTextFormat`（enum） | 入力欄の表記（`NameWithAlpha` = 色名 + 不透明度 / `HexCode` = `#AARRGGBB`） |
| `ColorString`（static class） | 色文字列の解析（`TryParse`）・整形（`Format`）・表示（`ToDisplayText` / `FormatWithName`）・保存値への正規化（`ToArgbHex`）・表記の切替（`ToText`） |
| `ColorValidation`（static class） / `ColorValidationState`（record struct） | 入力の妥当性（`IsValid`）、エラー状態の決定（`Determine`）、フォーカスを失ったときの復帰判定（`ShouldRecover`） |

**色名の出所は Windows 標準です**（`KnownColor` から作り、`ActiveBorder` などのシステム色は除く）。 UI フレームワークの色名の表を使わないため、4 つの UI 版で同じ名前・同じ並びになります。 リフレクションを使わないため Native AOT でもそのまま動きます。 代表色には日本語名（`RepresentativeColorPalette`）があり、整形では代表色の日本語名を優先します。 解析は Windows 標準の色名・代表色の日本語名・カスタムの別名を受け付け、`+{0〜100}%` と全角の `＋` / `％` を扱えます。

**色文字列の 2 形式**:

| 形式 | 例 | 用途 |
| --- | --- | --- |
| 保存値 | `#AARRGGBB`（アルファが先頭） | 設定ファイル・`SelectedColor`（`ToArgbHex` の出力） |
| 画面表示 | `{色名または #RRGGBB}+{不透明度%}`（100% なら `+…` を省く） | ドロップダウンと入力欄の表示（`ToDisplayText` / `ToText` / `Format` の出力） |
| 入力欄の表記切替 | `ColorTextFormat.NameWithAlpha` → 画面表示 / `ColorTextFormat.HexCode` → `#AARRGGBB` | 色選択コントロールの `TextFormat`（`ToText` の出力） |

**受理する入力**: 色名 / `#RRGGBB` / `#AARRGGBB`（`#` は省略可）/ それらに `+{0〜100}%` を付けた形。 3・4 桁の 16 進や `+50`（% なし）は**拒否します**（緩い解釈をしない）。 不透明度はアルファへ合成し、`50%` は誤差の出ない整数計算で `128`（`#80`）になります。

**色名を付けた表示**（`FormatWithName`）は、色名の後ろへ不透明度を足します（`枠線の赤+50%`）。 不透明度は `+{n}%` があればその値、無ければ**アルファ**を使います（入力欄の値は `#AARRGGBB` のため）。 `TryParse` の `opacity` は「書かれた不透明度」であり `#80FF0000` では `1.0` になるため、表示には `FormatWithName`（または `ToDisplayText`）を使います。 100% のときは足しません。

**窓口**: `using EsUtil.Platform.Core;` だけで `EsColor`（`TryParse` / `ToArgbHex` / `ToDisplayText` / `ToText` / `FormatWithName` / `Format` / `IsDefinedName` / `TryParseName` / `FindName` / `GetPalette` / `IsValid`）を使えます。

```csharp
if (EsColor.TryParse("#80FF0000", out var color, out var opacity))
{
    // color = ARGB(128, 255, 0, 0) / opacity = 1.0（書かれた不透明度。 アルファは color.A）
}

var text = EsColor.ToDisplayText("#80FF0000");   // "Red+50%"
var named = EsColor.FormatWithName("#80FF0000", "枠線の赤");   // "枠線の赤+50%"
var code = EsColor.ToText("#80FF0000", ColorTextFormat.HexCode);   // "#80FF0000"
var hex = EsColor.ToArgbHex("Red+50%");          // "#80FF0000"
foreach (var entry in EsColor.GetPalette(ColorSortMode.ByHue)) { /* Name と Color */ }
```

### 2.51 `Native.Win.WinClipboard`（sealed class : IClipboardService）

クリップボードの読み書きを **寿命の管理ごと** 提供します（`OpenClipboard` → ロック → 解放 → `CloseClipboard` の順序を単一所有し、解放漏れを作りません）。 **失敗は例外にしません**（他アプリが使用中・内容が無い場合は `false`）。 メンバーは [`IClipboardService`](#227-nativeiclipboardserviceinterface) と同じです。

**書き込みのメモリは `GMEM_MOVEABLE` で確保します**（`SetClipboardData` の要求。 固定メモリを渡すと内容が残らない）。 設定に成功したメモリの所有権はシステムへ移り、失敗した場合だけ解放します。
**DIB の書き込みもこのクラスが持ちます**（`TryWriteDib(ReadOnlySpan<byte> dib, IntPtr ownerWindow)`。 静的メソッド）。 呼び出し側は DIB のバイト列だけを渡し、クリップボードの開閉・移動可能メモリ・ロック・所有権の移動は本クラスが管理します。 DIB の内容の解釈・組み立てと、画像としての読み書きは [`WinClipboardImage`](#270-nativewinwinclipboardimagestatic-class) が持ちます。

### 2.52 `Imaging.EsImageFile`（sealed class : `IDisposable`）

画像ファイルを **1 回だけ読み込み**、寸法の取得と復号を同じ内容から行います。 パスの面を `EsImageCodec`（§2.44）へ置くと、寸法を先に求めてから復号する呼び出しで**同じファイルを 2 回読む**経路ができるため、パスの読み込みは本条が単一所有します。 **Windows 専用**です。

| メンバー | 内容 | WIC を使う |
| --- | --- | --- |
| `Open(string filePath)` | ファイルを読み込む（形式は内容から判別する。 この時点では復号しない） | はい |
| `GetSize(int maxSize = 0)` | 画素を読まずに寸法だけを返す（`maxSize` で縮小した後の寸法） | はい |
| `Decode(int maxSize = 0)` | 復号して密な画素と寸法を返す | はい |
| `Decode(int maxSize, Span<byte> destination)` | 呼び出し側の領域へ直接書く（画素を複製しない） | はい |
| `Dispose()` | 読み込んだ内容を手放す（復号の結果は呼び出し側のもの。 二重に呼んでも安全） | いいえ |

- **開いたままにしません**: 内容は `Open` でメモリへ取り込むため、ファイルは直ちに解放されます（他のアプリが開いているファイルも読めます）。
- **破棄後は `ObjectDisposedException`** になります（`GetSize` / `Decode`）。

### 2.53 `Common.NumberText`（static class）

数値を**自然な表記**の文字列へ書式化します（ログ・画面表示用）。 最短往復表記（`double.ToString()`）は 2 進小数の誤差をそのまま出すため（`1.5999999999999996`）、ログや利用者向けの表示には使いません。

| メンバー | 内容 |
| --- | --- |
| `Format(double)` → `string` | 実数を 12 桁で丸めて末尾の 0 を落とす（例: `1.5999999999999996` → `1.6`。 **指数表記にしない**。 有限でない値は型の標準表記） |
| `Format<T>(T)` → `string` | 数値を自然な表記へ（**整数はそのまま**。 実数だけを丸める） |

- **桁数を固定しません**: 丸めた結果だけを出します（`1.6` は `1.6`、`12` は `12`、`1.56` は `1.56`）。
- **カルチャに依存しません**（`CultureInfo.InvariantCulture` を使う。 小数点は常に `.`）。
- **使う場所**: ログの定義（`<機能>LogMessage`）が数値・座標・矩形を文字列化するときに使います（各層が個別に `ToString` を書かない）。

### 2.54 `Native.IUserPreferenceService`（interface）

OS のユーザー設定（操作の感覚に影響する値）を抽象化します。 実装はプラットフォームが提供します（Windows: `GetDoubleClickTime`）。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `DoubleClickIntervalMilliseconds` | `long DoubleClickIntervalMilliseconds { get; }` | ダブルクリックと見なす時間の上限（ミリ秒。 OS の設定値） |
| `TryResolveSystemDarkMode` | `bool TryResolveSystemDarkMode(out bool isDarkMode)` | アプリケーション表示テーマを OS の設定から解決する。設定を取得できた場合だけ `true` を返し、暗色テーマは `isDarkMode = true` とする |

**固定値を使わない理由**: コントロールが固定値を決めると、OS の設定を変えた利用者と操作の感覚が食い違うためです（値を照会して使います）。

### 2.55 `Native.Win.WinUserPreferenceService`（sealed class : `IUserPreferenceService`）

`IUserPreferenceService` の Windows 実装です（ダブルクリックの時間は `GetDoubleClickTime`、アプリケーション表示テーマはレジストリの `AppsUseLightTheme` を照会します）。 継承不可。

### 2.56 `Native.Win.WinTaskDialog`（static class）

ComCtl32 v6 のタスク ダイアログを表示します（XAML などの初期化前でも使える案内 UI）。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `TryShow` | `bool TryShow(string windowTitle, string mainInstruction, string content, IReadOnlyList<EsDialogButton> buttons, int defaultButtonId, Func<string, bool>? hyperlinkHandler, out int selectedButtonId)` | 表示できたら `true`。 表示できなかった場合は `selectedButtonId` = `defaultButtonId`、**閉じられた場合は `IDCANCEL`**（押されたボタンの識別子ではない値。 呼び出し側は識別子の一覧に無い値を「閉じられた」として扱う） |

- **`false` を返す条件**: ComCtl32 の v6 が有効でない（アプリのマニフェストが `Microsoft.Windows.Common-Controls` を宣言していない）環境。 呼び出し側は `WinMessageBox.ShowYesNoCancel` へ落ちます。
- **リンク**: 本文の `<a href="...">` が押されると `hyperlinkHandler` へ URL を渡します。 **外部から渡された文字列を実行しない**（処理は呼び出し側が自分の URL だけを開きます）。

### 2.57 `Native.Win.WinDialogService`（sealed class : IDialogService）

Win32 のダイアログを [`IDialogService`](#230-nativeidialogserviceinterface) として提供します。 タスク ダイアログの表示は `WinTaskDialog` が、メッセージ ボックスの表示は `WinMessageBox` が担い（本クラスは P/Invoke を持たない）、**「タスク ダイアログを使い、使えなければメッセージ ボックスへ落ちる」対を 1 つの入口にまとめます**。

### 2.58 `Native.Win.WinProcessDpi`（static class）

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `TryEnablePerMonitorV2` | `bool TryEnablePerMonitorV2()` | プロセス全体を Per-Monitor V2 の DPI 対応にする。 既に設定済み・OS が拒否した場合は `false` |

**UI フレームワークを持つアプリは使いません**: WinForms / MewUI / Avalonia はそれぞれの初期化がプロセスの DPI 対応を所有します。 本クラスは UI フレームワークを持たないホスト（サービス・ツール・コンソール アプリ）向けです。

### 2.59 `Capture.CaptureMethod`（enum）

画面の取得方式を表します。

| メンバー | 説明 |
| --- | --- |
| `Gdi` | GDI の `BitBlt` で画面へ描かれた結果をコピーする（**既定**）。 単発の取得に向く。 他のウィンドウに隠れた領域は写らない |
| `WindowsGraphicsCapture` | Windows.Graphics.Capture で合成前の内容を取得する。 隠れた領域も写る。 取得のたびに GPU とセッションの初期化を伴う |

既定は `Gdi` です（単発の取得が中心のアプリでは初期化の費用が見合わず、WGC は環境によって枠が出る・カーソルを外せないため）。 実際に使えるかは `Capture.WindowsGraphicsCaptureSupport` が返します。

### 2.60 `Capture.WindowsGraphicsCaptureSupport`（static class）

実行中の環境で Windows.Graphics.Capture を使えるかを返します。 設定画面の選択肢の有効・無効を決めるために使います。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `IsDisplayCaptureSupported` | `bool`（取得のみ） | 画面（モニター）を撮影できるか。 **Windows 10 バージョン 1809（ビルド 17763）以降**で、かつ型が実在する場合に `true`。 本パッケージの下限（バージョン 1809 / ビルド 17763）では型が実在すれば `true` |
| `IsWindowCaptureSupported` | `bool`（取得のみ） | ウィンドウを撮影できるか（`IsDisplayCaptureSupported` と同じ判定） |
| `IsCursorCaptureSupported` | `bool`（取得のみ） | 撮影へカーソルを含めるかを切り替えられるか。 **Windows 10 バージョン 2004（ビルド 19041）以降**で `IsCursorCaptureEnabled` が実在する場合は `true` |
| `IsBorderControlSupported` | `bool`（取得のみ） | 撮影中の枠を消せるか。 **Windows 11（ビルド 22000）以降**で `IsBorderRequired` が実在する場合は `true` |
| `IsSupported` | `bool`（取得のみ） | Windows.Graphics.Capture を選択肢として提示できるか（`IsDisplayCaptureSupported` と同じ） |
| `DescribeUnsupportedReason` | `string DescribeUnsupportedReason()` | 選択できない理由（利用者へ見せる日本語）。 使える場合は空文字列 |

**判定は OS の版と API の実在の両方で行います**: 撮影そのものは **Windows 10 バージョン 1809（ビルド 17763）以降**で、かつ型が実在する場合に使えます。 版で足切りしてから `ApiInformation` へ問い合わせ、問い合わせ自体が失敗した場合も `false`（使えない）として扱います。

**カーソルと枠の制御は OS の版で決まります**: `IsCursorCaptureEnabled`（Windows 10 バージョン 2004 / ビルド 19041）と `IsBorderRequired`（Windows 11 / ビルド 22000）は**射影（17763）にメンバーが無い**ため、そのままでは呼べません。 撮影側は内部インターフェース（`IGraphicsCaptureSession2` / `IGraphicsCaptureSession3`）を **COM の IID で問い合わせて呼ぶ**ため、**パッケージの対象フレームワークを上げずに設定できます**（射影を上げると利用側のプロジェクトも同じ射影を要求するため、この手段を採ります）。 設定できない環境では、カーソルを写さない設定は GDI へ委譲し（GDI はカーソルを合成しません）、枠は OS の既定（枠を描く）のままになります。

### 2.61 `Native.Win.WinGraphicsCaptureService`（sealed class : `ICaptureService`）

Windows.Graphics.Capture で画面をキャプチャする `ICaptureService` の実装です。 コンストラクターの引数でカーソルと枠を指定します（既定は `includeCursor: true` / `hideBorder: true`）。 指定は**撮影を始める前**にセッションへ適用します（開始後の変更は反映されません）。 **設定できない環境**（`WindowsGraphicsCaptureSupport.IsCursorCaptureSupported` / `IsBorderControlSupported` が `false`）では、カーソルを写さない設定は GDI へ委譲し、枠は OS の既定どおり描かれます。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `CaptureArea` | `EsBitmap CaptureArea(EsRectInt bounds)` | 指定領域を撮影する。 **撮影できない場合は GDI の実装へ委譲**する（例外にしない） |
| `CaptureVirtualScreen` | `EsBitmap? CaptureVirtualScreen(out EsPointInt origin)` | 仮想スクリーン全体を撮影する。 **モニターごとに `CaptureArea` で撮って 1 枚へ合成**する（複数モニターに跨っていても WGC を使える） |
| `FallbackCount` | `int`（取得のみ） | GDI へ委譲した回数。 **撮影方式に WGC を選んでも GDI で撮った**ことを呼び出し側がログへ残せる（本層はログを出力しない） |

**GDI へ委譲する条件**: 型が実在しない・領域がモニターの外へはみ出す・**カーソルを写さない設定を満たせない環境**（ビルド 19041 未満）・GPU の初期化やフレームの取得に失敗した場合です。 いずれも**利用者の操作を失敗させません**（結果の画像は GDI のものと等価）。

**Direct3D の宣言だけは CsWin32 を使いません**: `d3d11.dll` は Win32 メタデータに含まれないため、`[LibraryImport]` で宣言します。

### 2.62 `Native.Win.CaptureServiceFactory`（static class）

設定された方式に対応する `ICaptureService` を作ります。 **使えない方式は GDI へ落とします**（設定画面の表示と実際の動作を一致させます）。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `Create` | `ICaptureService Create(CaptureMethod method, bool includeCursor = true, bool hideBorder = true)` | 方式に対応する実装を返す。 WGC が使えない場合は `WinCaptureService` |
| `Resolve` | `CaptureMethod Resolve(CaptureMethod method)` | 実際に使われる方式を返す（設定が使えない場合は `Gdi`）。 **ログへ「設定は WGC だが GDI で撮った」と残すために使う** |
| `Resolve` | `CaptureMethod Resolve(CaptureMethod method, bool includeCursor)` | **カーソルを写さない設定を満たせない環境**では WGC を選ばない（`Gdi` を返す）。 `Create` と同じ判定を使う |

### 2.63 `Native.Win.WinMonitorWorkArea`（static class）

ウィンドウが載っているモニターの**作業領域**（タスク バーを除いた矩形・画面物理ピクセル）を照会します。 フローティング パネルを画面の外へ出さないための値であり、UI フレームワークごとに異なる API（WinForms の `Screen`・Avalonia の `Screens`・WinUI 3 の `DisplayArea`）を 1 つの形に揃えます。 照会できない場合は `null` を返し、例外にしません。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `GetWorkArea` | `static EsRectInt? GetWorkArea(IntPtr windowHandle)` | ウィンドウが載っているモニターの作業領域。 ハンドルが 0・照会に失敗した場合は `null` |

### 2.64 `Input.DoubleClickTracker`（sealed class）

続けて押された位置と時刻から**ダブルクリック**を判定します。 入力の仕組みがクリック回数を返さない UI（WinForms / WinUI 3）が同じ値（500 ms・4 DIP）を書き写さないよう、規則を本型へ集約します。 座標はクライアント座標（DIP）です。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `DefaultInterval` | `static readonly TimeSpan` | ダブルクリックと見なす最大の間隔（500 ms） |
| `DefaultDistance` | `const double` | ダブルクリックと見なす最大の移動距離（4 DIP） |
| `IsDoubleClick` | `bool IsDoubleClick(EsPoint position, DateTimeOffset now)` | 押下を受け取り、直前の押下との関係からダブルクリックかを返す（直前の押下は常に更新する） |
| `Reset` | `void Reset()` | 直前の押下の記録を捨てる（次の押下をダブルクリックと判定しない） |

```csharp
using EsUtil.Platform.Core.Input;

var doubleClick = new DoubleClickTracker();
var first = doubleClick.IsDoubleClick(new EsPoint(10, 10), DateTimeOffset.UtcNow);   // false
var second = doubleClick.IsDoubleClick(new EsPoint(12, 11), DateTimeOffset.UtcNow);  // true（間隔・距離の内側）
```

### 2.65 `Ocr.*`（文字認識の抽象）

画像から文字を取り出す手段の抽象です（実装は `Native.Win.WinOcrTextRecognizer`）。 **位置は画像ピクセル**であり、表示座標への変換は呼び出し側が行います。 失敗（言語が無い・結果が得られない）は例外にせず値で表します。

| 型 | 内容 |
| --- | --- |
| `ITextRecognizer`（interface） | `EngineName`（保存する結果へ残す識別子）/ `MaxImageDimension`（長辺の上限。 0 は上限なし）/ `GetAvailability()` / `RecognizeAsync(EsReadOnlyBitmap, TextRecognitionLanguage, CancellationToken)` |
| `IOcrEngine`（interface : `ITextRecognizer`） | エンジンの識別名・表示名・推奨する輪郭強調・可用性の再測定を持つ文字認識エンジン。 |
| `OcrAvailabilityCache`（sealed class） | 可用性判定を初回だけ測り、`Refresh()` で再測定するスレッドセーフなキャッシュ。 |
| `TextRecognitionAvailability`（record） | `IsAvailable` / `Languages` / `MaxImageDimension` / `UnavailableReason`（利用できない理由。 利用者へそのまま案内できる文言）。 `CreateUnavailable(maxImageDimension, reason)` は利用できない状態 |
| `TextRecognitionLanguage`（record） | `LanguageTag`（`ja-JP` 等）/ `DisplayName` |
| `TextRecognitionResult`（record） | 実際に使われた `LanguageTag` と `Lines`（認識した順） |
| `TextRecognitionLine`（record） | `Words`（認識した順）・`Bounds`（単語の外接矩形の和）・`Text`（**エンジンが返した行の文字列**。 英語・コードの区切りを保つために残す。 日本語の連結の規則は機能アセンブリが単一所有する） |
| `TextRecognitionWord`（record） | `Text` と `Bounds`（画像ピクセル） |

**認識できる画像は長辺 10000 ピクセルまで**です（`OcrEngine.MaxImageDimension`）。 超える画像は呼び出し側が縮小してから渡します。

### 2.66 `Native.Win.WinOcrTextRecognizer`（sealed class : `IOcrEngine`）

Windows の OCR（`Windows.Media.Ocr`）の実装です。 追加のモデル・ネイティブ DLL を持たず、完全にローカルで動きます。 認識できる言語は Windows の言語オプション（光学式文字認識）で入ります。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `EngineName` | `string`（取得のみ） | `Windows.Media.Ocr` |
| `EngineId` | `string`（取得のみ） | 保存・ログ用の識別子 `windows-ocr` |
| `DisplayName` | `string`（取得のみ） | 利用者へ表示するエンジン名 `Windows の OCR` |
| `MaxImageDimension` | `int`（取得のみ） | `OcrEngine.MaxImageDimension` |
| `PreferredSharpenAmount` | `double?`（取得のみ） | 細い文字へ効く輪郭強調の推奨値 `0.6` |
| `GetAvailability` | `TextRecognitionAvailability GetAvailability()` | 使える言語と上限。 **OCR の機能が無い環境でも例外にせず「利用できない」を返す** |
| `RefreshAvailability` | `TextRecognitionAvailability RefreshAvailability()` | 可用性を再測定し、判定結果を更新する |
| `RecognizeAsync` | `Task<TextRecognitionResult?> RecognizeAsync(EsReadOnlyBitmap image, TextRecognitionLanguage language, CancellationToken cancellationToken = default)` | 認識する。 言語を解決できない場合は `null`。 取り消しは `OperationCanceledException` |

**日本語のエンジンでも英数字を認識できます**。 日本語の行は単語が 1 文字ずつ返ることがあり、行の文字列の組み立ては機能アセンブリ（`EsUtil.Feature.TextRecognition.Core`）が行います。

### 2.67 保存形式の JSON コンバーター

| 型 | 内容 |
| --- | --- |
| `Geometry.EsPointJsonConverter` | `EsPoint` の JSON 表現（`X` / `Y` だけ。 欠落した項目は 0） |
| `Geometry.EsRectJsonConverter` | `EsRect` の JSON 表現（`X` / `Y` / `Width` / `Height` だけ。 欠落した項目は 0） |
| `Imaging.DrawingColorJsonConverter` | `System.Drawing.Color` の JSON 表現（`#AARRGGBB`。 解釈できない場合は透明） |

未知のプロパティは無視し、派生プロパティ（`EsRect.Right` 等）は保存しません。 機能アセンブリ（`EsUtil.Feature.*.Core`）が自前で持たず、本ライブラリの型の保存形式を 1 か所に集約します。

### 2.68 `Imaging.EsImageDrawMath`（static class）

画像の配置と切り出しの純粋計算です。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `ComputeUniformScale` | `static double ComputeUniformScale(double sourceWidth, double sourceHeight, double targetWidth, double targetHeight)` | 縦横比を保つ均一な描画スケール（幅・高さのスケールの小さい方）を返します。 無効な寸法では 1 を返します。 |
| `ComputeUniformScale` | `static double ComputeUniformScale(EsSize sourceSize, EsSize targetSize)` | コアの寸法型を受け取る均一スケールの入口です。 |
| `ComputeDestination` | `static EsRect ComputeDestination(int sourceWidth, int sourceHeight, int targetWidth, int targetHeight, EsImageDrawMode mode)` | 画像を対象の矩形へ配置する矩形（`Fill` は全面、`Uniform` は縦横比を保って中央寄せ） |
| `ClipToImage` | `static (EsRectInt Crop, EsRect Draw) ClipToImage(EsSizeInt sourceSize, EsRectInt cropRect, EsRect drawRect)` | 切り出し矩形を画像の内側へ切り詰め、対応する描画先の矩形を求める（交差しない場合は切り出し矩形の幅が 0） |
| `IsSameSize` | `static bool IsSameSize(EsSizeInt left, EsSizeInt right)` | 2 つの寸法の幅と高さが一致するかを判定する（表示用の射影が拡大元と一致するかの判定に使う） |

### 2.69 `Imaging.EsImageMagnifierSampler`（static class）

拡大画像（ルーペの 1 面）を最近傍で切り出して BGRA8888 の画素を作ります。 UI 非依存の画素計算であり、各 UI のルーペが共有します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `Sample` | `static void Sample(EsReadOnlyBitmap source, EsRectInt cropSourceRect, EsRect drawClientPixelRect, int surfaceSize, Span<byte> destination)` | `destination`（`surfaceSize × surfaceSize × 4` バイト）を透明で埋め、描画先の各画素へ切り出し領域の対応する画素を最近傍で写す。 拡大元の外へ出る画素は書かない |

`source` が null、`surfaceSize` が負、`destination` の長さが一致しない、または `source` が破棄済みの場合は例外を送出します。

### 2.70 `Native.Win.WinClipboardImage`（static class）

クリップボードとの画像の受け渡しを単一所有します（Windows の `CF_DIB` を使います）。 クリップボードの開閉・移動可能メモリ・所有権の移動は `WinClipboard` が担い、本クラスは `CF_DIB` の内容の解釈と組み立て、および書き込みの再試行を担います。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `TryRead` | `static bool TryRead(out EsBitmap? image)` | クリップボードの画像（`CF_DIB`）を読み取り、アルファ乗算済みの BGRA8888 の画像を返す。 画像が無い・解析できない・他アプリが使用中の場合は `false` |
| `TryWrite` | `static bool TryWrite(EsReadOnlyBitmap image, IntPtr ownerWindow)` | 画像を 32bpp・圧縮なし・下から上の `CF_DIB` として書き込む。 他アプリが使用中の場合は短い間隔で数回試す |
| `TryWriteFile` | `static bool TryWriteFile(string filePath, IntPtr ownerWindow)` | 画像ファイルを等倍で読み込んで書き込む。 復号できない場合は `false` |

- **読み取る形式**: `BITMAPINFOHEADER`（40 バイトのヘッダー。 パレット・色マスクを含む）の 32 / 24 / 16 / 8 bpp、上下反転の両方。 アルファが 0 の 32bpp の画素は不透明として扱います。 半透明の画素はアルファ乗算済みへ直します（コアの画像の形式に合わせる）。
- **書き込む向き**: 下から上（`biHeight` が正値）にします。 上から下は規格上は正しいものの、受け取る側が読めないことがあります。
- **失敗を例外にしない**: 他アプリが使用中・画像が無い・解釈できない場合は `false` を返します。 復号の失敗（`TryWriteFile`）も例外にせず `false` で表します（記録は呼び出し側が行います）。

### 2.71 `Native.Win.WinRecycleBin`（static class）

ファイルをごみ箱へ移動する Windows のシェル操作（`SHFileOperationW`）を単一所有します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `TryDelete` | `static bool TryDelete(string filePath)` | ファイルをごみ箱へ移動する（完全削除しない）。 シェルが失敗した、または操作が中止された場合は `false` |

- **シェルの既定 UI を出しません**（`FOF_NOCONFIRMATION` / `FOF_SILENT` / `FOF_NOERRORUI`。 確認は呼び出し側のダイアログが行います）。
- 失敗は戻り値で表し、例外への変換は呼び出し側が行います。 `filePath` が null の場合は `ArgumentNullException` を送出します。

### 2.72 `Native.Win.WinKnownFolder`（static class）

Windows の既知フォルダのパスを `SHGetKnownFolderPath` で取得します（`Environment.SpecialFolder` に名前が無いフォルダ・別のドライブへ移動されたフォルダの解決に使います）。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `FindPath` | `static string? FindPath(string name)` | 名前（`Downloads` / `OneDrive`。 大文字小文字を区別しない）に対応するパス。 名前を知らない場合・取得できない場合は `null` |

`name` が null の場合は `ArgumentNullException` を送出します。

### 2.73 `Native.Win.WinFileDialog`（static class）

エクスプローラー形式のファイルを開くダイアログ（`IFileOpenDialog`）を単一所有します。 WinRT の `FileOpenPicker` は既定のフォルダを指定できないため、COM の `IFileOpenDialog` を直接使います。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `ShowOpenFile` | `static unsafe string? ShowOpenFile(IntPtr owner, string? initialFolder, string title, string filterName, string filterPattern)` | ファイルを 1 つ選ぶダイアログを表示し、選ばれたファイルのパスを返す。 取り消した場合は `null`。 「すべてのファイル」の選択肢も付けます |

- **オーナー ウィンドウを指定します**（デスクトップ アプリでは指定しないとダイアログが出ません）。 `initialFolder` が存在しない場合は無視します。
- `title` / `filterName` / `filterPattern` が null の場合は `ArgumentNullException` を送出します。 ダイアログを表示できなかった場合は OS の HRESULT から作った `COMException` を送出します。
- **COM の相互運用は CsWin32 が生成した構造体を使います**（`[ComImport]` / RCW を使わない。 Native AOT でも安全）。

### 2.74 `Native.Win.WinTaskbar`（static class）

タスク バー（プライマリの `Shell_TrayWnd` とセカンダリの `Shell_SecondaryTrayWnd`）の検索と表示の切り替えを単一所有します（画面撮影の間にタスク バーを隠す用途）。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `FindAll` | `static unsafe IReadOnlyList<EsPlatformHandle> FindAll()` | 存在するタスク バーのウィンドウ ハンドルを列挙する（プライマリの次にセカンダリを順に並べる） |
| `HideAll` | `static IReadOnlyList<EsPlatformHandle> HideAll()` | すべてのタスク バーを隠し、実際に隠した（呼び出し前に表示されていた）ハンドルを返す |
| `ShowAll` | `static void ShowAll(IEnumerable<EsPlatformHandle> handles)` | 指定したタスク バーをアクティブ化せずに（`SW_SHOWNOACTIVATE`）表示へ戻す |

`ShowAll` の `handles` が null の場合は `ArgumentNullException` を送出します。

### 2.75 `Native.Win.WinWindowDpi`（static class）

ウィンドウの DPI（`GetDpiForWindow`）の照会を単一所有します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `StandardDpi` | `const uint StandardDpi = 96` | 基準の DPI（表示倍率 100%） |
| `GetDpi` | `static uint GetDpi(EsPlatformHandle handle)` | ウィンドウの DPI を返す（OS が取得できない場合は 96） |
| `GetScaling` | `static double GetScaling(EsPlatformHandle handle)` | ウィンドウの表示倍率（DPI ÷ 96）を返す |

### 2.76 `Native.Win.WinWindowDrag`（static class）

枠を持たないウィンドウの移動・サイズ変更を OS のドラッグ ループへ委ねる操作（`ReleaseCapture` と `WM_NCLBUTTONDOWN` の送信）を単一所有します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `HtClient` / `HtCaption` / `HtLeft` / `HtRight` / `HtTop` / `HtTopLeft` / `HtTopRight` / `HtBottom` / `HtBottomLeft` / `HtBottomRight` | `const int` | ヒットテストの結果（`HTCLIENT` / `HTCAPTION` / `HTLEFT` などの Win32 の値） |
| `BeginDrag` | `static void BeginDrag(EsPlatformHandle handle, int hitTest)` | ポインターのキャプチャを解放し、指定したヒットテスト結果で移動またはサイズ変更のドラッグを開始する |

### 2.77 `Native.Win.WinClipboardChangeDetector`（sealed class）

クリップボードのシーケンス番号を監視し、内容の変更を検出します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `RecommendedPollIntervalMilliseconds` | `const int RecommendedPollIntervalMilliseconds = 250` | 推奨するポーリング間隔（ミリ秒） |
| `HasChanged` | `bool HasChanged()` | 前回の確認からシーケンス番号が変化したかを返す（同じ場合は状態を更新しない） |

- **UI フレームワーク・タイマーに依存しません**: シーケンス番号の読み取りを関数として受け取るため、ヘッドレスで単体テストできます。
- 呼び出しは同一スレッドから行います（内部状態を排他制御しません）。

### 2.78 `Imaging.ImageColorMath`（static class）

画像の色を要約する純粋計算です（画像の平均色・下地色の上に重ねた色のアルファ合成）。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `SampleDivisor` | `const int SampleDivisor = 40` | 平均色の標本を間引く基準（長辺をこの値で割った間隔でサンプルする） |
| `Composite` | `static DrawingColor Composite(DrawingColor backdrop, DrawingColor overlay)` | 下地色の上に暗転色を重ねた色を返す（アルファ合成） |
| `AverageColor` | `static DrawingColor AverageColor(EsReadOnlyBitmap image)` | 画像の平均色を返す（標本を間引いて求める） |
| `BlendBilinear` | `static byte BlendBilinear(byte topLeft, byte topRight, byte bottomLeft, byte bottomRight, double x, double y)` | 4隅の値を横方向と縦方向の重みで補間する |

### 2.79 `Window.MonitorScalingMath`（static class）

モニターの表示倍率（サイズ ラベルの表示倍率など）を解決する純粋計算です（OS を呼びません）。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `ResolveScaling` | `static double ResolveScaling(IEnumerable<double> scalings)` | 画面のスケーリング一覧の先頭を正規化して返す（画面が無い場合は基準値 1.0） |
| `Collect` | `static IReadOnlyList<(EsRectInt Bounds, double Scale)> Collect(IEnumerable<(EsRectInt Bounds, double Scale)> monitors)` | 表示倍率が確定しているモニター（倍率が 0 以下のものを除外）だけを返す |
| `ResolveForRect` | `static double ResolveForRect(EsRectInt target, IReadOnlyList<(EsRectInt Bounds, double Scale)> monitors, double fallback)` | 対象矩形の中心を含むモニターの表示倍率を返す（無い場合は `fallback`） |
| `ResolveForSourceRect` | `static double ResolveForSourceRect(EsRect sourceRect, EsPointInt origin, IReadOnlyList<(EsRectInt Bounds, double Scale)> monitors, double fallback)` | 対象座標（画像ピクセル）の矩形を原点の加算と丸めで画面物理座標へ直し、`ResolveForRect` で表示倍率を返す |

### 2.80 `Svg.SvgIconFile`（static class）

SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てます。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `CreateIco` | `static byte[] CreateIco(IReadOnlyList<SvgPathFigure> figures, IReadOnlyList<int> sizes, uint argb)` | 各サイズで図形を描画して PNG に符号化し、PNG を同封した ICO のバイト列を返す |

- **描画と符号化の委譲**: 画素は `SvgPathRasterizer`（表示ツリーに依存しない）、PNG の符号化は `EsImageCodec.Encode`（WIC）が担います。 **Windows 専用**です。
- `figures` / `sizes` が null の場合は `ArgumentNullException`、`sizes` が空の場合は `ArgumentException`、256 を超えるサイズを含む場合は `ArgumentOutOfRangeException` を送出します。 ICO の幅・高さは 1 バイトで表すため、256 は 0 と書きます。

### 2.81 `Common.DebounceTimer`（sealed class : IDisposable）

連続した要求を短い間隔へまとめ、最後の要求だけを遅延実行する共通タイマーです。 同期処理とキャンセル可能な非同期処理の両方を受け取れます。

| メンバー | 説明 |
| --- | --- |
| `Request` | 保留中の実行をキャンセルし、指定した遅延時間後に最後の要求だけを実行します |
| `CancelPending` | 保留中の実行をキャンセルします |
| `RunNow` / `RunNowAsync` | 保留中の実行をキャンセルして直ちに処理します |
| `Dispose` | 保留中の実行をキャンセルしてリソースを破棄します |

設定保存やフォルダー再列挙の遅延など、製品ごとの保存処理とデバウンス制御を二重に定義しない入口です。

### 2.82 `Native.NeverHideCursorService`（sealed class : ICursorService）

カーソル位置の取得だけを委ね、移動と表示/非表示の切替を抑止するカーソル サービスです。 nudge 中にカーソルを隠したり動かしたりすると利用者の操作位置がずれるため、複合コントロールと撮影オーバーレイで共通の実装を使います。

| メンバー | 説明 |
| --- | --- |
| `TryGetCursorScreenPoint` | 内部のカーソル サービスへ委任します |
| `TrySetCursorScreenPoint` | 常に移動せず `false` を返します |
| `ShowCursor` | 表示状態を変更せず無視します |

### 2.83 `Native.IClipboardChangeMonitor`（interface : IDisposable）

クリップボードの内容変更を通知する監視の抽象です。 通知を UI フレームワークへ公開せず、利用側が UI スレッドへ委譲します。

| メンバー | 説明 |
| --- | --- |
| `Changed` | クリップボードの内容が変化したときに発火します |
| `Dispose` | ポーリングやOSイベントの購読を停止します |

### 2.84 `Native.Win.PollingClipboardChangeMonitor`（sealed class : IClipboardChangeMonitor）

`IClipboardService.SequenceNumber` を定期的に確認し、シーケンス番号が変化したときだけ `Changed` を発火する Windows 実装です。

| メンバー | 説明 |
| --- | --- |
| コンストラクタ | `IClipboardService` とポーリング間隔を受け取ります。間隔を省略した場合は 250ms を使います |
| `Changed` | シーケンス番号の変化ごとに発火します |
| `Dispose` | ポーリング タイマーを破棄します |

通知はシステム スレッドから届くため、内容の読み取りと表示更新は利用側が UI スレッドへ委譲します。

### 2.85 `Native.Win.WinTaskbarScope`（sealed class : IDisposable）

撮影中にタスクバーを隠し、スコープの破棄時とプロセス終了時に表示へ戻します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `HideSettleDelay` | `static readonly TimeSpan HideSettleDelay` | タスクバーを隠した反映を待つ時間 |
| `Hide` | `static WinTaskbarScope Hide()` | すべてのタスクバーを隠してスコープを返す |
| `EnsureVisible` | `static void EnsureVisible()` | 起動時に隠れたタスクバーを表示へ戻す |
| `Dispose` | `void Dispose()` | 隠したタスクバーを表示へ戻す。複数回呼んでも安全 |

### 2.86 `EsCapture.AwaitVirtualScreenAsync`（static method）

仮想スクリーン取得タスクをタイムアウト付きで待ちます。タイムアウト時は遅れて完了した未使用の画像を破棄します。取得タスク自身の例外は呼び出し側へ伝搬します。タイムアウト値は利用側の運用方針であり、このメソッドへ渡します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `AwaitVirtualScreenAsync` | `static Task<EsBitmap?> AwaitVirtualScreenAsync(Task<EsBitmap?> captureTask, TimeSpan timeout)` | 取得が先に完了した場合は画像または `null` を返し、タイムアウトした場合は `null` を返す |

### 2.87 `Capture.CaptureOwnerScope` / `Capture.ICaptureOwnerWindow`

撮影中のオーナーウィンドウの退避と復帰を管理します。キャプチャ除外を先に設定し、除外に成功した場合は退避をオーバーレイ表示後まで予約します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `Enter` | `static CaptureOwnerScope Enter(IWindowService windowService, EsPlatformHandle handle, ICaptureOwnerWindow owner, bool hideOwner)` | オーナー退避とキャプチャ除外のスコープを開始する |
| `IsExcluded` | `bool IsExcluded { get; }` | キャプチャ除外を設定できたか |
| `ApplyPendingHide` | `void ApplyPendingHide()` | 予約した退避を実行する |
| `Dispose` | `void Dispose()` | 配置を復帰し、キャプチャ除外を解除する |

### 2.88 `Common.TextNormalization`（static class）

テキストの改行表記を正規化します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `NormalizeLineEndings` | `static string NormalizeLineEndings(string text)` | `\r\n` と `\r` を `\n`へ揃える |

- ログのプレビューは本正規化を使った後、改行を `\n` の表示へ変換します。
- 本文へ入力する文字列は本正規化を使い、保存形式と本文の改行表記を揃えます。

### 2.89 `Imaging.BmpStreamBuilder`（static class）

画素から無圧縮の32ビットBMPバイト列を組み立てます。UIフレームワークに依存せず、ヘッダー・画素の並び・ストリームへの直接書き込みを単一所有します。

| メンバー | シグネチャ | 説明 |
| --- | --- | --- |
| `HeaderSize` | `const int HeaderSize = 54` | BMPヘッダーのバイト数（BITMAPFILEHEADERとBITMAPINFOHEADER） |
| `Build` | `static byte[] Build(int width, int height, ReadOnlySpan<byte> pixels)` / `static byte[] Build(EsReadOnlyBitmap image)` | 配列または画像からBMPバイト列を組み立てる |
| `Write` | `static void Write(Stream destination, int width, int height, ReadOnlySpan<byte> pixels)` / `static void Write(Stream destination, EsReadOnlyBitmap image)` | 一時配列を必要とせずストリームへBMPを直接書き込む |

- 画素はBGRA8888（幅×4×高さバイト）として扱います。
- ヘッダーは負の高さを使い、画素を上から下へ並べます。
- UIがサーフェスへストリームを渡す場合も、ストリームへ書く内容と同じバイト列を組み立てます。

## 3. 使用例

### 3.1 幾何と座標変換

```csharp
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;

// 幾何（DIP 相当の値型。UI の座標型は境界で 1 行変換する）
var rect = EsRect.FromLTRB(10, 20, 110, 120);
var center = rect.Center;                             // EsPoint
var clamped = rect.ClampToArea(new EsSize(200, 100)); // 領域内へクランプ

// 座標系の変換ポート（対象座標 = ローカル DIP × 倍率）
var port = CoordTransform.CreateClientToSource(() => 2.0);
var source = port.ToSource(new EsPoint(100, 100));
```

### 3.2 OS サービスの注入（上位のアプリ）

```csharp
// 実行時のプラットフォーム分岐を持たないため、ホストが具象を生成して抽象型として注入する
services.AddSingleton<IGlobalHotKeyService<CaptureType>>(_ => new WinGlobalHotKeyService<CaptureType>());
services.AddSingleton<ICursorService, WinCursorService>();
services.AddSingleton<IUserPreferenceService, WinUserPreferenceService>();
```

### 3.3 ログの取得と記録

本プロジェクトはログを出力しません（外部パッケージを参照しないため `ILogger` を扱えません）。 **失敗は例外または戻り値で返る**ため、記録は呼び出し側の層が行います。

```csharp
// 失敗は値で返る（呼び出し側が判断して記録する）
if (!cursor.TryGetCursorScreenPoint(out var point))
{
    log.LogCursorPositionQueryFailed();   // 記録は呼び出し側の定義が担う
}

// OS 操作の失敗は例外として返る（対象と Win32 のエラー コードをメッセージに持つ）
try
{
    var image = captureService.CaptureArea(new EsRectInt(0, 0, 1920, 1080));
    // ... 画像を使う（破棄は呼び出し側）
}
catch (Win32Exception ex) when (BoundaryCatch.IsRecoverable(ex))
{
    log.LogOperationError(ex, nameof(CaptureArea));   // 境界で記録して継続する
}
```

「ロガー未設定（null）は出力なしとして扱う」規則は [`.github/ログ規約.md`](../../../.github/ログ規約.md) §5 が所有し、`ILogger` を保持する各層の入口で `?? NullLogger.Instance` により適用します。

### 3.4 ピクセルコンテナ

```csharp
using var bitmap = EsBitmap.Create(1920, 1080);      // 全ピクセル透明（書き換え可能）
bitmap.Clear(b: 0, g: 0, r: 255, a: 255);            // 赤で塗りつぶし（BGRA の順）
bitmap.SetReadOnly();                                 // 書き終えたら凍結する（共有の準備）

using var shared = EsReadOnlyBitmap.FromBitmap(bitmap);      // 凍結済みなので 0 コピーで共有
using var region = shared.Crop(new EsRectInt(10, 20, 800, 600));   // 切り出し（複製。 外側も透明で埋める）
using var view = shared.ToPixmap(new EsRectInt(10, 20, 800, 600)); // 切り出し（0 コピーのビュー。 内側のみ）
using var copy = bitmap.Copy();                       // 凍結前に戻したい場合の複製（独立した画素）
```

## 4. 制限事項

- 本プロジェクトは UI フレームワークへ依存しません。 UI 型との相互変換は、各 UI 実装の Interop 層を用意して境界で行います。
- 実行時のプラットフォーム分岐（ファクトリ）を持ちません。 OS サービスの既定実装はホストが生成して抽象型として注入します（テストはモックを注入できます）。
- `Native/` 配下（Win32 P/Invoke・OS 標準のコーデック）は Windows 専用です。
- 描画は本プロジェクトの対象外です（画像の型と配置計算だけを提供し、描画 API は各 UI が呼びます）。
