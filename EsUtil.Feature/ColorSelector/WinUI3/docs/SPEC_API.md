# EsUtil.Feature.ColorSelector.WinUI3 API リファレンス

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `ColorSelectorControl`](#21-colorselectorcontrol)
  - [2.2 入力の扱い](#22-入力の扱い)
  - [2.3 型](#23-型)
- [3. 使用例](#3-使用例)
- [4. 座標系と単位](#4-座標系と単位)
  - [4.1 カラーピッカーの構成](#41-カラーピッカーの構成)
- [5. 制限事項](#5-制限事項)

---

## 1. 前提条件

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0`（Windows App SDK 2.0.1 以降） |
| 色名と色文字列 | `EsUtil.Platform.Core` の `Palette`（`ColorNames` / `ColorString` / `ColorValidation` / `ColorEntry` / `ColorSortMode` / `ColorTextFormat`） |

## 2. 公開 API

### 2.1 `ColorSelectorControl`

| メンバー | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| `SelectedColor` | `string` | `#FFFFFFFF` | 選択中の色（保存値）。 色名や `+{n}%` を設定すると正規化される |
| `SelectedThemeColor` | `string?` | `null` | 選択中の**テーマの色の識別子**（例: `背景`）。 値を持つ間は `SelectedColor` をそのときのテーマの色へ解決し直す（明暗・アクセントの変更に追随する）。 色名・カラーコードを選ぶと `null` に戻る |
| `ThemeColorKeys` | `IReadOnlyList<string>`（static・get） | UI ごとの一覧 | `SelectedThemeColor` へ設定できる識別子の一覧（並びは一覧と同じ）。 設定画面の選択肢と保存値の検証に使う |
| `TryResolveThemeColor(string key, out string hex)` | method（public） | - | 識別子（`背景` など）から、そのときのテーマの色（`#AARRGGBB`）を解決する。 その UI に無い色は false（一覧と同じ解決を使う） |
| `RequestApply()` | method（public） | - | 現在の有効な入力を確定し、一覧やカラーピッカーと同じ方法で `ColorApplied` を通知する。 無効な入力の場合は通知しない |
| `ColorSortMode` | `ColorSortMode`（コア） | `ByHue` | 一覧（タブ「色名」）の並び順（`ByName` / `ByHue`）。 テーマの色は意味の順で固定 |
| 一覧のタブ | （UI の要素） | 代表 / 色名 / テーマ / Picker | 標準のコンボボックスの展開（展開ボタン、または F4 / Alt+↓）で、標準の一覧の代わりに**タブ付きの一覧**を出す（展開ボタンは開閉、入力欄は開くだけで閉じない）。 標準タブは **代表 → 色名 → テーマ → Picker**、カスタム タブは先頭へ複数追加できる。 表示設定は `ShowRepresentativeTab` / `ShowNamedColorTab` / `ShowThemeColorTab` / `ShowPickerTab` / `ShowCustomTabs` と `CustomTabs` で決める。 テーマの色は数が多いため、色名と同じ一覧へ混ぜない。 代表色・色名・Picker はコントロール間で項目とタブ定義を共有し、カスタム タブだけをコントロールごとの設定から作る。 一覧を開いても枠（入力欄）の幅は変えない（一覧だけを、タブの行・内容のうち最も広い幅へ広げ、コントロールの幅は一覧へ引き継がない。 垂直スクロール バーを右端へそろえる）。 各タブは「代表 / 色名 / テーマ / Picker」の題名の最大幅を最低幅とし、それを超えるカスタム題名は実寸へ広げる（非表示タブは含めず、余りは表示中のタブへ配る。 幅に収まらないときは按分して詰める）。 前回選んだタブから開き、選べる項目が無いタブは開かない。 表示できるタブが 1 つも無ければ一覧を開かない。 **タブの行の右端に設定（歯車）ボタン**を置き、押すと設定タブが開く（非表示のタブも含む各タブ（カスタム タブを含む）を並べ、チェック ボックスで表示・非表示を切り替え、行の左端のつまみのドラッグで並び順を変更できる。 並び順はタブの並びへ反映される。 最後の色を選べるタブは非表示にできない。 設定はコアの `ColorSelectorTabSettings` が保持し、同じ `TabSettingsGroup` のコントロールでは同じプロセス内で共有する（`TabSettingsGroup` が null の場合はインスタンス固有）。 永続化しない）。 一覧の幅は格子 8 列分（8 × 32 = 256 DIP）を下回らず、各タブの幅は「代表 / 色名 / テーマ / Picker」の題名の最大幅を最低幅とし、それを超えるカスタム題名は実寸へ広げる。 カラーピッカーのタブの選択は覚えない（WinUI 3 の `ColorPicker` はタブを持たない）。 現在入力されている値と同じカラーコード（不透明度を含む）の項目は、リスト表示・タイル表示とも選択状態の外観で示す |
| `TabOrder` | `IReadOnlyList<string>` | 空 | API が指定するタブの**基準の並び順**（タブの識別子は `ColorSelectorTabKeys`。 カスタム タブは `ColorSelectorTabKeys.CreateCustom(title)`）。 指定しなかったタブは既定の順序のまま末尾へ置く。 利用者が設定タブで並べ替えた共有設定がある場合は利用者の並びを優先する。 表示・非表示は変えない |
| `TabSettingsGroup` | `string?` | `null` | タブの表示・非表示と並び順の共有設定をグループ分けするキー。 同じ文字列のコントロール同士で同じプロセス内で共有する（大文字小文字を区別する）。 `null` の場合はインスタンス固有。 変更すると共有設定の購読を張り直し、`TabSettings` の取得結果と開いている一覧を更新する |
| `TabSettings` | `ColorSelectorTabSettings`（コア） | 利用可能なタブを既定の順ですべて表示 | 一覧のタブの表示・非表示と並び順の**実効設定**。 取得は現在の利用可能なタブ・同じ `TabSettingsGroup` の共有設定・`TabOrder` の基準を当てはめた結果を返す。 設定はこのコントロールの利用可能なタブへ正規化して共有設定へ書き込み、同じ `TabSettingsGroup` の他のコントロールへ通知する（`TabSettingsGroup` が null の場合はインスタンス固有）。 このコントロールに無いタブの設定は残す。 `ColorSelectorTabSettings.Empty` を設定すると表示と未設定の並びへ戻す。 最後の色を選べるタブは非表示にできない。 null は `ArgumentNullException` |
| `ShowSettingsTab` | `bool` | `true` | タブの行の右端に設定タブ（歯車ボタン）を表示するか。 false の場合は歯車ボタンを出さず、利用者は設定タブを開けない（タブの幅の計算からも歯車ボタンの幅を除く） |
| `CanReorderTabs` | `bool` | `true` | 設定タブで行の左端のつまみのドラッグによる並べ替えを許可するか。 false の場合はつまみを出さず、チェック ボックスによる表示・非表示の切り替えだけを使える |
| `ShowThemeColors` | `bool` | `true`（取得または設定） | 一覧の先頭に **UI のテーマの色をすべて**並べる（共通の 20 色を「背景 / レイヤー / カード / コントロールの背景 / コントロールの枠線 / 区切り線 / 文字 / 副次テキスト / 無効の文字 / 無効の背景 / アクセント / アクセント（淡）/ アクセント（濃）/ アクセント文字 / アクセント上の文字 / 選択の背景 / ホバーの背景 / 押下の背景 / フォーカス / エラー」の順に並べ、その UI にしか無い色（三次テキスト・成功・注意・スクロール バーなど）を後ろへ足す）。 値は一覧を作り直すたびにテーマ資源と `SystemAccentColor` から解決する |
| `ShowCustomTabs` | `bool` | `true` | カスタム タブを表示するか（`CustomTabs` が空のときは表示しない） |
| `ShowThemeColorTab` | `bool` | `true` | 一覧の「テーマ」タブを表示するか（中身が無いときは表示しない） |
| `ShowNamedColorTab` | `bool` | `true` | 一覧の「色名」タブを表示するか |
| `ShowPickerTab` | `bool` | `true` | 一覧の「Picker」タブを表示するか（一覧を閉じ、カラーピッカーを別ポップアップへ表示する） |
| `ShowRepresentativeTab` | `bool` | `true` | 一覧の「代表」タブを表示するか |
| `RepresentativeViewMode` | `ColorSelectorViewMode` | `SwatchGrid` | 代表色タブを「リスト表示」または「タイル表示」で表示するか。 タイル表示は色相の系統ごとの行（無彩色 8 色、赤 → 橙 → 茶 → ベージュ → 黄 → 黄緑 → 緑 → 青緑 → 水色 → 青 → 藍 → 紫 → 桃の 13 系統 × 8 色）で改行し、列数は固定しない（行は `RepresentativeColorPalette.Rows` が単一所有する） |
| `NamedViewMode` | `ColorSelectorViewMode` | `List` | 色名タブを「リスト表示」または「タイル表示」で表示するか |
| `ShowTabTitles` | `bool` | `true` | タブが **1 つだけ**のときに題名の行を出すか。 2 つ以上あるときは切り替えに必要なので常に出す |
| `CustomTabs` | `IReadOnlyList<ColorSelectorCustomTab>` | 空 | 一覧へ追加する「カスタム」タブ（題名 + 色名/色コードの並び + ■ の列数）。 複数指定できる（題名は一意である必要があり、重複する題名は `ArgumentException` を送出する）。 `Colors` が空のタブは表示しない。 **列数 0（`Rows` なし）は色名付きの一覧、1 以上は ■ だけをその列数で並べる格子、`Rows`（1 要素が 1 行のジャグ配列）があるときは行ごとに改行する格子（列数は最も長い行に合わせる）**。 `Rows` は `Rows` プロパティ（または `new ColorSelectorCustomTab(title, rows)`）で渡す |
| `TextFormat` | `ColorTextFormat`（コア） | `NameWithAlpha` | **入力欄**の表記（`NameWithAlpha` = `{色名}+{%}` / `HexCode` = `#AARRGGBB`）。 色名は表示中のタブを左から順に探し、最初に一致した 1 つの色名だけを表示する（不透明度があるときは `+{n}%`）。 一覧の項目は常に色名。 一覧・格子の各色のツールチップは `#AARRGGBB （表示色名+n%）`（そのタブで定義されている色名、不透明度 100% では `+n%` を省略）、入力欄のツールチップは同じ表記で、同じカラーコードを定義する複数のタブの表示色名を 「, 」区切りで列挙する。 テーマの色を選んでいる間は入力欄が識別子（例: `背景`）になる |
| `TextFontSize` | `double` | `NaN`（テーマの既定） | 入力欄の文字サイズ（DIP） |
| `ShouldHighlightBorderOnError` | `bool` | `false` | 現在の入力が無効な間、外周の枠線を赤にする（既定は無効） |
| `HasValidationError` | `bool`（取得のみ） | `false` | 現在の入力が無効か |
| `ValidationErrorMessage` | `string?`（取得のみ） | `null` | 無効な場合の理由 |
| `Logger` | `ILogger` | `NullLogger` | ログの出力先（変更の記録と、文字計測を近似へ切り替えたことの記録） |
| `LogPrefix` | `string?` | `null` | ログの接頭辞（null は `[ColorSelector]`） |
| `SelectedColorChanged` | `event EventHandler?` | — | 保存値が変わったときに発火する |
| `ColorApplied` | `event EventHandler?` | — | 一覧・カラーピッカーで色を確定したときに発火する（**同じ色を選び直したときも発火**。 `SelectedColor` は変わらないため `SelectedColorChanged` では足りない用途向け）。 入力欄へ打ち込んだ場合は発火しない（確定はフォーカスを外したとき） |
| 入力欄の左の四角 | （UI の要素） | 現在色（無効な入力の間は非表示） | 入力欄の左へ**現在色の四角**（12 DIP・角の丸み 2・半透明の灰色の 1 DIP の枠線・左の余白 7 DIP・上下の中央）を重ね、文字はその右（左から 24 DIP）から始める。 標準のコンボボックスは文字しか出せないため、「■ + 色名」に見せる。 無効な入力の間は隠す（前の色を出すと、その色が選ばれていると誤解される） |

### 2.2 入力の扱い

| 入力 | 結果 |
| --- | --- |
| `Red` / `#FF0000` | `#FFFF0000` |
| `Red+50%` | `#80FF0000` |
| `#80FF0000` | そのまま |
| 空文字 | エラーなし |
| それ以外 | エラー（フォーカスを外すと最後の有効値へ戻る） |

### 2.3 型

| 型 | 可視性 | 説明 |
| --- | --- | --- |
| `ColorSelectorControl` | public | 色を選ぶコントロール（基底は `Microsoft.UI.Xaml.Controls.UserControl`。 中身は標準のコンボボックス + 現在色の四角） |
| `ColorSelectorCustomTab` | public | 一覧へ追加するタブ（`Title` + `Colors` + `Columns`、または `Title` + `Rows`（行ごとの色のジャグ配列））。 `IsList` は `Columns <= 0` かつ `Rows` が空。 `Rows` があれば行ごとに改行して格子で並べる（列数は最も長い行に合わせる）。 `Colors` が空のタブは表示しない |
| `ColorSelectorCustomColor` | public | カスタム タブの 1 色（`Name` + `Value`）。 `Value` は色名または `#AARRGGBB` |
| `ColorSelectorItem` | public（コア） | 一覧の 1 件（表示名・適用値・分類・テーマの色の識別子）。 `ToolTipText` は `#AARRGGBB （表示色名+n%）` のツールチップ表記を返す。 定義は `EsUtil.Feature.ColorSelector`（`EsUtil.Feature.ColorSelector.Core` パッケージ） |
| `ColorSelectorCategory` | public（コア） | 一覧の項目の分類（`Representative` / `Theme` / `Named` / `Custom`）。 定義は `EsUtil.Feature.ColorSelector` |
| `ColorSelectorTabSpec` | public（コア） | 一覧の 1 タブ（題名・識別子・■ の列数・並べる項目・カラーピッカーかどうか・行ごとの項目 `Rows`。 `IsList` は `Columns <= 0`。 `HasRows` / `GridColumns` / `GridRows` が格子の並びを決める）。 定義は `EsUtil.Feature.ColorSelector` |
| `ColorSelectorApplyPlan` | public（コア） | 一覧・カラーピッカーで色を確定したときの適用の計画（適用する値・テーマの色の識別子・確定を通知するか）。 定義は `EsUtil.Feature.ColorSelector` |

## 3. 使用例

```csharp
using EsUtil.Platform.Core.Palette;
using EsUtil.Feature.ColorSelector.WinUI3;

var color = new ColorSelectorControl
{
    SelectedColor = EsColor.ToArgbHex("Red"),
    ColorSortMode = ColorSortMode.ByName,
    TextFormat = ColorTextFormat.HexCode,               // 入力欄を #AARRGGBB で表示する
    Logger = loggerFactory.CreateLogger("ColorSelector"),
};
color.SelectedColorChanged += (_, _) => settings.CaptureBorderColor = color.SelectedColor;

// 用途ごとのタブ（「代表色」）を追加する。 空のタブは表示されない
color.CustomTabs =
[
    // 色名付きの一覧
    new ColorSelectorCustomTab("枠線", [
        new ColorSelectorCustomColor("枠線の赤", "#FFDC2626"),
        new ColorSelectorCustomColor("枠線の青", "#FF2563EB"),
    ]),

    // ■ を 8 列の格子に並べる（列数固定の指定。 行ごとに並べるときは new ColorSelectorCustomTab(title, rows) を使う）
    new ColorSelectorCustomTab("代表色", [
        new ColorSelectorCustomColor("黒", "#FF000000"),
        new ColorSelectorCustomColor("赤", "#FFDC2626"),
        // … 16 色まで
    ], 8),
];
```

## 4. 座標系と単位

寸法はすべて DIP です（タブの間隔 4、タブの行の右端の設定（歯車）ボタンの幅 22、設定タブの 1 行の高さ 26・行間 2、一覧の最大の高さ 360、格子のセル 32、色の四角 20、ピッカーの幅 312、入力欄の左の現在色の四角 12・左の余白 7・文字の開始位置 24、リスト表示の行の左余白 8）。 入力欄と展開ボタンは標準の `ComboBox` が持つ寸法に従います。 一覧は軽量な `Popup` で表示し、`ShouldConstrainToRootBounds = false` で親ウィンドウ（`XamlRoot`）の外へはみ出して表示できます（横はアンカーの左端にそろえ、縦はモニターの作業領域の下端に収まらず上に収まる場合だけ上へ反転します。 どちらにも収まらない場合は切り詰めずに下へ出します。 作業領域を取得できない場合は親ウィンドウの範囲で判定します）。 標準のコンボボックスのドロップダウンと同じ枠線・地色・角の丸み・影・表示アニメーションへそろえます（標準のテンプレートの資源から取ります）。 リスト表示の行は左右に余白を取り、色の四角と色名が一覧の端へ詰まらないようにします。 「リスト表示」「タイル表示」を切り替えると、表示中のタブの列数を組み直して中身を作り直します。

一覧の幅は `max(格子 8 列分の幅（256 DIP）, タブの行の幅, 内容の幅)` です（コントロールの幅は一覧へ引き継がず、**コントロールの幅と最小幅は変わりません**）。 タブの列は「代表 / 色名 / テーマ / Picker」の題名の最大幅を最低幅とし、それを超えるカスタム題名は実寸へ広げます（余りは表示中のタブへ均等に配り、幅に収まらないときは按分して詰めます）。 カラーピッカーは一覧とは別ポップアップへ開くため、一覧の幅へピッカー専用幅を含めません。 一覧はその幅いっぱいに置くため、**垂直スクロール バーはポップアップの右端**に来ます。

### 4.1 カラーピッカーの構成

「Picker」タブを選ぶと一覧を閉じ、枠線と背景を持つ別ポップアップへリアルタイム反映の WinUI 3 の `Microsoft.UI.Xaml.Controls.ColorPicker` を表示します。 OK / キャンセルは表示しません。 ピッカーを閉じても一覧は再表示しません。 **ピッカーはタブを持ちません**（スペクトル・プレビュー・スライダー・RGB/HSV/16 進の入力・「More」ボタンを 1 画面に並べ、`IsColorSpectrumVisible` / `IsColorSliderVisible` / `IsColorChannelTextInputVisible` などで構成を選ぶ）。 宣言しているメンバーに `SelectedIndex` / `SelectedTab` のようなタブの選択は無いため、**カラーピッカーのタブの選択を覚える機能はありません**。 覚えるのは一覧の外側のタブ（`_listTabKey`）だけです。

## 5. 制限事項

- **XAML からは配置できません**（コードで生成します）。
- **色名は Windows 標準と代表色の日本語名**であり、追加・変更はできません（コアの `ColorNames` / `RepresentativeColorPalette` が所有します）。 カスタム タブの色名は利用側が追加できます。
- **一覧へは `Items.Add` で 1 件ずつ渡します**（Native AOT では `ItemsSource` へ managed コレクションを渡せないため）。
- **タブの表示・非表示と並び順の利用者設定は永続化しません**（同じ `TabSettingsGroup` のコントロールでは同じプロセス内で共有し、`TabSettingsGroup` が null の場合はインスタンス固有です。 アプリの再起動後は API の既定へ戻ります）。
- **利用者が設定できるのは API が指定した範囲内です**（`Show*` で利用できないタブは表示できず、`ShowSettingsTab = false` の場合は設定タブを開けず、`CanReorderTabs = false` の場合は並べ替えできません。 利用者が並べ替えた並びは `TabOrder` の基準の並びより優先されます）。
