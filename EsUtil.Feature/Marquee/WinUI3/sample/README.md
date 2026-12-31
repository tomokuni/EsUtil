# EsUtil.Feature.Marquee.WinUI3 サンプルアプリケーション

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 実行方法](#2-実行方法)
  - [2.1 前提](#21-前提)
- [3. 操作方法](#3-操作方法)
- [4. 検証項目（動作確認チェックリスト）](#4-検証項目動作確認チェックリスト)
- [5. 構成](#5-構成)
- [6. 使い方（初めての方向け）](#6-使い方初めての方向け)
- [7. 拡張例（計画の差し替え）](#7-拡張例計画の差し替え)
- [8. 他の UI 版サンプルとの違い](#8-他の-ui-版サンプルとの違い)
- [9. ドキュメント](#9-ドキュメント)

## 1. 概要

`EsUtil.Feature.Marquee.WinUI3` の使い方を、**動くアプリ**として確認するためのサンプルです（WinUI 3 / アンパッケージ）。

| 示すこと | 内容 |
| --- | --- |
| 重ね方 | 背景のテスト パターン（別のキャンバス）の上へコントロールを重ねる（コントロールの背景は透明のまま） |
| 枠線・ハンドル・ラベル | 起動直後に選択が 1 つあり、枠線・8 方向のハンドル・サイズ ラベル・カーソル座標ラベルが見える |
| マーカー | 選択の後に矢印キーを押すと nudge（微調整）が始まり、十字マーカーが出る |
| ドラッグ選択 | 左ドラッグで新規選択、ハンドルのドラッグでリサイズ・移動 |
| 確定・キャンセル | Enter / Escape と「確定」「キャンセル」ボタン、選択矩形の内側・外側のダブルクリック |
| 色の設定 | 設定パネルは `ColorSelectorControl` を使う |
| 表示倍率 | `CoordTransform.CreateClientToSource` による倍率の変更（コントロールは倍率を知らない） |
| ログ表示 | コントロールの `Logger` へ設定した `ILogger` の出力と、サンプルが受けた通知 |
| 見た目の差し替え | 描画計画（`DrawPlanResolver`）だけで破線とガイド線へ差し替える |

## 2. 実行方法

```powershell
dotnet run --project EsUtil.Feature/Marquee/WinUI3/sample/EsUtil.Feature.Marquee.WinUI3.Sample.csproj
```

**アンパッケージ**（MSIX を使わない）で動かします。 プロジェクトは **AnyCPU**（アーキテクチャを固定しない）で、通常のビルドはインストール済みの Windows App SDK ランタイムを使います。

Windows App SDK を同封する（自己完結）ときは `-r` を渡します（`-r` があるときだけ自己完結になります）。

```powershell
dotnet run --project EsUtil.Feature/Marquee/WinUI3/sample/EsUtil.Feature.Marquee.WinUI3.Sample.csproj -r win-x64
```

### 2.1 前提

| 項目 | 要件 |
| --- | --- |
| OS | Windows 10 バージョン 1809（ビルド 17763）以降 |
| .NET | .NET 11 SDK 11.0.100（対象フレームワークは .NET 10） |
| 実行時の配置 | 通常のビルドはインストール済みの Windows App SDK ランタイムを使う（`-r` を渡したときだけ同封。 MSIX でのインストールは不要） |

## 3. 操作方法

| 操作 | 動作 |
| --- | --- |
| 「表示テーマ」を切り替える | サンプル共通の設定行（`SampleTheme`）。 コントロールはフレームワークのテーマから明暗を読むため、指定は不要 |
| 左ドラッグ（ハンドルの外） | 新しい選択矩形を作る |
| 左ドラッグ（ハンドルの上） | リサイズ・移動（ハンドルは 8 方向） |
| 矢印キー | nudge（1 対象ピクセル単位の微調整。 十字マーカーが出る） |
| Enter / 「確定」ボタン | 確定（`ConfirmRequested` が発火し、選択がクリアされる） |
| Escape / 「キャンセル」ボタン | キャンセル（`CancelRequested` が発火し、選択が消える） |
| 選択矩形の内側をダブルクリック | 確定 |
| 選択矩形の外側をダブルクリック | キャンセル |
| 「選択をクリア」ボタン | 選択を消す（`ClearSelection()`） |
| 「ハイライト切替」ボタン | **表示専用の注目矩形**を設定する（`HighlightSourceRect`）／解除する。 選択（`SetSelection`）とは別で、**ハンドルを出さず、ドラッグやキー操作も受け付けない**（確定・キャンセルの対象にもならない）。 注目矩形はハイライトが優先されるため、外側マスク・枠線・サイズ ラベルもハイライト一つになる |
| 「表示倍率」 | 対象座標と表示 DIP の倍率を変える（選択の座標は対象座標のまま） |
| 「描画計画を差し替える（破線・ガイド線）」 | 描画計画を差し替える |
| 「状態を状態欄へ出す（CurrentSnapshot）」ボタン | CurrentSnapshot（選択の有無・矩形・マーカーの追従）と HasSelection を状態の行へ出し、TryGetCurrentLoupePosition でルーペの現在位置も出す |
| 「ポインターが上にあるか」ボタン | `IsPointerOver`（ポインターがコントロールの上にあるか）を状態の行へ出す |

**キー入力の前提**: 矢印キー・Enter・Escape はコントロールにフォーカスがある間だけ届きます（ステージを一度クリックしてから押してください）。

## 4. 検証項目（動作確認チェックリスト）

| 項目 | 期待 |
| --- | --- |
| 起動直後 | 枠線・8 個のハンドル・サイズ ラベルが見える（カーソル座標ラベルはポインターを乗せると見える） |
| ドラッグ選択 | 選択の外からドラッグすると選択が作り直され、ログへ `SelectionStarted` / `SelectionChanged` / `SelectionCompleted` が出る |
| 最小サイズ未満 | 小さすぎる矩形はキャンセルされ、ログへ `SelectionCancelled` が出る |
| ハンドルのリサイズ | ハンドルをドラッグすると矩形の辺が動き、カーソル形状が方向に応じて変わる |
| 矢印キー | nudge が始まり十字マーカーが出る。 フォーカスを外すと nudge が終わりカーソルが戻る |
| Enter | `ConfirmRequested` が出て選択が消える |
| Escape | ドラッグ中なら `SelectionCancelled`、選択ありなら `CancelRequested` が出る |
| 表示倍率 | 倍率を変えると選択矩形の表示位置・寸法が追随する（ラベルの数値は対象座標のまま） |
| 見本 | 枠線が破線、内側に三分割のガイド線が出る（チェックを外すと既定に戻る） |
| ログ | コントロール内部のログ（`[Marquee]` の接頭辞）とサンプルの通知が同じ表示に並ぶ |

**自動テストで検証できない理由**: コントロール本体の生成・入力・描画は、WinUI 3 の XAML ランタイム初期化
（`Application` と `DispatcherQueue`）を必要とするため、テスト ホストでは実行できません。 そのため入力経路（ポインター・キー・カーソル・画面座標）
は本サンプルでの手動確認に委ねています。 自動テストが検証する範囲は [`../README.md`](../README.md) の「テスト」と
[`../docs/SPEC_System.md`](../docs/SPEC_System.md) の「制限事項」を参照してください。

## 5. 構成

```text
sample/
    EsUtil.Feature.Marquee.WinUI3.Sample.csproj
    app.manifest
    App.xaml
    App.xaml.cs
    MainWindow.cs                 # メイン ウィンドウ（設定パネル＋画像＋ログ）
    Imaging/
        TestImageFactory.cs       # 背景画像生成（4 UI 共通の画素。 グラデーション＋グリッド＋マーカー）
    Presentation/
        GuideMarqueePlan.cs
```

| ファイル | 役割 |
| --- | --- |
| `EsUtil.Feature/Marquee/WinUI3/sample/App.xaml` / `EsUtil.Feature/Marquee/WinUI3/sample/App.xaml.cs` | アプリケーションのエントリ（ウィンドウの生成と表示） |
| `EsUtil.Feature/Marquee/WinUI3/sample/Imaging/TestImageFactory.cs` | 背景のテスト画像の生成（4 UI 共通の画素。 グラデーション＋グリッド＋マーカー） |
| `EsUtil.Feature/Marquee/WinUI3/sample/MainWindow.cs` | 座標変換ポート・通知の購読・ログ表示・見本の切り替え |
| `EsUtil.Feature/Marquee/WinUI3/sample/Presentation/GuideMarqueePlan.cs` | 見本（描画計画の差し替え）の定義 |

## 6. 使い方（初めての方向け）

1. サンプルを起動します（起動直後に選択が 1 つ見えます）。
2. ステージ（背景）の中をドラッグして、新しい選択を作ります。
3. 選択のハンドルをドラッグして寸法を変え、内側をドラッグして位置を動かします。
4. ステージをクリックしてから矢印キーを押し、nudge（微調整）で十字マーカーを確認します。
5. Enter で確定、Escape でキャンセルします（ログ表示で通知の順序を確認できます）。
6. 「表示倍率」と「見本」を切り替え、コントロールへ与える設定だけで見た目と座標の扱いが変わることを確認します。

## 7. 拡張例（計画の差し替え）

`EsUtil.Feature/Marquee/WinUI3/sample/Presentation/GuideMarqueePlan.cs` は、
**提示層を派生せずに**見た目を差し替える例です。

```csharp
// 外観（色・枠線の太さ・表示可否）と、矩形の並びで表せる装飾を差し替える
GuideMarqueePlan.Apply(control, show: true);
```

| 差し替えるもの | 入口 |
| --- | --- |
| 色・枠線の太さ・ラベルの体裁・表示可否 | `Appearance` |
| 装飾の矩形列（破線・ガイド線）とラベルの文言・位置 | `DrawPlanResolver` |
| 矩形で表せない描画（円・斜線等） | `Appearance` の `Show*` を止め、`Rendered` のキャンバスへ描く |

## 8. 他の UI 版サンプルとの違い

| 項目 | 本サンプル（WinUI 3） |
| --- | --- |
| 実行形態 | アンパッケージ（MSIX を使わない）。 AnyCPU（自己完結にするときだけ `-r` を渡す） |
| 背景 | 4 UI 共通のテスト画像（`EsUtil.Feature/Marquee/WinUI3/sample/Imaging/TestImageFactory.cs` の画素）を `WriteableBitmap` にして表示する（他の UI と同じ画素・同じ位置） |
| ルーペ位置 | `LoupePositionMoved` の位置を状態表示（`追従位置: X=… Y=…`）へ出す（他の UI と同じ） |

## 9. ドキュメント

| 文書 | 内容 |
| --- | --- |
| [`../README.md`](../README.md) | コントロールの概要・使い方・API の要約 |
| [`../docs/SPEC_API.md`](../docs/SPEC_API.md) | 公開 API・操作仕様・使用例 |
| [`../docs/SPEC_System.md`](../docs/SPEC_System.md) | 構造・依存・設計判断 |
