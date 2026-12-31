# EsUtil.Feature.ColorSelector.AvaloniaUI

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ColorSelector.AvaloniaUI.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![Avalonia](https://img.shields.io/badge/UI-Avalonia-8D46D6)
![License](https://img.shields.io/badge/License-MIT-3DA639)

Avalonia UI 用の色選択コントロールです。 色名・16 進コードの入力、タブ付きの一覧からの選択、カラーピッカー（`ColorView`）を 1 つにまとめ、選択色の検証まで行います。

**色名の表と色文字列の解釈はコア（`EsUtil.Platform.Core` の `Palette`）が単一所有**します。 そのため MewUI 版・WinUI 3 版と**同じ入力・同じ保存値・同じ並び順**になります（UI ごとに規則を持ちません）。 一覧のタブ構成・表示テキスト・ツールチップ・レイアウト計算は `EsUtil.Feature.ColorSelector.Core` が単一所有します。

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 機能一覧](#2-機能一覧)
- [3. システム要件](#3-システム要件)
- [4. インストール](#4-インストール)
- [5. クイックスタート](#5-クイックスタート)
  - [5.1 AXAML](#51-axaml)
  - [5.2 Code-behind](#52-code-behind)
  - [5.3 ColorView テーマ（ホストが取り込む）](#53-colorview-テーマホストが取り込む)
- [6. 操作](#6-操作)
- [7. カスタマイズ](#7-カスタマイズ)
- [8. ログ](#8-ログ)
- [9. 未対応](#9-未対応)
- [10. サンプルアプリケーション](#10-サンプルアプリケーション)
- [11. ドキュメント](#11-ドキュメント)
- [12. プロジェクト構成](#12-プロジェクト構成)
- [13. テスト](#13-テスト)
- [14. ライセンス](#14-ライセンス)

---

## 1. 概要

`ColorSelectorControl` は 1 行の複合コントロールです。 **標準のコンボボックス**を入力欄とし、その左に**現在色の四角**を重ねて「■ + 色名」で表示します。 一覧は展開ボタンを押すと出るタブ付きのフライアウト（代表 / 色名 / テーマ / Picker）で、カスタム タブは先頭へ複数追加できます。

- **自前の枠・▼・… のボタン・区切りの線は作りません**（標準のコンボボックスをそのまま使います）。
- **入力欄は「■ + 色名」で表示**します（現在色の四角を入力欄の左へ重ね、文字はその右から始める。 文字は上下の中央にそろえる）。 無効な入力の間は四角を隠します。
- **保存値**は `#AARRGGBB`（アルファが先頭。 例: `#80FF0000`）です（設定ファイルへそのまま保存できます）。
- **画面表示**は既定で `{色名または #RRGGBB}+{不透明度%}`（100% なら `+…` を省く。 例: `Red+50%`）です。 `TextFormat` で `#AARRGGBB` へ切り替えられます。
- **表示中のタブの色名を入力欄に出します**（表示中のタブを左から順に探し、最初に一致した 1 つの色名を出す。 不透明度があるときは `+{n}%` を足す。 ツールチップは一致する複数のタブの色名を列挙します）。
- 入力は色名 / `#RRGGBB` / `#AARRGGBB` / それらに `+{0〜100}%` を付けた形を受け付けます（代表色の日本語名、カスタムの色名、全角の `＋` / `％` も受け付けます）。
- 一覧・格子の各色と入力欄のツールチップに「`#AARRGGBB` （表示色名+n%）」を表示します（入力欄は同じ色を定義する複数のタブの色名を 「, 」区切りで列挙します）。

## 2. 機能一覧

- 色名・16 進コードのテキスト入力（色名、16 進コード、`+{n}%` の不透明度、カスタム タブの色名を受け付ける）
- **標準のコンボボックス**による入力欄と一覧の表示（自前の枠・▼・… を作らない）
- **入力欄は「■ + 色名」で表示**（現在色の四角を入力欄の左に重ね、文字はその右から始める。 文字は上下の中央にそろえる）
- 一覧はタブで切り替える（**代表 / 色名 / テーマ / Picker**。 カスタム タブは先頭へ複数追加できる。 色名は色相順 / 色名順）
- **カスタム タブ**（`CustomTabs`。 題名と色名/色コードを動的に指定。 複数可。 **一覧**と**■ だけの格子**を選べる（列数 0 = 一覧 / 1 以上 = 格子。 **行ごとの色（`Rows`。 ジャグ配列）を渡すと列数は固定せず行ごとに改行して並べる**））
- **表示中のタブの色名を入力欄に表示**（表示中のタブを左から順に探し、最初に一致した 1 つの色名を出す。 不透明度があるときは `+{n}%`）
- Picker タブで一覧を閉じ、枠線と背景を持つ別ポップアップへカラーピッカー（`ColorView`）をリアルタイム反映で表示する。 OK / キャンセルは表示せず、ポップアップ外のクリックで閉じても一覧は再表示しない
- テーマの色の一覧（タブ「テーマ」）からの選択と、テーマの変更への追随（選んだテーマの色は明暗・アクセントの変更に追随）
- **色を確定したときの通知**（`ColorApplied`。 一覧・カラーピッカーで**同じ色を選び直したときも**発生する）
- 入力の検証（無効な入力はエラー状態になり、フォーカスを外すと最後の有効値へ戻る）
- バリデーション失敗時の枠線強調（`ShouldHighlightBorderOnError`）
- 入力欄の表記を切替可能（`TextFormat`。 色名 + 不透明度 / `#AARRGGBB`）
- 一覧・格子の各色と入力欄のツールチップ（`#AARRGGBB （表示色名+n%）`。 不透明度 100% では `+n%` を省略）
- 現在入力されている値と同じカラーコード（不透明度を含む）の一覧・格子の項目を選択状態の外観で表示
- タブの表示切替（`ShowCustomTabs` / `ShowRepresentativeTab` / `ShowThemeColorTab` / `ShowNamedColorTab` / `ShowPickerTab`）
- **タブの表示・非表示と並び順を利用者が設定できる**（タブの行の右端の歯車ボタンを押すと設定タブが開き、各タブ（カスタム タブを含む）の表示・非表示をチェック ボックスで切り替え、行の左端のつまみのドラッグで並び順を変更できる。 並び順は一覧のタブへ反映される。 最後の色を選べるタブは非表示にできない。 同じ `TabSettingsGroup` のコントロールとは同じプロセス内で共有し、`TabSettingsGroup` が null の場合はインスタンス固有。 永続化はしない）
- **タブの構成を API で指定できる**: 基準の並び順（`TabOrder`。 タブの識別子は `ColorSelectorTabKeys`）、設定タブ（歯車ボタン）の表示（`ShowSettingsTab`）、設定タブ内のドラッグ並べ替えの許可（`CanReorderTabs`）。 利用者が設定できるのは API が指定した範囲内で、API が非表示にしたタブは表示できない。 利用者が並べ替えた並びは API の基準の並びより優先する
- **設定タブの設定を API で取得・設定できる**（`TabSettings`。 取得は利用可能なタブへ共有設定と `TabOrder` の基準を当てはめた実効値。 設定はこのコントロールの利用可能なタブへ正規化して共有設定へ書き込み、同じ `TabSettingsGroup` の他のコントロールへ通知する。 `ColorSelectorTabSettings.Empty` で表示と未設定の並びへ戻す。 最後の色を選べるタブは非表示にできない）
- タブが 1 つだけのときの題名の表示切替（`ShowTabTitles`）
- 一覧を開いても**コントロールの幅は変わらない**（一覧だけを、タブの行・項目のうち最も広い幅へ広げる。 下限は格子 8 列分 = 256 DIP。 コントロールの幅は一覧へ引き継がない。 一覧はその幅いっぱいに置くため、スクロール バーは右端に来る）
- **一覧の幅の上限は設けない**（標準テーマの `FlyoutThemeMaxWidth` による上限を外し、親ウィンドウより大きい一覧も出せる。 画面の外へ出ない位置はフライアウトが決める）
- **タブの幅は「代表 / 色名 / テーマ / Picker」の題名の最大幅を最低幅にする**（それを超えるカスタム題名は実寸へ広げ、余りは表示中のタブへ配分する。 非表示タブは含めない。 幅に収まらないときは按分して詰める）
- **カラーピッカーのタブの選択も覚える**（スペクトル / パレット / 成分。 コントロール単位の記憶で、永続化はしない）
- 入力欄の文字サイズ（`TextFontSize`）の指定
- `ILogger` による変更の記録（`Logger` / `LogPrefix`）

## 3. システム要件

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 対応 OS | Windows 専用（`net10.0-windows10.0.17763.0`）。 Windows 10 バージョン 1809（ビルド 17763）以降 |
| UI フレームワーク | Avalonia 12.1 以降（`Avalonia.Controls.ColorPicker` の `ColorView` を利用） |
| 言語 | C# 14（.NET 10） |
| Native AOT | 対応（`IsAotCompatible=true`。 Native AOT の解析警告がないことをビルドで検査する） |

---

## 4. インストール

```xml
<ProjectReference Include="..\EsUtil.Feature\\ColorSelector\\AvaloniaUI\src\EsUtil.Feature.ColorSelector.AvaloniaUI.csproj" />
```

必要な名前空間:

```csharp
using EsUtil.Platform.Core.Palette;   // ColorSortMode（並び順）と ColorTextFormat（表記）
using EsUtil.Feature.ColorSelector.AvaloniaUI;
```

---

## 5. クイックスタート

### 5.1 AXAML

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:cp="clr-namespace:EsUtil.Feature.ColorSelector.AvaloniaUI;assembly=EsUtil.Feature.ColorSelector.AvaloniaUI">
    <cp:ColorSelectorControl SelectedColor="{Binding BorderColor, Mode=TwoWay}"
                           ColorSortMode="ByHue"
                           TextFormat="HexCode"
                           ShouldHighlightBorderOnError="True"
                           Width="300" />
</Window>
```

### 5.2 Code-behind

```csharp
using EsUtil.Platform.Core.Palette;
using EsUtil.Feature.ColorSelector.AvaloniaUI;

var color = new ColorSelectorControl
{
    SelectedColor = "#80FF0000",              // 保存値（色名や "Red+50%" も設定できる）
    ColorSortMode = ColorSortMode.ByHue,      // 色名順にするなら ByName
    TextFormat = ColorTextFormat.HexCode,     // 入力欄を #AARRGGBB で表示する（既定は色名 + 不透明度）
};
color.SelectedColorChanged += (_, _) => Save(color.SelectedColor);
color.ColorApplied += (_, _) => ApplyToSelection(color.SelectedColor); // 一覧・ピッカーで確定するたび（同じ色でも）

panel.Children.Add(color);
```

- `SelectedColor` へ設定した値は**保存値の形へ正規化**されます（`Red` → `#FFFF0000`）。
- 同じ色を選び直したときは `SelectedColorChanged` が出ません。 確定を伝える必要がある場合は `ColorApplied`（一覧・カラーピッカーで色を確定するたびに発生）を使ってください。

### 5.3 ColorView テーマ（ホストが取り込む）

**ホストはカラーピッカー（`ColorView`）のテーマをアプリの `Application.Styles` へ `StyleInclude` で取り込んでください**。

```xml
<Application.Styles>
    <FluentTheme />
    <StyleInclude Source="avares://Avalonia.Controls.ColorPicker/Themes/Fluent/Fluent.xaml" />
</Application.Styles>
```

- フライアウトはオーバーレイ レイヤーへ表示されるため、コントロールのローカル Styles では `ColorView` へ伝播しません。
- 取り込みを忘れるとカラーピッカーがテーマ未適用（既定の見た目）で表示されます（例外にはなりません）。
- **本コントロールは実行時の XAML 解決を行いません**（トリミング / Native AOT では失敗するため、自動適用はしません）。

---

## 6. 操作

- **テキスト入力**: 色名または 16 進コードを直接入力できます（表示中の表記と異なる形でも受理します）。 入力のたびに保存値へ反映します。
- **一覧**: 展開ボタン（右端）を押すとタブ付きの一覧が開きます（`Alt+↓` / `F4` でも開きます）。 選ぶと入力欄と現在色の四角が更新されます。 一覧の上部のタブで「代表」「色名」「テーマ」「Picker」を切り替えます。 カスタム タブは先頭へ複数追加できます（前回のタブから開きます）。
- **設定タブ**: **タブの行の右端の歯車ボタン**を押すと設定タブが開き、各タブの表示・非表示（チェック ボックス）と並び順（行の左端のつまみのドラッグ）を変更できます。 変更は一覧のタブへすぐ反映され、通常のタブを選ぶと一覧へ戻ります。
- **代表タブの格子**: 色相の系統ごとに行を分けます（無彩色 8 色、赤 → 橙 → 茶 → ベージュ → 黄 → 黄緑 → 緑 → 青緑 → 水色 → 青 → 藍 → 紫 → 桃の 13 系統 × 8 色。 行は `RepresentativeColorPalette.Rows` が単一所有し、列数は固定しません）。
- **無効な入力**: フォーカス喪失時に最終有効値へ自動復帰します（無効な間は現在色の四角を隠します）。 `ShouldHighlightBorderOnError` が `true` のときは枠線を赤くします。
- **カラーピッカー**: 「Picker」タブを開くと一覧を閉じ、枠線と背景を持つ別ポップアップへ `ColorView` をリアルタイム反映で出します。 OK / キャンセルは表示せず、ポップアップ外をクリックして閉じても一覧は再表示しません。
- **ツールチップ**: 一覧・格子の各色と入力欄に「`#AARRGGBB` （表示色名+n%）」を表示します（表示色名はタブで定義されている色名。 不透明度 100% では `+n%` を省略。 入力欄は同じ色を定義する複数のタブの色名を 「, 」区切りで列挙します）。
- **同じ色を選び直したとき**: `SelectedColor` は変わらないため変更イベントは出ません。 確定を伝える必要がある場合は `ColorApplied` を使ってください。

---

## 7. カスタマイズ

| 変える対象 | 入口 |
| --- | --- |
| 色の一覧の並び順 | `ColorSortMode`（`ByName` / `ByHue`） |
| 入力欄の表記 | `TextFormat`（`NameWithAlpha` / `HexCode`） |
| 一覧に出す色 | コアの `ColorNames`（Windows 標準の色名。 システム色は含まない）、代表色、UI が提供するテーマの色（`ShowThemeColors` で一覧から外せる） |
| 一覧に出すタブ | 標準タブは「代表 / 色名 / テーマ / Picker」。 `ShowRepresentativeTab` / `ShowNamedColorTab` / `ShowThemeColorTab` / `ShowPickerTab` / `ShowCustomTabs`（タブを隠す）、`ShowTabTitles`（タブが 1 つだけのときに題名を省く）、`CustomTabs`（先頭へ複数追加。 空のタブは表示しない。 並べ方は列数で選ぶ（0 = 一覧 / 1 以上 = ■ の格子）） |
| タブの構成（API） | `TabSettings`（表示・非表示と並び順の取得・設定。 コアの `ColorSelectorTabSettings`）、`TabOrder`（基準の並び順。 識別子は `ColorSelectorTabKeys`）、`ShowSettingsTab`、`CanReorderTabs` |
| 入力欄の文字サイズ | `TextFontSize`（`NaN` は親（テーマ）の値を継承） |
| エラー時の枠線の強調 | `ShouldHighlightBorderOnError` |
| ログの接頭辞 | `LogPrefix`（既定 `[ColorSelector]`） |

一覧と色文字列の規則はコアが単一所有するため、**本コントロールに派生や差し替え点はありません**（3 つの UI で同じ結果にするため）。

---

## 8. ログ

`Logger` へ `ILogger` を設定すると、選択色の変更・一覧とピッカーの表示・フォーカス喪失を記録します（既定は出力なし）。

| レベル | 出力例 |
| --- | --- |
| Information | `[ColorSelector] 設定: 選択色 #FFFFFFFF → #80FF0000` |
| Debug | `[ColorSelector] 一覧を開きました: 色=#FFFFFFFF` |
| Trace | `[ColorSelector] フォーカスを失いました: 色=#FFFFFFFF 有効=True` |

接頭辞は `LogPrefix` で設定します。 ログ基盤（出力先・レベルの制御）はホストが所有します。

---

## 9. 未対応

- **ColorView のテーマの自動適用**: 行いません（実行時の XAML 解決はトリミング / Native AOT で失敗するため。 ホストが `Application.Styles` へ取り込む。 §5.3）。
- **複数色の同時編集**: 持たない（1 つの色だけを扱う）。
- **色名の追加・変更**: 持たない（色名は Windows 標準と代表色。 追加したい場合はコアの `ColorNames` を拡張する）。 よく使う色は `CustomTabs` でタブとして足せる。
- **タブの設定の永続化**: 持たない（同じ `TabSettingsGroup` のコントロールとは同じプロセス内で共有し、`TabSettingsGroup` が null の場合はインスタンス固有）。

---

## 10. サンプルアプリケーション

`sample/` に動作確認用のサンプル アプリケーションがあります。 起動方法と確認項目は [`sample/README.md`](sample/README.md) を参照してください。

```powershell
dotnet run --project EsUtil.Feature/ColorSelector/AvaloniaUI/sample/EsUtil.Feature.ColorSelector.AvaloniaUI.Sample.csproj
```

---

## 11. ドキュメント

- [docs/SPEC_API.md](docs/SPEC_API.md) — 公開 API のリファレンス
- [docs/SPEC_System.md](docs/SPEC_System.md) — 構造と依存
- 色の規則（色名・受理する入力・保存値）… [`EsUtil.Platform.Core` の SPEC_API](../../../EsUtil.Platform/Core/docs/SPEC_API.md)

---

## 12. プロジェクト構成

```text
EsUtil.Feature/ColorSelector/AvaloniaUI/
├── src/                                             # UI 層（Avalonia の要素と入出力の結び付け）
│   ├── EsUtil.Feature.ColorSelector.AvaloniaUI.csproj     # 独立プロジェクト（Feature.ColorSelector.Core と Platform.Core を参照）
│   ├── ColorSelectorControl.axaml                    # 見た目（標準のコンボボックス + 現在色の四角）
│   ├── ColorSelectorControl.axaml.cs                 # 公開 API（StyledProperty・イベント・検証状態）と入力・一覧の配線
│   ├── ColorSelectorPickerFactory.cs                 # カラーピッカーのポップアップ内容の構築（internal）
│   ├── StringToBrushConverter.cs                     # 色文字列 → ブラシの変換（internal）
│   └── Logging/                                      # ログ定義（LoggerMessage ソース生成）
├── docs/                                             # SPEC_API.md / SPEC_System.md
├── sample/                                           # サンプルアプリ（sample/README.md 参照）
├── tests/                                            # 単体テスト（ウィンドウ不要の範囲）
├── uitests/                                          # UI 操作テスト（Avalonia ヘッドレス）
└── uitests_manual/                                   # 手動確認書（SPEC_ManualTest.md）
```

---

## 13. テスト

```powershell
# UnitTest（全ビルドで実行する。 ウィンドウ不要の範囲）
dotnet test --project EsUtil.Feature/ColorSelector/AvaloniaUI/tests/EsUtil.Feature.ColorSelector.AvaloniaUI.Tests.csproj

# UIUnitTest（UI を変更したとき・指示されたときだけ実行する。 Avalonia ヘッドレス）
dotnet test --project EsUtil.Feature/ColorSelector/AvaloniaUI/uitests/EsUtil.Feature.ColorSelector.AvaloniaUI.UiTests.csproj
```

`tests/` は色文字列 → ブラシの変換（`StringToBrushConverter`）を検証します。 `uitests/`（`Category=UI`）は Avalonia ヘッドレス上で、入力の評価・ログ定義・一覧のタブ・ツールチップ・選択状態・設定タブ・テーマ色の解決を検証します。 一覧のタブ・格子の行数と幅・ツールチップ表記・レイアウト計算は `EsUtil.Feature.ColorSelector.Core` のテストが検証します。 実行手順と合否基準は [検証規約](../../../.github/検証規約.md) が定めます。

---

## 14. ライセンス

[MIT License](LICENSE)
