# EsUtil.Ui.MewUI.StyledText API リファレンス

書式付き文字列を表示し、その場で編集する MewUI のコントロールです。 折り返し・行の配置・キャレットの位置・削除の単位は `EsUtil.Feature.StyledText.Core` が単一所有します。

## 目次

- [1. `StyledTextControl`（クラス）](#1-styledtextcontrolクラス)
- [2. 編集の API](#2-編集の-api)
- [3. 制限事項](#3-制限事項)
- [4. 書式バーの差し替え契約](#4-書式バーの差し替え契約)
- [5. 前提条件（座標系・単位）](#5-前提条件座標系単位)
- [6. 使用例](#6-使用例)

## 1. `StyledTextControl`（クラス）

| メンバー | 説明 |
| --- | --- |
| `RichTextValue` | 表示・編集する本文（`RichText`。 run 単位の書式） |
| `TextMeasurer` | 文字列と書式から実寸を測る関数（既定は描画と同じエンジンで測る） |
| `LineHeightFactor` | 行間の倍率（0 以下・非有限は 1） |
| `SourceToClientScaling` | 元画像ピクセルから画面の DIP への倍率（0 以下・非有限は 1） |
| `Editor` | 本文の値と編集の状態（`TextEditor`。 キャレット・選択・以降の入力へ効かせる書式を含む）。 ホストと共有できる |
| `Logger` / `LogPrefix` | ログの出力先と接頭辞（定義はコアの `TextLogMessage`。 設定すると現在の設定値を 1 行記録する） |
| `IsInputEnabled` | 入力を受け付けるか（既定は受け付ける）。 表示専用にする場合は `false`（ホストが入力とフォーカスを持つ場合） |
| `HasInputFocus` | キーと IME の宛先が本コントロールにあるか（ホストがフォーカスを戻すかの判断に使う） |
| `ShowFormatBarWhileEditing` | 編集中に書式バーを自動で表示するか（既定は `true`）。 ホストが独自にバーを出す場合は `false` |
| `FormatBarItems` | 書式バーに出す項目の組み合わせ（既定はすべて表示）。 すべて非表示にするとバー自体を出さない |
| `ShouldShowFormatBar` | いま書式バーを表示すべきか（編集中・自動表示が有効・1 文字以上を選択・出す項目がある） |
| `FormatBar` | コントロールが単一所有する書式バー（初回の取得で作る）。 ホストは `View` を置くだけでよい |
| `FormatBarHosting` | バーをどこへ出すか（`Custom` = ホストが置く（既定） / `Popup` = 選択範囲の近くへコントロールが出す） |
| `FormatBarFactory` / `FormatBarOptions` | バーの生成（`IStyledTextFormatBarFactory`）と構成（フォント・色・表記）。 差し替えると作り直す |
| `CreateDefaultFormatBarFactory()` | 組み込みのバーを返すファクトリーを作る（別プロジェクトの編集パネルから既定値へ戻すときに使う） |
| `IsFormatBarOpen` | ポップアップで表示中か（`Custom` のときは常に `false`） |
| `PreeditText` | IME の変換中の文字列（本文へは入れず、キャレットの位置へ描く） |
| `RichTextChanged` / `SelectionChanged` / `EditingChanged` | 本文・選択範囲・編集の開始と終了の通知 |

- **座標は元画像ピクセル**です。 `SourceToClientScaling` を掛けて DIP へ写します。
- **本文の値と編集の状態は `EsUtil.Feature.StyledText.Core` の `TextEditor` が単一所有**します。 編集は新しい `RichText` を `RichTextValue` へ書き戻し、`RichTextChanged` を発生させます。
- **編集器を 2 つ持たない**ため、ホストが本文と状態を持っている場合は `Editor` に同じ実体を設定します。
- **書式バーは 1 文字以上を選んだときだけ出す**（自動表示が有効でも、適用先が決まらない間は出さない）。
- **IME の入口（`CompositionStartIndex` / `IsComposing` / `GetCharRectInWindow` / `HandleTextCompositionStart` / `HandleTextCompositionUpdate` / `HandleTextCompositionEnd` / `HandleTextInput`）は MewUI のバックエンドが呼びます**（`ITextCompositionClient` / `ITextInputClient` の明示的実装として持ち、公開メンバーには出さない。 ホストは呼ばない）。

## 2. 編集の API

| メンバー | 説明 |
| --- | --- |
| `IsEditing` / `BeginEdit()` / `EndEdit()` | 編集の状態（開始時のキャレットは本文の末尾）。 本文を押すと編集が始まり、押した位置へキャレットを置く |
| `CaretIndex` / `SelectionStart` / `SelectionEnd` / `SelectionLength` / `HasSelection` | キャレットと選択 |
| `Select(start, length)` / `SelectAll()` | 選択範囲の指定（端は書記素クラスタの境界へ揃える） |
| `MoveCaret(index, selectionMode)` | キャレットの移動（書記素クラスタの境界へ丸める） |
| `MoveCaretByCluster(direction, selectionMode)` | 前後の 1 クラスタへ移動（選択は端へ畳む） |
| `MoveCaretByLine(delta, selectionMode)` / `MoveCaretToLineEdge(edge, selectionMode)` | 上下の行・行の先頭と末尾 |
| `SetCaretFromPoint(point, selectionMode)` | 位置（元画像ピクセル）に最も近い文字位置 |
| `TryReplaceSelection(text)` / `TryReplaceRange(start, end, text)` | 文字列の挿入・置き換え |
| `TryDeleteAtCaret(direction)` | 選択範囲、または前後の 1 クラスタの削除 |
| `TryApplyStyle(style)` / `TryApplyStyle(start, length, style)` | 選択範囲（指定範囲）の書式の差し替え |
| `TryTransformStyle(transform)` / `TryTransformStyle(start, length, transform)` | 1 属性だけの変換 |
| `SelectedTextStyle` / `MatchesSelectedText(match)` | 書式バーへ表示する値・押下状態 |
| `GetSelectedText()` / `CopyAsync()` / `CutAsync()` / `TryCopyAsync()` / `TryCutAsync()` / `PasteAsync()` | 選択文字とクリップボード（旧 `CopyAsync` と `CutAsync` は互換の `Task` API、成功判定が必要な場合は `TryCopyAsync` と `TryCutAsync` を使う。失敗時は本文を変更しない。`PasteAsync` は貼り付けた文字列を返し、無い場合は `null`） |
| `RefreshCaretBlink()` | キャレットの点滅を点灯から始め直す（ホストが入力を所有する場合に呼ぶ） |

- **選択が無いときの書式変更は以降の入力へ回します**（既存の文字は変えない）。
- **キー入力は同じ API を呼びます**（キーの割り当ては `EsUtil.Feature.StyledText.Core` の `TextEditKeyMap` が単一所有する）。

## 3. 制限事項

- **IME は制御できません**（変換候補の表示位置と内容は OS と入力方式が決める）。 本コントロールは位置と文字列を渡すだけです。
- **キャレットと選択範囲の色・太さは変更できません**（`EsUtil.Feature.StyledText.Core` の `TextEditorAppearance` が単一所有する。 4 つの UI 版で同じ見た目にするため）。
- **書式は run 単位**です（文字単位の任意の属性は持たない）。

## 4. 書式バーの差し替え契約

本文を編集中、**1 文字以上を選んだとき**に出す**文字単位の書式**のバーです。 **バーは本文コントロールが所有します**（生成・項目の反映・キーとフォーカスの転送・内容の更新は `StyledTextControl` が行う）。 ホストは出し方を 2 つから選べます。 `FormatBarHosting` が `Custom`（既定）なら `FormatBar.View` を自分のレイアウトへ置き、`ShouldShowFormatBar` で出し入れします（`RefreshState` はコントロールが行う）。 `Popup` ならコントロールが選択範囲の近くへ出し入れします。 位置は `EsUtil.Feature.StyledText.Presenter.Formatting.FloatingPanelPlacement`、枠・余白・高さは `FloatingPanelAppearance.FormatBar` が単一所有します（上・下・右・左の順に探し、置ける領域へ収める）。 パネルは**枠と余白を持ち、バーのどこを掴んでも動かせます**（ボタンや入力欄の上からでも動きます。 **動かしたときはボタンの操作になりません**）。 動かした位置は閉じるまで選択より優先し、位置は置ける領域へ収めます。 表示の条件は `TextFormatBarVisibility` が単一所有し、`StyledTextControl.ShouldShowFormatBar` が公開します。 **出さない項目は詰めて並べ、すべて非表示のときはバー自体を出しません**（`FormatBarItems`）。

| メンバー | 説明 |
| --- | --- |
| `View` / `PreferredWidth` | バーの画面要素と幅（DIP。 置く位置の計算に使う） |
| `TextFormat` | 色の入力欄へ出す表記（色名 + 不透明度 / カラーコード） |
| `RefreshState()` | 現在の選択範囲の書式を表示へ反映する |
| `SetKeyHandler(forward)` / `SetFocusRequest(request)` | バーがフォーカスを持つ間のキー転送と、操作後に本文へフォーカスを戻す処理（**4 つの UI 版で同じ挙動**。 バー内の入力欄では転送しない） |
| `ITextFormatBarContext`（計算層） | バーが書式を読み書きする相手（`SelectedTextStyle` / `MatchesSelectedText` / `TryTransformStyle` / `TryApplyStyle` / `HasSelection`）。 ホストが自分の編集状態へつなぐ |
| `StyledTextFormatBarContext` | `StyledTextControl` をバーの相手にする既定の接続（ホストはバーを作るときにこれを渡すだけでよい） |
| `StyledTextFormatBarOptions` | フォントの一覧・色の入力を作る処理（`ColorInputFactory`）・色の表記・出す項目（`Items`。 非表示の項目は詰めて並べる） |

**差し替えの入口**: ホストは `IStyledTextFormatBarFactory` を実装し、`IStyledTextFormatBar`（`View` / `RefreshState` / `TextFormat` / キーとフォーカスの設定）を返します。 既定は `StyledTextControl.CreateDefaultFormatBarFactory()` が作る組み込みのバーです。 差し替えはバーを出す前に行います（表示中の入れ替えは位置と操作の対象が食い違うため）。

## 5. 前提条件（座標系・単位）

- 対象フレームワークは `net10.0-windows10.0.17763.0` です。
- 座標と文字の大きさは元画像ピクセルです（`SourceToClientScaling` を掛けて画面の DIP へ写します）。
- 折り返し・行の配置・キャレットの位置・削除の単位は `EsUtil.Feature.StyledText.Core` が単一所有します。

## 6. 使用例

```csharp
using EsUtil.Feature.StyledText;
using EsUtil.Ui.MewUI.StyledText;

var control = new StyledTextControl
{
    RichTextValue = RichText.Create("Hello", TextStyle.Default),
    SourceToClientScaling = 1.0,
    LineHeightFactor = 1.2,
};
control.BeginEdit();
control.Select(0, 5);
control.TryTransformStyle(style => style with { IsBold = !style.IsBold });
var text = control.RichTextValue;
control.EndEdit();
```
