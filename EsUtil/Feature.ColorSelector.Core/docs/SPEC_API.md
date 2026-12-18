# EsUtil.Feature.ColorSelector.Core API リファレンス

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `ColorSelectorPresenter`](#21-colorselectorpresenter)
  - [2.2 `ColorSelectorLayoutMath`](#22-colorselectorlayoutmath)
  - [2.3 `ColorSelectorThemeColors`](#23-colorselectorthemecolors)
  - [2.4 `ColorSelectorMetrics`](#24-colorselectormetrics)
  - [2.5 データ型](#25-データ型)
  - [2.6 `ColorSelectorTabSettings` / `ColorSelectorTabSetting`](#26-colorselectortabsettings--colorselectortabsetting)
  - [2.7 `ColorSelectorTabSettingsStore` / `ColorSelectorTabKeys`](#27-colorselectortabsettingsstore--colorselectortabkeys)
- [3. 契約（利用者が守る・受け取る値）](#3-契約利用者が守る受け取る値)
- [4. 制限事項](#4-制限事項)

## 1. 前提条件

- 対象フレームワークは `net10.0-windows10.0.17763.0` です。
- 色名・色文字列の解析と整形は `EsUtil.Platform.Core` の `Palette`（`ColorString` / `ColorEntry` / `ColorValidation`）が単一所有します。
- テーマの色は UI が解決し、`ColorSelectorThemeColor`（識別子と `#AARRGGBB`）として渡します。

## 2. 公開 API

### 2.1 `ColorSelectorPresenter`

一覧のタブ・項目・表示テキスト・適用の計画を解決する提示層のファサードです。

| メンバー | 役割 |
| --- | --- |
| `CreateTabs(...)` | 表示の設定・表示モード・並び順・項目・カスタム タブから一覧のタブを作ります（カスタム → 代表 → 色名 → テーマ → Picker）。 |
| `CreateItems(themeItems, sortMode)` | テーマの色の項目と色名の項目を並べます。 |
| `ResolveTabForViewMode(tab, mode)` | 表示モードを反映した列数のタブ定義を返します。 |
| `FormatDisplayText(normalized, format, customTabs)` | 入力欄へ出す文字列（カスタム タブの色名を優先）を返します。 |
| `IsSameColor(left, right)` | 2 つの色文字列が同じカラーコード（不透明度を含む ARGB）を表すかを調べます。 解析できない値は一致しません。 |
| `FormatColorToolTip(color, tabs)` | 入力欄のツールチップ（`#AARRGGBB （表示色名+n%）`。 複数のタブが同じ色を定義する場合は表示色名を 「, 」区切りで列挙）を組み立てます。 不透明度 100% では `+n%` を省きます。 |
| `ResolveCustomName(normalized, customTabs)` | 色に一致するカスタム タブの色名を返します（値は色として比較します）。 |
| `ResolveCustomNameValue(text, customTabs)` | 入力された色名を保存値へ解決します（照合は大文字小文字を無視します）。 |
| `PlanItemSelection(item)` | 一覧の項目を選んだときの適用の計画を返します。 |
| `PlanPickerSelection(value)` | カラーピッカーで確定したときの適用の計画を返します。 |
| `PlanPickerRealtimeSelection(value)` | カラーピッカーのリアルタイム変更に対する適用の計画を返します。 |

### 2.2 `ColorSelectorLayoutMath`

レイアウトの状態を持たない純粋計算です。 文字の実寸は `Func<string, double>` で渡し、省略時は文字数からの近似を使います。

| メンバー | 役割 |
| --- | --- |
| `ShouldShowTabStrip(tabCount, showTabTitles)` | タブの行を出すかを決めます。 |
| `ApproximateTabTitleWidth(title)` | 題名の幅を文字数から近似します。 |
| `ResolveTabStripWidth(tabs, ..., trailingWidth)` | タブの行の幅を求めます（`trailingWidth` は右端に置くボタンの幅。 その前の余白も含めます）。 |
| `ResolveTabColumnWidths(tabs, width, ..., trailingWidth)` | タブごとの列幅を求めます（右端のボタンの幅はタブへ配らず、余りを均等に配り、収まらないときは按分します）。 |
| `ResolvePopupWidth(frameWidth, showTabStrip, tabs, contentWidth, ..., trailingWidth)` | 一覧の幅を求めます（格子 8 列分を下限にし、タブの行を出す場合は右端のボタンの幅も含めます）。 |
| `CalculateSwatchGridWidth(columns)` | 格子の幅（セルの大きさ × 列数）を求めます。 |
| `CalculateSwatchRows(itemCount, columns)` | 格子の行数を求めます。 |
| `ResolveVisibleRowRange(itemCount, verticalOffset, rowHeight, visibleHeight)` | 仮想化する一覧へ生成する行の範囲を求めます。 |
| `IsInToggleArea(x, width, toggleWidth)` | 押下が展開ボタンの範囲かを判定します。 |
| `ResolveToggleWidth(overlayWidth, overlayRightMargin, fallbackToggleWidth)` | 展開ボタンの操作領域の幅を求めます。 |

### 2.3 `ColorSelectorThemeColors`

| メンバー | 役割 |
| --- | --- |
| `LabelPrefix` | テーマの色の表示名の接頭辞（`テーマ:` の後ろに半角空白を置く）です。 |
| `CommonKeys` | 3 UI で共通の意味を持つテーマの色の識別子です（並び順が一覧の順序になります）。 |
| `GetLabel(key)` | 表示名を作ります。 |
| `CreateItem(color)` | テーマの色を項目へ変換します（解析できない値・アルファ 0 は `null`）。 |
| `CreateItems(colors)` | テーマから解決した色を項目の並びへ変換します。 |

### 2.4 `ColorSelectorMetrics`

3 UI で共有する寸法の既定値（DIP・列数）です。

| 定数 | 値 |
| --- | --- |
| `SwatchCellSize` | 32 |
| `TileSwatchColumns` | 10 |
| `MinPopupSwatchColumns` | 8 |
| `TabSpacing` | 4 |
| `MinTabWidth` | 56 |
| `CategoryTabFontSize` | 11 |
| `CategoryTabHorizontalPadding` | 8 |
| `TabSettingsButtonWidth` | 22 |

### 2.5 データ型

| 型 | 役割 |
| --- | --- |
| `ColorSelectorTabSpec` | 一覧の 1 タブ（題名・識別子・列数・項目・Picker か・行ごとの項目）。 `IsList` / `HasRows` / `GridColumns` / `GridRows` / `WithColumns` を持ちます。 |
| `ColorSelectorItem` | 一覧の 1 件（表示名・適用値・分類・テーマの識別子）。 `ToolTipText` は `#AARRGGBB （表示色名+n%）` のツールチップ表記を返します（不透明度 100% では `+n%` を省きます）。 |
| `ColorSelectorCategory` | 項目の分類（`Representative` / `Theme` / `Named` / `Custom`）。 |
| `ColorSelectorCustomTab` | 利用者が追加するタブ（題名・色の並び・列数、または行ごとの色）。 `IsList` を持ちます。 |
| `ColorSelectorCustomColor` | カスタム タブの 1 色（表示名と適用値）。 |
| `ColorSelectorThemeColor` | UI が解決したテーマの色（識別子と `#AARRGGBB`）。 |
| `ColorSelectorApplyPlan` | 適用の計画（適用する値・テーマの識別子・確定を通知するか）。 |
| `ColorSelectorTabSetting` | タブ 1 つの設定（`Key` と `IsVisible`）。 |
| `ColorSelectorTabSettings` | タブの表示・非表示と並び順の利用者設定（後述）。 |

### 2.6 `ColorSelectorTabSettings` / `ColorSelectorTabSetting`

一覧のタブの表示・非表示と並び順を UI 非依存で保持します。 設定タブのチェック ボックスとドラッグの並び替えは、この型の操作として実装されます。

| メンバー | 役割 |
| --- | --- |
| `Empty` | 未設定の状態（利用可能なタブを既定の順ですべて表示として扱います）。 |
| `Entries` | タブ 1 つの設定（`ColorSelectorTabSetting(string Key, bool IsVisible)`）の、非表示のタブも含む並び順の一覧。 |
| `ColorSelectorTabSettings(entries)` | 指定した並びの設定を作ります（重複した識別子は先頭だけを使い、空でなければ並び順も利用者が決めたものとして扱います）。 |
| `Normalize(availableTabs)` / `Normalize(availableTabs, baselineOrder)` | 利用可能なタブへ合わせた設定を返します（消えたタブを除き、新しいタブは並び順が未設定なら基準の並びへ、設定済みなら末尾へ表示として加えます）。 `baselineOrder` は API が指定する基準の並び順（識別子）です。 |
| `WithVisibility(key, isVisible)` / `WithVisibility(key, isVisible, availableTabs)` | タブの表示・非表示を変えた設定を返します。 最後の色を選べるタブ（Picker 以外）を隠す変更は行わず、同じ設定を返します。 `availableTabs` を渡す版は共有する生の設定として更新し（このコントロールに無いタブの設定は残す）、未設定の並び順を保ちます。 |
| `Move(key, targetIndex)` | タブを指定した位置へ移動した設定を返します（範囲外は端へ丸めます）。 |
| `WithOrder(orderedKeys)` / `WithOrder(orderedKeys, availableTabs)` | 列挙した並びへ並べ替えた設定を返します（指定しなかったタブは元の並びのまま末尾へ置きます）。 `availableTabs` を渡す版は共有する生の設定として更新し（このコントロールに無いタブは末尾へ残す）、利用者の並びとして扱います。 |
| `Apply(availableTabs)` / `Apply(availableTabs, baselineOrder)` | 利用可能なタブへ設定を当てはめ、表示するタブを並び順で返します。 |

### 2.7 `ColorSelectorTabSettingsStore` / `ColorSelectorTabKeys`

タブの設定を同じプロセス内の同じ `Tag` のコントロールで共有します（`Tag` は `Equals` と `GetHashCode` で比較し、`null` は共有しません）。 永続化はしません。

| メンバー | 役割 |
| --- | --- |
| `ColorSelectorTabSettingsStore.Get(tag)` | 指定した `Tag` の共有設定を返します（未設定・`null` は `Empty`）。 |
| `ColorSelectorTabSettingsStore.Set(tag, settings)` | 共有設定を設定し、その `Tag` を購読しているコントロールへ通知します（`null` の `Tag` は何もしません）。 |
| `ColorSelectorTabSettingsStore.Subscribe(tag, subscriber, onChanged)` | 変更を購読します（購読者は弱参照で保持します。 `onChanged` は購読者を直接捕まえず引数で受け取る静的ラムダを渡します）。 破棄で購読を解除します。 |
| `ColorSelectorTabSettingsStore.Clear()` | すべての共有設定を消去し、購読者へ `Empty` を通知します（テスト・ホストの初期化用）。 |
| `ColorSelectorTabKeys.Representative` / `Named` / `Theme` / `Picker` / `CustomPrefix` / `Custom(title)` | タブの識別子（`representative` / `named` / `theme` / `picker` / `custom:<題名>`）。 |

## 3. 契約（利用者が守る・受け取る値）

- **タブの並びは「カスタム → 代表 → 色名 → テーマ → Picker」**です。 中身の無いタブは作りません。
- **共有項目**: 代表色・色名・Picker の項目とタブ定義はプロセス内で共有されるため、戻り値のコレクションを書き換えないでください。
- **テーマの色**: 並び順は `ColorSelectorThemeColors.CommonKeys` が単一所有します。 UI 固有の色は共通の色の後ろへ足してください。
- **表示テキスト**: カスタム タブの色名との比較は色として行い、名前の照合は大文字小文字を無視します。
- **選択状態の一致**: 現在の色と同じカラーコード（不透明度を含む ARGB）の項目を選択状態として扱います。 一致の判定は `IsSameColor` が単一所有します。
- **ツールチップ**: 一覧・格子の各色は `#AARRGGBB （表示色名+n%）`（そのタブで定義されている色名）です。 入力欄のツールチップは同じ表記で、同じカラーコードを定義する複数のタブの表示色名を 「, 」区切りで列挙します（同じ表示色名は重複しません）。 不透明度が 100% のときは `+n%` を省きます。
- **列幅**: `ResolveTabColumnWidths` は最低幅を確保し、右端のボタン（`trailingWidth`）の幅を除いた残りを配ります。 幅に収まらないときは按分して詰めます。
- **利用者のタブ設定**: 並び順は非表示のタブを含む 1 つの並びで表し、表示するタブはその順序を保って抽出します。 色を選べるタブ（Picker 以外）が 1 つも表示されない状態にはできません（Picker だけになると一覧を開けず、設定タブへ戻れなくなるため）。 表示・非表示だけを切り替えた間は並び順が未設定のままなので、新しく加わったタブも利用可能なタブの並び（API の基準の並び順、未指定ならカスタム → 代表 → 色名 → テーマ → Picker）へ入ります。
- **API の基準の並び順と利用者の並び**: API が指定する `baselineOrder` は利用者が並べ替えていないタブにだけ効きます。 利用者が並べ替えた後は利用者の並びを優先し、API の基準の並びは使いません。
- **共有設定は生のまま保持する**: 共有ストアはコントロールごとに利用可能なタブが違うため正規化せず、各コントロールが自分の利用可能なタブへ当てはめて使います。 共有設定を更新するときは `WithVisibility(..., availableTabs)` / `WithOrder(..., availableTabs)` を使い、他コントロールにしかないタブの設定を消さないようにします。

## 4. 制限事項

- UI フレームワークの要素・テーマ・文字計測は扱いません（UI 層が担います）。
- テーマの色の解決は UI ごとに異なるため、本アセンブリは解決方法を持ちません。
