# EsUtil.Feature.ColorSelector.WinUI3 システム仕様書

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
- [4. 例外処理ポリシー](#4-例外処理ポリシー)
- [5. コンポーネント構成](#5-コンポーネント構成)
  - [5.1 入力欄（標準のコンボボックス + 現在色の四角）](#51-入力欄標準のコンボボックス--現在色の四角)
  - [5.2 一覧のタブと幅](#52-一覧のタブと幅)
- [6. 依存関係](#6-依存関係)

---

## 1. 概要

WinUI 3 の要素だけで色選択の UI を組み立て、**色名・色文字列の規則はコア（`EsUtil.Platform.Core` の `Palette`）へ委譲**します。 これにより 3 つの UI 版が同じ入力と同じ保存値を共有します。

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| 言語 | C# 14（.NET 10） |
| UI | WinUI 3（`UserControl` / `ComboBox`（編集可） / `ListView` / `Grid` / `Border` / `Button` / `Popup` / `ColorPicker`） |
| ログ | `Microsoft.Extensions.Logging.Abstractions`（`LoggerMessage` ソース生成） |
| 色の規則 | `EsUtil.Feature.ColorSelector.Core`（一覧の構成・計算）と `EsUtil.Platform.Core` の `Palette` |
| AOT | `IsAotCompatible=true`。 一覧へは `Items.Add` で 1 件ずつ渡す |

## 3. アーキテクチャ

```mermaid
graph TD
  UI["ColorSelectorControl（WinUI 3）"] --> FC["EsUtil.Feature.ColorSelector.Core（一覧の構成・表示テキスト・レイアウト計算）"]
  UI --> Core["Palette（Platform.Core）"]
  UI --> Win["WinUI の要素（ComboBox / ListView / Grid / Popup / ColorPicker）"]
  FC --> Core
  Core --> Names["ColorNames（Windows 標準の色名）"]
  Core --> Str["ColorString（解析・整形）"]
  Core --> Val["ColorValidation（妥当性）"]
```

- **UI 層が持つもの**: 標準のコンボボックスの入力の扱い、**入力欄の左の現在色の四角**（「■ + 色名」）と文字の位置、タブ付きの Popup の開閉、タブの構築（一覧 / 格子 / カラーピッカー）、カスタム タブの色名の表示、ツールチップ（`ToolTipService`）、テーマの色の解決（テーマ資源と `SystemAccentColor`）、`SelectedColorChanged` / `ColorApplied` の発火、タブの設定タブと `TabSettingsGroup` ごとの共有設定の購読。
- **`EsUtil.Feature.ColorSelector.Core` が持つもの**: 一覧のタブ構成（`ColorSelectorPresenter.CreateTabs`）、表示テキストとツールチップの整形、入力の評価（`EvaluateInput`）、適用の計画（`PlanItemSelection` / `PlanPickerRealtimeSelection`）、一覧の幅の計算（`ColorSelectorLayoutMath.ResolvePopupWidth`）、タブの表示・非表示と並び順の利用者設定（`ColorSelectorTabSettings`）と `TabSettingsGroup` ごとの共有（`ColorSelectorTabSettingsStore`）。
- **`EsUtil.Platform.Core` が持つもの**: 受理する入力、保存値と表示の形式（`ColorTextFormat`）、色名の表、並び順、妥当性の判定。

## 4. 例外処理ポリシー

共通方針は [`例外処理規約.md`](../../../../.github/例外処理規約.md) に従います。 本プロジェクト固有の扱いはありません（無効な入力は例外ではなく検証状態として扱います）。

## 5. コンポーネント構成

| 型 | 役割 |
| --- | --- |
| `ColorSelectorControl` | 公開 API。 標準のコンボボックス（編集可）の入力・タブ付きの一覧・カラーピッカーの 3 経路を `SelectedColor` へ集約する（一覧は `Popup`）。 展開時に標準の一覧を閉じてから `CreateTabs` でタブを作り、項目は表示領域だけを渡す。 代表色・色名・Picker は項目とタブ定義をコントロール間で共有し、カスタム タブだけをコントロールごとの設定から作る。 入力欄の左には**現在色の四角**を重ね、一覧・カラーピッカーで確定すると `ColorApplied` を発火する |
| `ColorSelectorApplyPlan`（コア） | 一覧・カラーピッカーで色を確定したときの適用の計画（適用する値・テーマの色の識別子・確定を通知するか）。 2 経路が同じ計画を使うため、「同じ色を選び直したときも通知する」規則が片方だけ欠けない |
| `ColorSelectorCustomTab` / `ColorSelectorCustomColor` | 公開の入力型。 利用者が用途ごとのタブ（題名と色の並び、色名付きの一覧（`Columns = 0` かつ `Rows` なし） / 指定した列数の格子（`Columns >= 1`） / 行ごとの色（`Rows`。 ジャグ配列で行ごとに改行し、列数は最も長い行に合わせる））を足すために使う |
| `ColorSelectorItem`（コア） | 一覧の 1 件（表示名・適用値・分類・テーマの色の識別子） |
| `ColorSelectorCategory`（コア） | 一覧の項目の分類（`Representative` / `Theme` / `Named` / `Custom`） |
| `ColorSelectorTabSpec`（コア） | 一覧の 1 タブ（題名・識別子・■ の列数・項目・カラーピッカーかどうか・行ごとの項目 `Rows`。 `IsList` は `Columns <= 0`。 `HasRows` / `GridColumns` / `GridRows` が格子の並びを決める）。 表示の設定と中身から作り、空のタブは作らない |
| `ColorSelectorLogMessage`（内部・`Logging/`） | 変更の記録（`設定: <設定名> <旧> → <新>`）と文字計測の近似への切り替え（Warning）。 `LoggerMessage` ソース生成によるログ定義 |

### 5.1 入力欄（標準のコンボボックス + 現在色の四角）

- **標準の要素をそのまま使う**: 入力欄と展開ボタンは `ComboBox`（`IsEditable = true`）であり、自前の枠・▼・… を持たない。 テンプレートの編集用 `TextBox`（`EditableText`）へ `TextChanged` / `LostFocus` を繋ぎ、入力のたびに色を反映し、フォーカス喪失時に無効な入力を戻す。
- **「■ + 色名」に見せる**: 標準のコンボボックスは文字しか出せないため、12 DIP の `Border`（角の丸み 2・半透明の灰色の 1 DIP の枠線・左の余白 7 DIP・上下の中央・押下は通す）を入力欄の上へ重ね、`UpdateCurrentColorSwatch` が現在色で塗る。 無効な入力の間は隠す（`TryResolveCurrentColorSwatch` が表示の可否を決める）。 文字は四角の右（左から 24 DIP）から始め、上下の中央にそろえる（`ApplyComboLayout`）。
- **標準の一覧は出さない**: 標準の一覧の展開通知を受け、すぐ閉じて自前のタブ付き Popup を開く。 矢印の右端を押したときは押下を先行して受け、ネイティブの一覧を開かずに自前の Popup を開閉する（開いていれば閉じる）。 **開くのは展開ボタンとキーボードの展開キー（F4 / Alt+↓）だけ**であり、入力欄の本文を押しても開かない（本文は文字を入力する領域であり、押しただけで一覧が出ると入力の邪魔になる）。 F4 の展開キーも先行ハンドラーで受ける。 表示は入力処理が終わってから行い、同じクリックで閉じられないようにする。
- **表示中のタブの色名を入力欄へ出す**: `FormatTabDisplayText` / `ResolveDisplayName`（表示中のタブを左から順に探し、最初に一致した 1 つの色名だけを表示する。 ツールチップは一致する複数のタブの色名を列挙する）。 不透明度は `ColorString.FormatWithName` が決める（`+{n}%` があればその値、無ければアルファ。 100% では足さない）。
- **設定タブのドラッグとピッカーのログ状態**: 行の並び替えの状態は `ColorSelectorTabReorderSession`、ピッカーの操作中のログ抑止と閉じたときの変更前後の色は `ColorSelectorPickerLogSession` が持つ。 タブ検索・初期タブ・表示モード切替の計画は `ColorSelectorPresenter` が決める。
- **色を確定したときの通知**: 一覧の項目とカラーピッカーの変更は同じ適用の計画（`PlanItemSelection` / `PlanPickerSelection`）を使い、`ApplyPlan` が値を反映して `SelectedColorChanged` と必要に応じて `ColorApplied` を発火する。 カラーピッカーはリアルタイムに反映し、OK / キャンセルは表示しない。
- **検証エラーの強調**は入力欄の枠線へ反映する（`ShouldHighlightBorderOnError` が true のときだけ赤くし、それ以外はテーマの枠線へ戻す）。

### 5.2 一覧のタブと幅

- **タブは作り直す**: タブの数は `ShowCustomTabs` / `ShowRepresentativeTab` / `ShowThemeColorTab` / `ShowNamedColorTab` / `ShowPickerTab` / `CustomTabs` で変わるため、固定のタブを持たない。 カスタム タブはコントロールごとの設定から作り、代表色・色名・Picker は項目とタブ定義をコントロール間で共有する。 一覧を開くたびに `CreateTabs`（表示の設定と中身から作る純粋関数）でタブを作り直す。 中身の無いタブは作らない。
- **並びは「カスタム → 代表 → 色名 → テーマ → Picker」**: カスタム タブは設定で追加した順に先頭へ置き、標準タブはその後に並べる。 API の基準の並び順（`TabOrder`）がある場合はそれを基準にし、利用者が設定タブで並び順を変えた場合はその並びと表示・非表示（`ColorSelectorTabSettings`）を当てはめる。
- **共有と API の範囲**: 利用者のタブ設定は同じ `TabSettingsGroup` のコントロールで同じプロセス内で共有する（`ColorSelectorTabSettingsStore`。 `TabSettingsGroup` が null の場合はインスタンス固有、永続化しない）。 利用者が設定できるのは API が指定した範囲内（利用可能なタブ・`ShowSettingsTab`・`CanReorderTabs`）で、利用者が並べ替えた並びは API の基準の並びより優先する。 API は `TabSettings` で利用可能なタブの表示・非表示と並び順の実効設定を取得・設定できる（設定はこのコントロールの利用可能なタブへ正規化して共有設定へ書き込む）。
- **タブの右端の歯車ボタンと設定タブ**: タブの行の右端に設定（歯車）ボタンを置き、押すと一覧の本文が設定タブへ切り替わる。 設定タブには利用可能なタブ（非表示のタブとカスタム タブを含む）を並べ、チェック ボックスで表示・非表示を切り替え、行の左端のつまみのドラッグで並び順を変更する。 変更は一覧を作り直して反映する（設定タブは表示したまま）。 最後の色を選べるタブは非表示にしない。
- **同じタブから開く**: 直近に開いたタブの識別子を覚え、次に開くときはそのタブから始める（そのタブが無くなっていれば先頭）。
- **タブの題名は 1 つのときだけ省ける**: タブが 2 つ以上あるときは切り替えに必要なので、`ShowTabTitles` に関わらずタブの行を出す。 表示できるタブが 1 つも無ければ一覧を開かない。
- **一覧と格子**: 一覧のタブは「色の四角 + 色名」で、最大の高さ 360 の範囲で自分がスクロールする。 行は 32 DIP の高さで、左右に余白（左 8・右 10）を取る。 格子のタブは色の四角だけを並べ、**スクロールしない**（セル 32）。 行ごとの指定があるとき（代表タブ・`Rows` 付きのカスタム タブ）はその行で改行し（列数は最も長い行に合わせる。 代表色は無彩色 8 色 + 13 系統 × 8 色の 14 行）、無いときは `Columns` の列数（`Columns` が 1 未満なら 1 列）に並べる。 ポップアップの幅は格子 8 列分（8 × 32 = 256 DIP）を下回らない。 並べ方は `IsList`（`Columns <= 0`）で決める。
- **カラーピッカーは一覧とは別のポップアップ**: 「Picker」タブを選ぶと一覧を閉じ、枠線と背景を持つ別ポップアップへリアルタイム反映の `ColorPicker` を表示する。 OK / キャンセルは表示しない。 ピッカーを閉じても一覧は再表示しない。 **WinUI 3 の `ColorPicker` はタブを持たない**ため、カラーピッカー自身のタブの選択は覚えない（スペクトル・プレビュー・スライダー・RGB/HSV/16 進の入力・「More」ボタンを 1 画面に並べ、`IsColorSpectrumVisible` / `IsColorSliderVisible` / `IsColorChannelTextInputVisible` などで構成を選ぶ。 タブの選択に当たる `SelectedIndex` などのメンバーが無い。 AvaloniaUI 版の `ColorView` はタブを持つため覚える）。 覚えるのは一覧の外側のタブ（`_listTabKey`）だけである。 **色の変更ログはピッカーを閉じたときの 1 回だけ出す**（操作のたびに色が変わるため、変更ごとに記録すると多すぎる）。 開いた時点の色から閉じた時点の色への変化を 1 行で残し、変化が無ければ出さない。
- **タブの中身は開いたときに作る**: 開いていないタブ（特に Picker）の要素を先に生成しない。 入れ物だけを置き、そのタブを初めて開いたときに中身を作る（ログもそのときに出す）。
- **一覧の幅は枠の幅を変えない**: 一覧の幅だけを `max(タブの行の幅, 内容の幅)` にする（上限は設けない）。 ポップアップは `ShouldConstrainToRootBounds = false` で親ウィンドウの外へはみ出して表示する。 位置は `ResolvePopupOffset` が決め、横はアンカーの左端（`point.X`）にそろえ、縦はアンカーの下（`point.Y + anchor.ActualHeight`）を基本として、下が**モニターの作業領域**（画面の下端。 `WinMonitorWorkArea.GetWorkArea` と `TryClientToScreen` で XAML ルート内の DIP へ写す）に収まらず上に収まる場合だけ上へ反転する（どちらにも収まらない場合も切り詰めない。 作業領域を取得できない場合は親ウィンドウの範囲で判定する）。 コントロールの幅・最小幅は変えない（開閉のたびに周りのレイアウトが動かないようにする）。 コントロールを広くしても一覧の幅へ引き継がない。 **タブの行の幅も含める**（含めないとタブの行だけが広がり、一覧とスクロール バーがポップアップの途中で切れる）。 **カラーピッカーは別ポップアップで開くため、一覧の幅へピッカー専用幅を含めない**（「■」の列数または色名付きリストの実測文言幅へ合わせる）。 一覧（`ListView`）は幅いっぱいに置くため、垂直スクロール バーは右端に来る。
- **タブの幅は標準タブの題名の最大幅を最低幅にする**: タブの行は `Grid` の列へ並べる（`CreateTabStrip`）。 各列は「代表 / 色名 / テーマ / Picker」の題名のうち最も広い幅を最低幅とし、それを超えるカスタム題名は実寸（Fit 幅）へ広げる。 余りは表示中のタブへ均等に配り、行が一覧の幅に収まるようにする。 非表示タブは列に含めない。 右端に設定（歯車）ボタンの列（22 DIP）を置き、その幅はタブへ配らない。 外側の Popup は横スクロールを切る。

## 6. 依存関係

`EsUtil.Feature.ColorSelector.Core`・`EsUtil.Platform.Core`・`EsUtil.Platform.WinUI3` と Windows App SDK、ログ抽象だけを参照します（参照の許可範囲は [`依存関係.md`](../../../../.github/依存関係.md)）。
