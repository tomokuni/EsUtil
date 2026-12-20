# EsUtil.Feature.ColorSelector.Core

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ColorSelector.Core.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![License](https://img.shields.io/badge/License-MIT-3DA639)

**対応 OS**: Windows 専用（`net10.0-windows10.0.17763.0`）。 Windows 10 バージョン 1809（ビルド 17763）以降

色選択コントロール（`ColorSelectorControl`）の **UI 非依存の提示層**です。
一覧のタブ構成・色の項目・入力欄の表示テキスト・ツールチップ・入力の評価・適用の計画・レイアウト計算を単一所有します。
公開面（ファサードとそのメンバーに現れる型）の名前空間は `EsUtil.Feature.ColorSelector`、計算層の内部手順は `EsUtil.Feature.ColorSelector.Core.<カテゴリ>`（`src/Core/<カテゴリ>/`）、提示層の内部手順は `EsUtil.Feature.ColorSelector.Presenter.<カテゴリ>`（`src/Presenter/<カテゴリ>/`）です。 アセンブリ名は `EsUtil.Feature.ColorSelector.Core` です。

| フォルダ | 名前空間 | 型 |
| --- | --- | --- |
| `src/` | `EsUtil.Feature.ColorSelector` | 公開面（`ColorSelectorPresenter` とファサードのメンバーに現れる型） |
| `src/Core/Layout/` | `EsUtil.Feature.ColorSelector.Core.Layout` | `ColorSelectorLayoutMath` / `ColorSelectorMetrics` |
| `src/Core/Tabs/` | `EsUtil.Feature.ColorSelector.Core.Tabs` | `ColorSelectorTabKeys` / `ColorSelectorTabSetting` / `ColorSelectorTabSettings` / `ColorSelectorTabSettingsChange` / `ColorSelectorTabSettingsStore` / `ColorSelectorTabSettingsSession` / `ColorSelectorTabReorderSession` / `ColorSelectorTabReorderMove` |
| `src/Core/Picker/` | `EsUtil.Feature.ColorSelector.Core.Picker` | `ColorSelectorPickerLogSession` |
| `src/Presenter/Theme/` | `EsUtil.Feature.ColorSelector.Presenter.Theme` | `ColorSelectorThemeColors` / `ColorSelectorThemeColor` |

## 1. 概要

- **タブの構成**: 表示の設定（タブの有無・表示モード・並び順・カスタム タブ）と、UI が解決したテーマの色から、一覧のタブ定義（`ColorSelectorTabSpec`）を作ります。
- **タブの表示と並び順の利用者設定**: 各タブの表示・非表示と並び順を（`ColorSelectorTabSettings` / `ColorSelectorTabSetting`）として持ち、利用可能なタブ・API の基準の並び順へ合わせて正規化します（最後の色を選べるタブは非表示にできません）。 `ColorSelectorTabSettingsSession.SetSettings` は表示・非表示と並び順を丸ごと差し替えて共有設定へ適用します（このコントロールに無いタブの設定は残します）。
- **グループごとの共有**: `ColorSelectorTabSettingsStore` が同じグループ（文字列。 大文字小文字を区別する。 同じプロセス内）のコントロールでタブの設定を共有します（グループが null の場合は共有しません）。
- **項目**: 代表色・色名・テーマの色・カスタム タブの色を、一覧の項目（`ColorSelectorItem`）へ変換します。
- **表示テキスト**: 入力欄の色名表示は、表示中のタブ（利用者の表示・並び順の設定を当てはめた後のタブ）を左から順に探し、最初に一致した 1 つの色名だけを表示します（`ResolveDisplayName` / `FormatTabDisplayText`。 ツールチップは一致する複数の表示色名を列挙します）。
- **入力の評価**: 入力された色文字列の正規化と検証状態を `EvaluateInput` が単一所有します（カスタム タブに登録した色名も受け付けます）。
- **適用の計画**: 一覧・カラーピッカーで色を確定したときの適用内容（`ColorSelectorApplyPlan`）を単一所有します。
- **タブの操作**: タブの検索・初期タブの解決・表示モード切替の計画を `ColorSelectorPresenter`、設定タブのドラッグ状態を `ColorSelectorTabReorderSession` が単一所有します。
- **ピッカーのログ状態**: 操作中のログ抑止と閉じたときの変更前後の色を `ColorSelectorPickerLogSession` が扱います。
- **レイアウト計算**: タブの幅の配分・最低幅・格子の寸法・一覧の内容幅の集計・仮想化の表示範囲・設定タブのドラッグ移動先・展開ボタンの判定を行います（文字の実寸は UI が計測関数として渡します）。

UI フレームワークには依存しません（描画 API もテーマ API も持ちません）。

## 2. 使い方

```csharp
using EsUtil.Feature.ColorSelector;
using EsUtil.Feature.ColorSelector.Core.Layout;
using EsUtil.Feature.ColorSelector.Core.Tabs;
using EsUtil.Feature.ColorSelector.Presenter.Theme;
using EsUtil.Platform.Core.Palette;

// テーマの色は UI が解決して渡す（Key は ColorSelectorThemeColors.CommonKeys の識別子）
var themeItems = ColorSelectorThemeColors.CreateItems(
    [new ColorSelectorThemeColor("背景", "#FFF7F8FA")]);

// 一覧のタブを作る（カスタム タブは設定で追加した順に先頭へ並ぶ）
var tabs = ColorSelectorPresenter.CreateTabs(
    showCustomTabs: true,
    showThemeColorTab: true,
    showNamedColorTab: true,
    showPickerTab: true,
    themeItems,
    customTabs: [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("枠線の赤", "#FFDC2626")])],
    showRepresentativeTab: true,
    representativeViewMode: ColorSelectorViewMode.SwatchGrid,
    namedViewMode: ColorSelectorViewMode.List,
    namedSortMode: ColorSortMode.ByHue);
```

## 3. 含まれるもの

| 型 | 役割 |
| --- | --- |
| `ColorSelectorPresenter` | タブ・項目・表示テキスト・ツールチップ・入力の評価・テーマの色の解決・タブ検索・表示モード切替の計画・適用計画を解決する提示層のファサード |
| `ColorSelectorLayoutMath` | タブの幅・最低幅・格子の寸法・表示範囲・一覧の内容幅の集計・設定タブのドラッグ移動先・展開ボタンの純粋計算 |
| `ColorSelectorThemeColors` | テーマの色の共通カタログ（並び）と項目化 |
| `ColorSelectorMetrics` | 3 UI で共有する寸法の既定値 |
| `ColorSelectorTabSpec` / `ColorSelectorItem` / `ColorSelectorCategory` | 一覧のタブと項目のデータ |
| `ColorSelectorTabSettings` / `ColorSelectorTabSetting` | タブの表示・非表示と並び順の利用者設定（正規化・表示切替・並べ替え・表示するタブの抽出） |
| `ColorSelectorTabSettingsSession` | コントロール 1 つ分のタブ設定（インスタンス固有の設定・共有設定の購読・変更の適用・一括差し替え） |
| `ColorSelectorTabReorderSession` / `ColorSelectorTabReorderMove` | 設定タブの行のドラッグ並び替えの状態と移動結果 |
| `ColorSelectorTabSettingsStore` | 同じグループのコントロールで共有する設定のストア（取得・設定・弱参照の購読・通知・消去） |
| `ColorSelectorTabOptions` / `ColorSelectorViewModeChange` | タブを作る設定の束と表示モード切替の計画 |
| `ColorSelectorPickerLogSession` | ピッカーの操作中のログ抑止と閉じたときの変更前後の色 |
| `ColorSelectorInputEvaluation` | 入力の評価（正規化した保存値・有効性・検証状態） |
| `ColorSelectorTabKeys` | タブの識別子（`representative` / `named` / `theme` / `picker` / `custom:<題名>`） |
| `ColorSelectorCustomTab` / `ColorSelectorCustomColor` | 利用者が追加するタブと色の入力型（カスタム タブの題名は識別子 `custom:<題名>` になるため一意にする） |
| `ColorSelectorThemeColor` | UI が解決したテーマの色（識別子と保存値） |
| `ColorSelectorApplyPlan` | 色を確定したときの適用の計画 |

## 4. 依存

`EsUtil.Platform.Core` だけに依存します（色名・色文字列の規則は同プロジェクトの `Palette` が単一所有します）。

## 5. 対応フレームワーク

- .NET 10（`net10.0-windows10.0.17763.0`）
- Native AOT 対応（`IsAotCompatible=true`）

## 6. テスト

```powershell
dotnet test --project EsUtil/Feature.ColorSelector.Core/tests/EsUtil.Feature.ColorSelector.Core.Tests.csproj
```

## 7. ドキュメント

- [API リファレンス](docs/SPEC_API.md)
- [システム仕様書](docs/SPEC_System.md)

## 8. ライセンス

MIT ライセンスです。 詳細は [LICENSE](LICENSE) を参照してください。
