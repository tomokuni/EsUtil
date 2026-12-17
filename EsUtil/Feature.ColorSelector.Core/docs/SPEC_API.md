# EsUtil.Feature.ColorSelector.Core API リファレンス

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 `ColorSelectorPresenter`](#21-colorselectorpresenter)
  - [2.2 `ColorSelectorLayoutMath`](#22-colorselectorlayoutmath)
  - [2.3 `ColorSelectorThemeColors`](#23-colorselectorthemecolors)
  - [2.4 `ColorSelectorMetrics`](#24-colorselectormetrics)
  - [2.5 データ型](#25-データ型)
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
| `ResolveTabStripWidth(tabs, ...)` | タブの行の幅を求めます。 |
| `ResolveTabColumnWidths(tabs, width, ...)` | タブごとの列幅を求めます（余りを均等に配り、収まらないときは按分します）。 |
| `ResolvePopupWidth(frameWidth, showTabStrip, tabs, contentWidth, ...)` | 一覧の幅を求めます（格子 8 列分を下限にします）。 |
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

### 2.5 データ型

| 型 | 役割 |
| --- | --- |
| `ColorSelectorTabSpec` | 一覧の 1 タブ（題名・識別子・列数・項目・Picker か・行ごとの項目）。 `IsList` / `HasRows` / `GridColumns` / `GridRows` / `WithColumns` を持ちます。 |
| `ColorSelectorItem` | 一覧の 1 件（表示名・適用値・分類・テーマの識別子）。 |
| `ColorSelectorCategory` | 項目の分類（`Representative` / `Theme` / `Named` / `Custom`）。 |
| `ColorSelectorCustomTab` | 利用者が追加するタブ（題名・色の並び・列数、または行ごとの色）。 `IsList` を持ちます。 |
| `ColorSelectorCustomColor` | カスタム タブの 1 色（表示名と適用値）。 |
| `ColorSelectorThemeColor` | UI が解決したテーマの色（識別子と `#AARRGGBB`）。 |
| `ColorSelectorApplyPlan` | 適用の計画（適用する値・テーマの識別子・確定を通知するか）。 |

## 3. 契約（利用者が守る・受け取る値）

- **タブの並びは「カスタム → 代表 → 色名 → テーマ → Picker」**です。 中身の無いタブは作りません。
- **共有項目**: 代表色・色名・Picker の項目とタブ定義はプロセス内で共有されるため、戻り値のコレクションを書き換えないでください。
- **テーマの色**: 並び順は `ColorSelectorThemeColors.CommonKeys` が単一所有します。 UI 固有の色は共通の色の後ろへ足してください。
- **表示テキスト**: カスタム タブの色名との比較は色として行い、名前の照合は大文字小文字を無視します。
- **列幅**: `ResolveTabColumnWidths` は最低幅を確保し、余りを均等に配ります。 幅に収まらないときは按分して詰めます。

## 4. 制限事項

- UI フレームワークの要素・テーマ・文字計測は扱いません（UI 層が担います）。
- テーマの色の解決は UI ごとに異なるため、本アセンブリは解決方法を持ちません。
