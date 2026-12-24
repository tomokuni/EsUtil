# EsUtil.Feature.TextRecognition.Core API リファレンス

`EsUtil.Feature.TextRecognition.Core` の公開 API です（名前空間は `EsUtil.Feature.TextRecognition`）。

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `TextRecognitionCore`（認識の窓口）](#21-textrecognitioncore認識の窓口)
  - [2.2 `ITextRecognizerFactory`（エンジンを選ぶ手段）](#22-itextrecognizerfactoryエンジンを選ぶ手段)
  - [2.3 `TextRecognitionDocument`（結果）](#23-textrecognitiondocument結果)
  - [2.4 `TextRecognitionDocumentLine`（行）](#24-textrecognitiondocumentline行)
  - [2.5 `TextRecognitionJson`（JSON の書式とパス）](#25-textrecognitionjsonjson-の書式とパス)
  - [2.6 `TextRecognitionOptions` / `TextRecognitionMode`（調整値と取り出し方）](#26-textrecognitionoptions--textrecognitionmode調整値と取り出し方)
  - [2.7 `TextRecognitionAppearance`（外観）](#27-textrecognitionappearance外観)
  - [2.8 `TextRecognitionPresenter` / `TextRecognitionDrawPlan`（重ね表示と選択）](#28-textrecognitionpresenter--textrecognitiondrawplan重ね表示と選択)
  - [2.9 `ITextRecognitionTextMeasurer` / `TextRecognitionTextMetrics`（文字の実寸）](#29-itextrecognitiontextmeasurer--textrecognitiontextmetrics文字の実寸)
  - [2.10 `TextRecognitionTextMap` / `TextRecognitionTextRange`（文字の選択）](#210-textrecognitiontextmap--textrecognitiontextrange文字の選択)
  - [2.11 `OcrEngineChain`（複数のエンジンを順に試す）](#211-ocrenginechain複数のエンジンを順に試す)
- [3. 契約（利用者が守る・受け取る値）](#3-契約利用者が守る受け取る値)
- [4. 使用例](#4-使用例)
- [5. 制限事項](#5-制限事項)

## 1. 前提条件

- **対象の文字**: 横書きの画面フォント（日本語・英数字）です。 縦書き・手書きは対象外です。
- **OS の言語機能**: 認識できる言語は Windows の OCR 言語（設定 > 時刻と言語 > 言語 > 光学式文字認識）で入ります。 言語が無い場合は `Availability.IsAvailable` が false になり、`RecognizeAsync` は `null` を返します。
- **画像の上限**: 長辺が `ITextRecognizer.MaxImageDimension`（Windows の実装では 10000 ピクセル）を超える画像は、認識の前に縮小します（元画像は変更しません）。
- **位置の座標系**: 結果の位置は**元画像ピクセル**です。 画面の DIP への変換は提示層（`TextRecognitionPresenter`）が行います。

## 2. 公開 API

### 2.1 `TextRecognitionCore`（認識の窓口）

`new TextRecognitionCore(ITextRecognizerFactory factory, ILogger? logger = null, TextRecognitionOptions? options = null)` で作ります。 `factory` にはエンジンの生成を担う実装（`EsUtil.Feature.TextRecognition.Engines` の `TextRecognizerFactory`、またはホストの実装）を渡します。 **エンジンを 1 つに固定する場合は `new TextRecognitionCore(ITextRecognizer recognizer, ...)`** も使えます（テストや独自の実装向け。 この場合 `Engine` は常に `Auto` です）。

**本層はエンジンの実装を参照しません**（OneOCR / RapidOCR を参照するのは `EsUtil.Feature.TextRecognition.Engines` だけです）。

| メンバー | 内容 |
| --- | --- |
| `TextRecognitionEngine Engine { get; set; }` | 指定するエンジン（既定 `Auto`）。 固定した認識器を渡した場合は常に `Auto`。 |
| `TextRecognitionEngine ActiveEngine` | 実際に使うエンジン（`Auto` のときは最初に利用できるもの。 指定したときは指定したもの。 指定が使えなければ最初に利用できるもの）。 |
| `string ActiveEngineName` | 実際に使うエンジンの表示名。 |
| `TextRecognitionAvailability Availability` | 実行できるかどうか・使える言語・長辺の上限。 |
| `TextRecognitionAvailability RefreshAvailability()` | すべてのエンジンの可用性を測り直します。 |
| `Task<TextRecognitionDocument?> RecognizeAsync(EsReadOnlyBitmap image, TextRecognitionMode mode = TextRecognitionMode.Region, CancellationToken cancellationToken = default)` | 画像を認識します。 言語が無い・認識できない場合は `null`。 取り消しは `OperationCanceledException`。 |
| `long BeginRecognitionRequest()` / `void InvalidateRecognitionRequests()` / `bool IsRecognitionRequestCurrent(long generation)` | 認識要求の世代を開始・無効化・現在判定する。指定エンジン、実エンジン、画像の競合を結果適用前に検出する |
| `bool TryLoadForImage(string imagePath, out TextRecognitionDocument? document)` | `<画像名>.ocr.json` を読みます。 無い・読めない場合は `false`（例外は投げない）。 |
| `void SaveForImage(string imagePath, TextRecognitionDocument document)` | `<画像名>.ocr.json` を書きます。 失敗は記録して再スローします。 |
| `static string FormatText(TextRecognitionDocument document, TextRecognitionMode mode, EsPointInt? clickPoint = null)` | 結果から取り出す文字列を組み立てます（行・1 行・表・単語）。 |
| `ILogger Logger { get; set; }` | ログの出力先（null は何も記録しない）。 設定するとエンジンの実装へも伝搬します。 |
| `string? LogPrefix { get; set; }` | ログの接頭辞（既定 `[TextRecognition]`。 本インスタンスへ渡し、他インスタンスへ波及しない。 null・空白は既定値へ戻す）。 |

### 2.2 `ITextRecognizerFactory`（エンジンを選ぶ手段）

エンジンの生成を抽象化します（本層は実装を知りません）。

| メンバー | 内容 |
| --- | --- |
| `TextRecognitionEngine Engine { get; set; }` | 指定するエンジン（`Auto` は優先順に試す）。 |
| `TextRecognitionEngine ActiveEngine` / `string ActiveEngineName` | 実際に使うエンジンと表示名。 |
| `ILogger Logger { get; set; }` | 試行の記録に使うロガー。 |
| `TextRecognitionAvailability RefreshAvailability()` | 可用性を測り直します。 |
| `IOcrEngine Create()` | 指定に応じたエンジンを作ります（`Auto` は優先順に、指定したときは指定を先頭にした `OcrEngineChain`。 同じ指定の間は同じ実装を返します）。 |

実装は `EsUtil.Feature.TextRecognition.Engines` の `TextRecognizerFactory` です（RapidOCR の取得もこちらが持ちます）。

### 2.3 `TextRecognitionDocument`（結果）

| メンバー | 内容 |
| --- | --- |
| `int SchemaVersion` | JSON スキーマの版（現在 1）。 |
| `int ImageWidth` / `int ImageHeight` | 元画像の寸法（ピクセル）。 |
| `string LanguageTag` | 実際に使われた言語のタグ。 |
| `string Engine` | 認識に使ったエンジンの名前。 |
| `ImmutableArray<TextRecognitionDocumentLine> Lines` | 行の並び（上から下）。 |
| `EsSize ImageSize` | 画像の寸法。 JSON には書きません。 |
| `string Text` | 行を改行（CRLF）で連結した文字列。 JSON には書きません。 |

### 2.4 `TextRecognitionDocumentLine`（行）

`Text`（組み立てた文字列）・`Bounds`（行の外接矩形。 元画像ピクセル）・`Words`（単語と位置）を持ちます。 単語は `EsUtil.Platform.Core.Ocr.TextRecognitionWord`（`Text` と `Bounds`）です。

### 2.5 `TextRecognitionJson`（JSON の書式とパス）

| メンバー | 内容 |
| --- | --- |
| `const string FileSuffix` | `.ocr.json`。 |
| `static string Serialize(TextRecognitionDocument document)` | JSON 文字列へ変換します。 |
| `static TextRecognitionDocument Deserialize(string json)` | JSON 文字列から読みます（未知の項目は無視・大文字小文字は区別しない）。 |
| `static string GetDocumentPath(string imagePath)` | `<画像名>.ocr.json` のパスを求めます（拡張子を置き換える）。 |
| `static bool IsCompanionFile(string path)` | 付随ファイルかを名前の規則で判定します。 |

### 2.6 `TextRecognitionOptions` / `TextRecognitionMode`（調整値と取り出し方）

| メンバー | 内容 |
| --- | --- |
| `PreferredLanguageTags` | 優先する言語（既定 `["ja", "en"]`）。 一致する言語が無い場合は取得できた先頭の言語を使います。 |
| `EnhancedScale` | 小さい文字のための拡大率（既定 `1.5`）。 長辺の上限に収まる場合だけ拡大します。 |
| `MinimumDimension` / `Padding` | 認識へ渡す画像の最小の辺（既定 64）と、埋めるときの余白（既定 8）。 |
| `SharpenAmount` | 拡大したあとの輪郭の強調の強さ（既定 `0`。 0〜2）。 エンジンが `PreferredSharpenAmount` を持つ場合はそちらを使います。 |
| `TableColumnGapRatio` | 表の列を分ける隙間の比（既定 1.0）。 |
| `Normalize()` | 値を安全域へ補正します。 |

`TextRecognitionMode` は取り出し方です（`Region` / `SingleLine` / `Table` / `Word`）。 `RecognizeAsync` の第 2 引数は拡大の可否（`Word` 以外は拡大する）に、`TextRecognitionCore.FormatText` は文字列の組み立てに使います。

### 2.7 `TextRecognitionAppearance`（外観）

| メンバー | 内容 |
| --- | --- |
| `HighlightColor` / `TextColor` | 認識ハイライトと重ねて描く文字の色（不透明度を含む。 既定は白と濃い灰色）。 |
| `SelectionColor` | 選択ハイライトの色（不透明度を含む。 既定は薄い紫 `#993399FF`）。 |
| `BorderColor` / `BorderThickness` | 行を囲む枠線（既定は青・0 DIP。 0 の場合は描かない）。 |
| `HighlightPadding` | ハイライト矩形の余白（既定 2 ピクセル。 元画像ピクセル）。 |
| `HighlightCornerRadius` | ハイライト矩形の角丸半径（既定 4 DIP）。 |
| `static Default` / `Normalize()` | 既定値と安全域への補正。 |

### 2.8 `TextRecognitionPresenter` / `TextRecognitionDrawPlan`（重ね表示と選択）

**提示層の窓口**です。 結果・選択・表示矩形・実測を持ち、描画計画と押した位置の判定を解決します（認識・保存・読み込みは `TextRecognitionCore` が持ちます）。

| メンバー | 内容 |
| --- | --- |
| `TextRecognitionAppearance Appearance { get; set; }` | 外観（設定した値は安全域へ補正）。 変更すると `Changed` を発火します。 |
| `ITextRecognitionTextMeasurer? Measurer { get; set; }` | 文字の実寸を測る仕組み（UI が設定）。 null は文字数で按分した近似。 |
| `EsRect ImageDisplayRect { get; set; }` | 画像の表示矩形（プレビューの座標・DIP）。 |
| `TextRecognitionDocument? Document { get; }` / `bool HasDocument` | 表示する結果（未設定は null）。 |
| `TextRecognitionTextRange? Selection { get; set; }` | 行選択方式の選択の範囲（無い場合は null）。 設定すると矩形選択の範囲は捨てます。 |
| `EsRectInt? RectangleSelection { get; set; }` | 矩形選択方式の選択の範囲（元画像ピクセル。 無い場合は null）。 設定すると行選択の範囲は捨てます。 |
| `TextRecognitionSelectionMode SelectionMode { get; set; }` | ドラッグで選択する方式（`Line` = 行選択方式（既定）/ `Rectangle` = 矩形選択方式）。 変更すると選択を解除します。 |
| `bool HasSelection` | 行選択の範囲が空でないか、矩形選択の範囲（幅・高さ）がある場合に `true`。 |
| `event EventHandler? Changed` | 結果・選択・外観・表示矩形・実測が変わったときに発生します。 |
| `void SetDocument(TextRecognitionDocument? document)` / `void Clear()` | 結果を設定します（画像を差し替えたら `Clear`）。 |
| `TextRecognitionDrawPlan ResolveDrawPlan()` | 保持している結果から描画計画を解決します（無い場合は `Empty`）。 |
| `bool TryHitTest(EsPoint displayPoint, out TextRecognitionTextPosition position)` | 行の矩形の内側を指したときだけ `true` を返します（余白の操作をホストへ残すため）。 |
| `bool ContainsSelectionPoint(EsPoint displayPoint)` | 表示座標が選択ハイライトの矩形の内側かを判定します（右クリックメニューの表示条件。 行選択方式と矩形選択方式の両方の選択が対象）。 |
| `bool TryBeginSelection(EsPoint displayPoint)` / `void BeginSelection(TextRecognitionTextPosition position)` | 表示座標または文字の位置から選択を始めます。 文字の上で押したときだけ `true` を返します（矩形選択方式も同じ）。 矩形選択方式では押した位置（元画像ピクセル）を始点として覚え、ドラッグで矩形を作ります。 |
| `void ExtendSelection(EsPoint displayPoint)` / `void ExtendSelection(TextRecognitionTextPosition position)` | ドラッグ中の表示座標または文字の位置まで選択を広げます。 矩形選択方式では始点と現在位置を対角とする矩形（元画像ピクセル。 ポインターの画素を含み、画像の外は端へ丸める）にします。 文字の位置を渡す方は行選択方式で使います。 |
| `bool TrySelectWordAt(EsPoint displayPoint)` / `bool TrySelectWord(TextRecognitionTextPosition position)` | 表示座標または文字の位置の語を選びます（行選択の範囲で表します。 矩形選択方式でも使えます）。 |
| `void SelectAll()` / `void ClearSelection()` | 全選択（行選択の範囲で表す）・解除（行選択と矩形選択の両方）。 |

**行の配置と文字の実寸は使い回します**: 結果・表示矩形・実測・外観が変わらない間は、前回求めた行の配置と文字の実寸を再利用します（選択の範囲は含めないため、ドラッグ中の選択の更新では文字を測り直しません。 計画そのものは毎回作ります）。 行選択方式のドラッグ・矩形選択方式のドラッグ・コピーする文字列の解決のすべてで同じキャッシュを使います。
| `string GetText()` / `string GetText(TextRecognitionMode mode, EsPointInt? clickPoint = null)` | 選択（矩形選択があればその文字列、次に行選択、無ければ全体）・指定した取り出し方の文字列。 |

状態を持たない計算も公開します（ホストが保持していない結果を確かめるとき）。

`ResolveDrawPlan(TextRecognitionDocument document, EsRect imageDisplayRect, TextRecognitionTextRange? selection = null, ITextRecognitionTextMeasurer? measurer = null, EsRectInt? rectangleSelection = null)` が表示座標（DIP）の計画を返します（矩形選択の範囲がある場合は矩形を優先します）。

| 計画のメンバー | 内容 |
| --- | --- |
| `Lines` | 行の位置と描く文字（`TextRecognitionDrawLine` の一覧）。 行の下地もこの矩形へ塗る。 |
| `SelectionRects` | 選択した文字を覆う矩形（表示座標）。 選択が無い場合は空。 |
| `BorderThickness` | 枠線の太さ（DIP）。 0 の場合は描かない。 |
| `DrawItems` / `ResolveDrawItems()` | 行の下地 → 選択 → 枠線 → 文字の順の描画項目（`TextRecognitionDrawItemKind` / `TextRecognitionDrawItem`）を解決します。 |

`TextRecognitionDrawLine` は `Bounds`（表示座標の矩形）・`Text`（描く文字列）・`FontSize`（文字の大きさ。DIP）・`TextX` / `TextY`（文字を描き始める位置。表示座標）を持ちます。
文字の大きさは基本的に認識行の高さ（元画像ピクセル）× 表示倍率の比を使います（拡大・縮小の表示時も元文字の比を基準にします）。 ハイライト矩形へ収まらない場合だけ縮小し、矩形より文字を拡大してはいけません。
`TextRecognitionDrawItemKind` は描画項目の種類（`LineBackground` / `Selection` / `Border` / `Text`）を表し、`TextRecognitionDrawItem` は種類・矩形・文字・文字サイズ・描き始め位置を持ちます。 `TextRecognitionDrawPlan.ResolveDrawItems()` が行の下地 → 選択 → 枠線 → 文字の順を解決し、4 つの UI が同じ順で描画します。

**描く順序は外部仕様です**（UI が違っても同じ見た目にする）。 **角丸ハイライト → 選択ハイライト → 枠線 → 文字** の順に描きます。 選択ハイライトの色は `TextRecognitionAppearance.SelectionColor` を使います（既定は薄い紫 `#993399FF`）。 文字はハイライト矩形の内側で切り、**`TextX` / `TextY` をそのまま描き始めの位置にします**（UI が自分の実測で中央へ寄せると、選択の矩形とずれます）。

**文字の実寸は UI から受け取ります**: `ITextRecognitionTextMeasurer` を渡すと、文字の実寸（`TextRecognitionTextMetrics`）から `TextX` / `TextY` と `SelectionRects` を解決します。 渡さない場合は文字数で按分した近似になります（選択の枠が字幅とわずかにずれます）。 **選択の矩形と押した位置の判定は、重ねて描く文字と同じ実測を使います**。

行が無い・表示矩形が不正な場合は `TextRecognitionDrawPlan.Empty` を返します。 **画像の位置以外を覆う矩形は返しません**（全面を半透明で覆うと画像が灰色になるため。 重ねるのは行の下地と文字だけです）。 選択を渡すと `SelectionRects` も解決します。 `HitTest(document, imageDisplayRect, displayPoint, measurer = null)` は表示座標から最も近い文字の間を求め、`TryHitTest(document, imageDisplayRect, displayPoint, out position, measurer = null)` は**行の矩形の内側を指したときだけ** `true` を返します（余白の操作をホストへ残すため）。

### 2.9 `ITextRecognitionTextMeasurer` / `TextRecognitionTextMetrics`（文字の実寸）

| メンバー | 内容 |
| --- | --- |
| `Measure(text, fontSize)` | 1 行分の文字列の実寸と、文字の境界の位置を返します（**UI が実装する**）。 |
| `TextRecognitionTextMetrics.Size` | 文字列の実寸（幅・高さ）。 |
| `TextRecognitionTextMetrics.Offsets` | 文字の境界の位置（文字数 + 1 個。 先頭は 0、末尾は実寸の幅）。 |
| `TextRecognitionTextMetrics.Estimate(length, size)` | 文字数で按分した近似（測る仕組みが無いときだけ使う）。 |
| `ResolveOffset(index)` / `Length` | 境界の位置の取得（範囲外は端へ寄せる）と文字数。 |

**各 UI のコントロール（`EsUtil.Ui.<UI>.TextRecognition` の `TextRecognitionControl`）が実装しています**（描画に使う文字の仕組みで測るため、測った位置と描いた位置が一致します）。

### 2.10 `TextRecognitionTextMap` / `TextRecognitionTextRange`（文字の選択）

| メンバー | 内容 |
| --- | --- |
| `TextRecognitionTextMap(document)` | 文字ごとの位置を持ちます（単語の矩形を文字数で按分します。 単語の間の空白は両側の単語の間の矩形を持ちます）。 |
| `HitTest(EsPointInt)` | 画像ピクセルの位置から最も近い文字の間を求めます。 |
| `SelectWord(position)` / `SelectAll()` | 語・全体の範囲を求めます。 |
| `GetText(range)` / `Resolve(range)` | 範囲の文字列（行は改行で分ける）と、行ごとの選択矩形を求めます。 |
| `ResolveRectangle(EsRectInt)` / `GetText(EsRectInt)` | 矩形（元画像ピクセル）と少しでも重なる文字を行ごとに求めます（文字単位。 単語の間の空白も矩形と重なれば含めます。 OCR の単語の矩形で判定）と、その文字列を求めます。 |
| `GetText(ImmutableArray<TextRecognitionTextSegment>)` | 行ごとの選択（文字の添字の範囲）から文字列を取り出します（描いた文字の実寸で求めた範囲を渡すとき）。 |
| `TextRecognitionTextRange` | 行選択の範囲（正規化済み。 空は選択なし）。 |
| `TextRecognitionTextPosition` | 行と、その行の先頭からの文字数（文字の間）を表します。 |
| `TextRecognitionSelectionMode` | ドラッグで選ぶ方式（`Line` = 行選択方式（既定）/ `Rectangle` = 矩形選択方式）。 |

**行選択方式**は、始点の行は始点から行末まで、中間の行は行全体、終点の行は行頭から終点までを選びます。 **矩形選択方式**は、マウスの押下（始点）と現在位置（終点）を対角とする矩形（元画像ピクセル。 拡大・パンしても同じ文字が選ばれる）と重なる文字を文字単位で選びます。 **矩形選択の文字の判定と選択のハイライトは、重ねて描く文字の実寸（`ITextRecognitionTextMeasurer`）から求めた位置で行います**（OCR の単語の矩形で判定すると、実際に描いた文字の幅とのずれにより選択の端がマウスの位置とずれます）。 文字の上の押下で始め、ダブルクリックの語選択・全選択・コピーはどちらの方式でも使えます。 ドラッグ中に描くのは選択した文字のハイライトだけで、矩形の枠線は描きません。

### 2.11 `OcrEngineChain`（複数のエンジンを順に試す）

`new OcrEngineChain(IEnumerable<IOcrEngine> engines, ILogger? logger = null)` で作ります（先頭ほど優先）。 `TextRecognitionCore` には `ITextRecognizer` として渡せます。

| メンバー | 内容 |
| --- | --- |
| `IReadOnlyList<IOcrEngine> Engines` | 優先順に並べたエンジン。 |
| `IReadOnlyList<OcrEngineAttempt> LastAttempts` | 最後の認識で試したエンジンと結果（`Recognized` / `Skipped` / `NoText` / `Failed`）。 認識する前は空。 |
| `IOcrEngine? Resolve()` | 最初に利用できるエンジン。 どれも使えない場合は `null`。 |
| `RecognizeAsync` / `GetAvailability` / `RefreshAvailability` | `IOcrEngine` として振る舞います（利用できない・文字が無い・失敗した場合は次のエンジンへ進みます）。 どれも利用できない場合の `GetAvailability` は、各エンジンが返した理由をまとめて返します。 |

**試行の結果はログにも残ります**（第 2 引数の `ILogger` を渡した場合。 `Debug` は飛ばした・文字が無い、`Warning` は失敗。 失敗は例外込み）。 採用したエンジンの名前は結果（`TextRecognitionDocument.Engine`）に残ります。

## 3. 契約（利用者が守る・受け取る値）

- **結果の位置は元画像ピクセル**です。 別の大きさの画像へ重ねると位置がずれるため、読み込んだ結果は現在の画像の寸法と一致することを確かめてください。
- **`RecognizeAsync` は元画像を変更しません**（縮小は新しい画像を作ります）。 画像の破棄は呼び出し側が行います。
- **`SaveForImage` は失敗を再スローします**（記録は本層が行います）。 呼び出し側が利用者へ伝えてください。
- **`Icon` などの見た目は持ちません**（色と太さだけが外観です）。 実際の描画は UI が行います。

## 4. 使用例

```csharp
using EsUtil.Feature.TextRecognition;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Native.Win;

var core = new TextRecognitionCore(new WinOcrTextRecognizer(), logger);
var document = await core.RecognizeAsync(image, cancellationToken);
if (document is null)
{
    return;
}

core.SaveForImage(imagePath, document);

var presenter = new TextRecognitionPresenter();

// 文字の実寸は UI のコントロール（描画に使う文字の仕組み）から受け取る
var plan = presenter.ResolveDrawPlan(document, new EsRect(0, 0, 800, 600), null, overlay);
foreach (var line in plan.Lines)
{
    // 行の下地を塗り、line.Text を line.FontSize で line.TextX / line.TextY から描く（行の矩形の内側で切る）
}
```

## 5. 制限事項

- **縦書き・手書き・表構造の解釈は行いません**（OS の OCR の能力に従います）。
- **精度は OS のエンジンに依存します**（小さい文字・アンチエイリアスの文字は誤認識することがあります）。
- **認識の間は UI を止めないでください**（OS の呼び出しは非同期です。 取り消しは `CancellationToken` で行います）。
- **結果の JSON は画像の寸法を持ちます**（画像を差し替えた場合は古い結果を使わないでください）。
