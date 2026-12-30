# EsUtil.Feature.ColorSelector.MewUI API リファレンス

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `ColorSelectorControl`](#21-colorselectorcontrol)
  - [2.2 入力の扱い](#22-入力の扱い)
  - [2.3 カスタム タブの型](#23-カスタム-タブの型)
- [3. 使用例](#3-使用例)
- [4. 座標系と単位](#4-座標系と単位)
- [5. 制限事項](#5-制限事項)

---

## 1. 前提条件

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| UI フレームワーク | MewUI 0.23.0 |
| 色名と色文字列 | `EsUtil.Platform.Core` の `Palette`（`ColorNames` / `ColorString` / `ColorValidation` / `ColorEntry` / `ColorSortMode` / `ColorTextFormat`） |

## 2. 公開 API

### 2.1 `ColorSelectorControl`

色を選ぶ複合コントロールです（基底は `Aprillz.MewUI.Controls.Grid`）。

入力欄は**標準のコンボボックス**（枠・展開ボタン）と、その文字の位置へ重ねた**テキスト入力**（文字の表示と編集）で成ります。 MewUI 0.23.0 の `ComboBox` は読み取り専用の選択表示だけであり、AvaloniaUI 版の `IsEditable` に当たる API を持たないための代替です。 入力欄の左には**現在色の四角**を重ねて「■ + 色名」で表示し、文字はその右から始まります（文字は上下の中央にそろえる）。

| メンバー | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| `SelectedColor` | `string` | `#FFFFFFFF` | 選択中の色（**保存値** `<c>#AARRGGBB</c>`）。 色名や `+{n}%` を設定すると正規化される。 設定すると入力欄・一覧の選択が追従する |
| `SelectedThemeColor` | `string?` | `null` | 選択中の**テーマの色の識別子**（例: `背景`）。 値を持つ間は `SelectedColor` をそのときのテーマの色へ解決し直す（明暗・アクセントの変更に追随する）。 色名・カラーコードを選ぶと `null` に戻る |
| `ThemeColorKeys` | `IReadOnlyList<string>`（static・get） | UI ごとの一覧 | `SelectedThemeColor` へ設定できる識別子の一覧（並びは一覧と同じ）。 設定画面の選択肢と保存値の検証に使う |
| `TryResolveThemeColor(string key, out string hex)` | method（public） | - | 識別子（`背景` など）から、そのときのテーマの色（`#AARRGGBB`）を解決する。 その UI に無い色は false（一覧と同じ解決を使う） |
| `RequestApply()` | method（public） | - | 現在の有効な入力を確定し、一覧やカラーピッカーと同じ方法で `ColorApplied` を通知する。 無効な入力の場合は通知しない |
| `ColorSortMode` | `ColorSortMode`（コア） | `ByHue` | 一覧（タブ「色名」）の並び順（`ByName` / `ByHue`）。 テーマの色は意味の順で固定 |
| 一覧のタブ | （UI の要素） | 代表 / 色名 / テーマ / Picker | 展開ボタン（右端 30 DIP）の押下、または Alt+↓ / F4 でタブ付きの一覧を出す（標準の一覧は開かせない）。 標準タブは **代表 → 色名 → テーマ → Picker**、カスタム タブは先頭へ複数追加する（`ShowRepresentativeTab` / `ShowNamedColorTab` / `ShowThemeColorTab` / `ShowPickerTab` / `ShowCustomTabs` で取捨し、`CustomTabs` と表示モードで構成する）。 テーマの色は数が多いため、色名と同じ一覧へ混ぜない。 **一覧を開いても枠（入力欄）の幅は変えない**（一覧だけを、タブの行・内容のうち最も広い幅へ広げ、コントロールの幅は一覧へ引き継がない。スクロール バーを右端へそろえる）。 **各タブは「代表 / 色名 / テーマ / Picker」の題名の最大幅を最低幅とし**、それを超えるカスタム題名は実寸（Fit 幅）へ広げ、余りは表示中のタブへ配分する（非表示タブを含めない）。 幅に収まらないときは按分して詰め、はみ出さない。 **タブの行の右端に設定（歯車）ボタン**を置き、押すと設定タブが開く（非表示のタブも含む各タブ（カスタム タブを含む）を並べ、チェック ボックスで表示・非表示を切り替え、行の左端のつまみのドラッグで並び順を変更できる。 並び順はタブの並びへ反映される。 最後の色を選べるタブは非表示にできない。 設定はコアの `ColorSelectorTabSettings` が保持し、同じ `TabSettingsGroup` のコントロールでは同じプロセス内で共有する（`TabSettingsGroup` が null の場合はインスタンス固有）。 永続化しない）。 前回選んだタブから開く。 タブの中身は選んだものだけを作る（開いていないカラーピッカーのタブを作らない）。 カラーピッカーにはタブが無いため、カラーピッカーのタブの選択は覚えない。 現在入力されている値と同じカラーコード（不透明度を含む）の項目は、リスト表示・タイル表示とも選択状態の外観で示す |
| `TabOrder` | `IReadOnlyList<string>` | 空 | API が指定するタブの**基準の並び順**（タブの識別子は `ColorSelectorTabKeys`。 カスタム タブは `ColorSelectorTabKeys.CreateCustom(title)`）。 指定しなかったタブは既定の順序のまま末尾へ置く。 利用者が設定タブで並べ替えた共有設定がある場合は利用者の並びを優先する。 表示・非表示は変えない |
| `TabSettingsGroup` | `string?` | `null` | タブの表示・非表示と並び順の共有設定をグループ分けするキー。 同じ文字列のコントロール同士で同じプロセス内で共有する（大文字小文字を区別する）。 `null` の場合はインスタンス固有。 変更すると共有設定の購読を張り直し、`TabSettings` の取得結果と開いている一覧を更新する |
| `TabSettings` | `ColorSelectorTabSettings`（コア） | 利用可能なタブを既定の順ですべて表示 | 一覧のタブの表示・非表示と並び順の**実効設定**。 取得は現在の利用可能なタブ・同じ `TabSettingsGroup` の共有設定・`TabOrder` の基準を当てはめた結果を返す。 設定はこのコントロールの利用可能なタブへ正規化して共有設定へ書き込み、同じ `TabSettingsGroup` の他のコントロールへ通知する（`TabSettingsGroup` が null の場合はインスタンス固有）。 このコントロールに無いタブの設定は残す。 `ColorSelectorTabSettings.Empty` を設定すると表示と未設定の並びへ戻す。 最後の色を選べるタブは非表示にできない。 null は `ArgumentNullException` |
| `ShowSettingsTab` | `bool` | `true` | タブの行の右端に設定タブ（歯車ボタン）を表示するか。 false の場合は歯車ボタンを出さず、利用者は設定タブを開けない（タブの幅の計算からも歯車ボタンの幅を除く） |
| `CanReorderTabs` | `bool` | `true` | 設定タブで行の左端のつまみのドラッグによる並べ替えを許可するか。 false の場合はつまみを出さず、チェック ボックスによる表示・非表示の切り替えだけを使える |
| `ShowThemeColors` | `bool` | `true`（取得または設定） | 一覧の先頭に **UI のテーマの色をすべて**並べる（共通の 20 色を「背景 / レイヤー / カード / コントロールの背景 / コントロールの枠線 / 区切り線 / 文字 / 副次テキスト / 無効の文字 / 無効の背景 / アクセント / アクセント（淡）/ アクセント（濃）/ アクセント文字 / アクセント上の文字 / 選択の背景 / ホバーの背景 / 押下の背景 / フォーカス / エラー」の順に並べ、その UI にしか無い色（選択の文字・無効のアクセント・スクロール バーなど）を後ろへ足す）。 値は一覧を作り直すたびにテーマ（MewUI はパレット、WinUI 3 はテーマ資源と `SystemAccentColor`）から解決する |
| `ShowCustomTabs` | `bool` | `true` | カスタム タブを表示するか（`CustomTabs` が空のときは表示しない） |
| `ShowThemeColorTab` | `bool` | `true` | 一覧の「テーマ」タブを表示するか（中身が無いときは表示しない） |
| `ShowNamedColorTab` | `bool` | `true` | 一覧の「色名」タブを表示するか |
| `ShowPickerTab` | `bool` | `true` | 一覧の「Picker」タブを表示するか。 タブを選ぶと一覧を閉じてカラーピッカーのドロップダウンを開く（MewUI の `ColorPicker` はインライン表示できない） |
| `ShowRepresentativeTab` | `bool` | `true` | 一覧の「代表」タブを表示するか |
| `RepresentativeViewMode` | `ColorSelectorViewMode` | `SwatchGrid` | 代表色タブを「リスト表示」または「タイル表示」で表示するか。 タイル表示は色相の系統ごとの行（無彩色 8 色、赤 → 橙 → 茶 → ベージュ → 黄 → 黄緑 → 緑 → 青緑 → 水色 → 青 → 藍 → 紫 → 桃の 13 系統 × 8 色）で改行し、列数は固定しない（行は `RepresentativeColorPalette.Rows` が単一所有する） |
| `NamedViewMode` | `ColorSelectorViewMode` | `List` | 色名タブを「リスト表示」または「タイル表示」で表示するか |
| `ShowTabTitles` | `bool` | `true` | タブが **1 つだけ**のときに題名の行を出すか。 2 つ以上あるときは切り替えに必要なので常に出す |
| `CustomTabs` | `IReadOnlyList<ColorSelectorCustomTab>` | 空 | 一覧へ追加する「カスタム」タブ（題名 + 色名/色コードの並び + ■ の列数）。 複数指定できる（題名は一意である必要があり、重複する題名は `ArgumentException` を送出する）。 `Colors` が空のタブは表示しない。 **列数 0（`Rows` なし）は色名付きの一覧、1 以上は ■ だけの格子（その列数）、`Rows`（1 要素が 1 行のジャグ配列）があるときは行ごとに改行する格子（列数は最も長い行に合わせる）** |
| `TextFormat` | `ColorTextFormat`（コア） | `NameWithAlpha` | **入力欄**の表記（`NameWithAlpha` = `{色名}+{%}` / `HexCode` = `#AARRGGBB`）。 色名は表示中のタブを左から順に探し、最初に一致した 1 つの色名だけを表示する（不透明度があるときは `+{n}%`）。 一覧の項目は常に色名。 一覧・格子の各色のツールチップは `#AARRGGBB （表示色名+n%）`（そのタブで定義されている色名、不透明度 100% では `+n%` を省略）、入力欄のツールチップは同じ表記で、同じカラーコードを定義する複数のタブの表示色名を 「, 」区切りで列挙する。 テーマの色を選んでいる間は入力欄が識別子（例: `背景`）になる |
| `TextFontSize` | `double` | テーマの既定（`ThemeMetrics.FontSize`） | 入力欄の文字サイズ（DIP）。 **MewUI の文字サイズは継承されない**ため、周囲の入力欄と同じ大きさにする場合は明示する |
| `ShouldHighlightBorderOnError` | `bool` | `false` | 現在の入力が無効な間、入力欄（コンボボックス）の枠線を赤にする（既定は無効） |
| `HasValidationError` | `bool`（取得のみ） | `false` | 現在の入力が無効か |
| `ValidationErrorMessage` | `string?`（取得のみ） | `null` | 無効な場合の理由（`無効な色コードです。`） |
| `Logger` | `ILogger` | `NullLogger` | 変更の記録先（null は `NullLogger` へ） |
| `LogPrefix` | `string?` | `null` | ログの接頭辞（null は `[ColorSelector]`） |
| `SelectedColorChanged` | `event EventHandler?` | — | 保存値が変わったときに発火する（同じ値では発火しない） |
| `ColorApplied` | `event EventHandler?` | — | 一覧・カラーピッカーで色を確定したときに発火する（**同じ色を選び直したときも発火**。 `SelectedColorChanged` は値が変わらないと発火しないため、確定の通知が要る用途で使う）。 入力欄へ打ち込んだ場合は発火しない（確定はフォーカスを外したとき） |

### 2.2 入力の扱い

| 入力 | 結果 |
| --- | --- |
| `Red` / `red` / `#FF0000` | `#FFFF0000`（不透明度 100%） |
| `Red+50%` | `#80FF0000`（不透明度をアルファへ合成） |
| `#80FF0000` | そのまま（保存値） |
| 空文字 | エラーなし（未入力として扱う） |
| それ以外（`NotAColor` / `#FFF` / `Red+150%`） | エラー（`HasValidationError` が `true`。 フォーカスを外すと最後の有効値へ戻る） |

### 2.3 カスタム タブの型

**利用者が一覧へ足すタブ**（`CustomTabs` へ指定する）。

| 型 | メンバー | 説明 |
| --- | --- | --- |
| `ColorSelectorCustomTab` | `Title` / `Colors` / `Columns` / `Rows` | タブの題名（1 つだけ表示するときの見出しにも使う）/ 並べる色（並びが一覧の順序）/ **■ の列数**（既定は 0 = 一覧）/ 行ごとの色（ジャグ配列。 空でなければ行ごとに改行して格子で並べる） |
| `ColorSelectorCustomColor` | `Name` / `Value` | 一覧に表示する名前 / 選んだときに適用する色（色名または `#AARRGGBB`） |
| `ColorSelectorCustomTab.Columns` | `int` | **■ の列数**。 `0` は色名付きの一覧（スクロールする）、`1` 以上は ■ だけをその列数で並べる格子（名前は `#AARRGGBB （色名+n%）` のツールチップ。 スクロールしない） |
| `ColorSelectorCustomTab.Rows` | `IReadOnlyList<IReadOnlyList<ColorSelectorCustomColor>>` | 行ごとの色（ジャグ配列。 1 要素が 1 行）。 空でなければ行ごとに改行して ■ の格子で並べる（列数は固定せず、最も長い行に合わせる） |

```csharp
color.CustomTabs =
[
    new ColorSelectorCustomTab("代表色", [
        new ColorSelectorCustomColor("赤", "#FFDC2626"),
        new ColorSelectorCustomColor("青", "#FF2563EB"),
    ]),
    // ■ を 2 列に並べる（少ない色を色で選ぶとき。 名前はツールチップで示す）
    new ColorSelectorCustomTab("パレット", [
        new ColorSelectorCustomColor("黒", "#FF000000"),
        new ColorSelectorCustomColor("白", "#FFFFFFFF"),
    ], 2),
];
```

- `Colors` が空のタブは表示しません（設定の途中で空になっても壊れない）。
- タブは開くたびに作るため、`CustomTabs` の差し替えは次に開いた一覧から反映されます。
- 題名には `ShowTabTitles` が効きます（タブが 2 つ以上あるときは切り替えに必要なので常に表示）。
- **色名は入力欄にも出ます**（選んだ色がカスタム タブの色と一致したとき。 不透明度があるときは `+{n}%` を足す）。

## 3. 使用例

```csharp
using EsUtil.Platform.Core.Palette;
using EsUtil.Feature.ColorSelector.MewUI;

var color = new ColorSelectorControl
{
    SelectedColor = EsColor.ToArgbHex("Red"),          // "#FFFF0000"
    ColorSortMode = ColorSortMode.ByName,
    TextFormat = ColorTextFormat.HexCode,               // 入力欄を #AARRGGBB で表示する
    Logger = loggerFactory.CreateLogger("ColorSelector"),
};
color.SelectedColorChanged += (_, _) => settings.CaptureBorderColor = color.SelectedColor;
color.ColorApplied += (_, _) => ApplyToSelection(color.SelectedColor);   // 同じ色を選び直したときも届く
```

## 4. 座標系と単位

寸法はすべて DIP です（入力欄の最小幅 120、現在色の四角 12・左の余白 7・四角と文字の間 5（文字は 24 から始まる）、間隔 4、格子のセル 32・色の四角 20・列数はタブごとの指定（`Columns`。 既定 0 = 一覧。 タイル表示は 10 列）、一覧の最大の高さ 360）。 一覧のポップアップはコンボボックスの左端を基準に置きます。 一覧の幅は**タブの行の幅・内容の幅のうち最も広いもの**（下限は格子 8 列分 = 256 DIP、上限なし。 親ウィンドウのクライアント領域に合わせる上限を設けないので、親ウィンドウより大きい一覧も出せます）であり、コントロールの幅は一覧へ引き継ぎません。 **各タブは「代表 / 色名 / テーマ / Picker」の題名の最大幅を最低幅とし**（1 タブの下限は 56 DIP = `MinTabWidth`）、それを超えるカスタム題名は実寸（Fit 幅）へ広げ、余りは表示中のタブへ配分します（非表示タブは含めません）。 幅に収まらないときは按分して詰め、はみ出しません。 題名を省略せず、水平スクロールを使わない一覧幅へ広げます。 一覧（`ListBox`）はその幅いっぱいに置くため、**スクロール バーはポップアップの右端**に来ます。 一覧は MewUI の `Popup` で出し（標準の影が付き、**所有ウィンドウの外側の押下と、所有ウィンドウの非アクティブ化で閉じます**。 ポップアップの内側の操作では閉じません）、枠の地色・枠線色・太さ・角の丸みはテーマの値（`ControlBackground` / `ControlBorder` / `ControlBorderThickness` / `ControlCornerRadius`）を使います。 リスト表示は横スクロールを使いません（縦のスクロール バーで幅が縮んでも、横スクロール バーを出して最後の行を隠さない）。 **表示モードやタブを切り替えたらポップアップの大きさを測り直す**ため、タイル表示からリスト表示へ切り替えても下が切れません。 タブの高さは 22 DIP、タブの行の右端の設定（歯車）ボタンは 22×22 DIP（`ColorSelectorMetrics.TabSettingsButtonWidth`）、設定タブの 1 行は高さ 26 DIP・行間 2 DIP、表示モードの切替ボタンは 105×20 DIP（3 UI 共通の寸法）で、2 等分した区画の中央へ置きます。

## 5. 制限事項

- **色名は Windows 標準**（`System.Drawing.KnownColor`。 システム色は除く）と代表色の日本語名であり、追加・変更はできません（コアの `ColorNames` / `RepresentativeColorPalette` が所有します）。 カスタム タブの色名は利用側が追加できます。
- **テーマの色はアプリ実行後に並びます**（`Application.Run` 前はパレットが無いため、一覧に並ばず「テーマ」タブも作りません）。 一覧は開くたびに作り直すため、起動後の一覧には並びます。
- **ComboBox に編集可はありません**（MewUI 0.23.0）。 文字の編集と表示は、コンボボックスの文字の位置へ重ねたテキスト入力が担います。
- **カラーピッカーは一覧の中へ埋め込めません**（MewUI の `ColorPicker` はドロップダウンです）。 「Picker」タブを選ぶと一覧を閉じてから **入力欄（コンボボックス）と同じ枠線**を持つピッカーのドロップダウンを開きます（2 つのドロップダウンを重ねません）。 ドロップダウン外をクリックして閉じても一覧は再表示しません。 **色の変更ログはピッカーを閉じたときの 1 回だけ**出します（変更のたびには出しません）。
- **カラーピッカーのタブの選択は覚えません**（MewUI の `ColorPicker` にタブがありません。 公開 API は `SelectedColor` / `Kind` / `ShowAlpha` だけで、`Kind` は `Wheel` / `Panel` / `Both` の構成を選ぶ値であり、利用者が切り替えるタブではありません。 ポップアップの中身も色相環・アルファ スライダー・数値入力だけで、タブの切り替えを持ちません）。 一覧（外側）のタブの選択は覚えます。
- **ピッカーの折り畳み時の見出しは表示しません**（1×1 の入れ物で切り取り、行の上へ「︿」が出ないようにしています）。
- **文字サイズは継承されません**（MewUI の要素は自分の値だけを使います）。 周囲の入力欄と揃える場合は `TextFontSize` を設定してください。
- **1 つの色だけを扱います**（複数色の同時編集は持ちません）。
- **タブが非常に多いとポップアップがウィンドウより広がります**（最後のタブを欠かさないため、幅の上限は設けません。 配置は MewUI のネイティブ ポップアップがモニターの作業領域で行うため、画面の幅を超える数では収まりません）。
