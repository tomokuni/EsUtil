# EsUtil.Ui.WinUI3.Thumbnail API リファレンス

WinUI 3 版のサムネイル一覧コントロールが提供する公開 API のリファレンスです。  
使い方（概要・クイックスタート）は [`../README.md`](../README.md)、構造と設計判断は [`SPEC_System.md`](SPEC_System.md) を参照してください。

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 名前空間 `EsUtil.Ui.WinUI3.Thumbnail`](#21-名前空間-esutiluiwinui3thumbnail)
  - [2.2 `ThumbnailControl` のメンバー](#22-thumbnailcontrol-のメンバー)
  - [2.3 `ThumbnailActivatedEventArgs`（2 回押しの通知）](#23-thumbnailactivatedeventargs2-回押しの通知)
- [3. 使用例](#3-使用例)
- [4. 座標系と単位](#4-座標系と単位)
- [5. 制限事項](#5-制限事項)

## 1. 前提条件

- 対象フレームワークは `net10.0-windows10.0.17763.0` で、`UseWinUI` を有効にします（Windows App SDK）。
- 画像は **`EsReadOnlyBitmap`**（コアの読み取り専用画像型）で受け取ります。 **ピクセルは複製しません**（非所有ビューとして描画します）。
- 配置・選択・見た目は `EsUtil.Feature.Thumbnail.Core` と `EsUtil.Feature.Thumbnail.Core` が単一所有します。
- 単位は **DIP** です。

## 2. 公開 API

可視性は public のみを記載します（`internal` は [`SPEC_System.md`](SPEC_System.md) の可視性ポリシーを参照）。  
公開面はすべて名前空間 `EsUtil.Ui.WinUI3.Thumbnail` に属します。

### 2.1 名前空間 `EsUtil.Ui.WinUI3.Thumbnail`

| 型 | 種別 | 説明 |
| --- | --- | --- |
| `ThumbnailControl` | sealed class（`Grid` を継承） | サムネイル一覧のコントロール（内側にスクロールと `Canvas` を持つ） |
| `ThumbnailActivatedEventArgs` | sealed class（`EventArgs`） | 項目が 2 回押されたときの引数 |

**WinUI 3 の標準パネルには任意の大きさの子を折り返すパネルが無い**ため、コアが返す矩形を `Canvas` へ絶対配置します。

### 2.2 `ThumbnailControl` のメンバー

| メンバー | 種別 | 説明 |
| --- | --- | --- |
| `ThumbnailControl()` | ctor | 生成 |
| `ScrollChanged` | event | 一覧がスクロールされたときに発生する |
| `SelectionChanged` | event | 選択中の添字が変わったときに発生する |
| `ItemActivated` | event | 項目が 2 回押されたときに発生する（`ThumbnailActivatedEventArgs`） |
| `Presentation` | property（get） | 提示層（設定・外観・描画計画の解決）。 取得だけを公開し、設定と外観は `Options` / `Appearance` を通して本プロパティの実体が保持する。 名前を `Presenter` にしないのは、AvaloniaUI の基底クラス（`ContentControl`）が `Presenter` を持つため（4 つの UI 版で同じ名前にする） |
| `Options` | property | 計算に必要な設定（既定は `ThumbnailOptions.Default`）。 設定すると自動で配置を解き直す |
| `Appearance` | property | 外観（既定は `ThumbnailAppearance.Default`）。 設定すると自動で描き直す |
| `ImageWidth` | property | 画像の幅（DIP。既定は 96）。 **0 以下の指定は既定の下限へ引き上げられる**。 設定すると自動で配置を解き直す |
| `ItemCount` | property（get） | 項目数 |
| `SelectedIndex` | property | 選択中の添字。 範囲外と -1 は選択の解除 |
| `VisibleRange` | property（get） | ビューポートと交差する項目の範囲。 項目が無い場合は空 |
| `GetSlotBounds(int index)` | method | 項目の枠線の矩形（内容の座標）。 範囲外は `EsRect.Empty` |
| `ClearItems()` | method | 一覧を空にする |
| `Add(EsReadOnlyBitmap? image, string caption, string? toolTip = null, object? tag = null)` | method | サムネイルを 1 件追加し、追加した添字を返す |
| `SetImage(int index, EsReadOnlyBitmap? image)` | method | 項目の画像を差し替える（null は画像を消す）。 範囲外は何もしない |
| `SetCaption(int index, string caption)` | method | 項目の名前を差し替える |
| `ScrollToIndex(int index)` | method | 項目を表示領域へスクロールする |
| `RefreshLayout()` | method | 配置と見た目を解決し直す（外観の解決に使う値を外部で変えたときに呼ぶ） |
| `Logger` | property | ログの出力先（null は `NullLogger`）。 画像・項目数・テーマの変更と、文字計測を近似へ切り替えたこと（Warning）を本コントロールが記録する。 同じロガーを提示層・コアへ渡す |
| `LogPrefix` | property | ログの接頭辞（null または空白は既定値 `[Thumbnail]` へ戻す）。 本 UI 層・コア・提示層のログに適用する |

- **`Add` は項目を末尾へ追加します**（画像が null でも項目は作られ、画像の領域だけが空になります）。
- **影は計画の停止点をグラデーション ブラシへ写して `Rectangle` 8 個で置きます**（4 辺は `Edges` → `LinearGradientBrush`、4 隅は `CornerStops` → `RadialGradientBrush`）。 1 画素の帯を 1 要素ずつ置くと 1 件あたり数百個になり、一覧の初回描画が待たされます（8 要素にすると短くなります）。

### 2.3 `ThumbnailActivatedEventArgs`（2 回押しの通知）

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `ThumbnailActivatedEventArgs(int index, object? tag)` | ctor | 生成 |
| `Index` | `int` | 項目の添字 |
| `Tag` | `object?` | 項目へ付けた任意の値（`Add` の `tag`） |

## 3. 使用例

```csharp
using EsUtil.Feature.Thumbnail;
using EsUtil.Ui.WinUI3.Thumbnail;

var list = new ThumbnailControl
{
    ImageWidth = 96,
    Options = ThumbnailOptions.Default with { ColumnSpace = 4 },
};

list.ItemActivated += (_, e) => Open((string)e.Tag!);
list.ScrollChanged += (_, _) => Prefetch(list.VisibleRange);

list.ClearItems();
foreach (var file in files)
{
    list.Add(placeholder, Path.GetFileName(file), toolTip: file, tag: file);
}

// 生成が終わった画像は添字で差し替える
list.SetImage(index, bitmap);

// 見えている項目を先に作る
var visible = list.VisibleRange;
```

## 4. 座標系と単位

- `GetSlotBounds` の戻り値は**一覧の内容（スクロールする面）の左上を原点とする DIP** です（スクロール位置を含みません）。
- `ImageWidth` と `Options` の長さは DIP です。

## 5. 制限事項

- **画像は `EsReadOnlyBitmap` だけ**です（フレームワークのビットマップ型は受け取りません。 変換は本アセンブリの内部が行います）。
- **画像の所有権はホストに残ります**（コントロールはピクセルを複製せず、非所有ビューとして描画します）。
- **単体テストは `tests/` にあります**（検証の範囲と手順は [`../../.github/検証規約.md`](../../../.github/検証規約.md) を参照）。
- **複数選択は提供しません**（単一選択だけです）。
- **`Options` / `Appearance` / `ImageWidth` の変更は自動で反映されます**（各 setter が配置を解き直します）。
- **明暗（テーマ）はコントロールが自分で読みます**（`ActualTheme`）。 ホストが明暗を指定する必要はなく、切り替わると配色（ホバー・選択の背景）が自動で追随します。
