# EsUtil.Feature.ColorSelector.MewUI

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ColorSelector.MewUI.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![MewUI](https://img.shields.io/badge/UI-MewUI-00BFFF)
![License](https://img.shields.io/badge/License-MIT-3DA639)

色を選ぶ MewUI のコントロールです。 色名・16 進コードの入力、色の一覧からの選択、カラーピッカー（`ColorPicker`）を 1 つにまとめ、選択色の検証まで行います。

**色名の表と色文字列の解釈はコア（`EsUtil.Platform.Core` の `Palette`）が単一所有**します。 そのため Avalonia UI 版・WinUI 3 版と**同じ入力・同じ保存値・同じ並び順**になります（UI ごとに規則を持ちません）。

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

`ColorSelectorControl` は 1 行の複合コントロールです。 **標準のコンボボックス**が枠・入力欄・展開ボタンを担い、その左に**現在色の四角**を重ねて「■ + 色名」で表示します。 展開すると**タブ付きの一覧**（代表 / 色名 / テーマ / Picker）が出ます。 カスタム タブは先頭へ複数追加できます。

- **自前の枠・▼・… のボタン・区切りの線は作りません**（標準のコンボボックスをそのまま使います）。
- MewUI 0.23.0 の `ComboBox` は**編集できる入力欄を持たない**ため、枠も背景も持たないテキスト入力をコンボボックスの文字の位置へ重ね、文字の入力と表示を担わせます（AvaloniaUI 版の `IsEditable` の代替）。
- **入力欄は「■ + 色名」で表示**します（現在色の四角を入力欄の左へ重ね、文字はその右から始める。 文字は上下の中央にそろえる）。 無効な入力の間は四角を隠します。
- 展開時に**標準の一覧は出しません**。 展開ボタン（右端 30 DIP）の押下を自前で受けて標準の開閉を止め、タブ付きのポップアップを出します（押下の処理の後へ回して開く。 キーボードの Alt+↓ / F4 でも開けます）。
- **保存値**は `#AARRGGBB`（アルファが先頭。 例: `#80FF0000`）です（設定ファイルへそのまま保存できます）。
- **画面表示**は既定で `{色名または #RRGGBB}+{不透明度%}`（100% なら `+…` を省く。 例: `Red+50%`）です。 `TextFormat` で `#AARRGGBB` へ切り替えられます。
- **表示中のタブの色名を入力欄に出します**（表示中のタブを左から順に探し、最初に一致した 1 つの色名を出す。 不透明度があるときは `+{n}%` を足す。 ツールチップは一致する複数のタブの色名を列挙します）。
- 入力は色名 / `#RRGGBB` / `#AARRGGBB` / それらに `+{0〜100}%` を付けた形を受け付けます（代表色の日本語名、カスタムの色名、全角の `＋` / `％` も受け付けます）。
- 一覧・格子の各色と入力欄のツールチップに「`#AARRGGBB` （表示色名+n%）」を表示します（入力欄は同じ色を定義する複数のタブの色名を 「, 」区切りで列挙します）。

## 2. 機能一覧

- 色名・16 進コードのテキスト入力（入力のたびに解析して反映）
- **標準のコンボボックス**による枠・展開ボタン（自前の枠・▼・… を作らない）
- **入力欄は「■ + 色名」で表示**（現在色の四角を入力欄の左に重ね、文字はその右から始める。 文字は上下の中央にそろえる）
- 展開ボタン（右端）の押下でタブ付きの一覧を開く（標準の一覧を開かせない。 **開閉の往復がない**）。 キーボードの Alt+↓ / F4 でも開ける
- 色の一覧からの選択（色名順・色相順を切り替え可能）
- テーマの色の一覧（タブ「テーマ」）からの選択と、テーマの変更への追随（選んだテーマの色は明暗・アクセントの変更に追随）
- 一覧はタブで切り替える（**代表 / 色名 / テーマ / Picker**。 カスタム タブは先頭へ複数追加できる。 色名は色相順 / 色名順）
- **カスタム タブ**（`CustomTabs`。 題名と色名/色コードを動的に指定。 複数可。 **一覧**と**■ だけの格子**を選べる（列数 0 = 一覧 / 1 以上 = 格子。 **行ごとの色（`Rows`。 ジャグ配列）を渡すと列数は固定せず行ごとに改行して並べる**））
- **表示中のタブの色名を入力欄に表示**（表示中のタブを左から順に探し、最初に一致した 1 つの色名を出す。 不透明度があるときは `+{n}%`）
- タブの中身は**開いたときに遅延作成**（開いていないカラーピッカーのタブを生成しない）
- ネイティブのカラーピッカー（`ColorPicker`。 色相環とパレットの両方、アルファ編集あり）
- 入力欄の表記を切替可能（`TextFormat`。 色名 + 不透明度 / `#AARRGGBB`）
- 一覧・格子の各色と入力欄のツールチップ（`#AARRGGBB （表示色名+n%）`。 不透明度 100% では `+n%` を省略）
- 現在入力されている値と同じカラーコード（不透明度を含む）の一覧・格子の項目を選択状態の外観で表示
- 入力の検証（無効な入力はエラー状態になり、フォーカスを外すと最後の有効値へ戻る）
- **色を確定したときの通知**（`ColorApplied`。 一覧・カラーピッカーで**同じ色を選び直したときも**発生する）
- `ILogger` による変更の記録（`Logger` / `LogPrefix`）
- タブの表示切替（`ShowCustomTabs` / `ShowRepresentativeTab` / `ShowThemeColorTab` / `ShowNamedColorTab` / `ShowPickerTab`）
- **タブの表示・非表示と並び順を利用者が設定できる**（タブの行の右端の歯車ボタンを押すと設定タブが開き、各タブ（カスタム タブを含む）の表示・非表示をチェック ボックスで切り替え、行の左端のつまみのドラッグで並び順を変更できる。 並び順は一覧のタブへ反映される。 最後の色を選べるタブは非表示にできない。 同じ `TabSettingsGroup` のコントロールとは同じプロセス内で共有し、`TabSettingsGroup` が null の場合はインスタンス固有。 永続化はしない）
- **タブの構成を API で指定できる**: 基準の並び順（`TabOrder`。 タブの識別子は `ColorSelectorTabKeys`）、設定タブ（歯車ボタン）の表示（`ShowSettingsTab`）、設定タブ内のドラッグ並べ替えの許可（`CanReorderTabs`）。 利用者が設定できるのは API が指定した範囲内で、API が非表示にしたタブは表示できない。 利用者が並べ替えた並びは API の基準の並びより優先する
- **設定タブの設定を API で取得・設定できる**（`TabSettings`。 取得は利用可能なタブへ共有設定と `TabOrder` の基準を当てはめた実効値。 設定はこのコントロールの利用可能なタブへ正規化して共有設定へ書き込み、同じ `TabSettingsGroup` の他のコントロールへ通知する。 `ColorSelectorTabSettings.Empty` で表示と未設定の並びへ戻す。 最後の色を選べるタブは非表示にできない）
- タブが 1 つだけのときの題名の表示切替（`ShowTabTitles`）
- 一覧を開いても**コントロールの幅は変わらない**（一覧だけを、タブの行・項目のうち最も広い幅へ広げる。 下限は格子 8 列分 = 256 DIP。 コントロールの幅は一覧へ引き継がない。 一覧はその幅いっぱいに置くため、スクロール バーは右端に来る）
- **一覧は MewUI のポップアップ（`Popup`）で出す**（標準の影が付き、**所有ウィンドウの外側の押下と非アクティブ化で閉じる（内側の操作では閉じない）**）。 **一覧の幅の上限は設けない**（MewUI のネイティブ ポップアップがモニターの作業領域で配置するため、親ウィンドウより大きい一覧も出せる）。 枠の地色・枠線色・太さ・角の丸みは**テーマの値**（`ControlBackground` / `ControlBorder` / `ControlBorderThickness` / `ControlCornerRadius`）を使い、入力欄と同じ見た目にする。 **表示モードやタブを切り替えると一覧の大きさを測り直す**ため、タイル表示からリスト表示へ切り替えても下が切れない（リスト表示は横スクロールを使わない）
- **タブの幅は「代表 / 色名 / テーマ / Picker」の題名の最大幅を最低幅にする**（1 タブの下限は 56 DIP = `MinTabWidth`。 それを超えるカスタム題名は実寸へ広げ、余りは表示中のタブへ配分する。 非表示タブは含めない。 幅に収まらないときは按分して詰める）

## 3. システム要件

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 対応 OS | Windows 専用（`net10.0-windows10.0.17763.0`）。 Windows 10 バージョン 1809（ビルド 17763）以降。 |
| UI フレームワーク | MewUI 0.23.0（`MewUIVersion` プロパティで固定） |
| 言語 | C# 14（.NET 10） |
| Native AOT | 対応（`IsAotCompatible=true`。 Native AOT の解析警告がないことをビルドで検査する） |

---

## 4. インストール

```xml
<ProjectReference Include="..\EsUtil.Feature\\ColorSelector\\MewUI\src\EsUtil.Feature.ColorSelector.MewUI.csproj" />
```

必要な名前空間:

```csharp
using EsUtil.Platform.Core.Palette;   // ColorSortMode（並び順）と EsColor（窓口）
using EsUtil.Feature.ColorSelector.MewUI;
```

---

## 5. クイックスタート

```csharp
var color = new ColorSelectorControl
{
    SelectedColor = "#80FF0000",              // 保存値（色名や "Red+50%" も設定できる）
    ColorSortMode = ColorSortMode.ByHue,      // 色名順にするなら ByName
    TextFormat = ColorTextFormat.HexCode,     // 入力欄を #AARRGGBB で表示する（既定は色名 + 不透明度）
};
color.SelectedColorChanged += (_, _) => Save(color.SelectedColor);

panel.Children(color);
```

- `SelectedColor` へ設定した値は**保存値の形へ正規化**されます（`Red` → `#FFFF0000`）。
- 不正な値を設定すると `HasValidationError` が `true` になり、`ValidationErrorMessage` に理由が入ります。
- 一覧・カラーピッカーで色を確定すると `ColorApplied` が発生します（**同じ色を選び直したときも発生**。 入力欄へ打ち込んだ場合は発生しません。 確定はフォーカスを外したときです）。

---

## 6. カスタマイズ

| 変える対象 | 入口 |
| --- | --- |
| 色の一覧の並び順 | `ColorSortMode`（`ByName` / `ByHue`） |
| 入力欄の表記 | `TextFormat`（`NameWithAlpha` / `HexCode`） |
| 一覧に出す色 | コアの `ColorNames`（Windows 標準の色名。 システム色は含まない）と、UI が提供するテーマの色（`ShowThemeColors` で一覧から外せる） |
| 一覧に出すタブ | 標準タブは「代表 / 色名 / テーマ / Picker」。 `ShowRepresentativeTab` / `ShowNamedColorTab` / `ShowThemeColorTab` / `ShowPickerTab` / `ShowCustomTabs`（タブを隠す）、`ShowTabTitles`（タブが 1 つだけのときに題名を省く）、`CustomTabs`（先頭へ複数追加。 空のタブは表示しない。 並べ方は列数で選ぶ（0 = 一覧 / 1 以上 = ■ の格子）） |
| タブの構成（API） | `TabSettings`（表示・非表示と並び順の取得・設定。 コアの `ColorSelectorTabSettings`）、`TabOrder`（基準の並び順。 識別子は `ColorSelectorTabKeys`）、`ShowSettingsTab`、`CanReorderTabs` |
| ログの接頭辞 | `LogPrefix`（既定 `[ColorSelector]`） |

一覧と色文字列の規則はコアが単一所有するため、**本コントロールに派生や差し替え点はありません**（3 つの UI で同じ結果にするため）。

---

## 7. ログ

`Logger` へ `ILogger` を設定すると、選択色の変更を記録します（既定は出力なし）。

| レベル | 出力例 |
| --- | --- |
| Information | `[ColorSelector] 設定: 選択色 #FFFFFFFF → #80FF0000` |

接頭辞は `LogPrefix` で設定します。 ログ基盤（出力先・レベルの制御）はホストが所有します。

---

## 8. 未対応

- **ComboBox の編集可**: MewUI 0.23.0 の `ComboBox` に編集できる入力欄はありません。 文字の編集は、コンボボックスの文字の位置へ重ねたテキスト入力が担います（AvaloniaUI 版と同じ操作感）。
- **カラーピッカーのインライン表示**: MewUI の `ColorPicker` はドロップダウンであり、一覧のポップアップの中へ埋め込めません。 「Picker」タブを選ぶと一覧を閉じてから枠線と背景を持つピッカーのドロップダウンを開きます（2 つのドロップダウンを重ねません）。 ドロップダウン外をクリックして閉じても一覧は再表示しません。
- **カラーピッカーのタブの記憶**: MewUI の `ColorPicker` にはタブ（AvaloniaUI のスペクトル / パレット / 成分に当たるもの）がありません。 公開 API は `SelectedColor` / `Kind` / `ShowAlpha` だけで、`Kind` は **`Wheel` / `Panel` / `Both` の構成**（利用者が選ぶタブではない）です。 ポップアップの中身も色相環（`Wheel`）、アルファ スライダー、数値入力（`InputsPanel`）を並べただけで、タブの切り替えを持ちません。 そのため「カラーピッカーのタブの選択を覚える」に当たる状態は無く、覚える対象がありません（一覧のタブの記憶は実装済み）。
- **複数色の同時編集**: 持たない（1 つの色だけを扱う）。
- **色名の追加・変更**: 持たない（色名は Windows 標準。 追加したい場合はコアの `ColorNames` を拡張する）。

---

## 9. サンプルアプリケーション

`sample/` に動作確認用のサンプル アプリケーションがあります。 起動方法と確認項目は [`sample/README.md`](sample/README.md) を参照してください。

```powershell
dotnet run --project EsUtil.Feature/ColorSelector/MewUI/sample/EsUtil.Feature.ColorSelector.MewUI.Sample.csproj
```

---

## 10. ドキュメント

- [docs/SPEC_API.md](docs/SPEC_API.md) — 公開 API のリファレンス
- [docs/SPEC_System.md](docs/SPEC_System.md) — 構造と依存
- 色の規則（色名・受理する入力・保存値）… [`EsUtil.Platform.Core` の SPEC_API](../../../EsUtil.Platform/Core/docs/SPEC_API.md)

---

## 11. プロジェクト構成

```text
EsUtil.Feature/ColorSelector/MewUI/
├── src/                                           # UI 層（MewUI の要素の組み立てと同期）
│   ├── EsUtil.Feature.ColorSelector.MewUI.csproj        # 独立プロジェクト（Feature.ColorSelector.Core と Platform.Core を参照）
│   ├── ColorSelectorControl.cs                     # 公開 API・入力と状態の同期・一覧とピッカー
│   └── EsUtil.Feature/ColorSelector/MewUI/src/Logging/ColorSelectorLogMessage.cs          # ログ定義（LoggerMessage ソース生成）
├── docs/                                          # SPEC_API.md / SPEC_System.md
├── sample/                                        # サンプルアプリ（sample/README.md 参照）
├── tests/                                         # 単体テスト（ウィンドウ不要の範囲）
├── uitests/                                       # UI 操作テスト（MewUI Headless）
└── uitests_manual/                                # 手動確認書（SPEC_ManualTest.md）
```

---

## 12. テスト

```powershell
# UnitTest（全ビルドで実行する。 ウィンドウ不要の範囲）
dotnet test --project EsUtil.Feature/ColorSelector/MewUI/tests/EsUtil.Feature.ColorSelector.MewUI.Tests.csproj

# UIUnitTest（UI を変更したとき・指示されたときだけ実行する。 ウィンドウと入力の模擬を使う範囲）
dotnet test --project EsUtil.Feature/ColorSelector/MewUI/uitests/EsUtil.Feature.ColorSelector.MewUI.UiTests.csproj
```

`tests/` はウィンドウを開かずに検証できる範囲（既定値・正規化・検証・イベント・ログ・設定タブの状態と表示切替）を対象にします。 `uitests/`（`Category=UI`）はウィンドウ表示と入力の模擬を必要とする範囲（設定タブのつまみのドラッグによる並び替えと、並び替えた後に通常のタブを押すと設定タブが閉じてそのタブが開くこと）を対象にします。 UI 操作テストは `pwsh -NoProfile -File .github/verify/verify.ps1 -UiTests` でも実行できます（既定の検証では除外されます）。

---

## 13. ライセンス

[MIT License](LICENSE)
