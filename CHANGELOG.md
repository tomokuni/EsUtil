# 変更履歴

本リポジトリは**すべてのパッケージで版が 1 つ**です（値の所有者は [`Directory.Build.props`](Directory.Build.props) の `VersionPrefix`）。 そのため、この文書は**利用者に影響する変更**を時系列で記録します。

- **公開する版は人が決めます**（`VersionPrefix` 1 行を書き換える）。
- **版にローカル識別子（`-`）は含めません**。 ローカル フィードへ試しに出すときだけ [`buildScript/pack.ps1`](buildScript/pack.ps1) が `local.<n>` を付けます（公開物には含まれません）。

## 未リリース

### 破壊的な変更

- **成否を返す公開 API の名前を .NET の慣例（`Try` + 動詞）へ揃えました**。 `AnnotationCore.RemoveCompanionFiles` は `TryRemoveCompanionFiles` にしました。 `AnnotationEditSession` と 4 UI の `AnnotationLayerControl` の `ApplyStyle` / `TransformStyle` / `BeginEdit` / `DeleteSelected` / `BringSelectedToFront` / `SendSelectedToBack` / `SetSelectedText` / `SetSelectedBodyPadding` / `TransformSelectedAppearance` / `TransformSelectedTail` / `Undo` / `Redo` は先頭へ `Try` を付け、`AnnotationEditSession.CommitTextEdit` / `SetBounds` / `SetTailTip` は `TryCommitTextEdit` / `TrySetBounds` / `TrySetTailTip` にしました。 `AnnotationMarqueeSelection.ApplyBounds` は `TryApplyBounds`、`AnnotationPanelController.CloseIfOutside` は `TryCloseIfOutside`、4 UI の `AnnotationEditorPanel.CopyTextSelectionAsync` / `CutTextSelectionAsync` は `TryCopyTextSelectionAsync` / `TryCutTextSelectionAsync` です。 `ITextFormatBarContext` と実装の `ApplyStyle` / `TransformStyle` は `TryApplyStyle` / `TryTransformStyle`、4 UI の `StyledTextControl` の `ApplyStyle` / `TransformStyle` / `ReplaceSelection` / `ReplaceRange` / `DeleteAtCaret` は `Try` 付き、`TextEditState.MoveByLine` は `TryMoveByLine`、`ThumbnailSelection.Select` / `Clear` は `TrySelect` / `TryClear`、`ColorSelectorTabReorderSession.Begin` は `TryBegin` にしました。
- **`Try` を付けていたが成否の `bool` を返さない `TextEditor.TryExecute` を `Execute` へ改名しました**（戻り値は変更の種類を表す `TextEditChange`）。
- **同じ役割で異なっていた名前を揃えました**。 `MewFill.Rect` / `Rects` / `RoundRect` は `GdiFill` と同じ `FillRect` / `FillRects` / `FillRoundRect`、`AnnotationPointerPolicy.HandleKind` は `ResolveHandleKind`、`ColorSelectorTabKeys.Custom` は `CreateCustom`、`TextRecognitionAvailability.Unavailable` は `CreateUnavailable`、`SvgPathSegment.Line` / `Cubic` は `CreateLine` / `CreateCubic` にしました。
- **`bool` のプロパティ名を述語の接頭辞へ揃えました**。 `ColorSelectorApplyPlan.RaiseApplied` は `ShouldRaiseApplied`、`ColorSelectorTabReorderMove.Started` / `Moved` は `HasStarted` / `HasMoved`、`ColumnPackingLayoutResult.Changed` は `HasChanged`、`RapidOcrAssetStatus.ModelsAvailable` / `RuntimeAvailable` は `HasModels` / `HasRuntime` にしました。
- **`TextLineIndex` / `TextLineLayout` の取得メソッド名を `Get` 始まりへ揃えました**。 `LineTextLength` / `LineStart` / `LineIndexOf` は `GetLineTextLength` / `GetLineStart` / `GetLineIndex`、`TextLineLayout.Length` は `GetLength` にしました。
- **入力を処理したか・判定結果を返すメソッド名を、成否は `Try`、判定は述語の接頭辞へ揃えました**。 `MarqueeCore.HandleKeyDown` / `MarqueePresenter.HandleKeyDown` / `MarqueeSession.HandleKeyDown` は `TryHandleKeyDown`、`DoubleClickTracker.Press` は `IsDoubleClick`、4 UI の `AnnotationLayerControl.HitTestAt` は `IsOverAnnotation` にしました。
- **残っていた `bool` のメンバー名を述語の接頭辞へ揃えました**。 `TextEditRequest.Extend` は `ShouldExtend`、3 UI の `DualSourceItemsManager` / `DualSourceItemsPanel` の `ItemsSourceFirst` は `IsItemsSourceFirst`（依存関係プロパティ名は `IsItemsSourceFirstProperty`）、`ColorSelectorControl.AllowTabReorder` は `CanReorderTabs`、`ColorSelectorControl.HighlightBorderOnError` は `ShouldHighlightBorderOnError`、MewUI / WinForms の `Interop` の `ImageView.UniformDraw` は `IsUniformDraw`、AvaloniaUI 版 Loupe サンプルの `MainWindowViewModel.SelectionRectVisible` は `IsSelectionRectVisible` にしました。

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **サムネイル生成のスケジューラと代替画像を `EsUtil.Feature.Thumbnail.Core` に追加しました**。 `ThumbnailScheduler`（優先度付きの実行。 表示中は並列・非表示は 1 件ずつ・中断可能）、`ThumbnailPriority`（見えている項目を先に実行する優先度）、`ThumbnailPlaceholder`（生成が終わるまで表示する透明な正方形。 寸法ごとに共有）です。 一覧のサムネイル生成を背景で行うホストが共通に使えます。
- **Windows のシェル操作のラッパーを `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinRecycleBin.TryDelete`（ごみ箱への移動。 シェルのダイアログは出さない）、`WinKnownFolder.FindPath`（`Downloads` / `OneDrive` の既知フォルダのパス）、`WinFileDialog.ShowOpenFile`（既定のフォルダを指定できるファイルを開くダイアログ）です。 宣言は CsWin32 が生成します。
- **SVG の図形の外接矩形を正方形の枠いっぱいへ内接させる変換を `EsUtil.Platform.Core` の `Svg.SvgPathFitMath.Resolve` に追加しました**（結果は `SvgPathFit`。 `Scale` / `OffsetX` / `OffsetY`）。 `SvgPathRasterizer` も同じ計算を使い、各 UI が自前の描画 API でアイコンを描くときにも同じ拡大率・位置を使えるようにしました。
- **クリップボードとの画像の受け渡し（Windows の `CF_DIB`）を `EsUtil.Platform.Core` の `Native.Win.WinClipboardImage` に追加しました**（`TryRead` / `TryWrite` / `TryWriteFile`）。 DIB の内容の解釈（32 / 24 / 16 / 8 bpp・上下反転）と組み立て（32bpp・圧縮なし・下から上）を担い、他アプリが使用中のときは短い間隔で数回書き込みを試します。 画素はコアの画像の形式（アルファ乗算済みの BGRA8888）へ揃えます。
- **文字認識の結果の選択方式を選べるようにしました**（`TextRecognitionSelectionMode`。 既定は行選択方式）。 `TextRecognitionPresenter.SelectionMode` と各 UI の `TextRecognitionControl.SelectionMode` で切り替え、矩形選択方式ではマウスの押下（始点）と現在位置（終点）を対角とする元画像ピクセルの矩形と少しでも重なる文字を文字単位で選びます（単語の間の空白も矩形と重なれば選択とコピーに含めます）。 文字の上で押したときだけ選択を始め、ダブルクリックの語選択・全選択・コピーはどちらの方式でも使えます。 選択中の矩形は `RectangleSelection`、選択の有無は `HasSelection` で確かめられます。 `TextRecognitionTextMap` に `ResolveRectangle` / `GetText(EsRectInt)` / `GetText(ImmutableArray<TextRecognitionTextSegment>)` を追加しました。

### 修正

- **ログの出力内容と整形を揃えました**。 数値は `NumberText` / 各ログ定義の整形関数を通し、Loupe のジオメトリ（`表示=…x…` / `倍率=…`）と文字認識の認識用画像の倍率（`倍率=…`）を自然な表記にしました。 ColumnPacking の生成・レイアウトのログも同じ整形関数を通し、レベルが無効なときは整形しません。 Marquee の文字列プレースホルダーには他のログ定義と同じリテラル指定（`:l`）を付けました。 画像の寸法をログ用に整形する処理は `EsReadOnlyBitmap.ToSizeText` へ統一し（Loupe の AvaloniaUI 版と Thumbnail の 4 UI の重複した整形を削除）、注釈のファイル名（読み込み・保存・削除）は `LogText.ToPreview` で先頭 100 文字へ切り詰めるようにしました。 文字認識の結果の保存・読み込み成功は注釈と同じ `Information` で記録し、読み込み成功のログを追加しました。
- **リリース後にログレベルを上げて障害を確認できるよう、失敗の記録を補いました**。 文字認識で利用できるエンジンが 1 つも無い場合も、利用できない理由を Warning（`文字認識の言語がありません: 理由=…`）に含めるようにしました。 エンジンごとの `エンジンを利用できません`（Information）はログのレベルで出力されなかった場合に記録済みとせず、後からレベルを上げたときに理由が出力されるようにしました。 StyledText と注釈の本文でコピー・切り取りがクリップボードへ書き込めなかった場合は、文字認識と同じ書式で Warning（`選択文字をコピーできませんでした: 理由=…`）に記録するようにしました。
- **注釈の本文を編集するときのログの重複と接頭辞の混在を解消しました**。 注釈パネルに埋め込んだ `StyledTextControl` へロガーと接頭辞を渡していたため、同じ編集操作が `[Annotation]` と `[StyledText]` の両方で記録され、共有の接頭辞まで書き換わることがありました。 埋め込み先では `StyledText` のログを出さず、注釈の `AnnotationLogMessage` へ統一し、コピー・切り取り・貼り付けは `AnnotationClipboard` が記録するようにしました（貼り付けのログは呼び出しだけがあって記録されていなかったものを実装しました）。 あわせて `StyledTextControl.Editor` へ編集器を設定したとき、接頭辞を明示していなければ共有の接頭辞へ触れないようにしました。
- **文字認識の矩形選択で、マウスの位置と選択の始点・終点が一致しない不具合を修正しました**。 矩形と重なる文字の判定を OCR の単語の矩形ではなく、重ねて描く文字の実寸（選択のハイライトを描く位置）から求めた文字の矩形で行うようにしました。 行ごとに描かれる文字の幅が OCR の矩形と異なるため、選択の端が行ごとにばらついていました。
- **文字認識の結果でドラッグ選択すると、選択の表示がマウスから数秒遅れることがある不具合を修正しました**。 行の配置と文字の実寸を結果・表示矩形・実測・外観が変わらない間は使い回し、ドラッグ中の選択の更新のたびに文字を測り直さないようにしました（行選択方式・矩形選択方式の両方）。 WinUI 3 版は変更ごとに再計画を積んでいたため、連続する変更を 1 回の再計画へまとめるようにしました。
- **文字認識の結果を矩形選択方式で選んだとき、選択ハイライトの上で右クリックしてもコピーのメニューが開かない不具合を修正しました**（`TextRecognitionPresenter.ContainsSelectionPoint`）。 選択ハイライトの判定が行選択の範囲だけを見ていたため、矩形選択では選択の上と判定されませんでした。 行選択と矩形選択の両方の選択がある場合に内側と判定するようにしました。

### 変更

- **注釈の吹き出しの既定の外観を赤い枠線（`#FFDC2626`）とクリーム色の内側（`#FFFEFCE8`）へ変更しました**（`AnnotationDefaults.BubbleAppearance`）。 枠線の既定（赤い枠・透明な内側）と揃います。

## 0.15.0（2026-12-20）

### 破壊的な変更

- **色選択コントロールのタブ設定の共有キーを `TabSettingsGroup`（文字列）へ変更しました**（AvaloniaUI / MewUI / WinUI 3）。 従来は各 UI の標準 `Tag` プロパティを使っていましたが、設定タブの共有に使う専用のプロパティ `ColorSelectorControl.TabSettingsGroup` へ分離しました（`Tag` は共有に使いません）。 同じ文字列を設定したコントロール同士でタブの表示・非表示と並び順を同じプロセス内で共有し、`null` の場合はインスタンス固有です。 あわせて `EsUtil.Feature.ColorSelector.Core` の `ColorSelectorTabSettingsStore` / `ColorSelectorTabSettingsSession` のグループ引数を `string?` に変更し、`UpdateTag` を `UpdateGroup` に変更しました。

## 0.14.0（2026-12-19）

### 破壊的な変更

- **文字認識の選択ハイライト色を外観へ追加しました**。 `TextRecognitionAppearance.SelectionColor` を追加し、4 UIの選択ハイライトを同じ既定色（薄い紫）へ統一しました。 UIごとのテーマ解決を削除したため、ホストが共通の外観を設定すると4 UIで同じ色になります。
- **文字認識とStyledTextのクリップボード経路をWindowsの共通実装へ統一しました**。 4 UIの選択文字のコピー、切り取り、貼り付けを`WinClipboard`へ委譲し、フレームワーク固有のクリップボード APIから分離しました。
- **Platform.CoreのWinClipboardへDIB書き込みを追加しました**。 `TryWriteDib`を公開し、クリップボードの開閉・移動可能メモリ・ロック・所有権の移動を共通実装へ集約しました。

- **ログのレベル不整合を修正しました**。 Marquee のファサード生成と Loupe / Marquee の座標変換ポートの変更を `Debug` レベルへ揃えました。 Thumbnail の項目数は 1 件ずつの追加を `Trace`、一括のクリアや差し替えを `Information`へ揃えました。
- **文字認識とウィンドウ操作の成否を返す API を .NET の慣例へ揃えました**。 `TextRecognitionControl.CopySelectedTextAsync` を `TryCopySelectedTextAsync`へ、表示座標から選択を始める `BeginSelection(EsPoint)` を `TryBeginSelection(EsPoint)`へ、語を選ぶ `SelectWordAt(EsPoint)` を `TrySelectWordAt(EsPoint)`へ変更しました。 `TextRecognitionPresenter.SelectWord(TextRecognitionTextPosition)` は `TrySelectWord(TextRecognitionTextPosition)`へ変更しました。 `SystemWindowCommands.BeginMove` / `BeginSize` は `TryBeginMove` / `TryBeginSize`へ変更しました（4 UI / 文字認識の戻り値が成否であるため `Try` を付けます）。
- **ネイティブウィンドウのキャプチャ除外 API を成否を表す名前へ揃えました**。 `IWindowService.SetCaptureExclusion` と `WinWindowService.SetCaptureExclusion` を `TrySetCaptureExclusion`へ変更しました（設定できない OS・設定できない状態を false で返すため）。
- **AvaloniaUI 版の `StyledTextFormatBarOptions.MeasureText` を削除しました**。 色の入力欄の幅は描画と同じエンジン（`RichTextPainter.Measure`）で測るようになり、他の UI 版と同じ構成になります（`AnnotationEditorPanel` も参照しなくなりました）。
- **AvaloniaUI 版の `AnnotationLayerControl` / `StyledTextControl` / `TextRecognitionControl` の公開 `HitTest(Point)` を明示的なインターフェース実装（`ICustomHitTest`）にしました**。 公開メンバーではなくなりましたが、Avalonia のヒット テストは従来どおり動作します（`((ICustomHitTest)control).HitTest(point)` で呼べます）。
- **MewUI 版の `StyledTextControl` の IME の入口（`CompositionStartIndex` / `IsComposing` / `GetCharRectInWindow` / `HandleTextCompositionStart` / `HandleTextCompositionUpdate` / `HandleTextCompositionEnd` / `HandleTextInput`）を明示的なインターフェース実装（`ITextCompositionClient` / `ITextInputClient`）にしました**。 公開メンバーではなくなり、MewUI のバックエンドからは従来どおり呼ばれます。
- **公開 API の名前を .NET の慣例（メソッドは動詞、状態の `bool` は述語）に合わせて変更しました**。
  - `ThumbnailAppearance.BoldSelectedLabel` を `IsSelectedLabelBold` に変更しました（`EsUtil.Feature.Thumbnail.Core`）。
  - `ThumbnailLayoutResult.VisibleRange(offsetY, viewportHeight)` を `GetVisibleRange` に変更しました。
  - `ThumbnailShadowPlan.Edge(side)` を `GetEdge` に変更しました。
  - `ThumbnailControl.SlotBounds(index)` を `GetSlotBounds(index)` に変更しました（4 つの UI 版）。
  - WinForms の `EsUtil.Ui.WinForms.Interop` の `GdiFill.Rect` / `Rects` / `RoundRect` を `FillRect` / `FillRects` / `FillRoundRect` に変更しました。
- **色選択のテーマの色の表示名から接頭辞「テーマ: 」を削除し、`ColorSelectorThemeColors.LabelPrefix` と `GetLabel` を削除しました**（AvaloniaUI / MewUI / WinUI 3）。 一覧・入力欄のテーマの色の表示名とツールチップの表示色名は識別子そのまま（例: `背景`）になります。 分類は `ColorSelectorCategory.Theme` が持つため、表示名で分類を判別する必要はありません。
- **色選択の共通化に伴い、公開型と名前空間を変更しました**。 `ColorSelectorCustomTab` / `ColorSelectorCustomColor` は `EsUtil.Feature.ColorSelector.Core` パッケージの `EsUtil.Feature.ColorSelector` 名前空間へ移りました。 利用側は `EsUtil.Feature.ColorSelector` の参照（`using`）が必要です。 `EsUtil.Ui.<UI>.ColorSelector` は `EsUtil.Feature.ColorSelector.Core` を参照するようになりました。
- **色選択の内部型を共通コアへ移動しました**。 `ColorSelectorCategory` / `ColorSelectorItem` / `ColorSelectorTabSpec` は `EsUtil.Feature.ColorSelector` の公開型になり、WinUI 3 版の `ColorApplyPlan` は `ColorSelectorApplyPlan` に置き換わりました。

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **`EsUtil.Platform.Core` に画像の切り出しと保存形式の共通 API を追加しました**。 `EsImageDrawMath.ClipToImage`（切り出し矩形を画像の内側へ切り詰め、対応する描画先の矩形を求める）と `EsImageDrawMath.IsSameSize`（表示用の射影と拡大元の寸法比較）を追加し、3 UI のルーペに重複していた `ClipToImage` と射影の寸法判定を一本化しました。 `EsImageMagnifierSampler`（拡大画像を最近傍で切り出す画素計算）を WinUI 3 版ルーペの内部から移しました。 `EsPointJsonConverter` / `EsRectJsonConverter` / `DrawingColorJsonConverter` を `EsRectIntJsonConverter` と同じ保存形式の公開型として追加しました（注釈の内部クラスから移行）。
- **`EsUtil.Ui.MewUI.Interop` に描画・画像結び付けの共通ヘルパーを追加しました**。 `Imaging.MewFill`（矩形・角丸矩形の塗り）、`Imaging.MewText`（レイアウトをキャッシュする 1 行の文字描画）、`Imaging.ImageBinding`（公開型に変更し、切り出し矩形を描画先へ描く `Draw` と表示用の射影の判定を追加）を追加し、MewUI の Loupe / Marquee / Thumbnail の `Internal/` に重複していたコピーを削除しました。
- **`EsUtil.Ui.WinUI3.Interop` に画面座標の変換を追加しました**。 `Coord.ScreenConverter`（コントロール ローカルの DIP ↔ 画面物理ピクセル）と `Coord.XamlRootInterop`（`XamlRoot` / ウィンドウ ID からウィンドウ ハンドルを解決する）を追加し、Marquee の内部ヘルパーを移しました（ColorSelector と `OverlayWindowPlacer` も同じ解決処理を使います）。
- **`EsUtil.Ui.WinForms.Interop` の `GdiText` に表示倍率を適用した `Measure` / `Draw` を追加しました**。 WinForms 版ルーペの内部ヘルパー（`DrawingLabelText`）を削除し、ラベルの実寸測定と描画を `GdiText` に統一しました。
- **`EsUtil.Ui.AvaloniaUI.Interop` の `SolidColorBrushCache.GetOrCreate(uint argb)` を追加しました**。 パックした ARGB（`0xAARRGGBB`）からブラシを取得できるようにし、サムネイルと文字認識の直接のブラシ生成をキャッシュへ置き換えました。

- **ルーペの表示用の射影（`DisplaySource`）を MewUI / WinForms にも追加しました**。 `LoupeControl.DisplaySource`（MewUI は `IImage?`、WinForms は `Image?`）を追加し、`LoupeControl.DrawPlan` に省略可能な `display` 引数を追加しました。 拡大元と寸法（画素）が一致するときだけ使い、一致しない場合と破棄済みの場合は無視して拡大元から描きます（AvaloniaUI 版と同じ契約。 WinUI 3 版はコアの画像の画素を切り出して `WriteableBitmap` へ書くため持ちません）。
- **書式付きテキスト コントロールに `HasInputFocus` を追加しました**（AvaloniaUI / MewUI / WinForms。 WinUI 3 版には既にあります）。 キーと IME の宛先が本コントロールにあるかを取得でき、ホストがフォーカスを戻すかの判断に使えます。
- **AvaloniaUI 版の `ThumbnailControl` に `ScrollChanged` イベントを追加しました**（他の UI 版と同じ `EventHandler`。 基底の `ScrollViewer.ScrollChanged` を隠して中継します）。
- **MewUI 版の `MarqueeControl` に `IsPointerOver` を追加しました**（基底の `UIElement.IsMouseOver` を返します。 WinUI 3 / WinForms 版と同じ名前で読めます）。
- **色選択コントロールのタブ設定を API から取得・設定できるようにしました**。 3 UI の `ColorSelectorControl.TabSettings`（`ColorSelectorTabSettings`）で、設定タブの表示・非表示と並び順の実効設定を取得し、表示・非表示と並び順を一括で設定できます。 設定は同じ `Tag` の共有設定へ書き込まれ、このコントロールに無いタブの設定は残します。 `ColorSelectorTabSettings.Empty` で表示と未設定の並びへ戻します。
- **色選択のタブの表示・非表示と並び順を利用者が設定できるようにしました**（AvaloniaUI / MewUI / WinUI 3）。 タブの行の右端に歯車ボタンを置き、押すと設定タブが開きます。 設定タブでは各タブ（カスタム タブを含む）の表示・非表示をチェック ボックスで切り替え、行の左端のつまみのドラッグで並び順を変更でき、並び順は一覧のタブへ反映されます。 最後の色を選べるタブは非表示にできません（Picker だけになると一覧を開けず、設定タブへ戻れなくなるため）。 設定は同じ `Tag` を持つコントロールでは同じプロセス内で共有し、`Tag` が null の場合はインスタンス固有です（永続化しません）。 タブの構成は API でも指定できます。 基準の並び順は `TabOrder`（識別子は `ColorSelectorTabKeys`）、設定タブ（歯車ボタン）の表示は `ShowSettingsTab`、設定タブ内のドラッグ並べ替えの許可は `AllowTabReorder` です。 利用者が設定できるのは API が指定した範囲内で、利用者が並べ替えた並びは API の基準の並びより優先します。 `EsUtil.Feature.ColorSelector.Core` へ `ColorSelectorTabSettings` / `ColorSelectorTabSetting`、`ColorSelectorTabSettingsStore`、`ColorSelectorTabKeys`、`ColorSelectorMetrics.TabSettingsButtonWidth`、`ColorSelectorLayoutMath` の右端のボタン幅（`trailingWidth`）を追加しました。
- **`EsUtil.Feature.ColorSelector.Core` を追加しました**。 一覧のタブ構成・表示テキスト・適用計画・レイアウト計算・テーマの色の共通カタログを単一所有し、AvaloniaUI / MewUI / WinUI 3 の色選択コントロールが共有します。
- **失敗・フォールバックの記録を追加しました**。 `ThumbnailImageLoader.Load` に省略可能な `ILogger?` 引数を追加し、読み込み失敗を Warning で記録するようにしました（`EsUtil.Feature.Thumbnail.Core`）。 `EsUtil.Ui.WinUI3.Interop` の `Imaging.TextMeasure.Measure` / `MeasureWrapped` に近似へ切り替えた例外を受け取る `out` オーバーロードを追加し、`OverlayWindowPlacer.MoveClientArea` に枠を測れなかった例外を受け取る省略可能な `onFallback` を追加しました。 `AnnotationLogMessage.LogPositionFallback` を追加しました。

### 変更

- **色選択のカスタム タブは題名を一意にしました**。 題名がタブの識別子（`custom:<題名>`）になるため、同じ題名のタブを複数指定すると `ArgumentException` を送出します。 カスタム タブは設定で追加した順に先頭へ並び、その後に標準タブ（代表 → 色名 → テーマ → Picker）が続きます。
- **UI 層に重複していた描画・変換の補助を Interop とコアへ集約しました**。 UI コントロールは自前の色・座標・キー変換を持たず、同一 UI の `EsUtil.Ui.<UI>.Interop`（色・幾何・キー・画像・描画）と `EsUtil.Platform.Core`（画像の切り出し・ダブルクリック判定・ドラッグ閾値・ログの文字列整形）を呼ぶようにしました。 主な変更: MewUI の StyledText / Annotation / ColorSelector と AvaloniaUI / WinUI 3 の ColorSelector が `EsUtil.Ui.<UI>.Interop` を参照するようになりました（MewUI の `ToMewColor` / `ToColor` / `ToDipPoint` / `ToEsKey`、各 UI の `ToEsRect`・`ToWinUIColor`・`ToAvalonia`、手書きの `Color.FromArgb` / `MewColor.FromArgb` / `DrawingColor.FromArgb` の変換を削除）。 WinUI 3 Marquee のダブルクリック判定を `DoubleClickTracker` に、ColorSelector の行の並び替えの開始閾値を `DragThreshold` に、ARGB 値のパックの手書きを `ToPackedArgb` に、ColumnPacking のログのプレビュー整形を `LogText.ToPreview` に、Thumbnail の設定値ログの数値整形を `NumberText.Format` に置き換えました。

- **各 UI コントロールに重複していた UI 非依存の処理を、機能アセンブリ（コア / 提示層）へ移しました**。 公開 API と挙動は変わりません。
  - **注釈**: キーの割り当て（`AnnotationKeyPolicy`）、右クリックの振り分け（`AnnotationContextMenuPolicy`）、選択枠との選択状態の同期（`AnnotationMarqueeSelection`）、書式バーの接続（`AnnotationFormatBarContext`）、クリップボード操作のログ（`AnnotationClipboard`）、パネル種別ごとの外観の解決（`AnnotationPanelAppearance.Resolve`）を `EsUtil.Feature.Annotation.Core` へ追加し、4 UI は共通処理を呼ぶだけにしました。 矢印キーによる nudge 後に変更を確定する処理を全 UI でそろえました。
  - **複数列の配置**: レイアウトの計算の呼び出し・幅の上限の保持・結果の取得・結果が変わったかの判定を `ColumnPackingLayoutSession` と `ColumnPackingLayoutResult`（`EsUtil.Feature.ColumnPacking.Core`）へ追加し、3 UI のパネルは子要素の計測結果を渡すだけにしました。 項目の寸法が変わったときは計算の実体を作り直します。
  - **サムネイル一覧**: 項目を見える位置へスクロールする計算（`ThumbnailLayoutResult.ResolveScrollOffset`）とツールチップの文言（`ThumbnailToolTipText.Resolve`）を `EsUtil.Feature.Thumbnail.Core` へ追加しました。
  - **ルーペ / マーキー**: 描画計画を 1 フレーム 1 回だけ解決するキャッシュを `LoupePresenter.GetDrawPlan` / `InvalidateDrawPlan` と `MarqueePresenter.GetDrawPlan` / `InvalidateDrawPlan` へ追加し、UI 層からキャッシュの保持を除きました。
  - **色選択**: 共通のテーマの色と UI 固有のテーマの色をまとめて解決する `ColorSelectorThemeColors.ResolveColors` を追加し、3 UI から収集のループを除きました。
  - **書式付きテキスト**: 書式バーの項目の組み合わせをログ用の文字列にする `TextFormatBarItemVisibility.ToLogText` を追加し、注釈と StyledText のログ整形を統一しました。
- **色選択コントロールの重複したロジックを削除しました**。 AvaloniaUI / MewUI / WinUI 3 は、タブ構成・表示テキスト・適用計画・レイアウト計算を `EsUtil.Feature.ColorSelector.Core` へ委譲し、フレームワーク固有の入力・描画・テーマ解決だけを持ちます。 テーマの色の並びは `ColorSelectorThemeColors.CommonKeys` を共通の並びとして、UI 固有の色を後ろへ足します。
- **色選択の一覧（ポップアップ／フライアウト）が親ウィンドウの外へはみ出して表示できるようにしました**。 AvaloniaUI は `FlyoutPresenter` の `MaxWidth` を外し（`FlyoutThemeMaxWidth` による上限を撤廃）、MewUI はオーナー ウィンドウのクライアント幅に合わせる上限（`PopupMaxWidth`）を撤廃、WinUI 3 は `Popup.ShouldConstrainToRootBounds = false` で専用のトップレベル HWND に表示するようにしました（はみ出す場合も位置を切り詰めません）。
- **色選択のテストを拡充しました**。 `EsUtil.Feature.ColorSelector.Core` の単体テストでタブ・表示テキスト・レイアウト計算の境界値と例外を網羅し、WinUI 3 はポップアップの位置計算（はみ出し・反転）を単体テストで検証、AvaloniaUI は狭いウィンドウでの一覧幅とログ（一覧表示・色確定・ピッカー閉鎖）をヘッドレス UI テストで検証します。 親ウィンドウの外へのはみ出し表示は 3 UI の手動確認書にも項目を追加しました。
- **MewUI の色選択コントロールに UI 操作テスト（`EsUtil.Ui.MewUI.ColorSelector.UiTests`）を追加しました**。 設定タブのつまみのドラッグによる並び替えを、実際のウィンドウとマウス入力の模擬で検証します（`uitests/`・`Category=UI`。 既定の検証では除外し、`verify.ps1 -UiTests` で実行）。 ウィンドウを開かずに検証できる設定タブの開閉・チェック ボックスによる表示切替は `tests/`（UnitTest）へ追加し、既定の検証で実行します。 AvaloniaUI のヘッドレス UI 操作テストには、設定タブを開いている間に通常のタブを選ぶと設定タブが閉じる検証を追加しました。 MewUI の UI 操作テストでは、つまみのドラッグで並び替えた後に通常のタブを押すと設定タブが閉じてそのタブが選ばれることも検証します。
- **色選択のサンプル アプリ（AvaloniaUI / MewUI / WinUI 3）にウィンドウ操作と 20 列の格子タブを追加しました**。 サンプル設定の「ウィンドウの大きさ」（既定 1400×900 / 狭い 600×520 / 低い 1400×520）と「ウィンドウの位置」（既定 / 画面の右下へ寄せる）で、一覧の配置・幅・反転を実画面で確かめられます。 プロパティ設定には「20 列の格子タブを追加」を追加しました（20 列 × 3 行の色の四角を持つカスタム タブを `CustomTabs` へ設定します）。 狭いウィンドウでは右の内容を横スクロールして入力欄の右端（展開ボタン）へ届くようにしました。

### 修正

- **クリップボードの切り取りが失敗時に本文を削除したり、待機中に別の選択範囲を削除する問題を修正しました**。 StyledText の 4 UI 版で、コピー・切り取りの成否を成功判定で揃え、切り取り待機中に本文・選択・編集状態が変わった場合は削除しないようにしました。 注釈パネルのコピー・切り取りも成功時だけ記録し、互換の `void` API と成功判定を返す `Async` API を併記しました。
- **文字認識の古い非同期結果が別画像・後発の認識へ適用される競合を修正しました**。 画像・エンジン・Factory・認識要求の世代を確認し、現在の画像・現在のエンジンへ属する完了だけを 4 UI 版の Presenterへ適用します。
- **WinForms の画面座標変換の原点を最小長さへせず 0 として保つよう修正しました**。 DIP座標と物理ピクセル座標の丸めを `EsPointInt.FromEsPoint`へ統一し、標準の 0.5 は0から遠い側へ丸める規則へ揃えました。
- **サンプルのログ レベル切替を堅くし、4 UI でテストを固定しました**。 範囲外の添字・`Critical` / `None`など一覧にないレベルを例外で拒否し、既定の `Debug`・一覧の順・`Warning`以上だけを表示するフィルタリングを検証します。
- **文字認識のフォールバックと例外ログを再現テストへ固定しました**。 エンジンを飛ばした・文字が無い経路は `Debug`、エンジンの例外は `Warning`、認識窓口の例外は `Error`で記録され、例外オブジェクトとスタックトレースをロガーへ渡すことをテストで確認します。
- **リリース後に障害を確認できるよう、ログへ記録していなかった経路を記録するようにしました**。 マーキー描画の例外（AvaloniaUI / MewUI / WinForms の `MarqueeLogMessage.LogUpdateError`。 Error。 WinUI 3 も同じ定義へ統一）、文字認識の選択文字コピー失敗（4 UI の `TextRecognitionLogMessage`。 Warning）、WinUI 3 の文字計測の近似への切り替え（Marquee / Loupe / Thumbnail / ColorSelector。 Warning、最初の 1 回だけ）と注釈パネルの位置変換の失敗（Warning）、サムネイル画像の読み込み失敗（Warning）、ルーペ描画中の拡大元画像の破棄（AvaloniaUI / MewUI / WinForms の `LoupeLogMessage.LogSourceDisposed`。 Debug）を記録します。
- **ログの出力内容を UI・機能をまたいで揃えました**。 色選択のフォーカス喪失ログ（`フォーカスを失いました: 色=… 有効=…`）が、入力欄へ入力された値と有効性を復帰前に記録する形で 3 UI 共通になるよう修正しました（AvaloniaUI は復帰後の値、MewUI は保存値（最後の有効値）を記録しており、WinUI 3 と食い違っていました）。 WinForms 版サムネイルのテーマ切り替えログを、他の UI と同じ `テーマが変わりました: 暗色=…`（Debug）に統一しました（従来は `設定: IsDarkTheme … → …`（Information））。 文字認識のログの書式を、他の機能と同じ「接頭辞 修飾: 内容」形式・日本語の項目名に揃えました。
- **MewUI / WinUI 3 の Interop の `ToEsPointInt` の丸めを四捨五入（0.5 は 0 から遠い側）に統一しました**。 丸め規則はコアの `EsPointInt.FromEsPoint` が単一所有し、WinForms 版・`LoupeGeometry`・WinUI 3 の `ScreenConverter` と同じ規則になります。
- **サムネイル一覧の `ImageWidth` の既定値を 4 つの UI 版で 96 DIP に揃えました**（AvaloniaUI / WinUI 3 版は未設定のままだと実効 16 DIP になっていたのを、MewUI / WinForms 版と同じ 96 にしました）。
- **AvaloniaUI 版の色選択の `SelectedColor` の既定値を `#FFFFFFFF` に揃えました**（`White` だったのを MewUI / WinUI 3 版と同じ正規化済みの値にし、入力欄の購読の初期通知で既定値が空文字へ上書きされる問題も修正しました）。
- **WinUI 3 版の色選択の `TextFontSize` が未設定のとき `NaN` を返すようにしました**（設定前はコンボ ボックスのフレームワーク既定値を返しており、ドキュメントの「既定 `NaN`（テーマの既定）」と食い違っていました）。
- **Marquee のマウスダウン・マウスアップでルーペ位置（`MarkerPositionMoved` / `LoupePositionMoved`）を通知しないようにしました**（4 UI 共通）。 始点選択時の nudge のマウスダウン、終点選択時の nudge のマウスアップ、リサイズハンドル押下時のスナップでルーペ中心が飛んだように見えていました。 いずれもポインターが実際に動いたとき（マウスダウン・マウスアップの位置と異なる座標のポインター移動）に通知します。 マウスダウン・マウスアップの位置と同じ座標のポインター移動はポインターが動いていないものとして無視します（`MarqueeSnapshot.IsAwaitingPointerMove`）。 矢印キーによる nudge 中の通知は従来どおりです。
- **色選択の設定タブで行をドラッグして並び替えるとき、行の付け替えでポインター／マウスのキャプチャが外れて並び順が確定されない問題を修正しました**（AvaloniaUI / MewUI / WinUI 3）。 付け替えの間はドラッグを終えず、付け替えた後でキャプチャを取り直します。 AvaloniaUI のヘッドレス UI テストで、つまみのドラッグにより行が入れ替わりタブの並び順が確定することを検証します。
- **WinUI 3 の色選択の一覧が画面の下端に寄せたウィンドウで画面の外へ切れる問題を修正しました**。 一覧の反転の判定を親ウィンドウの高さから**モニターの作業領域**（`WinMonitorWorkArea.GetWorkArea` と `TryClientToScreen` で XAML ルート内の DIP へ写す）へ変更し、下に収まらず上に収まる場合は上へ反転、どちらにも収まらない場合は切り詰めずに下へ出すようにしました。 `ResolvePopupOffset` のテストへ作業領域を基準にした境界値を追加しました。

## 0.13.3（2026-12-15）

### 修正

- **過去の障害を再発防止テストへ固定しました**。 MewUI の不透明度表示と複数列の項目再構築を回帰テストで検証し、手動確認項目を実画面・UnitTest・UIUnitTestへ再分類しました。
- **テストとリリースの検証経路を揃えました**。 UnitTest と UIUnitTest の判定基準、検証スクリプト、リリース前の手順を規約へ反映しました。

## 0.13.2（2026-12-14）

### 変更

- **Aprillz.MewUI 系の依存パッケージを 0.23.0へ更新しました**。 `Aprillz.MewUI.Windows` / `Aprillz.MewUI.Core` / `Aprillz.MewUI.Backend.Gdi` を同じ版へ揃え、MewUI関連のロックと公開パッケージを再解決します。
- **テスト基盤を xUnit v3 と Microsoft Testing Platformへ移行しました**。
- **リポジトリ規約を汎用と EsUtil 固有へ分離し、リリースと検証の規約を独立させました**。

## 0.13.1（2026-12-14）

### 修正

- **WinUI 3 の `MarqueeControl` がポインター キャプチャを失ったとき、またはポインター操作がキャンセルされたときにドラッグ状態を終了するようにしました**。 キャプチャ喪失で解放イベントへ到達しない端末や、ウィンドウ切り替えによる入力キャンセルでも、選択矩形と nudge の状態が残らず、Enter による確定へ進めます。

## 0.13.0（2026-12-13）

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **付加情報の描画手段を 4 UI で同じ形にしました**。 `MarqueeRenderedEventArgs` に `AddRect(x, y, width, height, argb)` と `AddText(x, y, text, fontSize, argb)`、`LoupeRenderedEventArgs` に `AddRect(...)` を追加しました（AvaloniaUI / MewUI / WinUI 3 / WinForms）。 ホストは描画 API の型を書かずに付加情報（操作ラベル・情報ラベルの背景と文字、選択矩形の破線）を追加でき、UI ごとに描画コードを書き分けません（WinUI 3 だけが `AddRect` を持つ状態を解消）。
- **色を `0xAARRGGBB` の 32 ビット値へ変換する `ToPackedArgb()` を追加しました**（`EsUtil.Platform.Core.Imaging.DrawingColorExtensions` と、各 UI の `Interop` の `ColorInterop`）。 UI の描画 API とイベント引数が受け取る形式への変換を 1 か所に集約し、各コントロールがビット演算を書き写さないようにしました（基底の `Color.ToArgb()` は `int` を返すため、名前を分けています）。
- **WinForms の `ThumbnailControl` に `ScrollChanged` を追加しました**。 他の UI 版と同じ名前で表示位置の変化を通知します（基底の `ScrollableControl.Scroll` とは別名で、ホストが UI ごとに購読先を書き分けずに済みます）。

### 破壊的な変更

- **Marquee の入力通知を `HandlePointerPressed` / `HandlePointerMoved` / `HandlePointerReleased` へ改名しました**（`MarqueeCore` / `MarqueePresenter` / 4 UI の `MarqueeControl`）。 旧 `Press` / `Move` / `Release` は「何を押したか」を名前から読めず、`Move` は選択の移動とも読めるため、.NET のイベント処理の語彙（`OnPointerPressed` 系）に合わせました。
- **`MarqueeRenderRequest` / `MarqueeGeometry` / `CreateRequest` / `ResolveDrawPlan` の引数名 `pointerOver` を `isPointerOver`、`markerActive` を `isMarkerActive` へ改名しました**。 真偽値の引数は `is*` で始める規則（[`命名規約.md`](.github/命名規約.md)）に合わせました（位置引数で呼ぶ利用者は影響を受けません）。
- **`IStyledTextFormatBar.Refresh()` を `RefreshState()` へ改名しました**（AvaloniaUI / MewUI / WinUI 3 / WinForms）。 WinForms だけが基底の `Control.Refresh()`（再描画）を隠しており、同じ名前で意味が違う状態でした。 名前を分けて 4 UI の意味を揃えました。
- **WinForms の `TextRecognitionControl` から `BackgroundColor` と `BaseFont` を削除しました**。 同じ役割を基底の `BackColor` と `Font` が持つためです（同じ意味のプロパティを 2 つ持たない）。 `Font` を変えると行ごとのフォントと計画を作り直します。
- **`TextRecognitionCore.EngineName` を公開 API から外しました**（internal）。 実際に使うエンジンは `ActiveEngine` / `ActiveEngineName` で分かり、認識したエンジンの名前は結果（`TextRecognitionDocument.Engine`）とログに残ります。
- **AvaloniaUI の `StringToBrushConverter` を internal にしました**。 コントロールの XAML だけが使う変換であり、利用者へ公開する必要がないためです。
- **`ZenHanConverter.ConvertTabToSpace()` を `ToSpaceFromTab()` へ、`ConvertBackslashToHanYen()` を `ToHanYenFromBackslash()` へ改名しました**（`ZenHanConverterExtensions` の同名メンバーも同じ）。 文字列を変換するほかのメソッド（`ToHan` / `ToZen...`）と同じ `To*` に揃え、変換の向きを名前から読めるようにしました。
- **`Helper` を `internal` にしました**（`DecodeUnicodeNotation`）。 補助メソッドは公開面（ファサードとそのメンバーの型）ではないため、利用者へ公開しません。

### 変更

- **AvaloniaUI の `MarqueeControl` に残っていたデバッグ出力（一時ファイルへ描画情報を書く処理）を削除しました**。 配布物の動作には影響しません。
- ドキュメント（`SPEC_API` / `README` / `SPEC_System`）を実装へ追随させました。

## 0.12.0（2026-12-13）

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **WinForms の `MarqueeControl` に `IsPointerOver` を追加しました**。 他の UI 版がフレームワーク（`IsPointerOver` / `IsMouseOver`）で持つ「ポインターが上にあるか」を WinForms でも公開し、ホストの判定を 4 UI で同じ形にしました。
- **MewUI と WinUI 3 の `Interop` に `ColorInterop` を追加しました**（コア色型 `System.Drawing.Color` ↔ UI の色型）。 色の変換が幾何の変換（`EsGeometryInterop`）に混ざっていたため、概念ごとの所有者へ分けました（AvaloniaUI の `ColorInterop` と同じ形）。

### 破壊的な変更

- **`ThumbnailControl.Refresh()` を `RefreshLayout()` へ改名しました**（AvaloniaUI / MewUI / WinUI 3 / WinForms）。 WinForms だけが基底の `Control.Refresh()` を `new` で隠しており、同じ名前で意味が違う状態でした（基底は再描画だけ、本メソッドは配置の解決も行う）。 名前を分けて 4 UI の意味を揃えました。
- **`ColumnPacker.BinarySearchOptions.IsValid()` を `Validate()` へ改名しました**。 `Is*` は真偽値を返す述語にだけ使い、検証（失敗は例外）は動詞 `Validate` にしました。 あわせて例外を `ArgumentException` から `ArgumentOutOfRangeException`（パラメーター名と実際の値を持つ）へ変え、ドキュメントの記載と一致させました。
- **`MarqueeRenderedEventArgs.Graphics` / `LoupeRenderedEventArgs.Graphics`（WinForms）を `Context` へ改名しました**。 同じ役割のメンバーを 4 UI で同じ名前にするためです（型は `System.Drawing.Graphics` のまま）。
- **`MarqueeRenderedEventArgs.DrawText(text, x, y, ...)`**（MewUI） を **`AddText(x, y, text, ...)`** へ改名しました。 WinUI 3 と同じ名前・同じ引数の順にし、付加情報を置く手段を 4 UI で読み替え不要にしました。
- **MewUI と WinUI 3 の `Interop` で色の変換を `EsGeometryInterop` から `ColorInterop` へ移しました**（`EsGeometryInterop.ToMewUIColor` / `ToDrawingColor`（MewUI）、`EsGeometryInterop.ToWinUIColor` / `ToDrawingColor`（WinUI 3））。 拡張メソッドとして呼ぶ利用者は `using EsUtil.Ui.<UI>.Interop;` のままで動きます。 **型名を書いて静的に呼ぶ利用者**は `ColorInterop` へ呼び先を変えてください（幾何の変換と色の変換を概念ごとに分けたため。 AvaloniaUI の `ColorInterop` と同じ形）。
- **WinUI 3 の `Interop.Drawing.SolidBrushCache` を `SolidColorBrushCache` へ改名し、`Get` を `GetOrCreate` へ統一しました**。 ブラシのキャッシュの名前は 4 UI で 1 つ（`SolidColorBrushCache`）とし、容量制限付きの `CapacityLimitedCache` を使うようにしました（旧実装は無制限の辞書でした）。

### 変更

- **UI 層のログ定義を `src/Logging/` へ移し、名前空間を `EsUtil.Ui.<UI>.<機能>.Logging` に揃えました**（Marquee / Thumbnail / Loupe / ColorSelector）。 `src/` 直下は公開面（ファサードとそのメンバーの型）だけを置く規則に合わせています。 ログの接頭辞と書式は変わりません。
- **`LogOperationErrorCore` の引数順を `prefix` → `Exception` に統一しました**（`this ILogger` の直後に `prefix` を置く規則に合わせる）。 ログの出力内容は変わりません。
- **規約を「汎用」と「このリポジトリ固有」に分けました**（`.github/standards/` と `.github/*.md`）。 汎用（コーディング・例外処理・リファクタリング・テスト・文書）は複数のリポジトリで同じ内容を使い、`syncStandards.ps1` で配布してドリフトを検出します（`verify.ps1` の「汎用規約の同期」）。 **利用者に見える API の変化はありません**。
- **スキルを `dotnet-library-*` へ改名しました**（`.github/skills/`）。 製品名を含めず、別のライブラリ リポジトリへコピーして使えるようにしました。
- **Pull Request レビューに使うモデルを `MAI Code 2 Flash` に指定します**（[`リファクタリング指針.md`](.github/リファクタリング指針.md) §3）。
- **ドキュメントを実装に合わせて更新しました**（`ThumbnailControl.RefreshLayout` / `Validate` / `Context` / `AddText` / `SolidColorBrushCache` / `Logging/` の配置）。

## 0.11.0（2026-12-08）

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **利用できないエンジンを理由つきで Information へ記録するようにしました**。 画像認識のエンジンは環境によって必要なファイル（`oneocr.dll`・RapidOCR のモデルと `onnxruntime.dll`）が無いことがあり、その場合は**次のエンジンへ自動で切り替わります**（処理は失敗しません）。 記録は「エンジンを利用できません (engine=…, reason=… 必要なファイルがありません（ch_PP-OCRv5_det_mobile.onnx, …）)」の形で **1 回だけ**出し、`RefreshAvailability`（Snipping Tool の導入・モデルの取得の後）で測り直すと再び出します。 `TextRecognitionAvailability.UnavailableReason` に理由を持たせました。

- **文字認識の認識率を上げる前処理を実測にもとづいて強化しました**。
  - **RapidOCR の検出の入力の上限を 960 から 1280 へ**上げました（4K の画面で 88〜89% → 95%。 1080p・1440p では差なし。 4K で推論が約 0.3 秒増えます）。
  - **拡大したあとの輪郭の強調（アンシャープ マスク）を追加しました**（`TextRecognitionOptions.SharpenAmount`）。 **エンジンごとに効き方が違う**ため、エンジンが `IOcrEngine.PreferredSharpenAmount` で宣言します（Windows の OCR は 0.6。 13 ピクセルの文字で 76.5% → 82.6% に改善し、OneOCR と RapidOCR は変わらないため 0）。 等倍のときは行いません。
  - **コントラストの補正は入れていません**（実測で 3 エンジンとも結果が変わらなかったため）。
- **文字認識のエンジンを差し替えられるようにしました**（`EsUtil.Platform.Core.Ocr.IOcrEngine`）。 共通の入力（画像と言語）と出力（行・単語・位置）を使い、エンジンごとに型を変えません。 **可用性の判定はキャッシュ**し（`OcrAvailabilityCache`）、`RefreshAvailability()` が呼ばれたときだけ測り直します。 `EsUtil.Feature.TextRecognition.Core` の **`OcrEngineChain` が複数のエンジンを優先順に試し**、文字が取れた最初の結果を採用します（利用できない・文字が無い・失敗した場合は次へ進み、取り消しは伝えます）。
- **OneOCR（Snipping Tool の `oneocr.dll`）の実装を追加しました**（`EsUtil.Feature.TextRecognition.OneOcr`）。 Windows 11 の Snipping Tool が同梱するネイティブ ライブラリとモデルをそのまま使い、**追加の配布物なし**で動きます。 可用性は動的に判定してキャッシュします。 **実測では WindowsApps の DLL を直接読み込めない**（`E_ACCESSDENIED`）ため、DLL だけを `%LOCALAPPDATA%\EsUtil\ocr\oneocr\<版>` へ 1 回コピーして読み込みます（モデルはコピーしません）。
- **文字認識（RapidOCR / ONNX Runtime）の実装を追加しました**（`EsUtil.Feature.TextRecognition.RapidOcr`）。 `EsUtil.Feature.TextRecognition.Core` の `ITextRecognizer` を差し替えられる実装で、**PP-OCRv5 の ONNX モデルだけで日本語・英語・中国語を読みます**（OS の OCR 言語に依存しません）。 検出の入力は長辺 1280 ピクセルへ縮め、DB の事後処理（`unclip_ratio` 1.5）で領域を広げてから行ごとに認識します（PaddleOCR と同じ手順）。 **モデルは同梱しません**: `RapidOcrOptions.ModelDirectory`（既定はアプリのフォルダー配下の `models/rapidocr`）に置かれた ONNX と辞書を読み、無い場合は例外にせず「利用できない」として扱います。 Native AOT で動作することを実測しています。
- **文字認識（OCR）の層を追加しました**（`EsUtil.Feature.TextRecognition.Core`）。 PowerToys の Text Extractor と同じ方針へ作り直しました:
  - **小さい文字のために 1.5 倍へ拡大してから認識**します（長辺の上限に収まる場合）。 最小の辺が 64 ピクセル未満の画像は余白で埋めます。 位置は拡大率と余白を戻して元画像の座標で返します。
  - **言語ごとに行の文字列を選びます**: 日本語・中国語は単語を Unicode の文字種で詰めて連結し、それ以外はエンジンの行の文字列をそのまま使います（英語・コードの空白が崩れません）。
  - **取り出し方を 4 種持ちます**（領域・1 行・表（タブ区切り）・単語）。
  - **文字を選べます**（`TextRecognitionTextMap`）: 押した位置の文字・語の選択・複数行にまたがる範囲の文字列と、選択の矩形（描画計画の `SelectionRects`）を返します。
  - 結果の JSON（`<画像名>.ocr.json`）と重ね表示の描画計画（マスク・行ごとの文字と大きさ・選択）を持ちます。 OS の呼び出しは `EsUtil.Platform.Core` の `Ocr.ITextRecognizer` / `Native.Win.WinOcrTextRecognizer`（`Windows.Media.Ocr`）が担い、**追加のモデル・ネイティブ DLL を持たずローカルで動きます**（Native AOT で動作することを実測）。
- **`ICursorClipper` / `WinCursorClipper` を追加しました**（`ClipCursor`）。 選択中にポインターを指定した画面の範囲へ閉じ込め、破棄で解除します（マルチモニターで別のモニターへ出て誤操作するのを防ぐ。 PowerToys の `CursorClipper` と同じ対策）。
- **`Ocr.TextRecognitionLine` に `Text`（エンジンが返した行の文字列）を追加しました**。 英語・コードの単語の区切りを保つため、行の文字列の組み立てを機能アセンブリが言語ごとに選べるようにしました（既定は空文字で、単語だけを使う既存の実装はそのまま動きます）。
- **`EsUtil.Platform.Core` に文字認識の抽象と Windows 実装を追加しました**（`Ocr.*` / `Native.Win.WinOcrTextRecognizer`）。 位置は画像ピクセルで返し、失敗（言語が無い・結果が得られない）は例外にせず値で表します。
- **SVG のパス解析の対応コマンドを広げ、WinForms の Interop に GDI+ のパスへの変換を追加しました**。 `Svg.SvgPathParser`（`EsUtil.Platform.Core`）が滑らかな 3 次ベジェ（`S`）と 2 次ベジェ（`Q` / `T`）を解釈します（2 次ベジェは等価な 3 次ベジェへ変換して返し、図形の種別は増やしません）。 `EsUtil.Ui.WinForms.Interop` の `SvgPathInterop` が解析結果を `GraphicsPath` へ写します（塗りは SVG の既定に合わせ `FillMode.Winding`。 解析できないデータは例外にせず空のパスを返します）。
- **`Coord.DpiScaler.ToDpi(double scaling)` を追加しました**。 スケーリング係数を DPI へ戻す逆変換で、`ToScaling` と基準値の所有者を 1 か所にまとめます（無効な係数は基準 DPI へ正規化します）。
- **WinForms の Interop に `Imaging.GdiFill.CreateRoundRect` を追加しました**。 角丸矩形の輪郭を作る処理で、塗りと枠線が同じ弧の置き方を使います（半径は短辺の半分へクランプします）。

### 破壊的な変更

- **ColorSelector の標準タブを「代表 / 色名 / テーマ / Picker」に統一し、`ShowCustomTab` を `ShowCustomTabs` へ改名しました**（AvaloniaUI / MewUI / WinUI 3）。 カスタム タブは標準タブの後ろへ複数表示できます。
- **ロガーを保持するプロパティの名前を `Log` から `Logger` へ統一しました**（すべてのファサードと UI コントロール。 例: `MarqueeCore.Logger` / `LoupeControl.Logger`）。 `Log` は「記録そのもの」を表す名詞であり、書き込む主体（`ILogger`）を表さないためです。 接頭辞は従来どおり `LogPrefix` です。
- **選択の解除を `ClearSelection()` に統一しました**（`MarqueeCore` / `MarqueePresenter` / 4 つの UI 版の `MarqueeControl`。 旧 `ResetSelection()`）。 「選んでいない状態にする」操作は .NET の `Clear` の語彙に合わせます。 通知やイベントの名前は変わりません。
- **文字認識の結果の読み込みを `Try` パターンにしました**（`TextRecognitionCore.TryLoadForImage(imagePath, out document)`。 旧: `null` を返す）。 成否を `bool` で返し、結果を出力引数で受け取ります（.NET の `TryParse` と同じ形）。
- **`TextRecognitionCore` へ `Logger` と `LogPrefix` を追加しました**（他のファサードと同じく、生成後にも出力先と接頭辞を設定できます）。 `LogPrefix` は `static` ではなくインスタンスのプロパティになりました。
- **`MarqueeControl.ClientToPixelScaling` を削除しました**（MewUI / WinUI 3 / WinForms。 WinForms は内部の実装詳細へ降格）。 Marquee の描画計画は DIP で完結し（`MarqueeDrawPlan` の矩形はすべて DIP）、入力も 3 UI は DIP、WinForms だけが物理ピクセルのため自前で換算します。 **値を使わないまま公開していた**ため、4 つの UI の公開面を `ClientToSourceScaling` / `DisplayScaleScaling` に揃えました。 **`LoupeControl.ClientToPixelScaling` は残します**（拡大画像を物理ピクセル解像度で切り出すために 4 つの UI すべてで必要です）。
- **文字認識のファサードを 2 つに戻しました**（他機能と同じ形）。
  - `TextRecognitionCore` … 認識・保存・読み込み・書式
  - `TextRecognitionPresenter` … 結果・選択・表示矩形・実測を持ち、描画計画と押した位置の判定を解決する
  - **`TextRecognitionSession` を廃止**しました（`Session.RecognizeAsync` と `Core.RecognizeAsync` の二重経路と、Marquee の内部状態機械との語の衝突を無くすため）。
- **エンジンの生成を Core から外しました**。 優先順・フォールバックの規則は `EsUtil.Feature.TextRecognition.Core` が持ち、**エンジンの実装の生成は新しいアセンブリ `EsUtil.Feature.TextRecognition.Engines` の `TextRecognizerFactory`**（`ITextRecognizerFactory` の実装）が行います。 これにより **`EsUtil.Feature.TextRecognition.Core` だけを使う利用者へ ONNX Runtime（RapidOCR）が配布されなくなります**（旧: Core が OneOcr / RapidOcr を参照し、Windows の OCR だけを使う利用者にも ONNX が付いていた）。
- **4 つの UI の `TextRecognitionControl` はエンジンの実装を作らなくなりました**（`Factory`（`ITextRecognizerFactory`）をホストが渡します。 コンストラクターでも設定できます）。 旧 `Session` プロパティと `GetRapidOcrStatus` / `DownloadRapidOcrAsync` は削除しました（RapidOCR の取得は `TextRecognizerFactory` が持ちます）。

### 変更

- **ColorSelector の一覧を整えました**（AvaloniaUI / MewUI / WinUI 3）。 代表色は 40 色・日本語名にし、代表色タブと色名タブはリスト表示とタイル表示（■）を排他的に切り替えられます（`RepresentativeViewMode` / `NamedViewMode`）。 **Picker タブだけを表示するときは一覧を経由せず、カラーピッカーを直接開きます**。
- **ColorSelector のカラーピッカーを、選んだ色をその場で反映する別ポップアップにしました**（AvaloniaUI / MewUI / WinUI 3）。 枠線と背景を持ち、OK / キャンセルは表示しません。 ポップアップの外側をクリックして閉じても一覧は再表示しません。 ピッカーの変更ログは、開いた時点の色から閉じた時点の色への変化を 1 行にまとめます（変化が無ければ出しません）。 WinUI 3 の一覧は仮想化して表示を速くしました。
- **MewUI と WinUI 3 の ColorSelector 一覧幅をタブ名・リスト文言・■ の列数へ合わせました**。 コントロールの幅やカラーピッカーの幅を一覧の幅へ含めません。
- **ColorSelector の設定変更ログの書式を 3 UI で同じにしました**（`設定: <設定名> <旧> → <新>`）。 AvaloniaUI だけが固定の題名（`選択色`）で記録し、ほかの 2 UI と出力が食い違っていました。
- **`OcrEngineChain` が試行の結果を記録するようにしました**（`ILogger` を渡した場合。 飛ばした・文字が無いエンジンは `Debug`、失敗は `Warning`）。 リリース後にログ レベルを上げれば、どのエンジンがなぜ使われなかったかを確認できます。
- **エンジンの指定と可用性の扱いを契約に合わせました**（`TextRecognizerFactory` / `OcrEngineChain`）。 指定したエンジンが使えないときも優先順の残りへ進み、`ActiveEngine` は実際に使うエンジンと一致します。 `Create()` は同じ指定の間は同じ実装を返し、利用できないエンジンの記録が認識のたびに繰り返されません。 どれも使えない場合の `GetAvailability()` は各エンジンの理由をまとめて返します。
- **UI 操作テストと手動確認書を `uitests/` へ分けました**（UI フレームワークの実行時を必要とするテストだけを移しました）。
  - プロジェクトは `<プロジェクト名>.UiTests` で、`[assembly: Trait("Category", "UI")]` を宣言します。 既定の検証は **`Category!=UI` でこれらを除き**、`verify.ps1 -UiTests` が UI 操作テストだけを実行します（UI を変えたとき・指示されたときだけ回します。 CI も UI のコードを変えたときだけ `uitests` ジョブを走らせます）。
  - **`SPEC_ManualTest.md` は `<プロジェクト>/uitests/` へ移しました**（`docs/` ではありません）。
  - `tests/` に日常の単体テストが 1 件も残らないプロジェクトは `tests/` を持ちません（Avalonia の `Annotation` / `Loupe` / `StyledText` / `TextRecognition` / `Thumbnail`）。

### 修正

- **文字認識の重ね表示を 4 UI で同じ外部仕様へ揃えました**。 認識ハイライトは角丸矩形・半透明色・テキスト色を指定でき、認識テキストはハイライト内に収まらない場合だけ縮小します。 マウスドラッグとダブルクリックで複数行を含む文字を選択し、Ctrl+Cまたは`TryCopySelectedTextAsync`でクリップボードへコピーできます。 選択ハイライトは共通の `TextRecognitionAppearance.SelectionColor` を使い、サンプルではハイライト・テキスト・枠線の色と透明度、余白、角丸、枠線の太さを確認できます。
- **文字認識の重ね表示の外部仕様（描画順序と文字の配置）を明記しました**（`TextRecognitionDrawPlan`）。 UI が違っても同じ見た目になるよう、行の下地 → 選択 → 枠線 → 文字の順に描き、文字は行の矩形の内側で切って行の高さの中央へ寄せます。
- **クリップボードが使用中のときのコピーの戻り値を 4 UI で `false` に揃えました**（AvaloniaUI / WinUI 3 は例外を投げていました）。 コピーできなかったことを値で返す契約にし、呼び出し側が例外処理を書かなくても扱えます。
- **`EsUtil.slnx` の `Folder` の入れ子が壊れており、文字認識の OneOCR / RapidOCR がソリューションのビルドと pack の対象から外れていました**（`dotnet pack` がパッケージを作らない）。 フォルダの入れ子を直しました。
- **検証のビルド直列化（`EsUtilBuildLock`）が子プロセスで止まる不具合を直しました**。 `verify.ps1` → `verifyPackaging.ps1` → `pack.ps1` が同じ鍵を待ち合い、3600 秒待って止まっていました。 取得したプロセスは環境変数 `ESUTIL_BUILD_LOCK_HELD` を立て、子プロセスは取り直しません。
- **RapidOCR が ONNX Runtime の DLL 無しで使われた場合に例外を漏らさないようにしました**。 `RecognizeAsync` は利用できないとき `null` を返し、`GetAvailability()` が理由を返します。 `runtimes` フォルダーの存在だけで DLL があると判定せず、実際に `onnxruntime.dll` があることを確かめます。
- **OneOCR の置き場所の走査で、列挙順ではなく最も新しい版を選ぶようにしました**（パッケージの照会が使えない環境のフォールバック）。

## 0.10.0（2026-11-30）

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **利用できないエンジンを理由つきで Information へ記録するようにしました**。 画像認識のエンジンは環境によって必要なファイル（`oneocr.dll`・RapidOCR のモデルと `onnxruntime.dll`）が無いことがあり、その場合は**次のエンジンへ自動で切り替わります**（処理は失敗しません）。 記録は「エンジンを利用できません (engine=…, reason=… 必要なファイルがありません（ch_PP-OCRv5_det_mobile.onnx, …）)」の形で **1 回だけ**出し、`RefreshAvailability`（Snipping Tool の導入・モデルの取得の後）で測り直すと再び出します。 `TextRecognitionAvailability.UnavailableReason` に理由を持たせました。

- **しっぽの辺へ `BubbleEdge.Auto` を追加し、新規作成時の既定を自動にしました**（`AnnotationDefaults.TailEdgeDefault` / `AnnotationDraftDefaults` / `AnnotationDraftDefaultsFactory`）。 自動は**先端のある方向の辺**（本体の中心から見た先端の向きを幅・高さで正規化して比べる）を選び、付け根は先端を辺へ射影した位置に置きます（`BaseOffset` は使いません）。 外観パネルの選択肢は「自動 / 上 / 右 / 下 / 左」になりました（`AnnotationBubbleEdgeCatalog.ToEdge` / `ToIndex`。 保存値の数値は互換のため変えていません）。
- **選択枠の外観を設定できるようにしました**（4 つの UI 版の `AnnotationLayerControl`）。 `SelectionAppearance`（`MarqueeAppearance`。 枠線とハンドルの色・枠線の太さ）と `HandleBorderThickness`（ハンドルの枠線の太さ）を追加しました。 既定は `MarqueeAppearance.OutlineOnly` で、**暗転・ラベル・始点マーカーは常に出しません**（`MarqueeAppearance.AsOutlineOnly()` を追加）。
- **`ColorString.FormatWithName(text, name)`（窓口 `EsColor.FormatWithName`）を追加しました**。 利用者が付けた色名と不透明度を 1 つの文字列にします（`+{n}%` があればその値、無ければアルファ。 100% では付けない）。

### 変更

- **注釈のしっぽの付け根を枠の内側へ置くようにしました**（`AnnotationPresenter`）。 枠線の太さの半分と角丸の半径だけ内側へ寄せるため、先端が別の辺にあるときにもとの辺へ付け根の線が見えません。 付け根の幅は保ち、辺の端では内側へ寄せます（`BubbleTail.ResolveBase`）。
- **注釈のサンプルへ選択枠の設定としっぽの辺の操作を追加しました**（4 つの UI 版）。 選択枠の色は AvaloniaUI / MewUI / WinUI 3 が `ColorSelector`、WinForms は色の設定ダイアログで選びます（既定は `#00000000`（透明）で、色を選ぶまで選択枠の線は見えません）。

### 修正

- **`ColorSelector` の入力欄で、表記が「色名 + 不透明度」のときに不透明度が 100% 以外でも `+{n}%` が出ない不具合を直しました**（AvaloniaUI / WinUI 3。 MewUI は元から正しく、3 版で規則がずれていました）。 保存値 `#AARRGGBB` は `+{n}%` を含まないため、書かれた不透明度ではなく**アルファ**を不透明度として扱います。

### 手動確認

- 4 つの UI 版のサンプルで項目 67〜72（選択枠の色・ハンドルの大きさと枠線の太さ・しっぽの辺の下と自動・既定の透明・不透明度の表示）を実施し、すべて 〇 でした（`docs/SPEC_ManualTest.md`）。

## 0.9.0（2026-11-29）

### 破壊的な変更

- **書式バーの色の入力を差し替えるメンバーを 4 つの UI 版とも `CreateColorInput` にしました**（従来は AvaloniaUI / MewUI が `ConfigureColorSelector` + `PaletteColumns`、WinUI 3 が `CreateColorSelector`、WinForms が `CreateColorButton`。 同じ役割に 4 つの名前があり、UI を替えると読み替えが要りました）。 AvaloniaUI / MewUI は「作って構成する」から「作る」へ変わりました（構成は返す処理の中で行う。 代表色の列数はホストが自分で決める）。
- **`AnnotationPalette.RepresentativeColors` を 4 つの UI 版とも `IReadOnlyList<AnnotationPaletteColor>`（コアの型）にしました**（AvaloniaUI / MewUI / WinUI 3 は `ColorSelectorCustomColor`、WinForms は `(string Name, Color Value)` と、同じ役割で型が 3 通りありました）。 色の選択用の型への変換は `CreatePaletteTab` が行い、WinForms は色へ変換してからメニューへ並べます。
- **`AnnotationPalette.Configure` を AvaloniaUI でも公開しました**（MewUI / WinUI 3 と同じ公開面にする）。
- **AvaloniaUI の `AnnotationPalette.GetHex` / `TryGetColor` を削除しました**（コアの `AnnotationPaletteCatalog` と同じ実装の重複で、利用箇所がありませんでした）。

- **注釈の外観・しっぽの変更を `TryTransformSelectedAppearance` / `TryTransformSelectedTail` に改名しました**（`AnnotationEditSession` と 4 つの UI 版の `AnnotationLayerControl`）。 関数を受け取って新しい値を返す操作は `TryTransformStyle` と同じ語に揃えます（同じ役割に同じ名前を使う）。
- **`AnnotationLayerControl.SetPreviewImageRect(rect)` を削除し、`PreviewImageRect` を取得または設定できるプロパティにしました**（4 つの UI 版）。 同じ値を取得するプロパティと設定するメソッドを並べないためです。
- **AvaloniaUI の `AnnotationLayerControl.Source` を `EsReadOnlyBitmap?` にしました**（従来は `IImage?`）。 拡大元・切り出し元の画像を 4 つの UI 版で同じ契約にするためです（`EsUtil/README.md` §5）。 表示境界の画像しか持たないホストは、コアの画像へ変換してから設定します。
- **書式付き文字列の編集操作をログへ記録するようにしました**（`TextLogMessage`。 4 つの UI 版の `StyledTextControl` に `Logger` / `LogPrefix` を追加）。 定義はコアが単一所有し、接頭辞は `[StyledText]` です。 本文は先頭 100 文字へ切り詰めて記録します。
- **`PasteAsync` が貼り付けた文字列を返すようにしました**（`Task<string?>`。 貼り付ける文字列が無い場合は `null`）。 呼び出し側の `_ = PasteAsync()` はそのまま使えます。
- **WinUI 3 の `AnnotationLayerControl.MeasureText` を削除しました**（本文の実寸は描画に使うテキスト エンジンが決めるため、ホストが差し替える入口を置きません）。
- **`StyledTextControl.EditState` を `Editor` に置き換えました**（4 つの UI 版）。 状態だけでなく本文も含めて 1 つの `TextEditor` を共有するためです（別の実体を持つと本文とキャレットが食い違います）。 状態だけを差し替えていたホストは `Editor` へ `TextEditor` を渡します。
- **`AnnotationEditSession.TextEditState` を `TextEditor` に置き換え、本文の操作 API を削除しました**（`Select` / `SelectAllText` / `MoveCaret` / `MoveCaretByCluster` / `MoveCaretByLine` / `MoveCaretToLineEdge` / `SetCaretFromPoint` / `ClampCaret` / `DeleteAtCaret` / `ReplaceSelection` / `ReplaceRange` / `SelectedText`）。 本文の操作は `TextEditor` が単一所有し、セッションは選択中の本文を揃えて文書へ書き戻すだけにしました（操作の規則を 2 か所に持たない）。
- **公開 API の名前を .NET の慣例へ揃えました**（同じ役割に同じ名前を使い、メソッドは動詞で始める）。
  - `TextEditor.SelectedText()` → `GetSelectedText()`（4 つの UI 版の `StyledTextControl` も同じ）。
  - `TextEditState.Remember(style)` → `SetTypingStyle(style)`。
  - `AnnotationEditSession.TextEditor` → `Editor`（`StyledTextControl.Editor` と同じ名前にする）。
  - `AnnotationEditSession.ApplySelectedRichText(text)` → `TryCommitTextEdit()`（共有する編集器の結果を文書へ書き戻す）。
  - `AnnotationEditSession.MoveSelectedToFront/Back` → `TryBringSelectedToFront` / `TrySendSelectedToBack`（`AnnotationDocument.BringToFront` / `SendToBack` と同じ語にする。 4 つの UI 版のレイヤーも同じ）。
  - `AnnotationCore.SaveDocument(imagePath, document)` → `SaveForImage(imagePath, document)`（`Save(documentPath, document)` と対にする）。
  - `ThumbnailLayout.ImageHeight` / `ThumbnailPresenter.ImageHeight` → `ResolveImageHeight`（同じ型の `ResolveLayout` / `ResolveMetrics` と語を揃える）。
  - `TextEditor.Begin()` / `End()` → `BeginEdit()` / `EndEdit()`（`TextEditState.Begin(textLength)` / `End()` も同じ。 `IEditableObject` の名前へ揃える）。
  - `RichText.Normalized()` / `TextStyle.Normalized()` / `AnnotationAppearance.Normalized()` / `BubbleTail.Normalized()` → `Normalize()`（メソッドは動詞で始める。 `TextInput.Normalize` と同じ語にする）。
- **`AnnotationLayerControl.ExternalTextId` を `internal` にしました**（4 つの UI 版。 本文を重ねるコントロールとレイヤーの間の実装都合であり、ホストが使う値ではない）。
- **注釈レイヤーの矩形の取得を 4 つの UI 版ともコアの `EsRect`（DIP）に揃えました**（`GetSelectedBodyRect()` / `GetSelectedBoundsRect()`）。 同じクラスが画像の表示矩形を `EsRect` で公開しているのに、この 2 つだけフレームワークの矩形型を返していました（AvaloniaUI は `Rect`、WinForms は `RectangleF`）。
- **注釈レイヤーの `RenderComposedImage()` を 4 つの UI 版とも `EsBitmap`（非 null）に揃え、生成できない場合は `InvalidOperationException` にしました**（従来は AvaloniaUI だけが非 null で、他の 3 版は `null`。 合成画像を書けなかったことを黙って握りつぶすと、古い合成画像が残ります）。 失敗は境界で `Error` ログへ記録して再スローします。
- **`ThumbnailControl.SlotBounds(int)` を 4 つの UI 版ともコアの `EsRect` に揃えました**（WinForms だけ `System.Drawing.Rectangle`）。
- **AvaloniaUI の Marquee / Loupe がフレームワークの座標型を公開していた箇所をコアの座標型へ揃えました**（他の 3 版と同じ契約にするため）。
  - `MarqueeControl.SetSelection(EsRect)`（従来は `Rect`）。
  - `MarqueeControl.TryGetCurrentLoupePosition(out EsPoint)`（従来は `out Point`）。
  - `MarqueePointEventArgs.Point` が `EsPoint`（従来は `Point`）。
  - `LoupeControl.CenterPoint` が `EsPoint?`、`CenterPointProvider` が `Func<EsPoint?>?`（従来は `Point?`）。
- **`StyledTextControl.CaretRect` を `internal` にしました**（4 つの UI 版。 IME の変換候補の位置に使う実装値であり、ホストが使う値ではない）。
- **`WinAppUserModelId.SetProcessId` を `TrySetProcessAppUserModelId` に改名しました**（設定するのはプロセス ID ではなくアプリ ユーザー モデル ID であり、成否を返すため `Try` を付ける）。
- **`CoordTransform.ClientToSource` を `CreateClientToSource` に改名しました**（生成は動詞 `Create` で始める規則に合わせる）。
- **`AnnotationLogMessage.LogOperationError` を公開しました**（UI 層が公開操作の例外を Error で記録して再スローできるようにする。 ログ定義はアセンブリに 1 つという規則を保つ）。
- **書式バーの表示可否を提示層へ移しました**（`EsUtil.Feature.StyledText.Presenter.Formatting.TextFormatBarVisibility`）。 **表示可否はコアに置かない**規則（`EsUtil/README.md` §3）に合わせるためです。 次の公開 API を削除しました: `TextEditor.ShowFormatBarWhileEditing` / `TextEditor.ShouldShowFormatBar` / `TextEditState.ShouldShowFormatBar(bool)` / `TextEditState.FormatBarMinimumSelectionLength`。 UI コントロール（`StyledTextControl`）の `ShowFormatBarWhileEditing` / `ShouldShowFormatBar` はそのまま使えます（条件は本判定が単一所有する）。
- **本文の選択と書式の公開面を .NET の慣例へ揃えました**（値の設定で別の操作を起こさない。 `EsUtil/README.md` §9）。
  - `AnnotationEditSession.SelectedTextStyle` / 4 つの UI の `AnnotationLayerControl.SelectedTextStyle` の setter を削除しました（書式は `TryApplyStyle(style)` で適用する）。
  - `AnnotationEditSession.TextSelectionRange` / 4 つの UI の `TextSelectionRange` の setter を削除し、`Select(start, length)` を追加しました（選択は意図を表すメソッドで指定する）。
- **`AddFrameAt` / `AddBubbleAt` / `HitTestAt` の引数を 4 つの UI 版とも `EsPoint`（ローカル DIP）にしました**（フレームワークの `Point` を公開 API へ出さない。 UI を替えても同じコードで呼べ、座標の意味も 1 つに定まる）。 呼び出し側はフレームワークの点を `new EsPoint(x, y)` で渡します。
- **同じ役割のメンバー名を 4 つの UI 版で揃えました**（`EsUtil/Feature.*.Core` と各 UI の公開 API。 同じ処理に別名があると、UI を替えたときに読み替えが要る）。
  - 本文の編集開始・終了: `BeginEditing` / `EndEditing`・`BeginTextEditing` / `EndTextEditing` → **`BeginEdit` / `EndEdit`**。
  - 本文の編集中の判定: `IsEditingText` → **`IsEditing`**。
  - 本文の選択の有無: `HasTextSelection` → **`HasSelection`**。
  - 本文の選択: `SelectText(start, length)` → **`Select(start, length)`**。
  - 書式の適用・変換: `ApplyTextStyle` / `TransformTextStyle` → **`ApplyStyle` / `TransformStyle`**。
  - 注釈の選択: `AnnotationEditSession.Select(id)` → **`SelectItem(id)`**（本文の `Select(start, length)` と同じ名前で引数の意味が違うため）。
- **`SelectionRectEventArgs.Rect` を AvaloniaUI でも `EsRect`（対象座標）にしました**（他の 3 版と同じ型にする。 `Rect` のアダプタ変換は不要になり、区間の流儀も渡る）。
- **`ThumbnailControl.Add` / `SetImage` の画像を 4 つの UI 版とも `EsReadOnlyBitmap` にしました**（AvaloniaUI は `IImage`、WinForms は `Bitmap` を受け取っていた）。 表示境界の画像への変換は Interop（`EsBitmapAdapter` / `EsBitmapDrawingInterop`）が行い、ホストは変換を書きません。 WinForms は渡した画像の所有権を取りません（表示用の複製をコントロールが持ちます）。
- **`AnnotationEditorControls` を `internal` にしました**（AvaloniaUI / MewUI。 4 つの UI 版で公開面を揃える。 WinForms / WinUI 3 と同じ扱い）。 `MewUI` の `AnnotationStylePanel` も `internal` にしました。
- **MewUI の `ThumbnailControl.Clear()` を削除しました**（基底の `Panel.Clear()` を隠していた。 一覧を空にする API は `ClearItems()` に 1 本化）。
- **ログの切り詰めを `EsUtil.Platform.Core` の `LogText.ToPreview` に集約しました**（本文の切り詰めが Annotation と StyledText に同じ実装で 2 つあった）。
- **WinForms の `ThumbnailControl` の公開面を他の UI 版へ揃えました**。 `ItemBounds(int)` → `SlotBounds(int)`、`RefreshLayout()` → `Refresh()`（基底の `Control.Refresh` を隠し、配置の解決も行う）。 `Presentation` を取得として公開し、`Options` / `Appearance` は提示層の実体が保持します（設定の写しを UI が持たない）。
- **`ThumbnailLayoutResult.Slot` / `Image` / `Label` を `GetSlot` / `GetImageRect` / `GetLabelRect` に改名しました**（取得は動詞で始める。 `Image` / `Label` は同じ型のプロパティ名と紛らわしかった）。
- **`ColumnPacker.GetLastColumnSegments()` の要素名を `StartIdx` / `EndIdx` から `StartIndex` / `EndIndex` に改名しました**（略語を使わない）。
- **`ColumnPacker.ClearCache()` を `internal ClearMetrics()` にしました**（アイテムと余白は生成時に固定され、公開の利用者が計測を破棄する場面が無い。 名前も内部の実装都合（キャッシュ）を出さない）。
- **Marquee の `KeyDown(EsKey, EsPoint?)` を `HandleKeyDown(EsKey, EsPoint?)` に改名しました**（`MarqueeCore` / `MarqueePresenter`。 イベント名と同じ名前のメソッドを避け、動詞で始める）。
- **本文の編集状態（`TextEditor` / `TextEditState` / `TextEditKeyMap` 等）を提示層からコアへ移しました**（`EsUtil.Feature.StyledText.Presenter.Editing` → `EsUtil.Feature.StyledText.Core.Editing`）。 本文の編集は描画に依存しない状態と計算であり、層の帰属（単体で成立する概念は Core）に合わせます。 提示層にはキャレットと選択範囲の見た目（`.Presenter.Drawing`）と書式バーの並び・寸法（`.Presenter.Formatting`）だけが残ります。
- **注釈レイヤーの再描画要求を `InvalidateRender()` に揃えました**（4 つの UI 版。 WinUI 3 の `Redraw()` / `Invalidate()` は同じ処理の別名だったため削除）。 Marquee のコントロールと同じ名前になります。
- **Loupe の再描画要求を 4 つの UI 版とも `InvalidateRender()` に揃えました**（AvaloniaUI の `RequestRender()` と WinUI 3 の `RequestRedraw()` を改名し、MewUI / WinForms にも追加）。 Marquee・Annotation と同じ名前になります（同じ役割に同じ名前を使う）。 **AvaloniaUI の `LoupeControl` に `ResolveLayout(EsSize)` を追加**し、4 つの UI 版で同じ入口にしました。
- **AvaloniaUI の `AnnotationLayerControl.RenderComposedImage()` の戻り値を `EsBitmap` にしました**（従来は `RenderTargetBitmap`。 4 つの UI 版で同じ型を返し、保存形式の判定とエンコードは `EsBitmap.Save` が単一所有する）。 ホストは画素を写さずにそのまま保存できます。
- **AvaloniaUI だけが持っていた書式バーの `PaletteColumns` / `ColorWidth` を削除しました**（`AnnotationEditorPanel` と `StyledTextFormatBar`。 他の UI 版には無く、利用箇所も無かったため）。
- **倍率の名前へ向きを含めました**（4 つの UI 版の `StyledTextControl`）。 `RenderScale` → `SourceToClientScaling`（元画像ピクセル → DIP の倍率であることを名前で示す。 名前の規則は [`命名規約.md`](.github/命名規約.md) が単一所有する）。 注釈レイヤーの内部値 `ViewScale` も同じ名前に揃えました。
- **書式バーが書式を読み書きする相手のメソッド名を役割が分かる名前にしました**（`ITextFormatBarContext`。 4 つの UI 版）。 `Transform` → `TryTransformStyle`、`Apply` → `TryApplyStyle`（本文コントロールの同じ役割のメソッドと同じ名前にする）。
- **`AnnotationEditorPanel.TextFormat` を `ColorTextFormat` に改名しました**（4 つの UI 版）。 本文の書式（太字・色など）と紛らわしく、同じ役割の `AnnotationLayerControl.ColorTextFormat` と名前が食い違っていたためです。
- **`AnnotationEditSession.SelectedId` の setter を削除しました**（選択は `Select(id)` で行う。 §9「仕様の状態はプロパティに副作用を持たせない」に合わせる。 4 つの UI の `AnnotationLayerControl.SelectedId` はバインド可能なプロパティとして残る）。

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **利用できないエンジンを理由つきで Information へ記録するようにしました**。 画像認識のエンジンは環境によって必要なファイル（`oneocr.dll`・RapidOCR のモデルと `onnxruntime.dll`）が無いことがあり、その場合は**次のエンジンへ自動で切り替わります**（処理は失敗しません）。 記録は「エンジンを利用できません (engine=…, reason=… 必要なファイルがありません（ch_PP-OCRv5_det_mobile.onnx, …）)」の形で **1 回だけ**出し、`RefreshAvailability`（Snipping Tool の導入・モデルの取得の後）で測り直すと再び出します。 `TextRecognitionAvailability.UnavailableReason` に理由を持たせました。

- **`ColumnPackingPanel.LayoutResultChanged` イベントを追加しました**（AvaloniaUI / MewUI / WinUI 3）。 レイアウト結果（使用幅・最小高さ・列数・列の区切り）が変わったことをホストへ知らせます。 列の上限・間隔・配置の方法を変えるとサイズを変えずに再レイアウトされるため、イベントが無いと状態を出すホストは古い値を出し続けます。
- **文字の描画で使う外観の値（`TextDrawingAppearance`）を追加しました**（`EsUtil.Feature.StyledText.Presenter.Drawing`）。 行の実寸を測る代表の文字列と下線・取り消し線の太さの比率を単一所有し、4 つの UI 版が同じ値を使います（各 UI に同じ定数を書き写さない）。
- **書式バーに出す項目を選べるようにしました**（4 つの UI 版。 `TextFormatBarItemVisibility`）。 太字・斜体・下線・取り消し線・色・フォントの大きさ・フォント名のそれぞれを表示するか決められます（`StyledTextControl.FormatBarItems` / `AnnotationEditorPanel.FormatBarItems` / `StyledTextFormatBarOptions.Items`）。 **出さない項目は場所ごと詰めて並べ**、バーの幅も出す項目だけで決まります（空の枠を残しません）。 **すべて出さない場合は書式バー自体を表示しません**。
- **注釈の書式バーの差し替えを表示中でもできるようにしました**（4 つの UI 版の `AnnotationEditorPanel`）。 `FormatBarItems` / `FormatBarFactory` を書式バーの表示中に設定しても `InvalidOperationException` になりません（バーを作り直し、詰めた幅を測り直して出し直します）。 ホストに「出す前かどうか」を判断させると、判断を UI ごとに間違えて表示中に設定しただけで落ちるためです。
- **注釈の `AnnotationEditorPanel.TextFormat` の値を `AnnotationLayerControl.ColorTextFormat` が単一所有するようにしました**（4 つの UI 版）。 右クリックの外観フライアウトと同じ値を使い、書式バーを作り直しても値が失われません（従来はバーの値だけを読み書きしており、作り直すと既定へ戻りました）。
- **`AnnotationLogMessage.LogSettingChanged(string, string, string)` を公開しました**（列挙や組み合わせなど、数値・真偽で表せない設定値の変更を UI 層から記録できるようにする。 ログ定義はアセンブリに 1 つという規則を保つ）。
- **書式バーはボタンや入力欄の上からでもドラッグで動かせるようにしました**（4 つの UI 版のポップアップと、注釈の書式バー）。 **動かしたときはクリックと見なさない**ため、太字などの切り替えは動かさずに押したときだけ効きます（`EsUtil.Platform.Core.Input.DragThreshold` を超えて動いた時点で押下を項目から取り上げる）。 押しただけで動かすとボタンの操作ができなくなるため、押下では動かしません。
- **注釈の書式バーは、書式バーのどの位置を掴んでも動かせるようにしました**（4 つの UI 版の `AnnotationEditorPanel`）。 外観パネルは従来どおり余白だけで動かします（中身のスライダーとドラッグが競合するため）。
- **WinForms の書式バーの枠と余白をパネル（`FloatingPanelAppearance`）が単一所有するようにしました**。 バー自身が枠と余白を持っていたため二重になり、ポップアップの高さが他の UI 版（46 DIP）と揃っていませんでした（実測 55 DIP）。 大きさも外観の値で固定します（中身に合わせて広げない）。
- **WinUI 3 の書式バーのポップアップが表示されない不具合を直しました**。 読み込まれる前（ウィンドウの `Activated` の時点）は `XamlRoot` が無く、ポップアップを出せません（実測）。 本文コントロールは `Loaded` で出し直し、サンプルの起動オプションも読み込み後に切り替えます。
- **WinUI 3 の書式バーのドラッグを直しました**（ポップアップ）。 ポインターの引数から取った位置は、ポップアップが別のウィンドウに載るため動かしても変わりません（実測）。 画面のカーソル位置（`ICursorService`）から取り、規則は `FloatingPanelPlacement.ResolveDrag` に委ねます。
- **WinUI 3 の書式バーの色の入力欄の幅をコアの規則から決めるようにしました**（`TextFormatBarLayout.ResolveColorSelectorWidth`。 240 DIP の固定をやめる）。 同じ表記でも UI によってバーの長さが変わらないようにします。
- **書式バーのパネル（枠・余白・高さ）を StyledText 側へ移しました**（`EsUtil.Feature.StyledText.Presenter.Formatting.FloatingPanelAppearance`）。 書式バーの枠と余白は Annotation のパネル外観が持っていましたが、バーの部品は StyledText のものであるため、見た目も StyledText が単一所有します（`AnnotationPanelAppearance.FormatBar` は同じ値を注釈のパネルへ写すだけ）。 余白を 8,6 DIP へ広げ、枠と余白が見えるようにしました（掴む場所にもなります）。
- **ポップアップの書式バーを余白で掴んで動かせるようにしました**（4 つの UI 版）。 動かした位置は閉じるまで選択より優先し、置ける領域へ収めます。 枠なしのウィンドウは移動のつまみを持たないため、**移動は OS の移動の仕組み（`Window.DragMove`）に任せます**（要素へ届く移動の通知で動かすと、ウィンドウが動いた分だけ基準も動いて移動量が増幅されます。 実測）。
- **注釈のパネル（書式バー・外観）を余白で掴んで動かせるようにしました**（MewUI 版）。 押下の通知では `LeftButton` が押す前の状態（`false`）で入るため、押下の判定に使うとドラッグが始まりません（実測）。 押下自体を「押された」とみなし、移動は OS の移動の仕組みに任せます。
- **サンプルへ動作確認用の起動オプション `--popup-format-bar` を追加しました**（4 つの UI 版）。 起動しただけでポップアップの書式バーを出した状態になります。
- **書式バーの位置とドラッグの規則を StyledText 側へ移しました**（EsUtil.Feature.StyledText.Presenter.Formatting.FloatingPanelPlacement）。 対象に被せない配置・置ける領域への収め・ドラッグの規則を 1 か所が所有し、注釈のフローティング パネル（AnnotationPanelPlacement）も同じ規則を使います（規則を 2 つ持たない）。 ポップアップの書式バーは**余白を掴んで動かせます**（動かした位置は閉じるまで選択より優先）。
- **書式バーの余白を 6 DIP から 24 DIP へ広げました**（FloatingPanelPlacement.FormatBarGap。 実寸のずれで対象に重なるのを防ぐ注釈の値へ揃える）。
- **書式バーを本文コントロールが所有するようにしました**（4 つの UI 版の StyledTextControl）。 FormatBar（生成・項目の反映・キーとフォーカスの転送・内容の更新をコントロールが行う）・FormatBarFactory・FormatBarOptions・FormatBarHosting・IsFormatBarOpen を追加しました。 ホストは FormatBar.View を置くだけでよく、同じ配線を書き写す必要がありません。
- **書式バーをポップアップで出せるようにしました**（4 つの UI 版。 TextFormatBarHosting.Popup）。 置く場所を用意しなくても、選択範囲の近くへ出ます（位置は提示層の TextFormatBarPlacement が単一所有し、4 つの UI 版で同じ規則）。 既定は Custom（従来どおりホストが置く）です。
- **`StyledTextFormatBarContext` を追加しました**（4 つの UI 版の `EsUtil.Ui.<UI>.StyledText`）。 `StyledTextControl` の上に書式バーを置くための公開の適合（`ITextFormatBarContext`）です。 サンプルと同じ組み立てをホストが書けるようになります。
- **AvaloniaUI の `ColorSelectorControl` に `SelectedColorChanged` を追加しました**（他の UI 版と同じ契約。 同じ値では発生せず、同じ色を選び直したことは `ColorApplied` で知ります）。
- **`EsUtil.Platform.Core.Input.DoubleClickTracker` を追加しました**。 入力の仕組みがクリック回数を返さない UI（WinForms / WinUI 3）が書き写していたダブルクリックの判定（500 ms・4 DIP）を 1 か所に集約します。
- **`EsUtil.Platform.Core` に `WinMonitorWorkArea` を追加しました**（ウィンドウが載っているモニターの作業領域を画面物理ピクセルで返す）。 UI フレームワークごとに異なる API を 1 つの形へ揃え、フローティング パネルを画面の外へ出さない判定を共有します。
- **本文の値と編集の状態を `EsUtil.Feature.StyledText.Core` の `TextEditor` へ集約しました**。 4 つの UI 版の `StyledTextControl` と注釈の `AnnotationEditSession` が同じ操作（入力・削除・キャレット・選択・書式・キーの実行・折り返しとキャレット位置の解決）を 1 つの型へ委ね、UI はフレームワーク固有の描画・入力・IME・クリップボードだけを、注釈は選択中の本文の差し替えと文書への書き戻しだけを持ちます。 改行の正規化は `TextInput.Normalize` が単一所有し、本文へ入れる入口（`ReplaceSelection` / `ReplaceRange`）が 1 回だけ適用します。
- **書式バーの自動表示を `StyledTextControl.ShowFormatBarWhileEditing` で選べるようにし、表示の条件を「編集中・自動表示が有効・1 文字以上を選択」に揃えました**（`ShouldShowFormatBar` が単一所有する）。 注釈の編集パネルは `ShowFormatBarWhileEditing` を持ち、選択を畳むとバーを閉じます。
- **本文のコピー・切り取り・貼り付けを `Debug` で記録するようにしました**（操作名・キャレット・選択範囲・本文の先頭 100 文字。 `AnnotationLogMessage.LogTextOperation`）。 書式バーの自動表示の変更は `Information` で記録します。
- **本文の書式バー（文字単位の書式）を書式付き文字列の編集層へ移しました**。 `EsUtil.Ui.<UI>.StyledText` の `StyledTextFormatBar` が提供し、注釈は代表色の並びを渡して使います（注釈はバーを持ちません）。 **独自の GUI へ差し替えられます**: ホストは `IStyledTextFormatBarFactory` を実装して `FormatBarFactory` へ設定します（差し替えはバーを出す前に行います）。 並び順・寸法・フォントの並べ方も同層の `TextFormatBarLayout` / `TextEditorLayout` / `TextFontCatalog` が単一所有します。 **キー転送とフォーカスの戻しは 4 つの UI 版で同じ挙動**です（バーを操作した後もそのまま本文へ入力でき、バー内の入力欄では転送しません）。
- **書式付き文字列の編集コントロール（`StyledTextControl`）を 4 つの UI 版へ追加しました**。 `EsUtil.Ui.AvaloniaUI.StyledText` / `EsUtil.Ui.MewUI.StyledText` / `EsUtil.Ui.WinUI3.StyledText` / `EsUtil.Ui.WinForms.StyledText` です。 本文を入力欄で覆わず自分で描き、その場で編集します（run 単位の書式が反映され、書式バーを操作してもフォーカスと選択が外れません）。 すべての操作（キャレット・選択・入力・削除・書式・クリップボード）を API で行えます。 折り返し・行の配置・キャレット・削除の単位・キーの割り当ては `EsUtil.Feature.StyledText.Core` が単一所有します。 IME だけは例外です（変換候補の表示は OS と入力方式が決めるため、位置と文字列を渡すだけにします）。
  - **注釈の本文の描画と編集はこのコントロールが担います**: 選択中の吹き出しの本文の上へ重ね、注釈のレイヤーは本文を描きません（同じ文字を二重に描かない）。 キャレットの点滅と変換中の文字列の描画もコントロールが持ちます。
  - **`AnnotationTextEditor` を `AnnotationEditorPanel` へ改名しました**（本文の編集コントロールと名前が紛らわしいため。 役割は変わりません）。
  - **キャレットと選択範囲の見た目を `EsUtil.Feature.StyledText.Core` の `TextEditorAppearance` へ移しました**（4 つの UI 版で同じ見た目にするため）。
- **文字の書式と行の計算を `EsUtil.Feature.StyledText.Core` として分離しました**。 書式付きの文字列（`RichText` / `TextRun` / `TextStyle`）・折り返しと行の配置（`TextLayout`）・行と文字位置の対応（`TextLineIndex` / `TextLineLayout`）・書記素クラスタの境界（`TextCursor`）・入力の挿入（`TextStyleEdit`）を UI にも特定の機能にも依存しない層へ移しました。 名前空間は `EsUtil.Feature.StyledText` です。 注釈の本文はこの層を使うため、**注釈の機能から文字の型（`AnnotationTextStyle` / `AnnotationTextCursor` / `AnnotationTextLayout` 等）は無くなりました**（同じ型が接頭辞なしで `EsUtil.Feature.StyledText` にあります）。 文字の実寸の計測だけは UI が渡します（描画エンジンによって字幅が違うため）。 折り返し・行の配置・削除の単位を 1 か所で決めるため、4 つの UI 版で同じ位置に折り返し、絵文字（サロゲート ペア）と結合文字を半分に割りません。
- **注釈の編集状態の入口を `AnnotationEditSession` に集約しました**。 本文の編集状態は `EsUtil.Feature.StyledText.Core` の `TextEditState` へ移し、文書も注釈の識別子も知らない状態機械にしました（文書への書き戻しは編集セッションが担います）。 キーの割り当て（`Control` + B / I / U、`Alt` + `Shift` + 5 の取り消し線、`Escape` と `Control` + `Enter` の終了、矢印と `Shift` の選択の拡張など）も同層の `TextEditKeyMap` が単一所有し、4 つの UI 版は自分のキーの型を写すだけにしました（割り当てを UI ごとに書かないため、UI 版で操作が食い違いません）。 文字の書式の適用は 1 経路になり、文書を受け取る `AnnotationSelectionPresenter.ApplyStyle` / `ResolveTextStyle` は削除しました（書式は `AnnotationEditSession.TryApplyStyle` / `TryTransformStyle` で変えます）。
- **注釈（枠線・吹き出し）のコントロールを追加しました**。 `EsUtil.Feature.Annotation.Core`（Core / Presenter）と 4 つの UI 版（`EsUtil.Ui.AvaloniaUI.Annotation` / `EsUtil.Ui.MewUI.Annotation` / `EsUtil.Ui.WinUI3.Annotation` / `EsUtil.Ui.WinForms.Annotation`）です。 注釈は画像へ焼き込まず `*.annotations.json` として保存でき、保存時に `*.annotated.*`（合成画像）を書き出せます。 選択枠とハンドルは Marquee の提示層を、色の選択は ColorSelector を再利用します。
  - **ファサード**: `AnnotationCore` が文書と注釈の生成・JSON の読み書き・ログを集約し、`AnnotationPresenter` を共有します。 公開面は `EsUtil.Feature.Annotation`（`src/` 直下）です。
  - **ログ**: `Logger` / `LogPrefix` で出力先と接頭辞（既定 `[Annotation]`）を設定します。 ファサードの生成・注釈ファイルの読み書きと付随ファイルの削除（`Information`）・注釈の追加（`Debug`）を記録します。
  - **保存の入口**: `SaveDocument(imagePath, document)` と `TryRemoveCompanionFiles(imagePath)` を追加しました。 注釈ファイルのパス・書式・文字コード・削除はコアが単一所有し、ホストは合成画像の描画だけを持ちます（ホストごとに保存の作法がずれません）。 `AnnotationJson.IsCompanionFile` は付随ファイルかどうかの判定です（保存フォルダーの一覧から合成画像を除く用途）。
  - **変更の単位**: `AnnotationHistory.BeginChange` / `CommitChange` で 1 操作 = 1 手を型で表します（変更が無い操作は積みません。 UI は押下から解放までを囲むだけです）。
  - **共有する値**: `AnnotationDraftDefaultsFactory`（設定の値 → 新規作成時の既定値）と `AnnotationEditorAppearance`（キャレットと選択範囲の色・太さ）を追加しました。 4 つの UI 版が同じ値を使います。
  - **サンプル**: 4 つの UI 版すべてに動作確認用のサンプル アプリを用意しました（サンプル共通の `SampleShell` と Serilog のログを使います）。
  - **構成**: 公開面（ファサードとそのメンバーの型）は `EsUtil.Feature.Annotation`、層の内部は `EsUtil.Feature.Annotation.Core.*` / `.Presenter.*` に分けました（4 つの UI 版が共通で使う判断・外観・編集 UI の部品も層の名前空間に置きます）。 ログは Information（読み書き・生成）/ Debug（選択・編集・書式・パネル・押下）/ Trace（ドラッグ中の文書の変更）/ Error（読み書きの失敗）の 4 段階で、症状の報告時はレベルを上げて原因を切り分けられます。

- **Marquee の `MarqueeAppearance.OutlineOnly` を追加しました**。 枠線だけを描き、外側・内側のマスクと目印・ラベルを出さない外観です（注釈の選択枠のように、対象を隠さず枠だけを示す用途）。

### 修正

- **ColumnPacking のサンプルの状態表示が設定の変更に追随しない不具合を修正しました**（AvaloniaUI / MewUI / WinUI 3）。 `SizeChanged` でしか更新していなかったため、列の上限・間隔・配置の方法を変えても表示が古い値のままでした。 `LayoutResultChanged` で更新します。
- **MewUI の本文コントロールがフォーカスを持てず、打った文字が本文へ入らない不具合を修正しました**（MewUI）。 MewUI の `Panel` は既定でフォーカスを持てないため、`Focusable` / `IsTabStop` を自分で立てます（他の UI 版と同じ）。 フォーカスが無いと入力の受け取り（`HandleTextInput`）が呼ばれません。
- **MewUI の StyledText サンプルで本文の高さが 0 になり、本文をクリックしても編集が始まらない不具合を修正しました**（MewUI）。 `Grid` の子に行を指定していなかったため、本文の枠が高さ 0 の `Auto` 行へ入っていました（実測。 本文の `Bounds` の高さが 0.8 DIP）。 行を明示して本文が領域いっぱいに入るようにしました。
- **ColumnPacking のサンプルで 100 件以上を並べられるようにしました**（AvaloniaUI / MewUI / WinUI 3）。 アイテム数の上限を 200 に引き上げ、「項目を 200 件にする（SetItems）」を追加しました（例外が出ないことを画面から確かめられます）。
- **手動確認書を実装と実測に合わせました**。 カラーセレクターのタブの並び（カスタムタブを追加して確かめる）を実際の操作に合わせ、自動テストが持つ項目（表記の切り替え・ピッカーのテーマが無い状態）を外しました。 ColumnPacking の操作と期待結果も画面に合わせました。
- **マーキーのラベルが画面の右端・下端で切れる不具合を修正しました**（4 つの UI 版の共通層）。 保持した描画計画を寸法に関係なく返していたため、
  初回の配置（寸法 0）で解決した計画（ラベルのクランプ領域が 0）が描画に使われ続け、ラベルが領域の外へ出て切れていました。
  寸法ごとに解決し直し、サイズラベルにも描画領域のクランプを与え、右端では文字を折り返して全文を残すようにしました。
- **マーキーのサンプルに「サイズ ラベルを差し替える」を追加しました**（4 つの UI 版）。 `SizeLabelOverrideProvider` を画面から確かめられます。
- **手動確認書を実行して、実装と合わない記載を直しました**。
  - **ルーペの角丸は座標ラベルのもの**です（`Appearance.CornerRadius` は存在せず、`CoordLabelCornerRadius` が角の丸みを持ちます）。 手動確認書の記載を実装に合わせました。
  - **自動テストが持つ項目を手動確認書から外しました**（規約 §12「自動テストで確認できる項目はここへ書かない」）。 ルーペの `DisplaySource`（同寸法・異寸法・破棄済み）と `DrawPlanResolver` のラベル差し替え、カラーセレクターのタブの並び・幅の固定・ツールチップは `tests/` が検証しています。
  - **マーキーの最小サイズの振る舞いを実装に合わせました**。 ハンドルで縮めると最小サイズで止まり、キャンセルは「最小サイズ未満の新しい選択」で起きます（実測: 3x3 の新規選択はキャンセル、ハンドルの縮小は 6x6 で停止）。
- **手動確認書を実行して見つけた不具合を修正しました**。
  - **注釈の本文を選択すると 2 行目が 1 画素下がる不具合**（AvaloniaUI）。 本文コントロールの配置を画素に丸めていたため、レイヤーが描く時と行の位置がずれていました。 丸めを停め、選択の前後で本文が 1 画素も動かなくなりました。
  - **書式の切り替え（Ctrl+B / Ctrl+I など）で選択範囲の他の書式が失われる不具合**。 切り替え後の書式を範囲全体へ書いていたため、色・太字・大きさが範囲の先頭の値へ揃っていました。 変わった属性だけを各 run へ重ねるようにしました（`TextStyle.MergeChanges`）。
  - **注釈の書式バーのボタンを押しても書式が変わらない不具合**（AvaloniaUI）。 パネルのドラッグ終了時にポインターの捕捉を無条件に解放していたため、ボタンの押下が取り消されていました。 ドラッグしたときだけ解放します。
  - **`ShowImage` / `PreviewImageRect` を変えても描画が更新されない不具合**（4 つの UI 版）。 値の変更で再描画を要求するようにしました。
  - **0 件で保存しても付随ファイルが残る不具合**（4 つの UI のサンプル）。 保存はコアの `SaveOrRemoveCompanionFiles` を使います。
  - **手動確認書の項目を画面から確かめられるようにしました**（4 つの UI のサンプル）。 表示倍率のスライダーと、破棄済み画像・画像差し替えのボタンを追加しました。
- **サムネイル一覧のツールヒントが出ない・名前を差し替えても古い名前のままになる不具合を修正しました**（4 つの UI 版）。 AvaloniaUI と WinUI 3 は項目の要素がポインターを受け取れず（背景が無く、子はすべてヒット テストの対象外）、ツールヒントが一度も出ませんでした。 MewUI と WinForms はツールヒントの文言を生成時に 1 度だけ作っていたため、`SetCaption` で名前を変えても古い名前が出ていました（4 つの UI で挙動が違っていました）。 項目の要素がポインターを受け取り、名前を書き換えるたびにツールヒントを組み立て直します。
- **サムネイル一覧の活性化（ダブルクリック）を `Information` で記録するようにしました**（`活性化: 添字={Index} タグ={Tag}`。 4 つの UI 版）。 `ItemActivated` は公開イベントであるのに記録が無く、レベルを上げても「どの項目を開いたか」を追えませんでした（[`.github/ログ規約.md`](.github/ログ規約.md) §2）。
- **注釈サンプルが `AddMenuRequested` と `PreviewGestureRequested` を購読するようにしました**（4 つの UI 版）。 どちらもホストが処理する公開イベントであり、サンプルが購読していなかったため、手動確認書の項目（追加メニューの要求・プレビューへの受け渡し）を画面から確かめられませんでした。 要求された位置と操作を状態の表示へ出します。
- **AvaloniaUI の書式バーの入力欄で打ったキーが本文へ入る不具合を修正しました**（色の入力欄で文字を打つと本文へ入り、大きさの入力欄で `Enter` を押すと改行が入りました）。 書式を適用するたびにフォーカスを本文へ戻していたためです。 戻すのは項目を押したときと `Enter` の処理が終わった後だけにし、入力欄で打っている間は本文へ移しません。
- **生成とロガー接続のログに値を加えました**（`提示層を作成しました: 行間=…` / `枠線=… 十字線=…` / `ハンドル=…` / `間隔=(…)`、`ロガーを接続しました: 接頭辞=…`。 `Annotation` / `Loupe` / `Marquee` / `Thumbnail`）。 操作名だけの行では、障害の切り分けに要る「どの値で動いていたか」が残りません（[`.github/ログ規約.md`](.github/ログ規約.md) §2）。 **ログの文言が変わるため、文言で絞り込んでいる場合は追随が必要です**。
- **ColumnPacking のレイアウト ログ（列の区切り・項目ごとの Y 座標）を先頭 100 文字へ切り詰めるようにしました**。 項目数に比例して長くなる値であり、そのままでは 1 行が数百文字になります。 切り詰めは定義クラスの整形ヘルパーが単一所有します。
- **MewUI の本文コントロールのクリップボード操作をコアの `WinClipboard` へ寄せました**。 開く・ロックする・解放する・閉じるの順序を UI 側へ書き写さず、`EsUtil.Platform.Core` の単一実装を使います。
- **AvaloniaUI の書式バーの色でカラーピッカーが空になる不具合を修正しました**（サンプル）。 ColorView はカラーピッカーのテーマ（Avalonia.Controls.ColorPicker の Fluent.xaml）が無いと中身が描かれません。 サンプルがテーマを読み込むようにし、ホストの前提として SPEC_API.md へ明記しました。
- **ポップアップで出す書式バーを操作すると例外になる不具合を修正しました**（4 つの UI 版）。 バーを作り直すたびにウィンドウの中身を差し替えていたため、要素の付け替えが重なって `InvalidOperationException`（既に親がある）で落ちていました。 中身は変わらない根を 1 度だけ載せ、根の子だけを差し替えるようにしました。 中身は隠す前に外します（隠したウィンドウに要素を残すと次に載せられない）。
- **本文をドラッグで選択している間に書式バーがちらつく不具合を修正しました**（4 つの UI 版）。 選択が変わるたびにパネルを作り直していたため、ウィンドウの非表示と再表示が挟まっていました。 表示中の種別は作り直さず位置だけを移します。
- **4 つの UI 版の注釈レイヤーの公開面を揃えました**。 WinForms にも `GetSelectedBodyRect()` を追加し、MewUI の説明の座標系（元画像ピクセル → DIP）を実装に合わせました。
- **注釈の削除・重なり順・本文の差し替えを `Debug` で記録するようにしました**（種別と識別子、削除する注釈の位置・大きさ・本文の先頭 100 文字、差し替えた本文の先頭 100 文字）。 症状の切り分けで「どの注釈を・どの順へ動かしたか」を追えます。
- **キャンセル要求の記録に操作内容と値を加えました**。 Marquee はドラッグ中か・選択の有無・選択範囲、ColorSelector はキャンセルした時点の色を残します（`Debug` で何をキャンセルしたかを追える）。
- **書式バーの自動表示の設定は、値が変わったときだけ記録するようにしました**（同じ値の設定でログを増やさない）。
- **注釈の選択の記録に種別を加えました**（`選択: 種別={Kind} 識別子={Id}`）。 症状の切り分けで「どの種類の注釈を選んだか」を識別子だけで推測せずに済みます。
- **WinForms の注釈レイヤーにも `HandleHitRadius` を追加しました**（他の 3 UI と同じく、選択枠のハンドルを掴む半径を設定できる）。
- **注釈の作成（位置と大きさ）と、ドラッグ中の位置と大きさ・しっぽ・外観・本文の余白の変更を値つきで記録するようにしました**（作成は `Debug`、1 歩ごとに届く変更は `Trace`）。 レベルを上げれば「どこへ動かしたか・どの値へ変えたか」を追えます。
- **注釈レイヤーの矩形変換をコアの `AnnotationViewTransform.ToClient(EsRect)` へ統一しました**（各 UI が変換の式を書き写していました）。
- **書式バーの大きさの計算を提示層の `AnnotationPanelAppearance.ResolvePanelSize` へ集約しました**（4 つの UI 版が余白と枠を足す計算を書き写していました）。 **MewUI / WinUI 3 でも高さの固定値が効く**ため、実測値の揺れでバーが注釈に重なることがなくなります（AvaloniaUI と同じ見た目）。
- **注釈パネルを画面の作業領域へ収める計算を 4 つの UI 版で共有しました**。 同じ規則を各 UI が `Math.Clamp` で書き写していたため、`AnnotationPanelPlacement.Clamp` へ集約しました。
- **WinUI 3 の注釈の色の整形とテンキー 5 の判定を単一所有へ揃えました**（色は `DrawingColorExtensions.ToHexText`、キーは名前付きの定数を使います）。
- **4 つの UI 版で本文編集の挙動を揃えました**。 入力を受け付けない設定では編集を始めない・IME の変換候補の位置を変換中の文字列の末尾にする（MewUI / WinUI 3）・選択が変わったら外観パネルを閉じる（AvaloniaUI / MewUI）・IME の確定文字列の改行を揃える（WinUI 3）・キャレットの点滅の間隔を共有する（WinForms）。
- **本文の選択の変更がログと購読者へ届くようにしました**（本文コントロールの入力による変更が `Trace` の記録と `TextSelectionChanged` の対象外でした）。
- **コアの色からブラシへの変換を各 UI の Interop のキャッシュへ揃えました**（AvaloniaUI / WinUI 3 の注釈パネルが独自にブラシを作っていました）。
- **AvaloniaUI の注釈パネルの矩形変換を Interop の拡張メソッドへ揃えました**（同じ変換の写しを持っていました）。

- **WinUI 3 のサンプルが起動直後に `0xC000027B`（`Element is already the child of another element`）で落ちる不具合を修正しました**。 サンプル共通のヘルパーがウィンドウを先に作り、その `Content` を別のウィンドウへ移していました。 ヘルパーは中身の組み立て（`CreateContent`）だけを行い、各サンプルが自分のウィンドウの `Content` へ 1 度だけ設定します（ウィンドウを組み立てるヘルパーは置きません）。
- **MewUI の色選択で、ColorPicker のタブを押すと一覧が閉じて操作できなくなる不具合を修正しました**。 MewUI の `ColorPicker` は中身をポップアップへ埋め込めないため、タブを選んでも一覧は代表色のままにし、一覧を閉じてからピッカーのドロップダウンを開きます。 ピッカーを閉じると代表色のタブで一覧を開き直すため、**代表色はいつでも選べます**。
- **WinUI 3 の色選択で、ColorPicker のタブの中身が見切れる不具合を修正しました**。 ピッカーの幅を実測値の 312 DIP にし、操作ボタンは幅ではなく最小幅（70 DIP）にしました（「キャンセル」の文字が切れていました）。
- **AvaloniaUI の色選択で、ColorPicker のタブの中身が見切れる不具合を修正しました**。 カラーピッカーの幅を一覧の幅へ収め、成分の入力欄とスライダーが切れないようにしました。
- **色の入力欄の表記を「常に 8 桁のカラーコード」にしました**（`ColorString.Format`。 3 つの UI 版の色選択すべてに効きます）。 色名の無い色を 6 桁の `#RRGGBB` + `+{n}%` で表していたため、**色名の有無で桁数と形が変わり**、不透明度が読み取れない表記も生まれていました。 色名が無い色は `#AARRGGBB`、色名がある色は「色名 + 不透明度」で表します。
- **AvaloniaUI の色選択で、タブの題名が見切れる不具合を修正しました**。 タブの行の幅を固定値（1 タブ 112 DIP）で見積もっていたため、長い題名（「ColorPicker」）が省略記号で切られていました。 題名の実寸から幅を求めます。
- **一覧（ポップアップ）の中身へ余白（左右 10・上下 6 DIP）を与えました**。 ■ やスライダーが枠線に接して見えていたためです。
- **注釈の本文の編集中に、本文が二重に描かれる不具合を修正しました**（MewUI / WinUI 3）。 注釈のレイヤーと本文コントロールの両方が本文を描いていたため、IME の変換中の文字列の分だけ後ろの文字が押し出され、既存の文字と重なって見えていました。 本文コントロールを重ねている間はレイヤーが本文を描きません。
- **WinUI 3 の書式付き文字列で、日本語入力（IME）の変換が始まらない不具合を修正しました**。 再描画が子要素をすべて消していたため、IME の受け口（不可視の入力欄）が画面の木から外れてフォーカスを失っていました。 描画の要素だけを消して受け口を残し、押下とホストからのフォーカスも受け口へ渡します（あわせて `HasInputFocus` を追加し、ホストがフォーカスを戻すかの判断に使えるようにしました）。
- **WinUI 3 の書式付き文字列で、`Control` + `A`・矢印キー・`Backspace` が本文へ届かない不具合を修正しました**。 IME の受け口の入力欄がこれらのキーを自分で処理して「処理済み」にするため、通常のキー購読では本文へ届かず、全選択やキャレットの移動ができませんでした。
- **WinUI 3 の書式付き文字列で、1 回打つと 2 文字入る不具合を修正しました**。 文字入力の通知が受け口から親へ伝播するため、受け口と本文コントロールの両方が同じ文字を本文へ入れていました。 伝播した文字は扱いません。
- **WinForms の注釈で、ドラッグ中の矢印キー（nudge）が効かない不具合を修正しました**。 WinForms は矢印キーをダイアログ キーとして扱うため `OnKeyDown` が呼ばれず、1 画素も動きませんでした（`IsInputKey` を上書きし、編集中以外は本文の入力として受け取ります）。
- **MewUI の注釈で、本文を押してもキャレットが動かず、キー入力が不安定になる不具合を修正しました**。 本文コントロールが常にヒット テストの対象外になっていたため、押下が本文へ届いていませんでした（編集中だけ受け取ります）。
- **WinForms の注釈で、外観パネルが 2×2 へ潰れる・色の一覧を開くとパネルが閉じる不具合を修正しました**。 パネルの大きさを中身に合わせて確定し（潰れを解消）、前面にある自分のポップアップへフォーカスが移っただけでは閉じないようにしました。
- **ColumnPacking の生成のログのレベルを `Debug` へ直しました**（AvaloniaUI / MewUI / WinUI 3）。 「ファサードを作成しました」を `Information` で出していたため、アプリの起動のたびに利用者のログへ生成の行が出ていました（[`.github/ログ規約.md`](.github/ログ規約.md) §2 は生成を `Debug` と定めています）。 **`Information` 以上で定義すると `verify.ps1` が不合格にします**。

## 0.8.8（2026-11-19）

### 修正

- **MewUI の色選択で、一覧（代表色パレット）の下地が透明だった不具合を修正しました**。 ポップアップの中身へ**テーマの面の色と枠線**を与え、■ の間から背後の画面が透けないようにしました（AvaloniaUI のフライアウトと同じ見え方）。
- **MewUI の色選択の入力欄の最小幅を 40 DIP へ下げました**。 書式バーのように狭い欄へ置くとき、最小幅 120 DIP が効いて指定した幅より広がっていました。

## 0.8.7（2026-11-18）

### 修正

- **タブが多いとフライアウトに横スクロール バーが出る不具合を修正しました**（AvaloniaUI）。 一覧の中身の幅が**確定していなかった**ため、フライアウトの外側の `ScrollViewer` が内容を横方向に無限幅で測り、タブの行が自然幅まで広がっていました（5 つのタブで 576 DIP）。 中身へ確定した幅を与え、その上限は**テーマの資源から実行時に求める**（`FlyoutThemeMaxWidth` − 左右の余白 − 枠線）ようにしました。 **幅は固定せず**、カスタム タブの数・題名・一覧の内容に追随します（上限を超える分はタブの幅が詰まります）。 ■ の格子も指定した列数が上限を超えるときは収まる列数へ詰めます。 これにより**カスタム タブの構成に関わらずフライアウト自身は横スクロールしません**。

## 0.8.6（2026-11-17）

### 修正

- **タブが多いとフライアウトに横スクロール バーが出る不具合を修正しました**（3 UI）。 タブの幅を固定していたため、5 つ並べると端数と余白でフライアウトの幅を超え、横スクロールが出ていました。 **タブの行を均等な列へ並べ**、幅は列に決めさせるようにしました（タブが増えても横スクロールは出ません。 文言は詰めた幅で省略記号に切ります）。
- **カラーピッカーのタブの選択を覚えるようにしました**（AvaloniaUI）。 フライアウトのタブと同じく、カラーピッカー自身のタブ（スペクトル / パレット / 成分）も前回の位置から開きます（コントロール単位の記憶で、永続化はしません）。 MewUI / WinUI 3 のカラーピッカーはタブを持たない構成のため対象外です。

## 0.8.5（2026-11-17）

### 変更（互換性のない変更）

- **カスタム タブの並べ方を「列数」で指定するようにしました**（3 UI 共通）。 `ColorSelectorTabLayout`（`List` / `Grid`）を削除し、`ColorSelectorCustomTab.Columns`（`int`）に置き換えました。
  - `0` は**色名付きの一覧**（スクロールする）、`1` 以上は **■ だけをその列数で並べる格子**です（名前はツールチップ）。 6 列に固定されていたため、40 色を 8 列 × 5 行に並べるといった指定ができませんでした。
  - 例: `new ColorSelectorCustomTab("代表色パレット", colors, 8)` / `new ColorSelectorCustomTab("代表色", colors)`（一覧）

## 0.8.4（2026-11-17）

### 修正

- **タブの文言が途中で切れる不具合を修正しました**（3 UI）。 タブが多いと幅を詰めるため、「ColorPicker」が「ColorPicke」のように切れていました。 文言の文字サイズと余白を詰め、入りきらないときは**省略記号**（…）で切るようにしました。

## 0.8.3（2026-11-17）

### 修正

- **ColorSelector の一覧のスクロール バーがフライアウトの途中に出る不具合を修正しました**（AvaloniaUI / MewUI / WinUI 3 の 3 UI）。 タブの行が一覧の内容より広いとき、フライアウトだけがタブの行の幅になり、一覧（とスクロール バー）が途中で切れていました。 **一覧をフライアウトの幅いっぱい**に置くようにし、**スクロール バーが右端**に出ます。
- **タブが多いときに右端のタブが欠ける不具合を修正しました**（3 UI）。 4 つ以上のタブでフライアウトの既定の最大幅を超えていたため、**タブの幅を詰めて収める**ようにしました。

## 0.8.2（2026-11-17）

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **利用できないエンジンを理由つきで Information へ記録するようにしました**。 画像認識のエンジンは環境によって必要なファイル（`oneocr.dll`・RapidOCR のモデルと `onnxruntime.dll`）が無いことがあり、その場合は**次のエンジンへ自動で切り替わります**（処理は失敗しません）。 記録は「エンジンを利用できません (engine=…, reason=… 必要なファイルがありません（ch_PP-OCRv5_det_mobile.onnx, …）)」の形で **1 回だけ**出し、`RefreshAvailability`（Snipping Tool の導入・モデルの取得の後）で測り直すと再び出します。 `TextRecognitionAvailability.UnavailableReason` に理由を持たせました。

- **ColorSelector の入力欄を「■ + 色名」で表示するようにしました**（AvaloniaUI / MewUI / WinUI 3 の 3 UI）。 現在色の四角を入力欄の左に重ね、文字はその右から始めます（標準の入力欄は文字しか出せないため、四角を重ねて表します）。 無効な入力の間は四角を隠します。
- **`ColorApplied` イベントを追加しました**（3 UI 共通）。 一覧・カラーピッカーで色を確定するたびに発生します。 **同じ色を選び直したときも発生**するため、`SelectedColor` の変更（同じ値では通知されない）だけでは足りない用途（文字単位で色が混ざった範囲を一律にそろえる等）に使えます。 入力欄へ打ち込んだ場合は発生しません。

### 修正

- **ColorSelector の入力欄の文字が上へ寄っていたのを直しました**（3 UI 共通）。 文字を上下の中央にそろえ、四角と高さがそろって見えるようにしました。

## 0.8.1（2026-11-17）

### 修正

- **ColorSelector の一覧が開かない不具合を修正しました**（AvaloniaUI / MewUI / WinUI 3 の 3 UI）。 展開ボタンを押しても一覧が出ない（標準の一覧を開いてから閉じる方式が開閉の往復になっていた）ため、**展開ボタンの押下を自前で受け、標準の一覧を開かせない**方式に変えました。 キーボードの `Alt+↓` / `F4` でも開きます。
- **開いていないタブの中身を作らないようにしました**。 カスタム / テーマカラー / 色名 / ColorPicker のうち、開いたタブだけを生成します（カラーピッカーを開いていないのに「色の選択を開きました」が記録されていました）。

## 0.8.0（2026-11-17）

### 変更（互換性のない変更）

- **ColorSelector の見た目を標準のコンボボックスへ置き換えました**（AvaloniaUI / MewUI / WinUI 3 の 3 UI で共通）。 自前の枠・▼・… のボタンを作るのをやめ、**コンボボックスをそのまま使います**（展開ボタンを押すと標準の一覧の代わりにタブ付きのフライアウトが出ます）。
- **`ShowListButton` / `ShowPickerButton` を削除しました**。 代わりに **`ShowCustomTab` / `ShowPickerTab`** を使ってください（`ShowThemeColorTab` / `ShowNamedColorTab` は残ります）。
- **カラーピッカーは「ColorPicker」タブ**になりました（別のフライアウトを重ねず、一覧の中へ直接表示します）。

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **利用できないエンジンを理由つきで Information へ記録するようにしました**。 画像認識のエンジンは環境によって必要なファイル（`oneocr.dll`・RapidOCR のモデルと `onnxruntime.dll`）が無いことがあり、その場合は**次のエンジンへ自動で切り替わります**（処理は失敗しません）。 記録は「エンジンを利用できません (engine=…, reason=… 必要なファイルがありません（ch_PP-OCRv5_det_mobile.onnx, …）)」の形で **1 回だけ**出し、`RefreshAvailability`（Snipping Tool の導入・モデルの取得の後）で測り直すと再び出します。 `TextRecognitionAvailability.UnavailableReason` に理由を持たせました。

- **一覧のタブ**は「カスタム → テーマカラー → 色名 → ColorPicker」の順です（`ShowCustomTab` / `ShowThemeColorTab` / `ShowNamedColorTab` / `ShowPickerTab` で表示を選べます）。
- **カスタム タブの並べ方**を選べるようにしました（`ColorSelectorCustomTab.Layout`。 `List` = 色名付きの一覧 / `Grid` = 色の四角だけを **6 列**に並べる。 16 色なら 3 行に収まり、スクロールせずに選べます）。
- **カスタム タブの色名を入力欄へ表示**するようにしました（選んだ色がカスタム タブの色と一致したとき。 色コードを見比べなくても意図した色か分かります）。

## 0.7.9（2026-11-16）

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **利用できないエンジンを理由つきで Information へ記録するようにしました**。 画像認識のエンジンは環境によって必要なファイル（`oneocr.dll`・RapidOCR のモデルと `onnxruntime.dll`）が無いことがあり、その場合は**次のエンジンへ自動で切り替わります**（処理は失敗しません）。 記録は「エンジンを利用できません (engine=…, reason=… 必要なファイルがありません（ch_PP-OCRv5_det_mobile.onnx, …）)」の形で **1 回だけ**出し、`RefreshAvailability`（Snipping Tool の導入・モデルの取得の後）で測り直すと再び出します。 `TextRecognitionAvailability.UnavailableReason` に理由を持たせました。

- **ColorSelector に表示とタブの構成を選ぶ設定を追加しました**（AvaloniaUI / MewUI / WinUI 3 の 3 UI で共通）。
  - **一覧ボタン（▼）とカラーピッカー ボタン（…）の表示切替**（`ShowListButton` / `ShowPickerButton`。 既定はどちらも表示。 隠すときは隣の区切りの線も一緒に隠れます）。 狭い場所では入力欄とスウォッチだけを見せられます。
  - **既存タブの表示切替**（`ShowThemeColorTab` / `ShowNamedColorTab`。 既定はどちらも表示）。
  - **カスタム タブの追加**（`CustomTabs`。 題名と「色名 + 色コード」の並びを指定。 複数可。 中身が空のタブは表示しません）。
  - **タブが 1 つだけのときの題名の表示切替**（`ShowTabTitles`。 2 つ以上あるときは切り替えに必要なので常に表示します）。

### 変更

- **一覧（▼）を開いても ColorSelector の幅が変わらないようにしました**。 従来は内容が枠より広いとコントロールの最小幅を広げていたため、開閉のたびに周りのレイアウトが動いていました。 一覧（ポップアップ）だけを内容に合わせて広げます。

## 0.7.8（2026-11-16）

### 変更

- **ログのレベルを見直し、`Information` が操作の記録だけになるようにしました**（アプリのログで `[INF]` が埋まらず、既定の絞り込みでも必要な記録が残ります）。
  - **提示層の生成（`[Loupe]` / `[Marquee]` / `[Thumbnail] 提示層を作成しました`）を `Debug` にしました**（画面・撮影のたびに作られるため）。 ファサードの生成（`… ファサードを作成しました`）は `Information` のままです。
  - **サムネイル一覧の画像の差し替え（`設定: Image[0] …`）と画像の幅（`設定: ImageWidth …`）を `Trace` にしました**（一覧を表示するたびに項目数分・ページを開くたびに設定されるため）。 項目数の増減は `Information` のままです。
- 規則（[`.github/ログ規約.md`](.github/ログ規約.md) §2・§6）を、上記の判断に合わせて「表示のたびに作られるものの生成は `Debug`」「項目ごとに繰り返される設定の変更は `Trace`」と明記しました。

## 0.7.7（2026-11-15）

### 変更

- **利用者に見える動作の変化はありません**（文書・コメントと実装の食い違いの修正のみ）。
- **17763 で使う Windows API と、射影に無い API を扱う手段をビルド設定規約へ一覧で整理しました**（`ApiInformation` による実在確認・内部インターフェースの IID 問い合わせ・ABI の数値比較）。 17763 以下の API を一覧へ載せない基準も明記し、利用者が「どの環境でどの機能が使えるか」を文書から辿れるようにしました。
- **`EsUtil.Platform.Core` のシステム仕様書にあった、実装と食い違う記述（存在しないソースファイル名と、使っていない COM 宣言の方式）を実装どおりに直しました**。
- **撮影のカーソル・枠の説明を現仕様へ直しました**（ビルド 19041 / 22000 以降は内部インターフェース経由で設定できる）。
- **仕様書から経緯と陳腐化する値を取り除きました**（所要・件数・カバレッジ・実測日付の見出しなど）。 現在の仕様だけを読みます。
- コード コメントから最適化の手法の記述を削除し、定数 `StackAllocThreshold` の名前を命名規約に揃えました。

## 0.7.6（2026-11-15）

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **利用できないエンジンを理由つきで Information へ記録するようにしました**。 画像認識のエンジンは環境によって必要なファイル（`oneocr.dll`・RapidOCR のモデルと `onnxruntime.dll`）が無いことがあり、その場合は**次のエンジンへ自動で切り替わります**（処理は失敗しません）。 記録は「エンジンを利用できません (engine=…, reason=… 必要なファイルがありません（ch_PP-OCRv5_det_mobile.onnx, …）)」の形で **1 回だけ**出し、`RefreshAvailability`（Snipping Tool の導入・モデルの取得の後）で測り直すと再び出します。 `TextRecognitionAvailability.UnavailableReason` に理由を持たせました。

- **Windows.Graphics.Capture の撮影で、カーソルを含めるかと枠を消すかを設定できるようになりました**（Windows 10 バージョン 2004（ビルド 19041）以降 / Windows 11（ビルド 22000）以降。 判定は `WindowsGraphicsCaptureSupport.IsCursorCaptureSupported` / `IsBorderControlSupported`）。 これらの API は**パッケージの射影（17763）にメンバーが無い**ため、内部インターフェース（`IGraphicsCaptureSession2` / `IGraphicsCaptureSession3`）を COM の IID で問い合わせて設定します。 **パッケージの対象フレームワークは 17763 のまま**で、利用側のプロジェクトも上げる必要はありません。

### 変更

- **カーソルを写さない設定でも、設定できる環境では WGC を使うようになりました**（これまでは常に GDI へ委譲していました）。 設定できない環境（ビルド 19041 未満）では従来どおり GDI です。 枠を消す設定は、設定できる環境では枠を消し、できない環境では枠を描いたまま撮影します。

## 0.7.5（2026-11-15）

### 変更

- **仮想スクリーンの取得を、モニター単位の撮影と 1 枚への合成に変えました**（GDI / Windows.Graphics.Capture の共通手順）。 これまで `CaptureVirtualScreen` は GDI が 1 回の `BitBlt` で全モニターを撮り、WGC はモニターを跨ぐ領域を撮れないため常に GDI でしたが、**モニターごとに `CaptureArea` で撮って貼り付ける**ため、**撮影方式に WGC を選ぶと画面全体の取得にも WGC が効きます**（カーソルを写さない設定は従来どおり GDI）。 モニターが矩形状に並んでいない場合、モニターの無い領域は透明のままになります。 モニターの列挙は `Native.Win.WinVirtualScreen.Monitors` が単一所有します。

## 0.7.4（2026-11-15）

### 修正

- **Windows.Graphics.Capture で撮影できず、毎回 GDI へ委譲していたのを直しました**。 撮影項目の作成と撮影フレームの表面の読み出しで、ネイティブの内部インターフェース（`IGraphicsCaptureItemInterop` / `IDirect3DDxgiInterfaceAccess`）を正しく問い合わせるようにしました。 これまで WGC を選んでも結果は GDI の画像でしたが、**隠れた領域も写る WGC の利点が実際に使えます**（`WinGraphicsCaptureService.FallbackCount` が増えません）。

### 変更

- **枠を消す設定は、WGC を選んだ場合に撮影の方式を変えなくなりました**。 本ビルドは枠を消せないため、これまでは枠を消す設定で GDI へ委譲していましたが、**枠が写るだけで撮影は成立する**ため WGC のまま撮ります（枠を避けたい場合は GDI を選びます）。 **カーソルを写さない設定**はこれまでどおり GDI へ委譲します（GDI はカーソルを合成しません）。

## 0.7.3（2026-11-15）

### 修正

- **Windows App Runtime のアーキテクチャ判定で `X86OnArm64` の値を誤っていたのを直しました**（正しくは 14。 13 で比べていたため、ARM64 上の x86 プロセスで x86-on-arm64 のランタイム パッケージを見落としていました）。 対象フレームワーク 17763 の射影に `ProcessorArchitecture.Arm64` / `X86OnArm64` が無いため、ABI の値で比較しています。

### 変更

- **ドキュメントの OS 下限を、版名とビルド番号の両方で書くようにしました**（例: `Windows 10 バージョン 1809（ビルド 17763）以降`。 バッジも `Platform-Windows 10 (1809, 17763)+`）。 片方だけでは、読む人が自分の環境かを判断できないためです。 規則は [`.github/ドキュメント規約.md`](.github/ドキュメント規約.md) §3.4 が持ちます。

## 0.7.2（2026-11-15）

### 変更（破壊的）

- **実行に必要な Windows の下限を **ビルド 17763（Windows 10 バージョン 1809 / Windows Server 2019）** へ下げ、すべてのプロジェクトの対象フレームワークを `net10.0-windows10.0.17763.0` に統一しました**（下限は対象フレームワークが持ちます）。 利用側のプロジェクトも `net10.0-windows10.0.17763.0` 以上が必要です。

### 変更

- **Windows.Graphics.Capture のカーソルと枠は、本ビルドからは設定できません**（17763 の射影に `IsCursorCaptureEnabled` と `IsBorderRequired` が無いため）。 **カーソルを写さない設定を要求されたときは GDI へ委譲**し、**枠は消さず** OS の既定のままにします。 `WindowsGraphicsCaptureSupport.IsCursorCaptureSupported` と `IsBorderControlSupported` は常に `false` を返します。
- **WinUI 3 のキー数は 170 になりました**（17763 の射影。 `ImeOn` / `ImeOff` を含まない）。
- `ProcessorArchitecture.Arm64` / `X86OnArm64` は 17763 の射影に無いため、ABI の値で比較するようにしました。

## 0.7.1（2026-11-15）

### 修正

- **Marquee の公開イベント名を `CancelRequested` に戻しました**（0.7.0 では 4 UI 版とも日本語の識別子になっていました。 ログの出力文言は日本語のままです）。 併せて `MarqueeNoticeKind` のメンバー名とログ定義のメソッド名も英語へ戻しました。 **利用側のコードはイベント名 `CancelRequested` を使ってください**。 再発防止のため、検証（`verifyDocs.ps1`）へ**識別子に非 ASCII 文字を含めない**検査を追加しました。

## 0.7.0（2026-11-14）

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **利用できないエンジンを理由つきで Information へ記録するようにしました**。 画像認識のエンジンは環境によって必要なファイル（`oneocr.dll`・RapidOCR のモデルと `onnxruntime.dll`）が無いことがあり、その場合は**次のエンジンへ自動で切り替わります**（処理は失敗しません）。 記録は「エンジンを利用できません (engine=…, reason=… 必要なファイルがありません（ch_PP-OCRv5_det_mobile.onnx, …）)」の形で **1 回だけ**出し、`RefreshAvailability`（Snipping Tool の導入・モデルの取得の後）で測り直すと再び出します。 `TextRecognitionAvailability.UnavailableReason` に理由を持たせました。

- **Windows.Graphics.Capture で撮影できるようにしました**（`CaptureMethod` で GDI と切り替え。 既定は GDI。 使えない環境は自動で GDI へ退避し、`WindowsGraphicsCaptureSupport` が実行中の環境で使えるかを返します。 カーソル制御は 1903 以降、枠の制御は Windows 11 以降でのみ有効です）。

### 変更

- **実行に必要な Windows の下限を **ビルド 20348（Windows Server 2022 / Windows 11）** へ上げ、すべてのプロジェクトの対象フレームワークを `net10.0-windows10.0.20348.0` に統一しました**（下限は対象フレームワークが持ちます。 `<SupportedOSPlatformVersion>` は削除しました）。 **Windows 10 は対象外**になります（クライアントの最新ビルド 19045 が下限に届きません）。 対象フレームワークが 20348 になるため、**利用側のプロジェクトも `net10.0-windows10.0.20348.0` 以上が必要**です。
- **Windows.Graphics.Capture のカーソルと枠を、型付きのプロパティで設定するようにしました**（対象フレームワークが 20348 になり、射影に `IsCursorCaptureEnabled` と `IsBorderRequired` が含まれるため。 古い OS で実行された場合に備え、実在は `ApiInformation` で確かめます）。
- **WinUI 3 層が要求する Windows App SDK のサポート下限を 2.0.1 にしました**（`Directory.Packages.props` の `Microsoft.WindowsAppSDK` を 2.6.5 から 2.0.1 へ下げました）。 2.0.1 でビルド・テスト・Native AOT 発行が通ることを確認しています。 **本リポジトリが必要とするランタイムの版は、参照しているパッケージの版（2.0.1）になります**（`WindowsAppRuntimeInventory.RequiredVersion`）。 2.0.1 より新しい Windows App SDK でビルドするアプリは `WindowsAppRuntimeBootstrapOptions.RequiredVersion` の指定が必須です（従来どおり）。
- **ログの文言を日本語に統一しました**（各 `<対象>LogMessage` の英語の定型文を日本語へ。 ログのレベル・出力書式・項目の並びは変わりません。 ログを読む人が英語の語彙を知らなくても追えるようにするため）。

## 0.6.5（2026-11-13）

### 変更

- 依存パッケージを最新化しました（Avalonia 12.1.6・Microsoft.WindowsAppSDK 2.6.5・Meziantou.Analyzer・Microsoft.NET.Test.Sdk・Microsoft.Windows.CsWin32 ほか）。 API と動作は変わりません。
- **`Microsoft.Extensions.*` と `System.Drawing.Common` は 10.0.0 のままにしています**。 11.0.0 は `net10.0` のアセンブリを含み .NET 10 でも動作しますが、**nuspec の依存下限が 11.0.0 になり、.NET 10 の利用者へ 11.0.0 を強制**します（10.0.x を固定している利用者は `NU1605` になります）。 本リポジトリは `net10.0-windows10.0.17763.0` を対象にしているため、**公開パッケージの依存下限を 10.0.0** にし、動作に必要な最小の版に留めます（規則は [`.github/ビルド設定規約.md`](.github/ビルド設定規約.md) §8。 対象フレームワークと下限は [`README.md`](README.md) §5.1）。 上位の版を参照するアプリは、NuGet の統合によりその版で動作します（実測 2026-11-13: `.NET 10` / `.NET 11` の両ランタイムで動作）。

## 0.6.4（2026-11-13）

### 変更

- **ビルド環境を .NET 11 SDK にしました**（`global.json`。 パッケージが対象とするフレームワークは `net10.0-windows10.0.17763.0` のまま）。 配布物と利用者の環境は変わりません。 ランナー イメージに .NET 11 SDK が含まれないため、CI は `actions/setup-dotnet` で導入します。
- **.NET 11 SDK の新しい解析規則に追随しました**（待機タイマーの停止・ジェネリック版の利用・WinRT 向けコレクション式の具体型）。 API と動作は変わりません。

## 0.6.3（2026-11-13）

### 修正

- **保存できる形式の一覧を作るとき、エンコーダーが要求する画素形式を先に問い合わせるようにしました**。 従来は通常の画素（BGRA8888）で先に試していたため、**パレットを必須とするエンコーダーが必ず `NotSupportedException` を投げ、捕捉して捨てる例外が 1 プロセスに 1 回発生**していました（デバッガーはこれを「例外がスローされました」として表示するため、利用側のアプリの不具合に見えます。実測: `CanEncode` の試し書きで発生し、保存自体は成功する）。 問い合わせ（`IWICBitmapFrameEncode::SetPixelFormat` が返す形式）で判定するため、**形式ごとの対応を固定の一覧で持ちません**（OS とコーデック拡張で変わるため）。 形式の一覧（`EsReadOnlyBitmap.SupportedFileExtensions`）の内容は変わりません。

## 0.6.2（2026-11-10）

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **利用できないエンジンを理由つきで Information へ記録するようにしました**。 画像認識のエンジンは環境によって必要なファイル（`oneocr.dll`・RapidOCR のモデルと `onnxruntime.dll`）が無いことがあり、その場合は**次のエンジンへ自動で切り替わります**（処理は失敗しません）。 記録は「エンジンを利用できません (engine=…, reason=… 必要なファイルがありません（ch_PP-OCRv5_det_mobile.onnx, …）)」の形で **1 回だけ**出し、`RefreshAvailability`（Snipping Tool の導入・モデルの取得の後）で測り直すと再び出します。 `TextRecognitionAvailability.UnavailableReason` に理由を持たせました。

- **`WindowsAppRuntimeBootstrap.IsRequiredVersionSpecified`**: アプリが `RequiredVersion` を指定したかを返します。 **未指定は本アセンブリの下限へフォールバック**するため、アプリはこれで検出して `[WRN]` を記録できます（ライブラリはロガーを持たないため、記録はアプリが行います）。
- **`WindowsAppRuntimeInventory.TryGetLoadedVersion`**: このプロセスが**実際に読み込んでいる**ランタイムの版を返します（読み込まれた `Microsoft.UI.Xaml.dll` のパスから解決）。 `GetInstalledVersions`（インストール済みの一覧）とは別であり、**両者が要求版と食い違うと描画の不具合になる**ため、アプリは環境ログへ出します。

### 変更

- **インストーラーの取得先を `<major.minor>/latest/` にしました**（従来は要求版を URL へ固定）。 版を固定すると、その版の配布が終わったときに導入できなくなります（実測 2026-11-10: `2.6/latest/…` は `2.6/2.6.5/…` と同一のファイルへ解決）。 系統（`major.minor`）は要求する版から決めるため、要求と食い違う系統は導入しません。 特定の版を入れたい場合は `WindowsAppRuntimeBootstrapOptions.InstallerSource` で差し替えてください。

## 0.6.1（2026-11-10）

### 修正

- **`WindowsAppRuntimeBootstrap` が要求するランタイムの版を、利用側のアプリが指定できるようにしました**（`WindowsAppRuntimeBootstrapOptions.RequiredVersion` / `WindowsAppRuntimeBootstrap.GetRequiredVersion`）。 本アセンブリへ焼き込まれた版（ビルドに使った `Microsoft.WindowsAppSDK`）だけを使っていたため、**アプリが本アセンブリより新しい `Microsoft.WindowsAppSDK` でビルドすると、アプリのマネージド アセンブリより古いネイティブ ランタイムで初期化が成功**していました（実測 2026-11-10: 2.6.5 でビルドしたアプリが 2.6.4 のランタイムで初期化を通り、レイアウト・画像・アイコン フォントは正常なまま**本文のグリフだけが描かれない**）。 指定した版と本アセンブリの下限のうち**高い方**を、Bootstrapper の最小版・インストーラーの取得先・案内 UI の表示へ一貫して使います（版数が違うこと自体は問題ではなく、契約は「アプリの要求版 ≧ 本アセンブリの下限」です）。

## 0.6.0（2026-11-07）

### 破壊的な変更

- **すべてのパッケージの動作 OS を Windows に限定しました**。 対象フレームワークを `net10.0-windows10.0.17763.0`（WinUI 3 層は `net10.0-windows10.0.22621.0`）にし、`[SupportedOSPlatform]` を外しました。 利用側のプロジェクトも Windows 向けの対象フレームワークにしてください（`net10.0` からは参照できません）。
- **`MarqueePresenter` / `MarqueeCore` から `cursor` 引数を削除しました**。 カーソル操作は効果（`IMarqueeEffects` の `TryMoveCursor` / `ShowCursor`）越しに要求します（UI 層のコントロールのコンストラクターは `ICursorService` を受け取る形のままです）。 `TryMoveCursor` の戻り値は `bool?` で、**カーソルを操作しない実装は `null`**（未対応。 移動の失敗 `false` と区別します）。

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **利用できないエンジンを理由つきで Information へ記録するようにしました**。 画像認識のエンジンは環境によって必要なファイル（`oneocr.dll`・RapidOCR のモデルと `onnxruntime.dll`）が無いことがあり、その場合は**次のエンジンへ自動で切り替わります**（処理は失敗しません）。 記録は「エンジンを利用できません (engine=…, reason=… 必要なファイルがありません（ch_PP-OCRv5_det_mobile.onnx, …）)」の形で **1 回だけ**出し、`RefreshAvailability`（Snipping Tool の導入・モデルの取得の後）で測り直すと再び出します。 `TextRecognitionAvailability.UnavailableReason` に理由を持たせました。

- **`EsUtil.Platform.Core` に OS 機能を追加しました**（いずれも Windows 専用。 本リポジトリ内に利用者が居ない機能も、利用側のアプリで必要になるため公開します）。
  - `Native.IDialogService` / `Native.Win.WinDialogService`（タスク ダイアログとメッセージ ボックスを 1 つの入口にまとめた抽象） / `Native.Win.WinTaskDialog`（ComCtl32 v6 のタスク ダイアログ。 使えない環境では `false` を返す）/ `Native.EsDialogButton`
  - `Native.Win.WinMessageBox.ShowYesNoCancel`（3 択の確認）/ `Native.EsDialogResult`
  - `Native.Win.WinProcessDpi`（UI フレームワークを持たないホスト向けの Per-Monitor V2 の設定）
  - `Native.IUserPreferenceService` / `Native.Win.WinUserPreferenceService`（ダブルクリックと見なす時間の照会）
  - `Native.IClipboardService` / `Native.Win.WinClipboard`（クリップボードの読み書き。 他のアプリが使用中の失敗をテストで再現できる）
  - `Native.IMonitorDpi` / `Native.Win.WinMonitorDpi`（モニターの実効 DPI の照会。 任意の倍率をテストで再現できる）
  - `Native.IWindowFrameMetrics` / `Native.Win.WinWindowFrame`（枠の太さの計測。 テーマ・DPI の差をテストで再現できる）
  - `WinWindowService.TryClientToScreen` / `TryScreenToClient`（`IWindowService` のメンバー。 クライアント座標 ⇔ 画面物理座標）

### 変更

- **UI 層から Win32 の直接呼び出しを無くしました**。 WinUI 3 の `MarqueeControl` と `OverlayWindowPlacer` は `IWindowService`（既定実装は `WinWindowService`）と `IWindowFrameMetrics`（既定実装は `WinWindowFrame`）を、案内 UI は `IDialogService`（既定実装は `WinDialogService`）を使います（WinUI 3 から CsWin32 への依存を削除しました）。
- **WIC の型がコアの公開面へ漏れないようにしました**。 `EsBitmapOperations` の縮小は `EsImageScalingMode` を受け取り、WIC の型は `WinWicImageCodec` の内側に閉じます。

## 0.5.3（2026-11-06）

### 変更

- **パッケージの内容に変更はありません**（`0.5.2` と同じ実装です）。 版だけが変わります。
  - CI とリリース規約を変更しました（配布物に含まれないため、パッケージ ID・公開 API・機能は `0.5.2` と同一です）。
  - **配布物（パッケージ）と SBOM を `build.yml` で作るようにしました**。 検証で作った Release ビルドの出力を `dotnet pack --no-build` で使い、`package` ジョブが集めてパッケージングの検証と SBOM の作成を行います（同じツリーを 2 回ビルドしていました）。
  - **`dry-run` は版・タグ・ブランチの検証だけを行います**（配布物は `build.yml` が作る）。 パッケージへ影響しない変更（文書・workflow・テストだけ）では配布物を作らず、そのツリーを公開するときだけ `release` が 1 回作ります。
  - **`Locks` は lock が変わりうるファイルを触った Pull Request でだけ実行します**（文書・コードだけの変更では起動しません）。
  - **Copilot のコード レビューは低価格モデルで行います**（費用を増やさないため）。

## 0.5.2（2026-11-05）

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **利用できないエンジンを理由つきで Information へ記録するようにしました**。 画像認識のエンジンは環境によって必要なファイル（`oneocr.dll`・RapidOCR のモデルと `onnxruntime.dll`）が無いことがあり、その場合は**次のエンジンへ自動で切り替わります**（処理は失敗しません）。 記録は「エンジンを利用できません (engine=…, reason=… 必要なファイルがありません（ch_PP-OCRv5_det_mobile.onnx, …）)」の形で **1 回だけ**出し、`RefreshAvailability`（Snipping Tool の導入・モデルの取得の後）で測り直すと再び出します。 `TextRecognitionAvailability.UnavailableReason` に理由を持たせました。

- **`EsUtil.Ui.WinUI3.Interop` に `Bootstrapping.WindowsAppRuntimeBootstrap` を追加しました**。 Windows App Runtime が無い PC でも起動できるよう、Bootstrapper API（`MddBootstrapInitialize2`）で初期化し、見つからない場合は公式インストーラーを取得して黙って導入します。 導入の方法は `WindowsAppRuntimeBootstrapOptions.InstallMode`（`Download`（既定）/ `BootstrapUi` / `None`）で選べます。 初期化に使う版は参照している `Microsoft.WindowsAppSDK` のパッケージが決めます（ライブラリ側に版を書きません）。 自己完結の配置と MSIX では初期化しません。
- **`EsUtil.Ui.WinUI3.Interop` に `Bootstrapping.WindowsAppRuntimeInventory` を追加しました**。 インストール済みの Windows App Runtime の版（`GetInstalledVersions`。 このプロセスのアーキテクチャのみ、新しい順）と、EsUtil の WinUI 3 版が必要とする版（`RequiredVersion`）を返し、`IsRequiredVersionInstalled` で導入の有無を判定します。 **利用者へ確認してから導入する**場合は、この判定が false のときだけ `TryInstall` / `TryInstallAsync` を呼びます（新しく公開しました）。

### 変更

- **`InstallMode.BootstrapUi` の案内を「3 択のダイアログ」にしました**（Windows App SDK の案内 UI は使いません）。 ダウンロード ページの URL とインストール済みの版を表示し、「自動インストールする」「ダウンロードページを表示する」「インストールせずにアプリを終了する」を選べます。 **本文の URL はクリックでも開けます**（ダイアログは閉じません）。 「ダウンロードページを表示する」はブラウザーでページを開いてから**もう一度案内を出します**。 案内は `WindowsAppRuntimeBootstrapOptions.Prompt` で差し替えられます（自前の UI を使う場合）。 タスク ダイアログを使えないアプリではメッセージ ボックスへ落ちます（`app.manifest` へ `Microsoft.Windows.Common-Controls` を宣言すると 3 択のダイアログになります。 WinUI 3 のサンプルは宣言済みです）。
- **WinUI 3 層は Windows App Runtime 2.6 以降を要求します**（`Microsoft.WindowsAppSDK` 2.6.4）。 自己完結の配置と MSIX は従来どおりです。
- **WinUI 3 の描画と画像の受け渡しを最適化しました**（高速化・省メモリ化）。
  - `BmpStreamBuilder.Write` を追加しました。 BMP をファイル全体の配列へ組み立てず、サーフェスのストリームへ直接書きます（4K の画像 1 枚あたり 33 MB の一時配列が 2 つ減ります）。
  - 図形の層と下地のブラシを、色ごとに使い回すようにしました（`SolidBrushCache`。 更新のたびに `SolidColorBrush` を作りません）。
  - ルーペの画素の切り出しで、等倍の行を 1 回の領域コピーで写すようにしました。
  - サムネイルのツールヒントを項目ごとに 1 つにし（子要素へ 3 重に持たせない）、表示中の画像のキャッシュに上限を設けました（画像を差し替えたときに古い画素が残りません）。
  - サムネイル一覧の計測で、行の高さの作業領域を毎回確保しないようにしました。

## 0.5.1（2026-11-03）

### 変更

- **パッケージの内容に変更はありません**（`0.5.0` と同じ実装です）。 版だけが変わります。
  - 0.5.0 の公開後に、リポジトリの CI とリリース規約（Pull Request での dry-run 自動実行、`packages.lock.json` の自動更新、lock を持つ対象を `src` だけに限定）を変更しました。 これらは配布物に含まれないため、パッケージ ID・公開 API・機能は 0.5.0 と同一です。

## 0.5.0（2026-11-03）

### 変更

- **すべてのパッケージの版を 1 つに統一しました**（0.5.0）。 これまでは 5 つの版グループ（`EsUtil` / `EsUtil.Ui.<UI>`）ごとに版を持てましたが、実際には常に同時に公開しており、タグと GitHub Release だけが 5 件ずつ増えていました。 版を 1 つにしたため、**すべてのパッケージが同じ版**になり、**タグ（`v0.5.0`）と GitHub Release も 1 件**になります（SBOM はソリューションごとの 5 ファイルをまとめて添付します）。
  - **パッケージ ID・公開 API・機能に変更はありません**（`0.4.0` と同じ実装です）。 版だけが変わります。
  - 利用者の操作は変わりません（`PackageReference` の版を `0.5.0` にするだけです）。

## 0.4.0（2026-11-02）

### 破壊的な変更（`EsUtil` の機能パッケージ）

- **3 つの提示層パッケージ（`EsUtil.Feature.Loupe.Presenter` / `EsUtil.Feature.Marquee.Presenter` / `EsUtil.Feature.Thumbnail.Presenter`）を、それぞれの `.Core` パッケージへ統合しました**。 コアと提示層は 1 つのアセンブリに置き、公開面は `src/` 直下（名前空間 `EsUtil.Feature.<機能>`）、層の内部手順はフォルダ（`src/Core/` / `src/Presenter/`）と名前空間で分けます（コアから提示層への参照は禁止のままです）。
  - 移行: `.Presenter` パッケージへの参照を `.Core` へ置き換えてください。 公開型の名前空間（`EsUtil.Feature.Loupe` 等）は変わりません。
  - ログ定義はアセンブリに 1 つ（`EsUtil.Feature.<機能>.Logging.<機能>LogMessage`）になりました。 接頭辞（`LogPrefix`）は 1 回の設定で Core / Presenter の両方へ効きます。
  - 描画計画の一部のコレクションを値型へ変えました（`LoupeCrosshairRects` / `MarqueeHandleRects` / `MarqueeLabelPlacements`）。 ホストが差し替える `BorderPixelRects` / `BorderDipRects` / `OuterMaskDipRects` は従来どおり `IReadOnlyList<EsRect>` です。

### 破壊的な変更（`EsUtil` / `EsUtil.Ui.<UI>` の Thumbnail 関連）

- **強調（ホバー・選択）の帯の色を提示層が持つのをやめました**。 明暗 2 つの固定色（`ThumbnailAppearance.HoverBackgroundLightArgb` / `HoverBackgroundDarkArgb` / `SelectionBackgroundLightArgb` / `SelectionBackgroundDarkArgb` と `HoverBackground(isDark)` / `SelectionBackground(isDark)`）を削除し、**描画計画は意味だけを持つ**ようにしました。
  - `ThumbnailDrawPlan.BackgroundArgb`（`uint`）→ **`Highlight`（`ThumbnailHighlightKind`）**。 帯の色は各 UI が自分のテーマから解決します（AvaloniaUI は実効の文字色と OS のアクセント色、WinUI 3 はテーマの文字色と `SystemAccentColor`、MewUI は `Palette.WindowText` / `Palette.Accent`、WinForms は `ForeColor` / `SystemColors.Highlight`）。
  - **`ThumbnailPresenter.ResolveDrawPlan` から `isDark` 引数を削除**しました。
  - 濃さは外観が持ちます（`ThumbnailAppearance.HoverHighlightOpacity` = 0.10 / `SelectionHighlightOpacity` = 0.20）。 色の合成は `ThumbnailAppearance.ResolveHighlightArgb(kind, textArgb, accentArgb)` が行います。
  - **移行**: `BackgroundArgb` を設定していた差し替え（`DrawPlanResolver`）は、`Highlight` を設定するか、帯の色を UI 側の外観（`Appearance`）で調整してください。 `HoverBackground*Argb` / `SelectionBackground*Argb` を使っていた場合は、`HoverHighlightOpacity` / `SelectionHighlightOpacity` へ置き換えてください。
- **Thumbnail の「現在項目」を削除しました**（`CurrentIndex` / `CurrentIndexChanged` / `Add` の `isCurrent` 引数 / `ThumbnailAppearance.BoldCurrentLabel` / `ThumbnailDrawPlan.IsCurrent` / `ThumbnailPresenter.ResolveDrawPlan` の `isCurrent` 引数）。 一覧の中で「画像を表示している項目」という第 2 の状態は、選択（`SelectedIndex`）と紛らわしく、太字の意味も二重でした。 **選択だけが強調の対象**になります（帯と `BoldSelectedLabel` の太字）。 移行: `control.CurrentIndex = i` は削除し、強調したい項目は `SelectedIndex = i` にしてください。
- **`ThumbnailAppearance.HideShadowWhenSelected` を削除しました**。 選択は帯と太字（`BoldSelectedLabel`）で十分に分かり、影を消すと項目が沈んで見えるためです。 影は選択中も描きます（`ShowShadow` で全体を止められます）。 設定していた場合は行を削除してください（影は選択しても消えなくなります）。

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **利用できないエンジンを理由つきで Information へ記録するようにしました**。 画像認識のエンジンは環境によって必要なファイル（`oneocr.dll`・RapidOCR のモデルと `onnxruntime.dll`）が無いことがあり、その場合は**次のエンジンへ自動で切り替わります**（処理は失敗しません）。 記録は「エンジンを利用できません (engine=…, reason=… 必要なファイルがありません（ch_PP-OCRv5_det_mobile.onnx, …）)」の形で **1 回だけ**出し、`RefreshAvailability`（Snipping Tool の導入・モデルの取得の後）で測り直すと再び出します。 `TextRecognitionAvailability.UnavailableReason` に理由を持たせました。

- **`ColorSelector` に `SelectedThemeColor` と `ThemeColorKeys` を追加しました**（AvaloniaUI / MewUI / WinUI 3）。 一覧で選んだテーマの色を**識別子（例: `背景`）で保持**し、`SelectedColor` をそのときのテーマの色へ解決し直します。 明暗の切替・アクセント色の変更に追随し、入力欄には `テーマ: 背景` と表示します（色名・カラーコードを選ぶと `null` に戻ります）。 利用側は本値を保存すればテーマに追随します（**利用側のアプリでも同じ公開 API で指定できます**。 `ThemeColorKeys` が設定できる識別子の一覧です）。
- **`ColorSelector`（AvaloniaUI / MewUI / WinUI 3）の一覧を「テーマカラー」と「色名」のタブに分けました**。 テーマの色が 26〜33 色あり、色名と同じ一覧へ混ぜると目的の色を探しにくいためです（▼ の上部で切り替えます。 前回のタブから開き、選べる色が無いタブは開きません。 タブ名は **テーマカラー / 色名**）。 **一覧の幅は枠（入力欄）の幅と揃えます**（内容のほうが広い場合は枠の最小幅を広げます。 長い名前も切れません）。 **`TryResolveThemeColor` を公開しました**（識別子から、そのときのテーマの色を解決する）。 並び順（`ColorSortMode`）はタブ「色名」の中だけで効きます。
- **`ColorSelector`（AvaloniaUI / MewUI / WinUI 3）の一覧の先頭に UI のテーマの色をすべて並べました**（共通の 20 色を同じ名前・同じ順で並べ、その UI にしか無い色を後ろへ足します。 AvaloniaUI 26 色 / MewUI 26 色 / WinUI 3 33 色）。 値はコアの色名の表ではなく**その UI のテーマから解決**するため、明暗の切替とアクセント色の変更に追随します（`ShowThemeColors` で無効化できます）。
- **`ThumbnailAppearance.BoldSelectedLabel` を追加しました**（既定 `true`）。 選択中の項目の名前を太字にします。 帯だけでは選択が弱いテーマがあるため、名前の太さでも示します（`false` で従来どおり帯だけになります）。
- **ホスト固有の付加情報を描く手段を 4 UI に揃えました**（Marquee）。 MewUI は `MarqueeRenderedEventArgs.DrawText`、WinUI 3 は `MarqueeRenderedEventArgs.AddText` を追加しました（AvaloniaUI は `Context`、WinForms は `Graphics` を従来どおり使えます）。 WinUI 3 だけ操作ガイドを出せなかった非対称を解消します。

### 変更

- **テーマの色に従うようにしました**: 帯の色を UI のテーマから解決するため、テーマの切替と利用者のアクセント色の変更に追随します（明暗で固定の 2 色を持つと、テーマの実際の値と一致しませんでした）。
- **`ColorSelector` の一覧を ▼ のボタンへ揃えて開くようにしました**（3 UI）。 一覧の左端を ▼ に揃えていたため、画面の右外へはみ出して押し戻され、▼ から離れた位置に開いていました（右端を揃えて左へ開きます）。
- **Thumbnail の影の色を 50% の灰色（`0xC0808080`）にしました**。 黒（`0x8A000000`）は暗色テーマの地色に埋もれて影が見えませんでした（実測 2026-11-02: コントラスト 1.05）。 灰色は地色へ合成されるため明暗で同じ程度になります（1.21 / 1.27）。
- **サンプルのログ レベルを修正しました**（Marquee 4 UI）。 ポインター移動のたびに届く「ルーペ位置」とスクロール位置、ドラッグ中の選択矩形（`SelectionChanged`）を `Trace` へ落とし、状態の変化（開始・確定可能・キャンセル・確定要求）を `Debug` にしました（`Information` 固定だったため、既定の表示レベルで高頻度の行が出ていました）。 画面の状態表示（`選択: …` / `追従位置: …`）は従来どおり常に見えます。
- **サンプルの「ハイライト切替」を「サンプル設定」から「プロパティ設定」へ移し、文言を「ハイライト矩形を設定/解除」にしました**（Marquee 4 UI）。 切り替えているのはコントロールのプロパティ（`HighlightSourceRect`）であり、メソッドの実行ではないためです（区分の分け方は [`開発手順.md`](.github/開発手順.md) が所有します）。
- **Thumbnail サンプルの「描画計画を差し替える」見本を、外観では表せない差分だけに絞りました**（4 UI）。 名前の色は外観（`HighlightedLabelArgb`）で表せるため見本から外し、ホバーも選択と同じ帯にする（`Highlight` の差し替え）だけを示します。
- **`ColorSelector.ShowThemeColors` を 3 UI で同じ形にしました**（MewUI と WinUI 3 にも公開し、取得または設定にしました。 既定は `true`）。
- **MewUI の `ColorSelector` の一覧の幅を内容に合わせました**。 一覧（`ListBox`）の既定の幅は内容と関係なく広く（行が 2 件でも 237.6 DIP、20 件では 457.6 DIP。 実測 2026-11-02）、入力欄より大幅に広いポップアップになっていました。 行を実測して幅を決めるため、文字サイズ・文言・テーマの文字サイズが変われば幅も追随します。
- **MewUI の `ColorSelector` の一覧の表記を他 UI と揃えました**。 テーマの色だけ表示名ではなく保存値（`#FFF7F8FA`）が並んでいました（行の文字に適用値を書いていた。 実測 2026-11-02）。
- **カーソル座標ラベルを直しました**（Marquee 4 UI）。 位置を受ける前と、ポインターが領域の外にある間（押下中を除く）は描かず、選択の解除（キャンセル）でも原点へ戻りません（`(0, 0)` が左上へ出ていた。 実測 2026-11-02）。
- **Marquee のサンプルへ操作ガイドを追加しました**（MewUI / WinUI 3）。 描画部の左上へ「ドラッグで範囲を選択してください」/「選択 W x H」を出す表示が AvaloniaUI / WinForms だけにありました（下地の箱は 4 UI で揃えて廃止）。
- **WinUI 3 のサンプルのウィンドウを他の UI と同じ 1400 x 900 DIP にしました**。 `AppWindow.Resize` へ DIP の値をそのまま渡していたため、表示倍率の分だけ小さく（125% では 1120 x 720 DIP）開き、ColumnPacking の内容が切れていました（実測 2026-11-02）。 表示倍率を掛けて渡します。
- **Loupe サンプルの選択矩形の表示を 4 UI で揃えました**。 座標ラベルがルーペの下に潜って文字が欠けていたため、ラベルをルーペより前面へ置き（4 UI とも白 87% の下地を敷く）、枠の見た目もオレンジの破線 + 半透明のオレンジへ統一しました（WinUI 3 は水色の実線 1px でした。 実測 2026-11-02）。
- **起動構成を見直しました**（`.vscode/launch.json`）。 **VS Code のデバッグ一覧は階層を持てない**ため（`presentation.group` は区切り線を入れるだけで、グループ名を表示せず、同名の構成には `(1)` `(2)` を付ける）、**名前に UI 層を含め**（`AvaloniaUI / ColorSelector`）、`presentation.group` と `presentation.order` は UI 層ごとの区切りと並び順のためだけに使います。
- **サンプル アプリのウィンドウ名を `<機能> サンプル (<UI 名>)` に統一しました**（例: `ColorSelector サンプル (AvaloniaUI)`）。 これまでは `ColorSelectorControl サンプル（AvaloniaUI）` のように型名と全角括弧が混ざっていました。
- **サンプルの `RunSample.bat` を削除しました**（14 ファイル）。 起動は `dotnet run` と VS Code の起動構成（F5）で行います。

## 0.3.0（2026-11-01）

### 変更

- **依存パッケージを更新しました**（`Microsoft.WindowsAppSDK` 2.6.4。 `EsUtil.Ui.WinUI3.*` の利用側が要求する Windows App SDK の下限が上がります）。 アナライザーとテスト ランナーの更新は配布物に含まれません（`PrivateAssets=all`）。
- **`EsUtil.Ui.AvaloniaUI.Marquee` と `EsUtil.Ui.MewUI.Marquee` の対象フレームワークを `net10.0` へ戻しました**（`net10.0-windows10.0.17763.0` をやめます）。 Windows 専用なのは**引数なしコンストラクター**（`WinCursorService` を生成する既定構成）だけで、そこへ `[SupportedOSPlatform("windows10.0.17763")]` を付けます。 Windows 以外では `ICursorService` を渡すコンストラクターを使ってください（テストとサンプルは既定構築を使うため `net10.0-windows10.0.17763.0` のままです）。
- **サンプルのアーキテクチャ固定をやめ、AnyCPU にしました**（`PlatformTarget` = `x64` と WinUI 3 の `RuntimeIdentifier` = `win-x64` を `.csproj` から外しました）。 WinUI 3 の自己完結配置（`WindowsAppSDKSelfContained`）は `-r` を渡したとき（publish）だけ有効になり、通常のビルドはインストール済みの Windows App SDK ランタイムを使います。

## 0.2.0（2026-10-28）

### 追加

- **ウィンドウ・タスク バーの Win32 操作を `EsUtil.Platform.Core` の `Native.Win` に追加しました**。 `WinTaskbar`（タスク バーの検索・非表示・アクティブ化しない再表示）、`WinWindowDpi`（`GetDpiForWindow` による DPI・表示倍率）、`WinWindowDrag`（枠なしウィンドウのドラッグ開始。 `ReleaseCapture` と `WM_NCLBUTTONDOWN`）です。 宣言は CsWin32 が生成します。
- **SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる `Svg.SvgIconFile.CreateIco` と、画像をメモリ上でエンコードする `EsImageCodec.Encode` を追加しました**。 ICO の各エントリは PNG（WIC で符号化）で持ちます。
- **画像の平均色と色のアルファ合成（`Imaging.ImageColorMath`）と、矩形の中心を含むモニターの表示倍率の解決（`Window.MonitorScalingMath`）を追加しました**（汎用の画像色・モニター倍率の計算として、アプリから移設できる形にしました）。
- **利用できないエンジンを理由つきで Information へ記録するようにしました**。 画像認識のエンジンは環境によって必要なファイル（`oneocr.dll`・RapidOCR のモデルと `onnxruntime.dll`）が無いことがあり、その場合は**次のエンジンへ自動で切り替わります**（処理は失敗しません）。 記録は「エンジンを利用できません (engine=…, reason=… 必要なファイルがありません（ch_PP-OCRv5_det_mobile.onnx, …）)」の形で **1 回だけ**出し、`RefreshAvailability`（Snipping Tool の導入・モデルの取得の後）で測り直すと再び出します。 `TextRecognitionAvailability.UnavailableReason` に理由を持たせました。

- **`EsUtil.Platform.Core.Imaging.EsImageFile` を追加しました**。 画像ファイルを 1 回だけ読み込み、寸法の取得（`GetSize`）と復号（`Decode`）を同じ内容から行います（パスの読み込みの単一所有者）。
- **`EsUtil.Platform.Core.Native.Win.WinClipboard` にテキストの読み書きと変更の検出を追加しました**（`TryReadText` / `TryWriteText` / `SequenceNumber`）。 クリップボードの開閉・ロック・解放の順序と、書き込み用メモリの確保（`GMEM_MOVEABLE`）を 1 箇所に閉じます（利用側は書き込みの可否だけを見ればよい）。
- **3 つのパッケージを取り込みました**（別リポジトリで開発していたものを本リポジトリへ統合）。
  - **`EsUtil.Feature.ColumnPacking.Core`**: 複数のアイテムを複数列へ並べ、**最大列高さを最小化**する UI 非依存の計算層（動的計画法・貪欲法・二分探索）。 旧 `EsUtil.Algorithm` の `MultiColumnLayoutEngine`（旧パッケージ ID）を改名しました（**NuGet の ID が変わります**）。
  - **`EsUtil.Feature.ZenHan.Core`**: 全角・半角・ひらがな・カタカナ・記号の相互変換（定義は CSV から T4 で生成）。 旧 `EsUtil.Text` の `ZenHanConverter`（旧パッケージ ID）を改名しました（**NuGet の ID が変わります**）。
  - **`EsUtil.Ui.WinUI3.ColumnPacking`**: 上記の計算を使う WinUI 3 のパネル（型 `ColumnPackingPanel`。 `ItemsSource` と直接の子を同時に並べる）。 旧 `EsUtil.WinUI3.Controls` の `MultiColumnPanel`（旧パッケージ ID）を改名しました（**NuGet の ID が変わります**）。 機能名と型名の語幹を揃えています（`ColumnPacking` / `ColumnPackingPanel`）。
  - **パッケージ名（アセンブリ名）は機能名と一致させました**（`EsUtil.Feature.ColumnPacking.Core` / `EsUtil.Feature.ZenHan.Core` / `EsUtil.Ui.WinUI3.ColumnPacking`。 名前空間は層の接尾辞を付けず `EsUtil.Feature.ColumnPacking` / `EsUtil.Feature.ZenHan`）。 型名（`ColumnPacker` / `ZenHanConverter` / `ColumnPackingPanel`）をそのままパッケージ名にすると、**名前空間のセグメントと型名が一致**して配下から型を参照できなくなる（`MA0049`。 CS0118）ため、パッケージ名は機能名、型名は実装の名前です。
  - **機能名を `ColumnPacking`、型名を `ColumnPacker` にしました**（旧 `MultiColumn` / `MultiColumnLayoutEngine`）。 「複数列」は並べ方の説明で、解いている問題（最大列高さの最小化）を表さず、`EsUtil.Feature.Thumbnail.Core` の一覧も複数列に並ぶため機能名として弱いという判断です。 語幹を揃え（`ColumnPacking` = 行為 / `ColumnPacker` = 行為者）、規約の接尾辞表へ `Packer` を追加しました。 拡張メンバーのクラスは `ColumnPackerExtensions` です。
  - **UI 層が提示層を持たない機能のコア（`EsUtil.Feature.<機能>.Core`）を参照できる**ようにしました（`DEP0005` の許可を追加）。
  - 変換定義の生成物（`Generated.cs`）は CSV から機械的に作られるため、`CA1052` / `CA1707` / `IDE0055` / `MA0048` をファイル スコープで無効にし、付録 A へ理由付きで載せました。
- `EsUtil.Ui.AvaloniaUI.ColorSelector`: 色名・16 進コードの入力とカラーピッカー（`ColorView` の Flyout）を統合した色選択コントロール。
- **`ColorSelector`（Avalonia / MewUI / WinUI 3）のスウォッチと入力欄にツールチップを追加しました**
  （「色名 + 不透明度」と「`#AARRGGBB`」の 2 行）。
- **MewUI の `ColorSelector` の「…」の上へ折り畳み時の見出し（「︿」）が出ていた**のを修正しました。
  ピッカー（`ColorPicker`）は 1×1 にして右下へ寄せていましたが、折り畳んだ見出しは
  自分の矩形の外へ描かれるため、行の上に見えていました。 1×1 の入れ物で切り取ります
  （ドロップダウン本体は別の面へ出るため、切り取りの影響を受けません。 実測 2026-10-25）。
- **Avalonia UI 版の一覧を自前の `ListBox`（Flyout）にしました**。 選択後にテキストが全選択されたままにならず、
  行の見た目（スウォッチ + 表記）をコントロール側で決められます。
- **`EsUtil.Ui.WinUI3.Interop` に `SolidBrushCache` を追加しました**。 ARGB ごとに `SolidColorBrush` を
  使い回します。 マーキー / ルーペの図形の層は毎フレーム数十個の矩形へ色を設定するため、
  反映のたびに `new SolidColorBrush(...)` で作ると WinRT の割り当てが積み上がり、
  ドラッグ中の描画が目に見えて重くなっていました（実測 2026-10-25）。
- **MewUI の `ColorSelector` に入力欄の文字サイズ（`TextFontSize`）を追加しました**。 MewUI の要素は
  文字サイズを継承しないため、周囲の入力欄より 1 回り小さく表示されていました（他の UI は親の
  `FontSize` を継承するため揃います）。 ホストが同じ値を設定できます。
- **`EsUtil.Ui.WinUI3.Interop` の `CompositionImageView` に `WaitForSourceReadyAsync()` を追加しました**。
  `LoadedImageSurface` は**段階的に復号する**ため、読み込みの完了前に表示すると縮小された内容が
  1〜2 フレーム見えます（キャプチャのオーバーレイが一瞬だけ小さく出る原因。 実測 2026-10-25）。
- **入力欄の表記を選べるようになりました**: `EsUtil.Platform.Core.Palette.ColorTextFormat`（`NameWithAlpha` = 色名 + 不透明度 / `HexCode` = `#AARRGGBB`）を追加し、`ColorString.ToText(text, format)` と窓口 `EsColor.ToText` を追加しました。 `ColorSelector`（Avalonia / MewUI / WinUI 3）の `TextFormat` プロパティから切り替えられます。
- `EsUtil.Ui.*.Interop` に `TextMeasure` / `GdiFill.Rects` / `EsBitmapDrawingInterop.CopyRegion` / `DrawList` / `DrawRect` を追加（UI コントロールが持っていた複製を置き換えるため）。
- `EsUtil.Platform.Core`:
  - `EsInput` / `EsWindow` / `EsCapture` / `EsErrors` / `EsCallbacks`（機能の窓口）。
  - `Input.HotKeyParser`（ホットキー文字列の解釈）/ `Window.EsWindowPlacementMath`（ウィンドウ配置の規則）/ `Geometry.EsRectIntJsonConverter`（設定ファイルの保存形式）/ `Native.Win.WinVirtualScreen`。
  - `DpiScaler.ToPoint` / `DpiScaler.ResolveClientScale` / `EsSizeInt.ToSizeText` / `DrawingColorExtensions.TryParseHexText` / `EsInput.NoHotKey`。
  - **画像の保存形式を 5 から 8 へ拡張**しました（`EsImageFileFormat.JpegXr` / `Heif` / `JpegXl`）。 JPEG XR（`.jxr` / `.wdp`）は Windows 標準で常に使え、品質指定（`EsImageSaveOptions.JpegQuality`）も効きます。 HEIF（`.heic` / `.heif`）と JPEG XL（`.jxl`）はコーデック拡張が必要で、`EsReadOnlyBitmap.SupportedFileExtensions` は**実際にエンコーダーがある拡張子だけ**を返します（実行環境で判定し、結果を保持）。
  - **形式の一覧を実行環境から作るようになりました**（固定の一覧を廃止）。 `IWICImagingFactory::CreateComponentEnumerator` で登録済みのエンコーダーを列挙し、**8x8 の試し書きが通った形式だけ**を `SupportedFileExtensions` に残します。 この環境では 19 拡張子（`.bmp` / `.dib` / `.rle` / `.gif` / `.jpeg` / `.jpe` / `.jpg` / `.jfif` / `.exif` / `.png` / `.tiff` / `.tif` / `.wdp` / `.jxr` / `.dds` / `.heic` / `.heif` / `.hif` / `.jxl`）が並びます。
  - **減色（`ColorCount`）を受け付ける形式を固定しなくなりました**（エンコーダーの返答で決まります）。 実測では TIFF もパレット画像として保存できます（以前は「未検証」として拒否していました）。
  - `EsImageFileExtensions.All` に `.jxr` / `.wdp` / `.heic` / `.heif` / `.jxl` を追加（一覧に並べる判断は、読み書きできるかの判断と別であるため）。
- `CHANGELOG.md` / `.github/workflows/build.yml` / `.github/workflows/release.yml` / `.github/開発手順.md`（公開に向けた整備）。 **`CONTRIBUTING.md` は置きません**（開発の進め方は `.github/開発手順.md` が持ちます）。

### 変更（破壊的）

- **パッケージの版を中央管理（`Directory.Packages.props`）＋完全一致＋`packages.lock.json` へ移しました**。 以前は各 `.csproj` が範囲・浮動版（`[12.*,)` / `*` / `3.*`）を書いていたため、**同じコミット（タグ）でも復元した時点の最新が入り**、公開済みのパッケージを後から再現できませんでした。
  - **版は [`Directory.Packages.props`](Directory.Packages.props) だけが持ちます**（`ManagePackageVersionsCentrally`）。 各 `.csproj` の `PackageReference` から `Version` を削除しました（残すと NU1008）。
  - **版は完全一致**にしました（浮動版 100 件を解決済みの版へ固定）。
  - **復元結果は `packages.lock.json` で固定**します（`RestorePackagesWithLockFile`。 全 76 プロジェクト分をコミット）。 ビルドと検証は `-p:RestoreLockedMode=true` で復元し、lock と `Directory.Packages.props` の食い違いを `NU1004` で検出します。
  - **取得元は `nuget.org` だけ**とし、`NuGet.config` に `packageSourceMapping` を追加しました（中央パッケージ管理では必須。 無いと `NU1507`）。
  - **公開する nuspec の依存は最小版**のままです（`Avalonia` などは `12.1.4` と書かれ、利用側の解決幅は狭まりません）。
  - **構成に依存する `PackageReference` を置けなくなりました**（lock は構成ごとに分かれないため、Release のビルドが `NU1004` で失敗します）。 サンプル 4 本の `AvaloniaUI.DiagnosticsSupport`（Debug のみ・どこからも未使用）を削除しました。

- **縮小の指定を `EsImageQuality` から `EsImageScalingMode` へ変えました**（破壊的）。 縮小を **WIC の 5 つの補間**と**本ライブラリの 3 つの算法**から選べるようにしました。
  - **値**: `WicNearestNeighbor` / `WicLinear` / `WicCubic` / `WicFant`（**既定**）/ `WicHighQualityCubic` / `EsNearestNeighbor` / `EsBilinear` / `EsBox`（面積平均）。 `Low` / `Mid` / `High` という段階の名前を廃止し、**算法の名前**にしました（何をするかが型から読めます）。
  - **`Wic*` は WIC（`IWICBitmapScaler`）へ 1 対 1 で写します**（`ToInterpolationMode`。 読み込み時の縮小と同じ実装）。
  - **`Es*` は本ライブラリの計算**です（最近傍・双線形・面積平均）。 縮小先に必要な画素だけを読むため **WIC より 3〜340 倍速い**一方、**読み込み経路（WIC）とは画素が一致しません**（`EsBilinear` は `WicLinear` と同じ算法で最大差 1、`EsBox` は `WicFant` と同じフィルタで整数倍なら最大差 1）。
  - **既定は `WicFant`** です（読み込み時の縮小と同じ補間であり、経路によって画素が変わらないため）。 **画面キャプチャを速く縮小したい場合は `EsBox`** を選びます（同じフィルタで 5.5 倍以上速く、リンギングも出ません）。
  - **`Resize` は Windows 専用のまま**です（`Wic*` に加えて `Es*` も WIC の初期化を伴うため）。
  - 実測（速度・Lanczos-3 を参照とした一致度・参照を変えたときの逆転）は [`Result_Measurement.md`](EsUtil/Platform.Core/docs/Result_Measurement.md) §11.3 に記録しました。

- **`EsImageCodec` のパス受け取りのメンバーを削除し、`Imaging.EsImageFile` へ移しました**（`Decode(string, int)` / `Decode(string, int, Span<byte>)` / `ReadSize(string, int)`）。 パスの面を別に持つと、寸法を先に求めてから復号する呼び出しで**同じファイルを 2 回読む**経路ができます。 `EsImageFile.Open` が 1 回だけ読み、`GetSize` / `Decode` がその内容を使います（`EsImageCodec` は内容（`ReadOnlySpan<byte>`）を受ける面だけを持ちます）。

- **版の付け方をグループ単位へ変えました**。 版は 5 つのグループ（`EsUtil` / `EsUtil.Ui.AvaloniaUI` / `EsUtil.Ui.MewUI` / `EsUtil.Ui.WinUI3` / `EsUtil.Ui.WinForms`）ごとに 1 つになり、**グループ内の全パッケージが同じ版**になります。 グループの版は人が決め（[`Directory.Build.props`](Directory.Build.props) の `VersionPrefix`）、ソースの変更で自動的に上がることはありません。 初回の公開版は全グループ `0.1.0`、次の版は **`0.2.0`**（`EsImageScalingMode` への変更を含む）です。

- **README に「実行に必要な Windows の下限」を書きました**（[`ドキュメント規約.md`](.github/ドキュメント規約.md) §3.4）。
  - **パッケージの `README.md`**: バッジを `Platform-Windows 10 (1809)+`（ビルド 17763）/ `Platform-Windows 10 (2004)+`（ビルド 19041）/ `Platform-Portable`（OS 固有の対象フレームワークを持たない）に分け、本文の「システム要件」（節が無いものはバッジの直後）にも同じ値を書きました。
  - **「指定なし」を「どの OS でも動く」と書かないようにしました**。 `net10.0` の層も `EsUtil.Platform.Core`（Windows 専用の型を持つ）を参照するため、**Windows 以外での動作は未検証**と書きます（検証は Windows でだけ行っています）。
  - **値は `.csproj` の実測**: `net10.0-windows10.0.17763.0` の層はビルド 17763、`EsUtil.Ui.WinUI3.*` は `<SupportedOSPlatformVersion>` = `10.0.19041.0` のため**ビルド 19041**（対象フレームワークの `22621` は API 面であり、実行の下限ではありません）、`net10.0` の層は下限なし（ただし **Windows 以外での動作は未検証**）です。 `EsUtil.Platform.Core` は Windows 専用の型（`Native.Win` 配下・画像の保存/読み込み）だけが 17763、`EsUtil.Feature.Thumbnail.Core` は `ThumbnailImageLoader`（WIC）だけが 17763 です。
  - **ルート `README.md` §3** の表に「Windows の下限」の列を足し、層ごとの差（WinUI 3 だけ 2004 以降）を 1 か所で読めるようにしました。
- **README のバッジを「その README が説明している対象に当てはまるものだけ」に整理しました**（[`ドキュメント規約.md`](.github/ドキュメント規約.md) §3.4）。
  - **共通基盤・機能層（`EsUtil.Platform.Core*` / `EsUtil.Feature.*`）から 4 つの UI バッジを外しました**。 UI を含まないパッケージに「Avalonia / MewUI / WinUI 3 / WinForms」を並べると、そのパッケージが UI を含むと読めてしまいます（4 つの UI 版から使えることはルート `README.md` の表が示します）。
  - **`AOT` バッジ（`AOT-Ready`）を追加しました**。 対象はルート `README.md` と AOT に対応するパッケージで、**WinForms 層は除きます**（[`ビルド設定規約.md`](.github/ビルド設定規約.md) §6.1 と同じ判断）。
  - **nuget.org の版のバッジのラベルを `Release` から `NuGet` へ変えました**（`Release` は `release.yml` の状態を指すため、同じラベルで 2 つの意味を持たせない）。 併せて `release.yml` のバッジをパッケージの README にも置きました。
  - 並び順は NuGet → Release → Build → Platform → .NET → AOT → 対応 UI → License です。
- **ルート `README.md` を再編しました**: プロジェクトの一覧を**ソリューションごと**に並べ（版は nuget.org のバッジ）、`使い方` / `検証` の節を外しました（使い方は各プロジェクトの `README.md`、手順は `.github/開発手順.md` / `.github/検証規約.md` が所有します）。 **`CONTRIBUTING.md` を削除**し、内容を `.github/開発手順.md` へ移しました。
- **WIC の相互運用を CsWin32 の生成物へ移行しました**（`EsUtil.Platform.Core` の内部実装。 公開 API は変わりません）。 手書きの `[GeneratedComInterface]`（20 ファイル）を削除し、`wincodec.h` から生成した型を生ポインターで使います。 これにより **vtable の位置ずれによるアクセス違反（`0xC0000005`）が構造的に起きなくなります**（実測で 2 回踏んでいました）。 併せて `EsUtil/Platform.Core/src/NativeMethods.json` に `"allowMarshaling": false` を追加したため、Win32 の宣言から**実行時マーシャリングが無くなりました**（`string` の代わりに `PCWSTR` / `Span<char>`、デリゲートの代わりに `delegate* unmanaged` を使います）。
- **減色の実装を WIC へ置き換えました**（`EsUtil.Platform.Core`）。 `EsReadOnlyBitmap.ReduceColors` / `EsBitmap.ReduceColors` / `EsPixmap.ReduceColors` は **WIC のパレット生成（中央値分割）と 8bpp インデックスへの変換**を使い、**自前の減色の計算（ヒストグラム・中央値分割・CIELAB の距離・ディザ）を削除しました**。 保存の `ColorCount` と同じパレットを使うため、**保存したファイルの画素と `ReduceColors` の結果が一致します**（テストが検証）。
- **減色の API が変わりました（破壊的）**: 品質の指定を削除しました（WIC には品質の段階が無い）。 現在は `ReduceColors(int colorCount, EsDitherMode dither = None)` だけです。
- **減色は Windows 専用になりました**: `ReduceColors` は `[SupportedOSPlatform("windows10.0.17763")]` です（WIC は Windows にのみ存在するため）。 `Save` / `Load` と同じ制約です。
- **パレットの透過は「透明か不透明か」の 2 値になりました**: WIC のパレットは透明色を 1 つ持てるため、**完全透明はそのまま残り**、半透明は不透明な色へ寄ります（以前は 4 段階のアルファをパレットへ持てました）。
- **`EsUtil.Platform.Core` のルート名前空間は機能の窓口だけになりました**。 型は機能フォルダ（`Input` / `Window` / `Capture` / `Common`）へ移りました。 型を名指しする利用側は、その機能の名前空間を `using` してください
  （例: `using EsUtil.Platform.Core.Input;` で `EsKey`。 `EsInput.TryParseKey` などの窓口は `using EsUtil.Platform.Core;` だけで使えます）。
- `EsUtil.Ui.AvaloniaUI.ColorPicker` を **`EsUtil.Ui.AvaloniaUI.ColorSelector`** へ改名しました（型名 `ColorPickerControl` → `ColorSelectorControl`）。
- **`ColorSelector`（Avalonia UI 版）のレイアウト用プロパティを改名しました（破壊的）**: `ComboBoxWidth` / `ComboBoxMinWidth` / `ComboBoxMaxWidth` / `ComboBoxPadding` / `ComboBoxMargin` → **`TextWidth` / `TextMinWidth` / `TextMaxWidth` / `TextPadding` / `TextMargin`**（枠線を 1 つにしたため、調整の対象は入力欄であることを名前に表す）。
- **`EsUtil.Ui.AvaloniaUI.ColorSelector` から次の公開型を削除しました（破壊的）**: `ColorDisplayConverter`（表記の変換は `ColorTextFormat` と `ColorString.ToText` がコアで単一所有）と `TextBoxSelectionHelper`（一覧のポップアップを自前で持つため選択解除が不要）。
- 機能層・アプリ層にあった次の型を `EsUtil.Platform.Core` へ統合しました（利用側の実装は削除できます）。
  - ウィンドウ配置の復元規則 → `Window.EsWindowPlacementMath`
  - ホットキー文字列の解釈 → `Input.HotKeyParser`
  - `EsRectInt` の JSON コンバーター → `Geometry.EsRectIntJsonConverter`
  - 影の余白（4 辺の `double`）→ `Geometry.EsThickness`
- `EsUtil.Ui.WinUI3` の `LoupeRect` / `LoupeRectList` / `MarqueeRect` / `MarqueeRectList` を削除しました。 追加描画は `Interop.Drawing.DrawRect` / `DrawList` を使います（公開メソッド `AddRect(x, y, width, height, argb)` の形は変わりません）。
- UI コントロールが持っていた変換・描画の複製（18 型）を削除し、`EsUtil.Ui.<UI>.Interop` を参照するようにしました。 **UI 層は同一 UI の `Interop` を参照できます**（[依存関係](.github/依存関係.md) §3）。

### 修正

- **`EsUtil.Feature.ColumnPacking.Core` の動的計画法（`Method.DynamicProgramming`）が入力の増加に対して急激に遅くなっていた**のを修正しました。 末尾を固定した区間の幅・高さを列数ごとに引き直していたため、メトリクスの取得回数が「区間の数 × 列数の上限」になっていました。 末尾を固定すれば開始位置を減らしながら累積で求まるため、区間ごとに 1 回だけ計算します（結果は変わりません）。 実測 2026-10-28: 400 件・列上限 10 で 24.1 ms → 3.8 ms、200 件で 9.5 ms → 0.8 ms。

- **WinUI 3 のサムネイル一覧の初回描画が遅かった**のを修正しました。 影を 1 画素の帯
  （`IThumbnailShadowPlan.BuildDeviceBands`）ごとに `Rectangle` として置いていたため、1 件あたり
  532 個（125% の画面）、31 件で 16,000 個を超える要素になり、初回の描画に 258 ms かかっていました
  （実測 2026-10-25）。 計画が持つ停止点（4 辺 = `Edges` → `LinearGradientBrush` / 4 隅 =
  `CornerStops` → `RadialGradientBrush`）を写した**8 個の矩形**にすると 44 ms になります。
  濃さの変化は画像の位置・大きさに依存しないため、ブラシは一覧の全項目で共有します
  （`ThumbnailShadowBrushes`）。
- **WinUI 3 のマーキーが自分の大きさの変化を描き直していなかった**のを修正しました。 描画計画は
  表示の大きさで解決しますが、**レイアウト前（0×0）に解決した計画を保持**していたため、外側マスクが
  出ず、ポインターを動かして初めて描き直されていました（実測 2026-10-25）。 表示の大きさが変わった
  時点で計画を解決し直し、描き直します。
- **マーキー / ルーペの描画が重かった**のを修正しました。 図形の層が矩形ごとに
  `new SolidColorBrush(...)` で色を作っていたため、ドラッグのたびに WinRT オブジェクトの
  割り当てが数十件発生していました（実測 2026-10-25）。 `SolidBrushCache` で色ごとに 1 つだけ
  作って使い回し、同じ色なら代入もしません。 ルーペの拡大画像も画素の書き込みストリームを
  保持して使い回します（`PixelBuffer.AsStream()` を毎フレーム作らない）。
- **WinUI 3 のルーペが自分の矩形で切り取っていなかった**のを修正しました。 十字線・破線は
  「ルーペの面」の座標で作られますが、選択矩形が切り出し領域より大きいと破線は面の外まで伸び、
  `Canvas` は子を切り取らないため**ウィンドウ全体へ線が描かれていました**（実測 2026-10-25）。
  ルーペの矩形で切り取ります。 併せて `Trace` で割り当て（DIP）と面（物理ピクセル）の対応を
  記録するようにしました（DPI の解釈がずれた場合にログだけで特定できます）。
- **WinUI 3 のルーペが拡大画像を表示しなかった**のを修正しました。 2 つの原因がありました。
  1 つは表示の層（`LoupeVisualLayer`）が `Canvas` の子として既定の 0×0 のまま配置され、
  拡大画像の層が自分自身の矩形で切り取るため**常に空の切り取り**になっていたことです。
  もう 1 つは**レイアウト前（`ActualWidth` = 0）に解決した描画計画が固定されていた**ことで、
  面（`ClientPixelSize`）が 1 画素のままになり、拡大画像も十字線も 1 画素で描かれていました。
  大きさが決まった時点で計画を解決し直します（`SizeChanged`）。
- **WinUI 3 のルーペの拡大画像を CPU で切り出すようにしました**。 これまでは撮影画像全体の
  無圧縮 BMP（4K で 50 MB 超）を作って `LoadedImageSurface` へ渡していましたが、
  ルーペの面（1 辺 160 DIP 程度）の画素だけを `LoupeImageSampler` で最近傍のまま切り出し、
  `WriteableBitmap` へ書いて画像要素で表示します（画素を検証できるようになりました）。
- **MewUI のルーペが描画面全体を消していた**のを修正しました。 ペーストボード（画像外の色）を
  `IGraphicsContext.Clear` で塗っていたため、**背後に描いた撮影画像までルーペの色（既定 `#535353`）で
  塗り潰されていました**（実測 2026-10-25: 領域選択の背景が一色になり、撮影結果が見えない）。
  ルーペの矩形だけを塗るよう変更しました。
- **MewUI のルーペの図形・拡大画像が 1.25 倍に描かれていた**のを修正しました。 描画計画の矩形は
  物理ピクセルですが、描画コンテキストは DIP のため、125% の環境では十字線・枠線・拡大画像が
  ルーペの矩形からはみ出していました。 `1 / ClientToPixelScaling` の倍率を掛けてから描きます。
  併せてルーペの要素で切り取りを有効にしました。
- **WinUI 3 のルーペが拡大画像を表示しなかった**のを修正しました。 表示の層（`LoupeVisualLayer`）が
  `Canvas` の子として既定の 0×0 のまま配置され、拡大画像の層が自分自身の矩形で切り取るため
  **常に空の切り取り**になっていました。 層の大きさをルーペの表示サイズへ合わせました。
- `EnumCanonical.TryParse<TTarget>(string, out TTarget)` が失敗時に未定義値（例: `"999"` → `(EsKey)999`）を `out` に残していたのを `default` へ戻すよう修正しました。
- 各 UI 版の設定画面で、ホットキー入力の解釈と「未設定」の表現を窓口へ統一しました。
- **WinUI 3 のサンプルを `dotnet publish` した配布物が起動時に `0xC000027B` で終了していた**のを修正しました（`EnableMsixTooling` が無く、自分自身の `.pri` が発行されていませんでした）。
- **`IsAotCompatible` の宣言を実際に AOT で動く層だけへ限定しました**。 WinForms 層は宣言を外しています（Windows Forms 自体が AOT/トリミング非対応で `NETSDK1175` になります）。
- **WinUI 3 の Marquee のサンプルが Native AOT で起動しなかった**のを修正しました。 原因は `ItemsSource` へ managed コレクションを渡していたことで（AOT では CsWinRT が COM ラッパーを作れず `E_INVALIDARG`）、`Items.Add` で 1 件ずつ渡すよう変更しました。
- **MewUI の `Marquee` / `Loupe` が自分の位置を無視して描画していた**のを修正しました。 MewUI の描画コンテキストは**ウィンドウ絶対座標**（要素の左上は (0, 0) ではない）であるため、描画の前に自領域の左上へ原点を移します。 併せて `Clear` の使用をやめました（`Clear` は**描画面全体**を消すため、兄弟の要素まで消えていました。 実測 2026-10-24）。
- **WinUI 3 の `CompositionImageView` が `SetBounds` を呼ばない使い方で画像を表示しなかった**のを修正しました（スプライトの大きさが 0×0 のままでした。 割り当てられた大きさへ追従させます）。
- **`ColorSelector`（Avalonia / MewUI / WinUI 3）の見た目を揃えました**: スウォッチ・入力欄・一覧ボタン・ピッカーボタンの間隔を無くし、スウォッチを入力欄の内側へ入れました。 WinUI 3 版のポップアップは**ウィンドウの外へはみ出せる**ようにし（`ShouldConstrainToRootBounds = false`）、ピッカーのポップアップは高さの上限を外して**スクロールしない**ようにしました。 **枠は外周の 1 つだけ**にし、区画の区切りは枠より薄い 1 ピクセルの垂直線にしました（1 つの入力欄に見えるようにするため）。

- **MewUI の画像描画が拡大・位置ずれしていた**のを修正しました。 `IGraphicsContext.DrawImage` の 3 引数版は
  **`(image, 描画先, 元矩形)`** の順ですが、`ImageRenderer` / `ThumbnailViewport` / `MewImageBinding`（Loupe・
  Marquee・Thumbnail）が**元矩形と描画先を逆に渡していました**（画像が元の画素数で描かれ、切り出し位置も
  ずれる）。 実測 2026-10-24: 修正前はプレビューの画像が領域いっぱいに引き伸ばされ、修正後は縦横比を保った
  表示矩形へ描かれます。
- **`EsUtil.Platform.Core` の EXIF の向きの読み取りで例外が発生していた**のを修正しました。 名前が無い
  メタデータを読むと WIC が毎回 `COMException`（`0x88982F40`）を投げ、デバッガーの出力へ
  「例外がスローされました」が並んでいました。 読み取り器の**先頭の階層を列挙**してから読みに行くように
  変え、BMP / PNG（階層を持たない形式）では例外が出ません（実測: PNG の読み込みで 0 件）。
- **WinUI 3 の `ColorSelector` の入力欄の文字が上へ寄っていた**のを修正しました。 スウォッチの分だけ左の
  余白を足すときに上下の余白まで 0 にしていたためです（テーマの既定値を保つように変更）。
- **WinUI 3 の Loupe が像を 10 倍に拡大していた**のを修正しました。 `XamlRoot.RasterizationScale`（1.25）を
  `DpiScaler.ResolveClientScale(クライアント画素, クライアント DIP, 既定)` の**第 1 引数**へ渡していたため、
  倍率が `1.25 / 160 ≈ 0.0078` となり下限の `0.1` へ丸められていました（実測: ログの
  `ClientToPixelScaling` が `1` → `0.1`）。 `NormalizeScaling(RasterizationScale)` を使うよう変更しました。
- **WinUI 3 の `MarqueeControl` が選択枠を描画しなかった**のを修正しました。 追加描画のレイヤーを
  `Children` へ入れていませんでした（`LoupeControl` は入れていました）。 併せてレイヤーの大きさを
  `ActualWidth` / `ActualHeight` へ追従させました。
- **WinUI 3 の `Thumbnail` の影がずれていた**のを修正しました。 `ThumbnailShadowPlan.BuildDeviceBands` は
  **入力が DIP・出力が物理画素**ですが、呼び出し側が入力まで倍率を掛けていました。
- **MewUI の `ThumbnailViewport` がすべてのサムネイルをウィンドウ左上へ描いていた**のを修正しました
  （MewUI の描画コンテキストはウィンドウ絶対座標のため、自領域の左上へ原点を移します）。

- **MewUI の `ColorSelector` のポップアップがウィンドウ左上へ出ていた**のを修正しました（アンカーは
  **ウィンドウ座標**が必要ですが、自領域の矩形を渡していました）。 ピッカーのポップアップは内容の幅を
  明示し、極端に小さくならないようにしました。

### 既知の制限

- `EsUtil.Ui.WinForms.*`: Windows Forms がトリミング/AOT に対応しないため、Native AOT では使用できません。
- **WinUI 3 + Native AOT では managed コレクションを `ItemsSource` に渡せません**（`Items.Add` を使う。 ライブラリ側ではなく WinRT の制約です）。

## 公開前の版（0.x）

初回公開の版です。 すべてのプロジェクトが `0.x` で、**公開 API は破壊的変更を含みうる**ものとして扱ってください（`1.0` で安定させます）。
