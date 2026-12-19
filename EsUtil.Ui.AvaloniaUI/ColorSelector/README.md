# EsUtil.Ui.AvaloniaUI.ColorSelector

![NuGet](https://img.shields.io/nuget/v/EsUtil.Ui.AvaloniaUI.ColorSelector.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![Avalonia](https://img.shields.io/badge/UI-Avalonia-8D46D6)
![License](https://img.shields.io/badge/License-MIT-3DA639)

> プロジェクト名: `EsUtil.Ui.AvaloniaUI.ColorSelector`（Avalonia UI 版）。 MewUI 版（`EsUtil.Ui.MewUI.ColorSelector`）と WinUI 3 版（`EsUtil.Ui.WinUI3.ColorSelector`）は同じ外観・同じ API を持ちます。

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 機能一覧](#2-機能一覧)
- [3. システム要件](#3-システム要件)
- [4. インストール](#4-インストール)
- [5. クイックスタート](#5-クイックスタート)
  - [5.1 AXAML](#51-axaml)
  - [5.2 Code-behind](#52-code-behind)
- [6. 入力動作](#6-入力動作)
- [7. ColorView テーマ（ホストが取り込む）](#7-colorview-テーマホストが取り込む)
- [8. プラットフォーム](#8-プラットフォーム)
- [9. サンプル](#9-サンプル)
- [10. ドキュメント](#10-ドキュメント)
- [11. アーキテクチャ](#11-アーキテクチャ)
- [12. プロジェクト構成](#12-プロジェクト構成)
- [13. テスト](#13-テスト)
- [14. ライセンス](#14-ライセンス)

---

## 1. 概要

Avalonia UI 用の色選択コントロールです。 **標準のコンボボックス**を入力欄とし、その左に現在色の四角を重ねて「■ + 色名」で表示します。 一覧（展開ボタンを押すと出るタブ付きのフライアウト）とカラーピッカーを持ち、選択色のプレビュー・バリデーションを自己完結します。

色名の表と色文字列の解釈（受理する入力・保存値 `#AARRGGBB`・画面表示 `{色}+{不透明度%}`）は **コア（`EsUtil.Platform.Core` の `Palette`）が単一所有**します。 本コントロールは Avalonia の色型（`Avalonia.Media.Color`）との変換だけを行います（MewUI 版・WinUI 3 版と同じ解釈になります）。

## 2. 機能一覧

- 色名（Windows 標準の英名・代表色の日本語名）または16進カラーコードのテキスト入力（不透明度は `+50%` / `＋50％` で指定）
- **標準のコンボボックス**による入力欄と一覧の表示（自前の枠・▼・… を作らない。 展開ボタンの押下は自前で受け、タブ付きの一覧を出す）
- **入力欄は「■ + 色名」で表示**（現在色の四角を入力欄の左に重ね、文字はその右から始める。 文字は上下の中央にそろえる）
- 一覧はタブで切り替える（**代表 / 色名 / テーマ / Picker**。 カスタム タブは標準タブの後ろへ複数追加できる。 色名は色相順 / 色名順）
- **カスタム タブ**（`CustomTabs`。 題名と色名/色コードを動的に指定。 複数可。 **一覧**と**■ だけの格子**を選べる（列数 0 = 一覧 / 1 以上 = 格子。 **行ごとの色（`Rows`。 ジャグ配列）を渡すと列数は固定せず行ごとに改行して並べる**））
- **表示中のタブの色名を入力欄に表示**（表示中のタブを左から順に探し、最初に一致した 1 つの色名を出す。 不透明度があるときは `+{n}%`。 ツールチップは従来どおり一致する複数のタブの色名を列挙する）
- Picker タブで一覧を閉じ、枠線と背景を持つ別ポップアップへカラーピッカー（`ColorView`）をリアルタイム反映で表示する。 OK / キャンセルは表示せず、ポップアップ外のクリックで閉じても一覧は再表示しない
- テーマの色の選択と、テーマの変更への追随（選んだテーマの色は明暗・アクセントの変更に追随）
- **色を確定したときの通知**（`ColorApplied`。 一覧・カラーピッカーで**同じ色を選び直したときも**発生する）
- 入力バリデーション（無効な色はエラー通知・最終有効値への自動復帰）
- バリデーション失敗時の枠線強調（オプション）
- Avalonia Binding 対応の StyledProperty（双方向バインド）
- 入力欄の表記を切替可能（色名 + 不透明度 / `#AARRGGBB`）
- スウォッチと入力欄のツールチップ（`#AARRGGBB （表示色名+n%）`。 入力欄は一致する色を定義する複数タブの色名を 「, 」区切りで列挙）
- 現在入力されている値と同じカラーコード（不透明度を含む）の一覧・格子の項目を選択状態の外観で表示
- 入力欄のサイズ・パディング・マージンを外部制御可能
- タブの表示切替（`ShowCustomTabs` / `ShowRepresentativeTab` / `ShowThemeColorTab` / `ShowNamedColorTab` / `ShowPickerTab`）
- **タブの表示・非表示と並び順を利用者が設定できる**（タブの行の右端の歯車ボタンを押すと設定タブが開き、各タブ（カスタム タブを含む）の表示・非表示をチェック ボックスで切り替え、行の左端のつまみのドラッグで並び順を変更できる。 並び順は一覧のタブへ反映される。 最後の色を選べるタブは非表示にできない。 同じ `Tag` のコントロールとは同じプロセス内で共有し、`Tag` が null の場合はインスタンス固有。 永続化はしない）
- **タブの構成を API で指定できる**: 基準の並び順（`TabOrder`。 タブの識別子は `ColorSelectorTabKeys`）、設定タブ（歯車ボタン）の表示（`ShowSettingsTab`）、設定タブ内のドラッグ並べ替えの許可（`AllowTabReorder`）。 利用者が設定できるのは API が指定した範囲内で、API が非表示にしたタブは表示できない。 利用者が並べ替えた並びは API の基準の並びより優先する
- タブが 1 つだけのときの題名の表示切替（`ShowTabTitles`）
- 一覧を開いても**コントロールの幅は変わらない**（一覧だけが**タブの行・内容のうち最も広い幅**へ広がる。 コントロールの幅は一覧へ引き継がない。 一覧はその幅いっぱいに置くため、**スクロール バーは右端**に出る）
- **タブの幅は「代表 / 色名 / テーマ / Picker」の題名の最大幅を最低幅にする**（それを超えるカスタム題名は実寸へ広げ、余りは表示中のタブへ配分する。 非表示タブは含めない。 幅に収まらないときは按分して詰める）
- **一覧の枠線・地色はコンボボックスのドロップダウンと同じ**（`ComboBoxDropDownBorderBrush` / `ComboBoxDropDownBackground` / `ComboBoxDropdownBorderThickness` / `OverlayCornerRadius` を使い、標準の FlyoutPresenter のテンプレートを土台にする）
- **一覧の幅は動的**（下限は格子 8 列分 = 256 DIP。 タブの行・一覧の内容のうち最も広い幅へ広がる）。 コントロールの幅は含めない。 **幅の上限は設けない**（標準テーマの `FlyoutThemeMaxWidth` による上限を外し、親ウィンドウより大きい一覧も出せる。 画面の外へ出ない位置はフライアウトが決める）。 中身には**確定した幅**を与えるため、カスタム タブの数・題名・一覧の内容が変わっても**フライアウト自身は横スクロールしない**
- **カラーピッカーのタブの選択も覚える**（スペクトル / パレット / 成分。 コントロール単位の記憶で、永続化はしない）

## 3. システム要件

- .NET 10
- **対応 OS**: Windows 専用（`net10.0-windows10.0.17763.0`）。 Windows 10 バージョン 1809（ビルド 17763）以降
- Avalonia 12.1 以降
- C# 14

## 4. インストール

NuGet パッケージ（`EsUtil.Ui.AvaloniaUI.ColorSelector`）またはプロジェクト参照で利用します。

```xml
<ProjectReference Include="..\EsUtil.Ui.AvaloniaUI.ColorSelector\src\EsUtil.Ui.AvaloniaUI.ColorSelector.csproj" />
```

必要な名前空間:

```csharp
using EsUtil.Ui.AvaloniaUI.ColorSelector;
```

## 5. クイックスタート

### 5.1 AXAML

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:cp="clr-namespace:EsUtil.Ui.AvaloniaUI.ColorSelector;assembly=EsUtil.Ui.AvaloniaUI.ColorSelector">
    <cp:ColorSelectorControl SelectedColor="{Binding BorderColor, Mode=TwoWay}"
                           ColorSortMode="ByHue"
                           TextFormat="HexCode"
                           HighlightBorderOnError="True"
                           Width="300" />
</Window>
```

### 5.2 Code-behind

```csharp
using EsUtil.Ui.AvaloniaUI.ColorSelector;

var colorPicker = new ColorSelectorControl
{
    SelectedColor = "Red",
    ColorSortMode = ColorSortMode.ByHue,
    TextFormat = ColorTextFormat.HexCode,
    HighlightBorderOnError = true,
    Width = 300,
};

// 選択色の変更を監視（双方向バインドの代替）
colorPicker.PropertyChanged += (_, e) =>
{
    if (e.Property == ColorSelectorControl.SelectedColorProperty)
    {
        UpdatePreview(colorPicker.SelectedColor);
    }
};

panel.Children.Add(colorPicker);
```

## 6. 入力動作

- **テキスト入力**: 色名または16進コードを直接入力できます（表示中の表記と異なる形でも受理します）。
- **一覧**: 展開ボタン（右端）を押すとタブ付きの一覧が開きます（`Alt+↓` / `F4` でも開きます）。 選ぶと入力欄と現在色の四角が更新されます。 一覧の上部のタブで「代表」「色名」「テーマ」「Picker」を切り替えます。 カスタム タブは標準タブの後ろへ複数追加できます（前回のタブから開きます）。 **タブの行の右端の歯車ボタン**を押すと設定タブが開き、各タブの表示・非表示（チェック ボックス）と並び順（行の左端のつまみのドラッグ）を変更できます。 変更は一覧のタブへすぐ反映され、通常のタブを選ぶと一覧へ戻ります。 **「代表」タブの格子は色相の系統ごとに行を分けます**（無彩色 8 色、赤 → 橙 → 茶 → ベージュ → 黄 → 黄緑 → 緑 → 青緑 → 水色 → 青 → 藍 → 紫 → 桃の 13 系統 × 8 色。 行は `RepresentativeColorPalette.Rows` が単一所有し、列数は固定しません）。
- **無効な入力**: フォーカス喪失時に最終有効値へ自動復帰します（無効な間は現在色の四角を隠します）。
- **カラーピッカー**: 「Picker」タブを開くと一覧を閉じ、枠線と背景を持つ別ポップアップへ `ColorView` をリアルタイム反映で出します。 OK / キャンセルは表示せず、ポップアップ外をクリックして閉じても一覧は再表示しません。
- **ツールチップ**: 一覧・格子の各色と入力欄に「`#AARRGGBB` （表示色名+n%）」を表示します（表示色名はタブで定義されている色名。 不透明度 100% では `+n%` を省略。 入力欄は同じ色を定義する複数のタブの色名を 「, 」区切りで列挙します）。
- **同じ色を選び直したとき**: `SelectedColor` は変わらないため変更イベントは出ません。 確定を伝える必要がある場合は `ColorApplied`（一覧・カラーピッカーで色を確定するたびに発生）を使ってください。

## 7. ColorView テーマ（ホストが取り込む）

**ホストは ColorView テーマをアプリの XAML へ `StyleInclude` で取り込んでください**。

```xml
<Application.Styles>
    <FluentTheme />
    <StyleInclude Source="avares://Avalonia.Controls.ColorPicker/Themes/Fluent/Fluent.xaml" />
</Application.Styles>
```

- Flyout はオーバーレイ レイヤーへ表示されるため、コントロールのローカル Styles では ColorView へ伝播しません。 アプリの `Application.Styles` へ取り込む必要があります。
- 取り込みを忘れるとカラーピッカーがテーマ未適用（既定の見た目）で表示されます（例外にはなりません）。
- **本コントロールは実行時の XAML 解決を行いません**（トリミング / Native AOT では失敗するため、自動適用はしません）。

## 8. プラットフォーム

- プラットフォーム非依存（Avalonia のみに依存）。
- Windows / Linux / macOS で同一の動作を提供します。

## 9. サンプル

`sample/` に動作確認用のサンプルアプリが含まれています。 以下の機能をデモします。

- 色相順（`ByHue`）と色名順（`ByName`）の切替（並び順切替 ComboBox 連動）
- `HighlightBorderOnError` による枠線強調の有効/無効
- バリデーション状態（`HasValidationError` / `ValidationErrorMessage`）のライブ表示
- 入力欄のサイズと文字サイズ（`TextFontSize` / `TextMinWidth` / `TextMaxWidth` / `TextWidth`）
- 入力欄の表記（`TextFormat`）の切替
- カラーピッカー（「Picker」タブ）の表示

```bash
dotnet run --project sample/EsUtil.Ui.AvaloniaUI.ColorSelector.Sample.csproj
```

## 10. ドキュメント

- [外部機能仕様書](docs/SPEC_API.md)
- [システム仕様書](docs/SPEC_System.md)

## 11. アーキテクチャ

公開 API（公開プロパティ・StyledProperty）は `src/ColorSelectorControl.axaml.cs`（XAML コードビハインド）に集約します。
関心事ごとに専用クラスへ委譲し、単一責任（SRP）と一方向依存を維持します。

- `ColorSelectorControl.axaml.cs`: 公開 API（StyledProperty・公開プロパティ・イベント）＋ イベント処理 ＋ バリデーション状態
- `ColorSelectorControl.axaml`: UI レイアウト（標準のコンボボックス + 現在色の四角）
- [`src/ColorSelectorPickerFactory.cs`](src/ColorSelectorPickerFactory.cs): カラーピッカーのポップアップ内容の構築（Simple Factory パターン）
- `ColorValidator.cs`: 色文字列の妥当性検証
- `ColorSortMode.cs`: 公開 enum（並び順）
- `StringToBrushConverter.cs`: コンバーター（色 → Brush。 internal）
- `ColorEntry.cs`: 色一覧データ（internal）

依存方向は**一方向の階層構造**（コントロール → 生成/検証 → 対象（ColorString / ColorEntry / コンバーター））で、双方向依存・内部公開・具象依存を解消します。

## 12. プロジェクト構成

```text
EsUtil.Ui.AvaloniaUI/ColorSelector/
├── src/                                          # UI 層（Avalonia の要素と入出力の結び付け）
│   ├── EsUtil.Ui.AvaloniaUI.ColorSelector.csproj  # 独立プロジェクト（Feature.ColorSelector.Core と Platform.Core を参照）
│   ├── ColorSelectorControl.axaml                 # 見た目（標準のコンボボックス + 現在色の四角）
│   ├── ColorSelectorControl.axaml.cs              # 公開 API（StyledProperty・イベント・検証状態）
│   ├── （カラーピッカーのポップアップ内容は上記ファイルへ）
│   ├── StringToBrushConverter.cs                  # 色文字列 → ブラシの変換
│   └── Logging/                                   # ログ定義（LoggerMessage ソース生成）
├── sample/                                        # サンプルアプリ（sample/README.md 参照）
├── tests/                                         # 単体テスト（Avalonia ヘッドレス）
└── uitests/                                      # UI 操作テストと手動確認書（SPEC_ManualTest.md）
```

## 13. テスト

`tests/` が単体テスト（Avalonia ヘッドレス不要の範囲）を、`uitests/` が UI 操作テスト（Avalonia ヘッドレス。 `Category=UI`）と手動確認書を持ちます（xUnit v3 + MTP）。 実行手順と合否基準は [検証規約.md](../../.github/検証規約.md) が定めます。

```powershell
# UnitTest
dotnet test --project EsUtil.Ui.AvaloniaUI/ColorSelector/tests/EsUtil.Ui.AvaloniaUI.ColorSelector.Tests.csproj

# UIUnitTest（UI を変更したとき・指示されたときだけ実行する）
dotnet test --project EsUtil.Ui.AvaloniaUI/ColorSelector/uitests/EsUtil.Ui.AvaloniaUI.ColorSelector.UiTests.csproj
```

## 14. ライセンス

[MIT License](LICENSE)
