# EsUtil.Ui.AvaloniaUI.ColorSelector サンプルアプリケーション

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 実行方法](#2-実行方法)
- [3. 操作方法](#3-操作方法)
- [4. 検証項目（動作確認チェックリスト）](#4-検証項目動作確認チェックリスト)
- [5. 構成](#5-構成)
- [6. 使い方（初めての方向け）](#6-使い方初めての方向け)
- [7. バリデーション動作の確認](#7-バリデーション動作の確認)
- [8. AXAML での利用パターン](#8-axaml-での利用パターン)

---

## 1. 概要

`ColorSelector/sample/` にある **ColorSelectorControl 動作確認用の独立したサンプルアプリケーション**です。

- `ColorSelectorControl`（`EsUtil.Ui.AvaloniaUI.ColorSelector.ColorSelectorControl`）を実際に Visual Tree へ配置して動作を確認できます。
- 色名 / 16進コードのテキスト入力、ドロップダウン選択、カラーピッカー（ColorView Flyout）の動作を確認できます。
- 公開プロパティ（`SelectedColor` / `ColorSortMode` / `TextFormat` / `TextFontSize` / `TextMinWidth` / `TextMaxWidth` / `TextWidth` / `HighlightBorderOnError`）のバインドと動的変更を確認できます。
- バリデーション状態（`HasValidationError` / `ValidationErrorMessage`）の読み取りを確認できます。
- 設定タブ（歯車ボタン）からタブの表示・非表示と並び順を設定でき、先頭 2 行（同じ `Tag`）ではその設定を共有します。 `TabOrder` / `ShowSettingsTab` / `AllowTabReorder` も画面から切り替えられます。

---

## 2. 実行方法

```powershell
dotnet run --project EsUtil.Ui.AvaloniaUI/ColorSelector/sample/EsUtil.Ui.AvaloniaUI.ColorSelector.Sample.csproj
```

リリース構成で実行する場合:

```powershell
dotnet run -c Release --project EsUtil.Ui.AvaloniaUI/ColorSelector/sample/EsUtil.Ui.AvaloniaUI.ColorSelector.Sample.csproj
```

---

## 3. 操作方法

| 要素 | 内容 |
| --- | --- |
| 「表示テーマ」を切り替える | サンプル共通の設定行（`SampleTheme`）。 コントロールはフレームワークのテーマから明暗を読むため、指定は不要 |
| 選択色プレビュー | `SelectedColor` を公開コンバーター（`StringToBrushConverter`）で Brush 化して表示 |
| 色相順（ByHue）の ColorSelectorControl | `ColorSortMode="ByHue"` でドロップダウンが色相順 |
| 色名順（ByName）の ColorSelectorControl | `ColorSortMode="ByName"` でドロップダウンが色名順 |
| 入力欄のサイズと文字サイズ | `TextFontSize` / `TextMinWidth` / `TextMaxWidth` / `TextWidth` を外部制御 |
| バリデーション状態表示 | メインの ColorSelectorControl から `HasValidationError` / `ValidationErrorMessage` を読み取り表示 |
| 設定パネル | `ColorSortMode` 切替 / `TextFormat` 切替 / `HighlightBorderOnError` ON/OFF / `TextMinWidth` スライダー / 現在値の表示 |
| カスタムタブの表示と追加 | 「カスタムタブを表示」は `ShowCustomTabs` を切り替え、「カスタムタブを追加」は `CustomTabs` にタブ定義を設定する。 表示を OFF にしても追加済みの定義は残る。「20 列の格子タブを追加」は 20 列 × 3 行（60 色）の格子タブだけを `CustomTabs` へ追加・削除する（一覧の幅が親ウィンドウより広がる確認用） |
| 設定タブ（歯車）とタブ設定の共有 | タブの行の右端の歯車ボタンを押すと設定タブが開き、利用可能なタブ（カスタム タブを含む。 非表示のタブも含む）の表示・非表示（チェック ボックス）と並び順（行の左端のつまみのドラッグ）を設定できる。 設定は先頭 2 行（`Tag = "sample-shared"`）で共有され、3 行目は別の `Tag`（`"sample-other"`）、4 行目は `Tag` なし（null）のため共有されない。「タブ設定を消去（Tag 共有を初期化）」は共有ストアを消去して既定へ戻す |
| タブの構成（API） | 「設定タブ（歯車）を表示」は `ShowSettingsTab`、「設定タブの並び替えを許可」は `AllowTabReorder`、「タブの並び順（API）」は `TabOrder`（既定 / Picker 先頭 / 色名 先頭 / カスタム 先頭）をすべての行へ設定する。 API が非表示にしたタブは表示できず、利用者が並べ替えた後は利用者の並びが `TabOrder` より優先される |
| ウィンドウの大きさと位置 | 「ウィンドウの大きさ」（既定 1400×900 / 狭い 600×520 / 低い 1400×520 DIP）と「ウィンドウの位置」（既定 / 画面の右下へ寄せる）で、サンプル ウィンドウの大きさと画面内の位置を変える（一覧の幅・はみ出し・反転を実画面で確かめるため）。 狭いときは右の内容を横スクロールして、入力欄の右端（展開ボタン）を見える位置へ寄せる |
| 単独タブの題名 | 「単独タブの題名を表示」は `ShowTabTitles` を切り替える。 タブが 1 つだけのときだけ効き、タブが 2 つ以上なら切り替えに必要なので常に表示する |
| カラーピッカーボタン | 各 ColorSelectorControl 右側の「…」ボタンから ColorView Flyout を起動 |
| 「先頭をテーマ色へ（SelectedThemeColor）」/「テーマ色名を解決（TryResolveThemeColor）」/「テーマ色の一覧を状態へ（ThemeColorKeys）」ボタン | 先頭の行をテーマ色へ切り替え（`SelectedThemeColor`）、テーマ色名を色へ解決し（`TryResolveThemeColor`）、テーマ色の一覧（`ThemeColorKeys`）を状態の行へ出す |
| 重複した API の確認 | 同じ色を選び直したときも `ColorApplied`、値が変わったときだけ `SelectedColorChanged` が発生する（状態の行で確認できる） |

---

## 4. 検証項目（動作確認チェックリスト）

- [ ] テキスト入力で色名（`Red`）と16進コード（`#FF0000`）の両方が反映される
- [ ] ドロップダウンで色を選択すると `SelectedColor` が更新され、スウォッチ・プレビューに反映される
- [ ] `ColorSortMode` 切替でドロップダウン（タブ「色名」）の並び順が変わる（色相順 / 色名順）
- [ ] 「…」ボタンでカラーピッカー（ColorView Flyout）が開き、色の変更がリアルタイムに反映される
- [ ] 無効な色を入力してフォーカスを外すと最終有効値へ復帰し、枠線が赤くなる（HighlightBorderOnError 時）
- [ ] `TextMinWidth` / `TextMaxWidth` / `TextWidth` の変更がレイアウトに反映される
- [ ] `TextFontSize` の設定が入力欄へ反映される（未設定は親の文字サイズを継承する）
- [ ] タブの行の右端の歯車ボタンで設定タブが開き、チェック ボックスでタブの表示・非表示、行の左端のつまみのドラッグで並び順を変更できる
- [ ] 先頭 2 行のいずれかでタブの表示・非表示や並び順を変えると、もう一方の行（同じ `Tag`）のタブにも反映される（3 行目・4 行目には反映されない）
- [ ] 「タブ設定を消去（Tag 共有を初期化）」を押すと、先頭 2 行のタブ設定が既定へ戻る
- [ ] 「設定タブ（歯車）を表示」を OFF にすると歯車ボタンが消え、設定タブを開けない。 ON へ戻すと再び開ける
- [ ] 「設定タブの並び替えを許可」を OFF にすると設定タブにドラッグのつまみ（≡）が消え、表示・非表示の切り替えだけができる
- [ ] 「タブの並び順（API）」を変えるとタブの並びが変わる（利用者が並べ替えた後は利用者の並びが優先される）

---

## 5. 構成

```text
EsUtil.Ui.AvaloniaUI/ColorSelector/sample/
├── EsUtil.Ui.AvaloniaUI.ColorSelector.Sample.csproj   # サンプルアプリのプロジェクト（net10.0）
├── app.manifest                 # Windows DPI 設定（PerMonitorV2）
├── Program.cs                   # エントリポイント
├── App.axaml / App.axaml.cs     # アプリケーション定義（FluentTheme）
├── ViewModels/
│   └── MainWindowViewModel.cs   # 色の保持（各コントロールへ双方向バインド）
├── Views/
```

---

## 6. 使い方（初めての方向け）

1. **色名 / 16進コードの入力**: 任意の ColorSelectorControl のテキスト欄に色名（`Red`）または16進コード（`#FF0000`）を入力します。 入力のたびに選択色が更新され、プレビュー・スウォッチへ反映されます。
2. **ドロップダウン選択**: ▼ を開いて色を選ぶと、テキスト選択状態が自動解除されて選択色が反映されます。
3. **カラーピッカー（…ボタン）**: 右側の「…」ボタンから ColorView の Flyout が開きます。 色を変更すると保存値へリアルタイムに反映され、OK / キャンセルは表示しません。
4. **並び順の切替**: 設定パネルの「並び順」で色相順（ByHue）と色名順（ByName）を切り替えます（全コントロールへ連動。 タブ「色名」の並びが変わります）。
5. **バリデーション**: 無効な色（例: `zzz`）を入力してフォーカスを外すと、最終有効値へ自動復帰します。 `HighlightBorderOnError` を ON にすると枠線が赤くなります。
6. **入力欄のレイアウト**: 設定パネルの `TextMinWidth` で幅を変更できます（レイアウト確認用）。

---

## 7. バリデーション動作の確認

無効な色（例: `zzz`）を入力してフォーカスを外すと:

1. `HasValidationError` が `true` になり、`ValidationErrorMessage` に `"無効な色コードです。"` が設定される
2. `HighlightBorderOnError="True"` の場合、外周の枠線が赤くなる
3. フォーカス喪失時に**最終有効値**へ自動復帰する（`SelectedColor` が最後に有効だった色に戻る）

---

## 8. AXAML での利用パターン

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:cp="clr-namespace:EsUtil.Ui.AvaloniaUI.ColorSelector;assembly=EsUtil.Ui.AvaloniaUI.ColorSelector">
    <StackPanel>
        <cp:ColorSelectorControl SelectedColor="{Binding BorderColor, Mode=TwoWay}"
                               ColorSortMode="ByHue"
                               HighlightBorderOnError="True"
                               Width="300" />
    </StackPanel>
</Window>
```
