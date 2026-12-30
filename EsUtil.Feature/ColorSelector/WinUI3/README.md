# EsUtil.Feature.ColorSelector.WinUI3

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ColorSelector.WinUI3.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![WinUI3](https://img.shields.io/badge/UI-WinUI%203-0078D4)
![License](https://img.shields.io/badge/License-MIT-3DA639)

色を選ぶ WinUI 3 のコントロールです。 標準のコンボボックス（編集可）を入力欄に使い、**その左に現在色の四角を重ねて「■ + 色名」で表示**します。 色名・16 進コードの入力、タブ付きの一覧からの選択、カラーピッカー（`ColorPicker`）を 1 つにまとめ、選択色の検証まで行います。

**色名の表と色文字列の解釈はコア（`EsUtil.Platform.Core` の `Palette`）が単一所有**します。 そのため Avalonia UI 版・MewUI 版と**同じ入力・同じ保存値・同じ並び順**になります。

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 機能一覧](#2-機能一覧)
- [3. システム要件](#3-システム要件)
- [4. インストール](#4-インストール)
- [5. クイックスタート](#5-クイックスタート)
- [6. カスタマイズ](#6-カスタマイズ)
- [7. ログ](#7-ログ)
- [8. 未対応](#8-未対応)
- [9. サンプルアプリケーション](#9-サンプルアプリケーション)
- [10. ドキュメント](#10-ドキュメント)
- [11. プロジェクト構成](#11-プロジェクト構成)
- [12. テスト](#12-テスト)
- [13. ライセンス](#13-ライセンス)

---

## 1. 概要

`ColorSelectorControl` は 1 行の複合コントロールです（基底は `Microsoft.UI.Xaml.Controls.UserControl`）。 中身は標準の **コンボボックス（編集可）** と、その左へ重ねた**現在色の四角**（「■ + 色名」）です。 自前の枠・▼・… は作りません。

- 展開ボタンを押すと、標準の一覧の代わりに**タブ付きの一覧**（`Popup`）が出ます（開くのは展開ボタンと F4 / Alt+↓ だけです。 入力欄の本文を押しても開きません）。 標準タブは **代表 → 色名 → テーマ → Picker**、カスタム タブは先頭へ複数追加できます。 **「代表」タブの格子は色相の系統ごとに行を分けます**（無彩色 8 色、赤 → 橙 → 茶 → ベージュ → 黄 → 黄緑 → 緑 → 青緑 → 水色 → 青 → 藍 → 紫 → 桃の 13 系統 × 8 色。 行は `RepresentativeColorPalette.Rows` が単一所有し、列数は固定しません）。
- **入力欄の文字は四角の右から始まり、四角と上下の中央でそろいます**（四角は 12 DIP・左の余白 7 DIP、文字は左から 24 DIP）。
- **保存値**は `#AARRGGBB`（アルファが先頭）です。
- **画面表示**は既定で `{色名または #RRGGBB}+{不透明度%}`（100% なら `+…` を省く）です。 `TextFormat` で `#AARRGGBB` へ切り替えられます。 色名は表示中のタブを左から順に探し、最初に一致した 1 つの色名を表示します（ツールチップは一致する複数のタブの色名を列挙します）。
- 入力は色名 / `#RRGGBB` / `#AARRGGBB` / それらに `+{0〜100}%` を付けた形を受け付けます（代表色の日本語名、カスタムの色名、全角の `＋` / `％` も受け付けます）。
- 一覧とカラーピッカーのポップアップは**親ウィンドウ（`XamlRoot`）の外へはみ出して表示できます**（`Popup.ShouldConstrainToRootBounds = false`。 Windows App SDK では専用のトップレベル HWND で表示されます）。 横はアンカーの左端にそろえます。 縦はアンカーの下へ出し、**モニターの作業領域**（画面の下端）に収まらず上に収まる場合は上へ反転します。 上下のどちらにも収まらない場合は切り詰めずに下へ出します（はみ出して表示します）。 作業領域を取得できない場合（ウィンドウを特定できない場合）は親ウィンドウの高さで判定します。
- 一覧・格子の各色と入力欄のツールチップ（`ToolTipService`）に「`#AARRGGBB` （表示色名+n%）」を表示します（入力欄は同じ色を定義する複数のタブの色名を 「, 」区切りで列挙します）。

## 2. 機能一覧

- 色名・16 進コードのテキスト入力（入力のたびに解析して反映）
- **標準のコンボボックス**による入力欄と一覧の表示（自前の枠・▼・… を作らない）
- **入力欄は「■ + 色名」で表示**（現在色の四角を入力欄の左に重ね、文字はその右から始める。 文字は上下の中央にそろえる）
- 一覧はタブで切り替える（**代表 / 色名 / テーマ / Picker**。 カスタム タブは先頭へ複数追加できる。 色名は色相順 / 色名順）
- **カスタム タブ**（`CustomTabs`。 題名と色名/色コードを動的に指定。 複数可。 **一覧**と**■ だけの格子**を選べる（列数 0 = 一覧 / 1 以上 = 格子。 **行ごとの色（`Rows`。 ジャグ配列）を渡すと列数は固定せず行ごとに改行して並べる**））
- **表示中のタブの色名を入力欄に表示**（表示中のタブを左から順に探し、最初に一致した 1 つの色名を出す。 不透明度があるときは `+{n}%`）
- Picker タブで一覧を閉じ、枠線と背景を持つ別ポップアップへカラーピッカー（`ColorPicker`）をリアルタイム反映で表示する。 OK / キャンセルは表示せず、ピッカーを閉じても一覧は再表示しない
- テーマの色の選択と、テーマの変更への追随（選んだテーマの色は明暗・アクセントの変更に追随）
- **色を確定したときの通知**（`ColorApplied`。 一覧・カラーピッカーで**同じ色を選び直したときも**発生する）
- 入力の検証（無効な入力はエラー状態になり、フォーカスを外すと最後の有効値へ戻る。 無効な間は現在色の四角を隠す）
- バリデーション失敗時の枠線強調（`ShouldHighlightBorderOnError`。 既定は無効）
- 入力欄の表記を切替可能（`TextFormat`。 色名 + 不透明度 / `#AARRGGBB`）
- 一覧・格子の各色と入力欄のツールチップ（`#AARRGGBB （表示色名+n%）`。 不透明度 100% では `+n%` を省略）
- 現在入力されている値と同じカラーコード（不透明度を含む）の一覧・格子の項目を選択状態の外観で表示
- タブの表示切替（`ShowCustomTabs` / `ShowRepresentativeTab` / `ShowThemeColorTab` / `ShowNamedColorTab` / `ShowPickerTab`）
- **タブの表示・非表示と並び順を利用者が設定できる**（タブの行の右端の歯車ボタンを押すと設定タブが開き、各タブ（カスタム タブを含む）の表示・非表示をチェック ボックスで切り替え、行の左端のつまみのドラッグで並び順を変更できる。 並び順は一覧のタブへ反映される。 最後の色を選べるタブは非表示にできない。 同じ `TabSettingsGroup` のコントロールとは同じプロセス内で共有し、`TabSettingsGroup` が null の場合はインスタンス固有。 永続化はしない）
- **タブの構成を API で指定できる**: 基準の並び順（`TabOrder`。 タブの識別子は `ColorSelectorTabKeys`）、設定タブ（歯車ボタン）の表示（`ShowSettingsTab`）、設定タブ内のドラッグ並べ替えの許可（`CanReorderTabs`）。 利用者が設定できるのは API が指定した範囲内で、API が非表示にしたタブは表示できない。 利用者が並べ替えた並びは API の基準の並びより優先する
- **設定タブの設定を API で取得・設定できる**（`TabSettings`。 取得は利用可能なタブへ共有設定と `TabOrder` の基準を当てはめた実効値。 設定はこのコントロールの利用可能なタブへ正規化して共有設定へ書き込み、同じ `TabSettingsGroup` の他のコントロールへ通知する。 `ColorSelectorTabSettings.Empty` で表示と未設定の並びへ戻す。 最後の色を選べるタブは非表示にできない）
- タブが 1 つだけのときの題名の表示切替（`ShowTabTitles`）
- 一覧を開いても**コントロールの幅は変わらない**（一覧だけを、タブの行・項目のうち最も広い幅へ広げる。 下限は格子 8 列分 = 256 DIP。 コントロールの幅は一覧へ引き継がない。 一覧はその幅いっぱいに置くため、垂直スクロール バーは右端に来る）
- **タブの幅は「代表 / 色名 / テーマ / Picker」の題名の最大幅を最低幅にする**（それを超えるカスタム題名は実寸へ広げ、余りは表示中のタブへ配分する。 非表示タブは含めない。 幅に収まらないときは按分して詰める）
- **カラーピッカーのタブの選択は覚えない**（WinUI 3 の `ColorPicker` はタブを持たず、スペクトル・スライダー・数値入力を 1 画面に並べる。 覚えるのは一覧の外側のタブだけ）
- `ILogger` による変更の記録（`Logger` / `LogPrefix`）

## 3. システム要件

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0`（Windows App SDK 2.0.1 以降） |
| 対応 OS | Windows 10 バージョン 1809（ビルド 17763）以降 |
| 言語 | C# 14（.NET 10） |
| Native AOT | 対応。 ただし AOT では managed コレクションを `ItemsSource` へ渡せない（`Items.Add` を使う） |

---

## 4. インストール

```xml
<ProjectReference Include="..\EsUtil.Feature\\ColorSelector\\WinUI3\src\EsUtil.Feature.ColorSelector.WinUI3.csproj" />
```

必要な名前空間:

```csharp
using EsUtil.Platform.Core.Palette;   // ColorSortMode（並び順）
using EsUtil.Feature.ColorSelector.WinUI3;
```

---

## 5. クイックスタート

```csharp
var color = new ColorSelectorControl
{
    SelectedColor = "#80FF0000",              // 保存値（色名や "Red+50%" も設定できる）
    ColorSortMode = ColorSortMode.ByHue,
    TextFormat = ColorTextFormat.HexCode,     // 入力欄を #AARRGGBB で表示する（既定は色名 + 不透明度）
};
color.SelectedColorChanged += (_, _) => Save(color.SelectedColor);
color.ColorApplied += (_, _) => ApplyToSelection(color.SelectedColor); // 一覧・ピッカーで確定するたび（同じ色でも）

Host.Children.Add(color);
```

- **XAML からは置けません**（コードで生成します。 WinUI 3 の `ColorPicker` を内包するため、コードビハインドでの組み立てを前提にしています）。
- `SelectedColor` へ設定した値は**保存値の形へ正規化**されます（`Red` → `#FFFF0000`）。
- 同じ色を選び直したときは `SelectedColorChanged` が出ません。 確定を伝える必要がある場合は `ColorApplied`（一覧・カラーピッカーで色を確定するたびに発生）を使ってください。

---

## 6. カスタマイズ

| 変える対象 | 入口 |
| --- | --- |
| 色の一覧の並び順 | `ColorSortMode`（`ByName` / `ByHue`） |
| 入力欄の表記 | `TextFormat`（`NameWithAlpha` / `HexCode`） |
| 一覧に出す色 | コアの `ColorNames`（Windows 標準の色名。 システム色は含まない）と、UI が提供するテーマの色（`ShowThemeColors` で一覧から外せる） |
| 一覧のタブ | 標準タブは「代表 / 色名 / テーマ / Picker」。 `ShowRepresentativeTab` / `ShowNamedColorTab` / `ShowThemeColorTab` / `ShowPickerTab` / `ShowCustomTabs` で取捨でき、`CustomTabs`（`ColorSelectorCustomTab` の並び）で先頭へ用途ごとのタブを複数足せる。 カスタム タブは `Columns` で色名付きの一覧（`0`）と ■ だけの格子（`1` 以上 = その列数）を選べる。 タブが 1 つだけなら `ShowTabTitles` で題名の行を省ける |
| タブの構成（API） | `TabSettings`（表示・非表示と並び順の取得・設定。 コアの `ColorSelectorTabSettings`）、`TabOrder`（基準の並び順。 識別子は `ColorSelectorTabKeys`）、`ShowSettingsTab`、`CanReorderTabs` |
| ログの接頭辞 | `LogPrefix`（既定 `[ColorSelector]`） |

一覧と色文字列の規則はコアが単一所有するため、**本コントロールに派生や差し替え点はありません**（3 つの UI で同じ結果にするため）。

---

## 7. ログ

`Logger` へ `ILogger` を設定すると、選択色の変更を記録します（既定は出力なし）。

| レベル | 出力例 |
| --- | --- |
| Information | `[ColorSelector] 設定: 選択色 #FFFFFFFF → #80FF0000` |
| Warning | `[ColorSelector] 文字の実寸を測れませんでした: 文字数=3 近似値を使います`（テキストエンジンを使えない環境を検出した最初の 1 回だけ） |

接頭辞は `LogPrefix` で設定します。 ログ基盤（出力先・レベルの制御）はホストが所有します。

---

## 8. 未対応

- **XAML からの配置**: 行わない（コードで生成する。 内包する `ColorPicker` の構成を保つため）。
- **複数色の同時編集**: 持たない（1 つの色だけを扱う）。
- **色名の追加・変更**: 持たない（色名は Windows 標準。 追加したい場合はコアの `ColorNames` を拡張する）。 よく使う色は `CustomTabs` でタブとして足せる。

---

## 9. サンプルアプリケーション

`sample/` に動作確認用のサンプル アプリケーションがあります。 起動方法と確認項目は [`sample/README.md`](sample/README.md) を参照してください。

```powershell
dotnet run --project EsUtil.Feature/ColorSelector/WinUI3/sample/EsUtil.Feature.ColorSelector.WinUI3.Sample.csproj
```

---

## 10. ドキュメント

- [docs/SPEC_API.md](docs/SPEC_API.md) — 公開 API のリファレンス
- [docs/SPEC_System.md](docs/SPEC_System.md) — 構造と依存
- 色の規則（色名・受理する入力・保存値）… [`EsUtil.Platform.Core` の SPEC_API](../../../EsUtil.Platform/Core/docs/SPEC_API.md)

---

## 11. プロジェクト構成

```text
EsUtil.Feature/ColorSelector/WinUI3/
├── src/                                      # UI 層（WinUI の要素の組み立てと同期）
│   ├── EsUtil.Feature.ColorSelector.WinUI3.csproj # 独立プロジェクト（Feature.ColorSelector.Core と Platform.Core を参照）
│   ├── ColorSelectorControl.cs               # 公開 API・入力と状態の同期・タブ付き一覧とピッカー
│   └── EsUtil.Feature/ColorSelector/WinUI3/src/Logging/ColorSelectorLogMessage.cs    # ログ定義（LoggerMessage ソース生成）
├── docs/                                     # SPEC_API.md / SPEC_System.md
├── sample/                                   # サンプルアプリ（sample/README.md 参照）
├── tests/                                    # 単体テスト（XAML ランタイム不要の範囲）
├── uitests/                                  # UI 操作テスト（Appium 4 + Wincore）
└── uitests_manual/                           # 手動確認書（SPEC_ManualTest.md）
```

---

## 12. テスト

```powershell
dotnet test --project EsUtil.Feature/ColorSelector/WinUI3/tests/EsUtil.Feature.ColorSelector.WinUI3.Tests.csproj
```

WinUI のコントロールは XAML ランタイム（`Application`）を必要とするため、テストは**ポップアップの位置計算**（`ResolvePopupOffset`。 親ウィンドウの外へはみ出してよく、モニターの作業領域を基準に上下を決める配置）、**入力欄の左の四角の表示**（`TryResolveCurrentColorSwatch` / `TextLeftIndent`）、**リスト表示の行の余白**、**ログ定義**を対象にします。 一覧のタブ・格子の行数と幅・カスタム タブの色名の表示・一覧の幅は `EsUtil.Feature.ColorSelector.Core` のテストが検証します。 実表示（親ウィンドウの外へのはみ出しを含む）はサンプル アプリと手動確認書（[`uitests_manual/SPEC_ManualTest.md`](uitests_manual/SPEC_ManualTest.md)）で確認します。

---

## 13. ライセンス

[MIT License](LICENSE)
