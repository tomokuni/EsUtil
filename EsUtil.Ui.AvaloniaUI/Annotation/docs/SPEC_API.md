# EsUtil.Ui.AvaloniaUI.Annotation API リファレンス

## 目次

- [1. `AnnotationEditorPanel`（クラス）](#1-annotationeditorpanelクラス)
- [2. `AnnotationLayerControl`（クラス）](#2-annotationlayercontrolクラス)
- [3. `AnnotationEditorControls`（クラス）（内部）](#3-annotationeditorcontrolsクラス内部)
- [4. 書式バー（`StyledTextFormatBar`）](#4-書式バーstyledtextformatbar)
- [5. `AnnotationPalette`（静的クラス）](#5-annotationpalette静的クラス)
- [6. 前提条件（座標系・単位）](#6-前提条件座標系単位)
- [7. 使用例](#7-使用例)
- [8. 制限事項](#8-制限事項)

## 1. `AnnotationEditorPanel`（クラス）

**本文の表示・その場編集と書式バーを 1 つにまとめたコントロール**です（`Panel` の派生）。 ホストはこれを 1 つ置けば、本文の編集と文字単位の書式変更ができます。

| メンバー | 種別 | 説明 |
| --- | --- | --- |
| `Layer` | property | 内側の `AnnotationLayerControl`（画像・文書・選択・元に戻すはここから操作する） |
| `IsEditing` | property | 本文を編集中かどうか（書式バーは 1 文字以上を選んでいる間だけ出る） |
| `ShowFormatBarWhileEditing` | property | 編集中に書式バーを自動で表示するか（既定は `true`。 ホストが独自にバーを出す場合は `false`） |
| `FormatBarItems` | property | 書式バーに出す項目（太字・斜体・下線・取り消し線・色・大きさ・フォント名）の組み合わせ。 非表示の項目は詰めて並べ、すべて非表示のときはバー自体を出さない（表示中でも差し替えられ、作り直して出し直す） |
| `IsFormatBarOpen` | property | 書式バーを表示中かどうか（編集中で 1 文字以上を選んでいる間だけ `true`） |
| `ColorTextFormat` | property | 書式バーと右クリックのフライアウトの色の表記（色名 + 不透明度 / カラーコード）。 カラーコードは `#AARRGGBB`。 値は `AnnotationLayerControl.ColorTextFormat` が単一所有する（バーを作り直しても失われない） |
| `Logger` / `LogPrefix` | property | ログの出力先と接頭辞（コア・提示層・本 UI 層で共有する。 既定 `[Annotation]`） |
| `CopyTextSelection()` / `CutTextSelection()` / `TryCopyTextSelectionAsync()` / `TryCutTextSelectionAsync()` / `PasteText()` | method | 本文の選択範囲をクリップボードとやり取りする（キーの割り当てと同じ処理）。 旧メソッドは互換の `void` ラップ、新しい `Async` メソッドは完了時に成功判定を返し、失敗時は本文を変更せず、クリップボードへの書き込み失敗は `Warning` で記録する |
| `FormatBarFactory` / `FormatBarOptions` | property | 書式バーの生成（`IStyledTextFormatBarFactory`）と構成（フォント・色・表記）。 生成は表示中でも差し替えられる（作り直して出し直す） |
| `ConfigureColorSelector` | property | 注釈の色選択（右クリックの外観と書式バー）のタブ構成を利用側アプリから設定する処理（`Action<ColorSelectorControl>?`）。 既定の注釈向け構成へ追加で適用し、`null` で既定へ戻す。 設定すると書式バーを作り直す |
| `ShowStylePanel(x, y)` / `CloseStylePanel()` / `IsStylePanelOpen` | method / property | 外観・重なり順の編集パネルの表示・終了・表示状態 |
| `AvailableArea` / `CreatePanel(...)` / `MovePanel(...)` / `DestroyPanel(...)` / `GetPanelPosition(...)` / `GetPanelSize(...)` | property / method | 提示層（`IAnnotationPanelHost`）がパネルを置く領域を問い合わせ、作成・移動・破棄する入口 |

- 文書と注釈の生成・保存・読み込みは `Layer.CreateDocument` / `Layer.CreateFrame` / `Layer.CreateBubble` / `Layer.LoadDocument` / `Layer.SaveDocument` / `Layer.SaveDocumentForImage` / `Layer.SaveOrRemoveCompanionFiles` / `Layer.TryRemoveCompanionFiles` を使います。

- **書式バーは内側で出し入れします**（`Layer.EditingChanged` と `Layer.TextSelectionChanged` を購読し、**1 文字以上を選んでいる間だけ**出す）。 ホストがバーを置く必要はありません。
- **配置**: レイヤーは与えられた領域いっぱい、書式バーは**本文に被さらない位置**（本文の上・下・左右の外側）へ出す。 バーの大きさは**中身に合わせる**（説明の行と「完了」は置かない）。
- **書式バーと右クリックのフライアウトは枠なしのウィンドウへ載せます**: アプリのウィンドウの内側（画面の内側）へ収まる位置へ置きます（規則は `AnnotationPanelPlacement.ResolveAvailableArea` が単一所有する）。
- **文字を選んでいない間は操作を無効にします**（適用先が決まらないため。 `Layer.HasSelection`）。
- 文書の変更・選択の変更（`Layer.TextSelectionChanged`）でバーの表示（現在の書式・装飾の押下状態・有効無効）と位置を追随させます。

## 2. `AnnotationLayerControl`（クラス）

画像と注釈を重ねて表示し、選択・移動・サイズ変更・しっぽの移動・本文の編集要求を行うコントロールです。

| メンバー | 種別 | 説明 |
| --- | --- | --- |
| `Source` | property | 表示する画像（`EsReadOnlyBitmap`。 4 つの UI 版で同じ契約）。 null の場合は注釈だけを描く |
| `SourcePixelWidth` / `SourcePixelHeight` | property | 元画像の画素数（縦横比を保って中央へ表示する） |
| `ShowImage` | property | 画像をレイヤーが描くか（`false` の場合は注釈だけを描く） |
| `PreviewImageRect` / `ImageRectProvider` | property / method | 画像の表示矩形（`ImageRectProvider` が優先。 動的なズーム・パンへ追従させる） |
| `HitTest(EsPoint dip)` / `ClearSelection()` | method | 位置（ローカル DIP）が注釈に当たるか / 選択の解除 |
| `Document` | property | 注釈の文書。 差し替えると選択を解除する |
| `SelectedId` / `Selected` | property | 選択中の注釈（識別子・実体） |
| `DraftDefaults` | property | 新規作成時の既定値（`AnnotationDraftDefaults`。 既存の注釈は変わらない） |
| `ColorTextFormat` | property | 色の入力欄へ出す表記（色名 + 不透明度 / カラーコード）。 `AnnotationEditorPanel.ColorTextFormat` が同じ値を写す |
| `Logger` / `LogPrefix` | property | ログの出力先と接頭辞（コア・提示層・本 UI 層で共有する） |
| `Presenter` | property | 描画計画を解決する提示層（ログと接頭辞を共有する） |
| `Core` | property | 文書・保存形式・ログの入口（ファサード。 アプリは `Core.Load` / `Core.Save` を使う） |
| `LineHeightFactor` | property | 行間の倍率（既定 1.25） |
| `HandleHitRadius` / `HandleSize` | property | ハンドルを掴む半径・見えている一辺の大きさ（DIP。 描画と当たり判定で同じ値を共有する） |
| `HandleBorderThickness` | property | ハンドルの枠線の太さ（DIP。 既定は 1.5） |
| `SelectionAppearance` | property | 選択枠の外観（枠線・ハンドルの色と太さ。 `MarqueeAppearance`）。 既定は `MarqueeAppearance.OutlineOnly`。 暗転・ラベル・始点マーカーは常に出さない（`AsOutlineOnly` で補正する。 注釈ごとの `Appearance` とは別） |
| `TextSelectionRange` | property | 本文の書式を適用する範囲（開始位置・長さ。 長さ 0 は選択なし） |
| `Select(start, length)` | method | 本文の選択範囲を指定する（ホストが本文の選択範囲を写す） |
| `SelectedTextStyle` | property | 選択中の本文の書式（範囲の先頭の文字。 フライアウトの初期表示） |
| `SelectedTextMatches(match)` | method | 選択範囲の**すべての文字**が条件を満たすか（書式バーの押下状態。 選択が無ければキャレットの位置で判定） |
| `AddFrame(bounds)` / `AddBubble(bounds, text)` / `AddFrameAt(dip)` / `AddBubbleAt(dip)` | method | 注釈を追加し、追加した注釈を選択する（戻り値は識別子。 `At` は指定位置を左上にする既定の矩形を作る） |
| `TryDeleteSelected()` | method | 選択中の注釈を削除する |
| `TrySetSelectedText(text)` | method | 選択中の吹き出しの本文を置き換える（**書式は文字位置で引き継ぐ**） |
| `TryApplyStyle(style)` / `TryApplyStyle(start, length, style)` / `TryTransformStyle(transform)` / `TryTransformStyle(start, length, transform)` | method | 本文へ書式を適用する（`TextSelectionRange` の範囲、または指定した範囲。 **文字単位**。 長さ 0 は全体）。 `TryApplyStyle` は**書式を丸ごと差し替える**、`TryTransformStyle` は**指定した属性だけを書く**（他の属性を保つ） |
| `TryTransformSelectedAppearance(transform)` | method | 外観（枠線・内側・角丸）を差し替える |
| `TrySetSelectedBodyPadding(padding)` / `TryTransformSelectedTail(transform)` | method | 吹き出しの本文の余白・しっぽ（幅・辺）を差し替える（辺は **自動** / 上 / 右 / 下 / 左。 既定は自動で、先端のある方向の辺になる） |
| `SelectedAppearance` / `SelectedBodyPadding` / `SelectedTailWidth` / `SelectedTailBaseEdge` | property | 選択中の注釈の外観、本文余白、しっぽの幅と辺（吹き出し以外・選択なしでは `null`） |
| `TryBringSelectedToFront()` / `TrySendSelectedToBack()` | method | 重なり順を変える |
| `TryUndo()` / `TryRedo()` / `CanUndo` / `CanRedo` | method / property | 元に戻す・やり直す（変更の単位は 1 操作。 ドラッグは押下から離すまでで 1 手。 選択は識別子で引き継ぐ） |
| `ShowStyleEditor()` | method | 外観・書式・重なり順の編集フライアウトを表示する（右クリックと同じ） |
| `TryBeginEdit()` / `EndEdit()` / `IsEditing` | method / property | 本文を**その場で編集**する（キャレット・選択範囲を本文のレイアウトのまま描く。 入力欄を重ねない） |
| `CaretIndex` / `SelectionStart` / `SelectionEnd` / `SelectionLength` | property | キャレットと選択範囲（文字数） |
| `EditingChanged` | event | 本文の編集の開始・終了（書式バーの出し入れはパネルが行う） |
| `TextSelectionChanged` | event | 本文の選択範囲（キャレット）の変更（書式バーの現在値を追随させる） |
| `GetSelectedBodyRect()` / `GetSelectedBoundsRect()` | method | 選択中の本文・注釈の矩形（コアの `EsRect`・DIP）。 本文編集コントロールを重ねる位置と書式バーの位置を決める |
| `RenderComposedImage()` | method | 画像と注釈を元画像ピクセルの 1:1 で合成した `EsBitmap` を作る（保存用。 選択枠・ハンドル・キャレットは描かない。 所有権は呼び出し側。 生成できなければ `InvalidOperationException`） |
| `InvalidateRender()` | method | 今の状態で再描画する（ホストが画像の位置や表示倍率を変えたときに呼ぶ） |
| `DocumentChanged` / `SelectionChanged` / `PreviewGestureRequested` / `AddMenuRequested` / `StyleEditorRequested` | event | 文書の変更・選択の変更・注釈の無い場所の操作・注釈の追加メニュー・外観の編集要求 |

操作の割り当ては次のとおりです。

| 入力 | 動作 |
| --- | --- |
| クリック | 選択（最前面の注釈。 背景は選択解除） |
| **ハンドルの外周をクリック** | サイズ変更の開始（**カーソルが変わる範囲と同じ判定**。 選択は解除されない） |
| ドラッグ（本体） | 移動 |
| ドラッグ（8 方向のハンドル） | サイズ変更 |
| ドラッグ（しっぽの先端のハンドル） | しっぽの移動（本体と独立。 **本体と同じ外観のハンドル**。 上ではカーソルが手の形になる） |
| ダブルクリック / Enter | 本文の編集を始める（その場で編集。 キャレットと選択範囲を本文の上に描く） |
| **右クリック** | **外観・本文の書式・重なり順の編集フライアウト**（選択していない注釈なら先に選択する） |
| Delete | 選択中の注釈を削除（**本文の編集中は 1 文字削除**） |
| Ctrl+Z / Ctrl+Y | 元に戻す・やり直す（本文の編集中は入力を取り消す） |
| Ctrl+B / Ctrl+I / Ctrl+U（編集中） | 選択範囲の太字・斜体・下線を切り替える |
| Alt+Shift+5（編集中） | 選択範囲の取り消し線を切り替える |
| 方向キー（`Shift` 併用） | nudge（1 px / 10 px） |

**注意**: 保存（注釈 JSON・合成画像）は行いません。 ホストが `AnnotationJson` と `RenderComposedImage()` で書き出します。

## 3. `AnnotationEditorControls`（クラス）（内部）

注釈の編集 UI で使う行の部品です（右クリックのフライアウトとホストの設定ペインが共有する）。

| メンバー | 種別 | 説明 |
| --- | --- | --- |
| `LabelWidth` | const | 項目名のラベルの幅（DIP。 既定 104） |
| `ColorSelectorWidth` | const | 色の選択の幅（DIP。 既定 210 = 項目名 + 選択の行が収まる幅。 **横いっぱいへ広げない**） |
| `Heading(text)` | method | 見出しを作る |
| `Label(text)` | method | 項目名のラベルを作る |
| `ColorRow(label, initial, apply, textFormat, configureColorSelector)` | method | 色の行を作る（**`ColorSelectorControl` を使う**。 幅は `ColorSelectorWidth` へ固定する。 `apply` へは検証済みの色だけを渡す。 `textFormat` は入力欄の表記。 `configureColorSelector` で利用側がタブ構成を追加設定できる） |
| `ColorRow(label, selector, apply)` | method | 構成済みの色の選択を並べた行を作る（タブの構成を呼び出し側が決めるときに使う） |
| `CreateSelector(initial, columns, allPalettes, textFormat, configureColorSelector)` | method | 注釈向けに構成した色の選択を作る（`allPalettes` は代表色 + 標準のタブ。 設定画面向け。 `textFormat` は入力欄の表記。 `configureColorSelector` で利用側がタブ構成を追加設定できる） |
| `NumberRow(label, initial, minimum, maximum, apply, increment)` | method | 数値の行を作る（`NumericUpDown`） |
| `ChoiceRow(label, options, selectedIndex, apply)` | method | 選択肢の行を作る（`ComboBox`） |
| `Toggle(text, isChecked, apply, bold, italic, underline, strike)` | method | 装飾の切り替え（B / I / U / S）を作る |
| `ToHex(color)` | method | 色を `#AARRGGBB` の文字列へ変換する |

**前提**: `ColorRow` は `Avalonia.Controls.ColorPicker` のテーマを要求します（ホストが
`avares://Avalonia.Controls.ColorPicker/Themes/Fluent/Fluent.xaml` を読み込む）。

## 4. 書式バー（`StyledTextFormatBar`）

本文を編集中に本文の上へ出す書式バーは **`EsUtil.Ui.AvaloniaUI.StyledText` の `StyledTextFormatBar`** が提供します（文字単位の書式）。 注釈はバーを持たず、代表色の並びを渡して使います。

| メンバー | 種別 | 説明 |
| --- | --- | --- |
| `FormatBarFactory` | property | 書式バーを作る処理（`IStyledTextFormatBarFactory`）。 **独自の GUI へ差し替える入口**である |
| `FormatBarOptions` | property | バーの構成（フォントの一覧・色の選択・色の表記） |

バーの API と差し替えの規則は [`../../StyledText/docs/SPEC_API.md`](../../StyledText/docs/SPEC_API.md) が所有します。

## 5. `AnnotationPalette`（静的クラス）

注釈の色選択で使う**代表色（色名付きの 112 色）**です。

| メンバー | 種別 | 説明 |
| --- | --- | --- |
| `RepresentativeColors` | property | 代表色の並び（`IReadOnlyList<AnnotationPaletteColor>`。 色名と保存値 `#AARRGGBB`。 無彩色 → 赤 → 橙 → 茶 → ベージュ → 黄 → 黄緑 → 緑 → 青緑 → 水色 → 青 → 藍 → 紫 → 桃の色相順。 同じ系統は濃い色から薄い色。 112 色すべて異なる値） |
| `RepresentativeRows` | property | 代表色の行ごとの並び（無彩色 8 色 + 13 系統 × 8 色） |
| `PaletteTabTitle` | const | タブの題名（`代表色`） |
| `CreatePaletteTab()` | method | ■ だけを系統ごとの行で並べるタブの定義を作る（列数は固定しない） |
| `ConfigureAll(selector, columns)` | method | 色の選択を「代表色 + テーマカラー・色名・Picker」の構成にする（設定画面向け） |
| `Configure(selector, columns, showPicker)` | method | 色の選択を「代表色（+ Picker）」の構成にする（注釈の画面向け） |

- **書式バー・右クリックのフライアウト・設定ペインが同じ並びを使います**（画面ごとに色が違わない）。
- 色の選択の入力欄は**「■ + 色名」**（現在色の四角 + 色名）で表示します。
- タブは**「代表色」（■ の格子）と「Picker」の 2 つ**を出し、テーマ・色名のタブは隠します。 設定ペインはテーマカラー・色名のタブも出します。
- 代表色は系統ごとの行（無彩色 8 色 + 13 系統 × 8 色）で改行して並べます（列数は固定しません）。
- 16 進や色名を直接打ち込む入力欄は残します（代表色に無い色を指定できる）。

## 6. 前提条件（座標系・単位）

- 対象フレームワークは `net10.0-windows10.0.17763.0` です。
- 画像はコアの `EsReadOnlyBitmap` で渡します（表示境界の画像から変換してから設定します）。
- 注釈の矩形・ポイントは元画像のピクセル、コントロールの配置と表示は DIP です。
- 色は `System.Drawing.Color` で扱います（色型の変換は `EsUtil.Ui.AvaloniaUI.Interop` を使います）。

## 7. 使用例

```csharp
using EsUtil.Feature.Annotation;
using EsUtil.Ui.AvaloniaUI.Annotation;

var editor = new AnnotationEditorPanel { Width = 1920, Height = 1080 };
var layer = editor.Layer;
layer.Source = source;          // EsReadOnlyBitmap
layer.SourcePixelWidth = 1920;
layer.SourcePixelHeight = 1080;
layer.Document = new AnnotationDocument(1920, 1080, "shot.png");
layer.AddFrame(new EsRect(60, 60, 340, 220));
layer.AddBubble(new EsRect(900, 120, 380, 170), "ここが重要です。");
```

## 8. 制限事項

- 入れ子の二重枠・破線・楕円・矢印の注釈は持ちません（枠線と吹き出しだけです）。
- 本文の書式は文字単位であり、段落・行単位の書式は持ちません。
- 色の選択（`ColorSelectorControl`）の制限は各 UI 版の `ColorSelector` の API リファレンスを参照してください。
