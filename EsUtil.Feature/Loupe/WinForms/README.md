# EsUtil.Feature.Loupe.WinForms

![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Loupe.WinForms.svg)
![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?branch=main)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![WinForms](https://img.shields.io/badge/UI-WinForms-512BD4)
![License](https://img.shields.io/badge/License-MIT-3DA639)

他の UI 版と同一の **UI 非依存の機能アセンブリ（`EsUtil.Feature.Loupe.Core`。 コアと提示層）** を使い、描画を **System.Drawing（GDI+）** で行うルーペ（拡大鏡）コントロールです。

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

ルーペのロジック（数値の安全域補正・切り出し領域の計算・表示レイアウト）は `EsUtil.Feature.Loupe.Core` が、描画計画（層の順序・装飾の矩形・ラベルの文言と配置）と外観（色・枠線の太さ・表示可否）は提示層（`EsUtil.Feature.Loupe.Core` の `LoupePresenter` / `LoupeAppearance`）が所有します。
本プロジェクトはその計画を **GDI+ の描画面へ写すだけ** の層です。 そのため他の UI 版と**同じ設定・同じ見た目**になり、同じ外観の設定を各 UI で共用できます。 層構成（Core / Presenter / UI）の全体像は [`ARCHITECTURE.md`](../../../ARCHITECTURE.md) を参照してください。

---

## 2. 機能一覧

- 機能アセンブリ（`EsUtil.Feature.Loupe.Core`。 コアと提示層）を他の UI 版と共有する（同じ設定・同じ見た目）
- 拡大元はコアの画像（`EsReadOnlyBitmap`）を受け取る（GDI+ の `Bitmap` は受け付けない。 変換はホストが行う）
- 省略可能な表示用の射影（`DisplaySource: Image?`）。 渡すと切り出しの複製を作らずに描ける（寸法が一致するときだけ使う）
- 1〜64 倍の拡大表示と、画像外（ペーストボード）の色
- 十字線・枠線・中心座標ラベルの表示（色・太さ・表示可否は `Appearance`）
- 描画計画の差し替え（`DrawPlanResolver`）と描画完了通知（`Rendered`）
- 表示位置・表示サイズは提示層が計算し、ホストが `ResolveLayout` の結果で配置する
- `ILogger` によるログ（`Logger` / `LogPrefix`）

---

## 3. システム要件

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0`（`UseWindowsForms`。 Windows 専用） |
| 対応 OS | Windows 10 バージョン 1809（ビルド 17763）以降 |
| 描画 API | GDI+（`System.Drawing`） |
| Native AOT | 非対応（Windows Forms 自体がトリミング/AOT に対応しない。 `PublishAot` は `NETSDK1175` で失敗する） |
| 評価版の制限 | なし（パッケージは `EsUtil.Feature.Loupe.Core` / `EsUtil.Platform.Core` と `Microsoft.Extensions.Logging.Abstractions` のみを参照する） |

---

## 4. インストール

```xml
<ProjectReference Include="..\EsUtil.Feature\\Loupe\\WinForms\src\EsUtil.Feature.Loupe.WinForms.csproj" />
```

本プロジェクトは `EsUtil.Platform.Windows`（Windows 向けの画像変換）を参照しません（依存関係の規約により UI 層からは参照できない）。 画像変換・幾何変換は同一 UI の変換ブリッジ（`EsUtil.Platform.WinForms`）を使います。

---

## 5. クイックスタート

```csharp
using EsUtil.Feature.Loupe;                    // LoupeOptions（コア）と LoupeAppearance（描画にだけ必要な外観）
using EsUtil.Feature.Loupe.WinForms;
using EsUtil.Platform.Core.Geometry;
using DrawingColor = System.Drawing.Color;

var loupe = new LoupeControl
{
    Source = readOnlyImage,                  // 拡大元の 100% 画像（コアの EsReadOnlyBitmap）
    CenterPoint = new EsPoint(320, 240),     // 拡大中心（元画像ピクセル座標）
    PositionOffset = 24,                     // 中心からの右下オフセット（DIP）
    // 寸法（表示サイズ・拡大率）はコアの Options（with 式で部分変更する）
    Options = LoupeOptions.Default with
    {
        RequestedSize = 240,                 // 一辺の表示サイズ（DIP）
        ZoomLevel = 4,                       // 拡大率
    },
    // 外観（色・枠線の太さ・表示可否）は提示層の Appearance で指定する
    Appearance = LoupeAppearance.Default with
    {
        BorderThickness = 2,
        CrossColor = DrawingColor.FromArgb(102, 255, 0, 0),
    },
};

parent.Controls.Add(loupe);
```

`Source` と `CenterPoint` を更新すると自動的に再描画されます。 **表示位置と表示サイズはホストが決めます**（WinForms のレイアウトは親が所有するため、コントロール自身は動きません）。

```csharp
// 位置決めはコアのファサードが計算する（中心 + オフセット、親領域内へ補正）
// 親領域のサイズは物理ピクセルであるため、ToDipSize で DIP へ換算して渡す
var layout = loupe.ResolveLayout(loupe.ToDipSize(parent.ClientSize));
if (layout.Position is { } position)
{
    var size = loupe.ToClientPixel(layout.ClientSize);
    loupe.Bounds = new Rectangle(
        loupe.ToClientPixel(position.X), loupe.ToClientPixel(position.Y), size, size);
}
else
{
    // 拡大中心が未設定、または親領域が表示サイズを収められない場合は配置しない（描画もされない）
    loupe.Bounds = Rectangle.Empty;
}
```

描画の直後に呼ばれる `Rendered` では、同じ描画面へオーバーレイ（選択矩形の破線等）を追加描画できます。

```csharp
loupe.Rendered += (_, e) =>
{
    var content = e.Content;                       // 実際に使われた描画計画
    var plan = content;                            // in 引数へ渡すためローカルへ写す
    MyOverlayPainter.Paint(e.Context, in plan);   // 描画面は物理ピクセル（1 ピクセル = ルーペ画像の 1 ピクセル）
};
```

---

## 6. カスタマイズ

差し替えの入口は 3 つです（**派生は不要**。 コントロールのプロパティへ設定します）。

| 差し替える対象 | 差し替え方 |
| --- | --- |
| 色・枠線の太さ・表示可否・ラベルの体裁 | `Appearance`（`LoupeAppearance`）を設定する |
| 矩形で並べられる装飾（十字線・枠線）とラベルの文言・位置 | `DrawPlanResolver`（`Func<LoupeDrawPlan, LoupeDrawPlan>`）を設定する（計画の値の置き換え） |
| 矩形で表せない描画（円・斜線等） | `Appearance` の `Show*` を false にして `Rendered` で受け取る描画面へ自前で描く（`DrawPlan` を持つ UI 版では計画どおりの描画も呼べる） |

描画計画（`LoupeDrawPlan`）と外観（`LoupeAppearance`）は `EsUtil.Feature.Loupe.Core` が単一所有し、4 つの UI 版で共通です。 UI が持つのは UI フレームワーク固有の描画 API の呼び出しだけです（仕様は [`docs/SPEC_API.md`](docs/SPEC_API.md)）。

---

## 7. ログ

`Logger` へ `ILogger` を設定すると、設定変更・描画中の破棄（Warning）・描画の例外（Warning）を出力します（既定は出力なし）。

| レベル | 出力例 |
| --- | --- |
| Information | `[Loupe] 設定: Source 800x600 → null`（拡大元画像）/ `[Loupe] 設定: ZoomLevel 4 → 8`（設定・環境値・拡大中心はコアが出力する） |
| Warning | `[Loupe] 描画中に拡大元の画像が破棄されたため、画像の層を描きませんでした`（例外スタック付き。 描画中の破棄との競合。 画像の層は描かずに継続する） |
| Warning | `[Loupe] 描画の更新で例外が発生`（例外スタック付き。 アプリは継続する） |

---

## 8. 未対応

本コントロールが対象外とする操作・機能は次のとおりです（制限の詳細は [`docs/SPEC_API.md`](docs/SPEC_API.md) を参照）。

- **拡大元の画像**: コアの画像（`EsReadOnlyBitmap`）だけを受け取る（UI フレームワークのビットマップ型は受け付けない。 表示用の射影は `DisplaySource` へ渡せる）。
- **ポインター入力**: 拡大中心はホストが決める（入力の購読はホストが行う）。
- **印刷・画像の書き出し**: 持たない（`Rendered` で受け取る描画面へ描いた結果をホストが保存する）。

---

## 9. サンプルアプリケーション

動作確認用の独立サンプルアプリケーションを同梱しています（UI は C# のコードで組み立てます）。

```powershell
dotnet run --project EsUtil.Feature/Loupe/WinForms/sample/EsUtil.Feature.Loupe.WinForms.Sample.csproj
```

サンプルで確認できる内容:

- マウス追従による拡大表示（`Source` / `CenterPoint`）
- 画像端から外れた部分の画像外の色（無地）
- 拡大率・表示サイズ・描画スケール（DIP → 物理ピクセル）の変更
- 十字線・画像外の色・枠線・座標ラベルの変更（「なし」で非表示）
- `Source` の解除（未設定時の下地）と再設定
- `Logger`（設定変更ログの出力先 `ILogger` の設定例）
- 外観と描画計画の差し替え（見本。 `Appearance` と `DrawPlanResolver`）
- 描画完了通知（`Rendered`）へのオーバーレイ（選択矩形の破線）

詳細は [`sample/README.md`](sample/README.md) を参照してください。

---

## 10. ドキュメント

- [共有する UI 非依存ロジック](../Core/README.md)
- [共有する UI 非依存の描画層](../Core/README.md)
- [対になる Avalonia UI 版ルーペ](../AvaloniaUI/README.md)
- [対になる MewUI 版ルーペ](../MewUI/README.md)
- [サンプルアプリケーション](sample/README.md)

---

## 11. プロジェクト構成

| パス | 内容 |
| --- | --- |
| `EsUtil.Feature/Loupe/WinForms/README.md` | 本ファイル |
| `EsUtil.Feature/Loupe/WinForms/docs/SPEC_API.md` | API リファレンス |
| `EsUtil.Feature/Loupe/WinForms/docs/SPEC_System.md` | システム仕様書 |
| `EsUtil.Feature/Loupe/WinForms/src/EsUtil.Feature.Loupe.WinForms.csproj` | ライブラリ（`net10.0-windows10.0.17763.0` / `UseWindowsForms`） |
| `EsUtil.Feature/Loupe/WinForms/src/LoupeControl.cs` | コントロール（プロパティ・描画の入口・DPI 追従） |
| `EsUtil.Feature/Loupe/WinForms/src/LoupeGraphicsPainter.cs` | 描画計画を GDI+ へ写す描画実装 |
| `EsUtil.Feature/Loupe/WinForms/src/LoupeRenderedEventArgs.cs` | 描画完了の通知 |
| `EsUtil.Feature/Loupe/WinForms/src/Logging/LoupeLogMessage.cs` | ログ定義（本プロジェクトが所有する拡大元画像の変更・描画の例外） |
| `EsUtil.Feature/Loupe/WinForms/tests/EsUtil.Feature.Loupe.WinForms.Tests.csproj` | 単体テスト |
| `EsUtil.Feature/Loupe/WinForms/uitests_manual/` | 手動確認書（`SPEC_ManualTest.md`） |
| `EsUtil.Feature/Loupe/WinForms/sample/` | 独立サンプルアプリ（[`sample/README.md`](sample/README.md) を参照） |

---

## 12. テスト

```powershell
dotnet build EsUtil.Feature/Loupe/WinForms/src/EsUtil.Feature.Loupe.WinForms.csproj
dotnet test --project EsUtil.Feature/Loupe/WinForms/tests/EsUtil.Feature.Loupe.WinForms.Tests.csproj
```

画素の検証（描画の正しさ）は `Bitmap` とその描画面で行うため、ウィンドウもメッセージ ループも不要です。 コントロールの検証は**ハンドルを生成しない範囲**（プロパティの補正・表示レイアウトの解決・描画計画の解決・ログ）に限ります。

---

## 13. ライセンス

[MIT License](LICENSE)
