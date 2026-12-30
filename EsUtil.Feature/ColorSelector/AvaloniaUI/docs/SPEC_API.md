# EsUtil.Feature.ColorSelector.AvaloniaUI API リファレンス

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `ColorSelectorControl`](#21-colorselectorcontrol)
  - [2.2 入力の扱い](#22-入力の扱い)
  - [2.3 カスタム タブの型](#23-カスタム-タブの型)
  - [2.4 テーマの色](#24-テーマの色)
- [3. 使用例](#3-使用例)
- [4. 座標系と単位](#4-座標系と単位)
  - [4.1 カラーピッカーと ColorView テーマ](#41-カラーピッカーと-colorview-テーマ)
- [5. 制限事項](#5-制限事項)

---

## 1. 前提条件

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| UI フレームワーク | Avalonia 12.1 以降（`Avalonia.Controls.ColorPicker` の `ColorView` を利用） |
| 色名と色文字列 | `EsUtil.Platform.Core` の `Palette`（`ColorNames` / `ColorString` / `ColorValidation` / `ColorEntry` / `ColorSortMode` / `ColorTextFormat` / `ColorSelectorViewMode`） |
| 一覧の構成と計算 | `EsUtil.Feature.ColorSelector.Core`（`ColorSelectorPresenter` / `ColorSelectorLayoutMath` / `ColorSelectorTabSettings` / `ColorSelectorThemeColors`） |

## 2. 公開 API

### 2.1 `ColorSelectorControl`

色を選ぶ複合コントロールです（基底は `Avalonia.Controls.UserControl`。 `public sealed partial class`）。

標準の**コンボボックス**（枠・入力欄・展開ボタン）を入力欄とし、その左に**現在色の四角**を重ねて「■ + 色名」で表示します。 展開ボタンを押すと、標準の一覧の代わりにタブ付きのフライアウトを出します。

| メンバー | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| `SelectedColor` | `string` | `#FFFFFFFF` | 選択中の色（**保存値** `#AARRGGBB`・TwoWay バインド対応）。 色名や `+{n}%` を設定すると正規化される。 設定すると入力欄・一覧の選択が追従する |
| `SelectedThemeColor` | `string?` | `null` | 選択中の**テーマの色の識別子**（例: `背景`・TwoWay バインド対応）。 値を持つ間は `SelectedColor` をそのときのテーマの色へ解決し直す（明暗・アクセントの変更に追随する）。 色名・カラーコードを選ぶと `null` に戻る |
| `ThemeColorKeys` | `IReadOnlyList<string>`（static・get） | UI ごとの一覧 | `SelectedThemeColor` へ設定できる識別子の一覧（並びは一覧と同じ）。 設定画面の選択肢と保存値の検証に使う |
| `TryResolveThemeColor(string key, out string hex)` | method（public） | - | 識別子（`背景` など）から、そのときのテーマの色（`#AARRGGBB`）を解決する。 その UI に無い色は false（一覧と同じ解決を使う） |
| `RequestApply()` | method（public） | - | 現在の有効な入力を確定し、一覧やカラーピッカーと同じ方法で `ColorApplied` を通知する。 無効な入力の場合は通知しない |
| `ColorSortMode` | `ColorSortMode`（コア） | `ByHue` | 一覧（タブ「色名」）の並び順（`ByName` / `ByHue`）。 テーマの色は意味の順で固定 |
| 一覧のタブ | （UI の要素） | 代表 / 色名 / テーマ / Picker | 展開ボタン（右端）、または `Alt+↓` / `F4` でタブ付きの一覧を出す。 標準タブは **代表 → 色名 → テーマ → Picker**、カスタム タブは先頭へ複数追加する（`ShowRepresentativeTab` / `ShowNamedColorTab` / `ShowThemeColorTab` / `ShowPickerTab` / `ShowCustomTabs` で取捨し、`CustomTabs` と表示モードで構成する）。 テーマの色は数が多いため、色名と同じ一覧へ混ぜない。 **一覧を開いても枠（入力欄）の幅は変えない**（一覧だけを、タブの行・内容のうち最も広い幅へ広げ、コントロールの幅は一覧へ引き継がない。スクロール バーを右端へそろえる）。 **各タブは「代表 / 色名 / テーマ / Picker」の題名の最大幅を最低幅とし**、それを超えるカスタム題名は実寸（Fit 幅）へ広げ、余りは表示中のタブへ配分する（非表示タブを含めない）。 幅に収まらないときは按分して詰め、はみ出さない。 **タブの行の右端に設定（歯車）ボタン**を置き、押すと設定タブが開く（非表示のタブも含む各タブ（カスタム タブを含む）を並べ、チェック ボックスで表示・非表示を切り替え、行の左端のつまみのドラッグで並び順を変更できる。 並び順はタブの並びへ反映される。 最後の色を選べるタブは非表示にできない。 設定はコアの `ColorSelectorTabSettings` が保持し、同じ `TabSettingsGroup` のコントロールでは同じプロセス内で共有する（`TabSettingsGroup` が null の場合はインスタンス固有）。 永続化しない）。 前回選んだタブから開く。 カラーピッカーのタブ（スペクトル / パレット / 成分）の選択も覚える。 現在入力されている値と同じカラーコード（不透明度を含む）の項目は、リスト表示・タイル表示とも選択状態の外観で示す |
| `TabOrder` | `IReadOnlyList<string>` | 空 | API が指定するタブの**基準の並び順**（タブの識別子は `ColorSelectorTabKeys`。 カスタム タブは `ColorSelectorTabKeys.CreateCustom(title)`）。 指定しなかったタブは既定の順序のまま末尾へ置く。 利用者が設定タブで並べ替えた共有設定がある場合は利用者の並びを優先する。 表示・非表示は変えない |
| `TabSettingsGroup` | `string?` | `null` | タブの表示・非表示と並び順の共有設定をグループ分けするキー。 同じ文字列のコントロール同士で同じプロセス内で共有する（大文字小文字を区別する）。 `null` の場合はインスタンス固有。 変更すると共有設定の購読を張り直し、`TabSettings` の取得結果と開いている一覧を更新する |
| `TabSettings` | `ColorSelectorTabSettings`（コア） | 利用可能なタブを既定の順ですべて表示 | 一覧のタブの表示・非表示と並び順の**実効設定**。 取得は現在の利用可能なタブ・同じ `TabSettingsGroup` の共有設定・`TabOrder` の基準を当てはめた結果を返す。 設定はこのコントロールの利用可能なタブへ正規化して共有設定へ書き込み、同じ `TabSettingsGroup` の他のコントロールへ通知する（`TabSettingsGroup` が null の場合はインスタンス固有）。 このコントロールに無いタブの設定は残す。 `ColorSelectorTabSettings.Empty` を設定すると表示と未設定の並びへ戻す。 最後の色を選べるタブは非表示にできない。 null は `ArgumentNullException` |
| `ShowSettingsTab` | `bool` | `true` | タブの行の右端に設定タブ（歯車ボタン）を表示するか。 false の場合は歯車ボタンを出さず、利用者は設定タブを開けない（タブの幅の計算からも歯車ボタンの幅を除く） |
| `CanReorderTabs` | `bool` | `true` | 設定タブで行の左端のつまみのドラッグによる並べ替えを許可するか。 false の場合はつまみを出さず、チェック ボックスによる表示・非表示の切り替えだけを使える |
| `ShowThemeColors` | `bool` | `true`（取得または設定） | 一覧の先頭に **UI のテーマの色をすべて**並べる（共通の 20 色を「背景 / レイヤー / カード / コントロールの背景 / コントロールの枠線 / 区切り線 / 文字 / 副次テキスト / 無効の文字 / 無効の背景 / アクセント / アクセント（淡）/ アクセント（濃）/ アクセント文字 / アクセント上の文字 / 選択の背景 / ホバーの背景 / 押下の背景 / フォーカス / エラー」の順に並べ、その UI にしか無い色（三次テキスト・成功・注意・スクロール バーなど）を後ろへ足す）。 値は一覧を開くたびにテーマから解決する（明暗の切替・アクセント色の変更に追随） |
| `ShowCustomTabs` | `bool` | `true` | カスタム タブを表示するか（`CustomTabs` が空のときは表示しない） |
| `ShowThemeColorTab` | `bool` | `true` | 一覧の「テーマ」タブを表示するか（中身が無いときは表示しない） |
| `ShowNamedColorTab` | `bool` | `true` | 一覧の「色名」タブを表示するか |
| `ShowPickerTab` | `bool` | `true` | 一覧の「Picker」タブを表示するか（一覧を閉じ、カラーピッカーを別ポップアップへ表示する） |
| `ShowRepresentativeTab` | `bool` | `true` | 一覧の「代表」タブを表示するか |
| `RepresentativeViewMode` | `ColorSelectorViewMode` | `SwatchGrid` | 代表色タブを「リスト表示」または「タイル表示」で表示するか。 タイル表示は色相の系統ごとの行（無彩色 8 色、赤 → 橙 → 茶 → ベージュ → 黄 → 黄緑 → 緑 → 青緑 → 水色 → 青 → 藍 → 紫 → 桃の 13 系統 × 8 色）で改行し、列数は固定しない（行は `RepresentativeColorPalette.Rows` が単一所有する） |
| `NamedViewMode` | `ColorSelectorViewMode` | `List` | 色名タブを「リスト表示」または「タイル表示」で表示するか |
| `ShowTabTitles` | `bool` | `true` | タブが **1 つだけ**のときに題名の行を出すか。 2 つ以上あるときは切り替えに必要なので常に出す |
| `CustomTabs` | `IReadOnlyList<ColorSelectorCustomTab>` | 空 | 一覧へ追加する「カスタム」タブ（題名 + 色名/色コードの並び + ■ の列数）。 複数指定できる（題名は一意である必要があり、重複する題名は `ArgumentException` を送出する）。 `Colors` が空のタブは表示しない。 **列数 0（`Rows` なし）は色名付きの一覧、1 以上は ■ だけの格子（その列数）、`Rows`（1 要素が 1 行のジャグ配列）があるときは行ごとに改行する格子（列数は最も長い行に合わせる）** |
| `TextFormat` | `ColorTextFormat`（コア） | `NameWithAlpha` | **入力欄**の表記（`NameWithAlpha` = `{色名}+{%}` / `HexCode` = `#AARRGGBB`）。 色名は表示中のタブを左から順に探し、最初に一致した 1 つの色名だけを表示する（不透明度があるときは `+{n}%`）。 一覧の項目は常に色名。 一覧・格子の各色のツールチップは `#AARRGGBB （表示色名+n%）`（そのタブで定義されている色名、不透明度 100% では `+n%` を省略）、入力欄のツールチップは同じ表記で、同じカラーコードを定義する複数のタブの表示色名を 「, 」区切りで列挙する。 テーマの色を選んでいる間は入力欄が識別子（例: `背景`）になる |
| `TextFontSize` | `double` | `NaN`（親（テーマ）の値を継承） | 入力欄の文字サイズ（DIP） |
| `ShouldHighlightBorderOnError` | `bool` | `false` | 現在の入力が無効な間、外周の枠線を赤にする（既定は無効） |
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

カスタム タブに登録した色名も有効な入力として扱います（`ColorSelectorPresenter.EvaluateInput` が単一所有する）。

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

### 2.4 テーマの色

| 型 | メンバー | 説明 |
| --- | --- | --- |
| `ColorSelectorThemeColor` | `Key` / `Value` | UI がテーマから解決した 1 色（識別子と `#AARRGGBB`） |
| `ColorSelectorThemeColors` | `CommonKeys` / `TryCreateItem(color, out item)` / `CreateItems(colors)` | 3 UI で共通のテーマの色の並び（20 色）と、一覧の項目への変換（表示名は識別子そのまま。 解析できない値・透過は項目にしない） |

テーマの色の解決は UI が行い（`ColorSelectorThemeColors.CommonKeys` の順に並べ、その UI にしか無い色を後ろへ足す）、`SelectedThemeColor` は識別子で保持します。

## 3. 使用例

```csharp
using EsUtil.Platform.Core.Palette;
using EsUtil.Feature.ColorSelector.AvaloniaUI;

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

寸法はすべて DIP です（格子のセル 32、色の四角 20、タブの高さ 22、タブの行の右端の設定（歯車）ボタンの幅 22、設定タブの 1 行の高さ 26・行間 2、表示モードの切替ボタン 105×20、一覧の最大の高さ 360、入力欄の左の現在色の四角 12・左の余白 7、タブの間隔 4）。 入力欄と展開ボタンは標準のコンボボックスが持つ寸法に従います。 一覧は `Flyout` で出し、標準テーマの `FlyoutThemeMaxWidth` による幅の上限を外します（親ウィンドウより大きい一覧も出せる。 画面の外へ出ない位置はフライアウトが決める）。 一覧の幅は `max(格子 8 列分の幅（256 DIP）, タブの行の幅, 内容の幅)` で、コントロールの幅は一覧へ引き継ぎません。 タブの列は「代表 / 色名 / テーマ / Picker」の題名の最大幅を最低幅とし、それを超えるカスタム題名は実寸へ広げます（余りは表示中のタブへ均等に配り、幅に収まらないときは按分して詰めます）。 カラーピッカーは一覧とは別ポップアップへ開くため、一覧の幅へピッカー専用幅を含めません。 一覧はその幅いっぱいに置くため、**スクロール バーは一覧の右端**に来ます。

### 4.1 カラーピッカーと ColorView テーマ

「Picker」タブを選ぶと一覧を閉じ、枠線と背景を持つ別の `Flyout` へリアルタイム反映の `ColorView` を表示します。 OK / キャンセルは表示しません。 ピッカーを閉じても一覧は再表示しません。 `ColorView` のタブ（スペクトル / パレット / 成分）の選択はコントロールが覚え、次に開いたときに前回のタブで始まります（永続化はしない）。

**ホストは `ColorView` のテーマを `Application.Styles` へ `StyleInclude` で取り込んでください**。

```xml
<Application.Styles>
    <FluentTheme />
    <StyleInclude Source="avares://Avalonia.Controls.ColorPicker/Themes/Fluent/Fluent.xaml" />
</Application.Styles>
```

- フライアウトはオーバーレイ レイヤーへ表示されるため、コントロールのローカル Styles では `ColorView` へ伝播しません。
- 取り込みを忘れるとカラーピッカーがテーマ未適用（既定の見た目）で表示されます（例外にはなりません）。
- 本コントロールは実行時の XAML 解決を行いません（トリミング / Native AOT では失敗するため、自動適用はしません）。

## 5. 制限事項

- **色名は Windows 標準**（`System.Drawing.KnownColor`。 システム色は除く）と代表色の日本語名であり、追加・変更はできません（コアの `ColorNames` / `RepresentativeColorPalette` が所有します）。 カスタム タブの色名は利用側が追加できます。
- **タブの表示・非表示と並び順の利用者設定は永続化しません**（同じ `TabSettingsGroup` のコントロールでは同じプロセス内で共有し、`TabSettingsGroup` が null の場合はインスタンス固有です。 アプリの再起動後は API の既定へ戻ります）。
- **`ColorView` のテーマは自動適用しません**（§4.1 のとおりホストが取り込みます）。
- **1 つの色だけを扱います**（複数色の同時編集は持ちません）。
