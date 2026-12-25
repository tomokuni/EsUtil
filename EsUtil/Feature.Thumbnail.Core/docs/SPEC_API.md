# EsUtil.Feature.Thumbnail.Core API リファレンス

サムネイル一覧の**配置・選択・可視範囲**を解決する UI 非依存のコアが提供する公開 API のリファレンスです。  
使い方（概要・クイックスタート）は [`../README.md`](../README.md)、アーキテクチャと設計判断は [`SPEC_System.md`](SPEC_System.md) を参照してください。

## 目次 <!-- omit from toc -->

- [1. 前提条件](#1-前提条件)
- [2. 公開 API](#2-公開-api)
  - [2.1 名前空間 `EsUtil.Feature.Thumbnail`](#21-名前空間-esutilfeaturethumbnail)
  - [2.2 `ThumbnailLayoutResult`（配置の結果）](#22-thumbnaillayoutresult配置の結果)
  - [2.3 `ThumbnailOptions`（設定）](#23-thumbnailoptions設定)
  - [2.4 `ThumbnailRange`（項目の範囲）](#24-thumbnailrange項目の範囲)
  - [2.5 `ThumbnailSelectionChangedEventArgs`（選択変更の引数）](#25-thumbnailselectionchangedeventargs選択変更の引数)
  - [2.6 `ThumbnailMetrics`（外観から決まる寸法）](#26-thumbnailmetrics外観から決まる寸法)
  - [2.7 `ThumbnailTextMeasure`（実寸の測定）](#27-thumbnailtextmeasure実寸の測定)
  - [2.8 `ThumbnailPriority`（生成の優先度）](#28-thumbnailpriority生成の優先度)
  - [2.9 `IThumbnailGenerationScheduler`（生成のスケジュール）](#29-ithumbnailgenerationscheduler生成のスケジュール)
- [3. 使用例](#3-使用例)
- [4. 座標系](#4-座標系)
- [5. 制限事項](#5-制限事項)

## 1. 前提条件

- 本コアは UI フレームワークに依存しません（依存は `EsUtil.Platform.Core` のみ）。 UI 固有の型は利用者（各 UI のコントロール）が境界で変換します。
- 座標・寸法は `EsPoint` / `EsSize` / `EsRect`（`EsUtil.Platform.Core`）で扱います。 単位は **DIP**（デバイス非依存ピクセル）です。
- **色・フォントサイズ・影の濃さは含みません**（描画にだけ必要な設定であり、コアの計算・判断に入らないため）。 これらは提示層（`ThumbnailAppearance` / `ThumbnailShadowPlan`）が単一所有します。
- 本コアは**画像を持ちません**。 受け取るのは「有限かつ0以上の画像の高さ（DIP）」だけであり、画素には触れません。 負値・NaN・無限大は例外にします。

## 2. 公開 API

可視性は public のみを記載します（`internal` は [`SPEC_System.md`](SPEC_System.md) の可視性ポリシーを参照）。  
公開面はすべてルート名前空間 `EsUtil.Feature.Thumbnail` に属します。

### 2.1 名前空間 `EsUtil.Feature.Thumbnail`

| 型 | 種別 | 説明 |
| --- | --- | --- |
| `ThumbnailCore` | static class | 配置・画像高さ・名前行・ツールチップ・生成スケジューラ・代替画像・縮小読み込みの正規な解決入口を集約するファサード |

| `ThumbnailLayoutResult` | sealed class | 配置の結果（項目の枠線・画像・名前の矩形、内容の寸法、当たり判定、可視範囲） |
| `ThumbnailOptions` | sealed record | 計算に必要な設定（余白・行の寸法・列数の上限）と既定値・補正 |

| `ThumbnailRange` | readonly record struct | 項目の連続した範囲（両端を含む） |
| `ThumbnailTextMeasure` | delegate | 名前を折り返して描いたときの実寸を測る関数（UI 層が描画 API で実装する） |

| `ThumbnailPriority` | readonly record struct | サムネイル生成の優先度（見えている帯 / 見えていない帯と、帯の中の位置） |
| `IThumbnailGenerationScheduler` | interface | サムネイル生成の優先度付きスケジュールと要求の優先度変更 |

### 2.2 `ThumbnailLayoutResult`（配置の結果）

| メンバー | 種別 | 説明 |
| --- | --- | --- |
| `Empty` | static property | 項目が無い配置 |
| `ImageWidth` | property | 画像の幅（DIP） |
| `SlotWidth` | property | 項目の枠線の幅（DIP） |
| `Count` | property | 項目数 |
| `Columns` | property | 列数 |
| `Rows` | property | 行数（`Count` が 0 の場合は 0） |
| `ContentSize` | property | 内容の寸法（DIP。 一覧のスクロール範囲を決める） |
| `Slots` | property | 項目の枠線（ホバー帯）の矩形（並び順） |
| `Images` | property | 画像の矩形（並び順） |
| `Labels` | property | 名前の矩形（並び順） |
| `GetSlot(int index)` | method | 指定した項目の枠線の矩形。 **範囲外は `EsRect.Empty`** |
| `GetImageRect(int index)` | method | 指定した項目の画像の矩形。 **範囲外は `EsRect.Empty`** |
| `GetLabelRect(int index)` | method | 指定した項目の名前の矩形。 **範囲外は `EsRect.Empty`** |
| `IndexAt(EsPoint position)` | method | 指定した位置にある項目の添字。 **どの項目にも当たらない場合は -1** |
| `GetVisibleRange(double offsetY, double viewportHeight)` | method | 見えている項目の範囲。 **項目が無い場合は `ThumbnailRange.Empty`** |

- `IndexAt` は**枠線（ホバー帯）で判定**します。 枠線は隙間なく並ぶため、`RowSpace` / `ColumnSpace` を空けた場合を除いて「どこにも当たらない」帯は生じません。
- `GetVisibleRange` は**行の下端で最初の行を決め、行の上端がビューポートの下端に達したら打ち切ります**（行の下端・上端は行の順に増えるため）。 行内は下端を揃えるため上端が揃わず、端の行だけは項目ごとに交差を判定します。
- `IndexAt` は枠線の下端で行を求め、**その行の列（`Columns` まで）だけ**を調べます。 下端は行の中で同じ値（行の高さ）で行の順に増えるため行を決められますが、**行内で上端は揃わない**（下端を揃える）ため上端では行を決められません。
- `GetVisibleRange` はビューポートと**交差する**項目を返します（一部だけ見えている項目を含む）。 高さが 0 以下の場合は、スクロール位置にある項目 1 件を返します（生成の優先度に使えるようにするため）。

### 2.3 `ThumbnailOptions`（設定）

不変の値オブジェクトです。 `Default` を基点に `with` 式で部分変更します。

| 項目 | 型 | 既定値 | 補正 |
| --- | --- | --- | --- |
| `RowSpace` | `double` | 8 | 負の値は 0 |
| `ColumnSpace` | `double` | 8 | 負の値は 0 |
| `LabelHorizontalPadding` | `double` | 1 | 負の値は 0 |
| `ContentPadding` | `double` | 2 | 負の値は 0 |
| `MinimumImageWidth` | `double` | 16 | 0 以下は既定値（16） |
| `MaximumColumns` | `int` | 0（無制限） | 0 以下は無制限 |

- `Default` は「すべての項目を既定値にした設定」です。
- **利用者が決める値だけを持ちます**: 影の余白と名前の行の高さは外観（影の算法・文字サイズ）から決まるため、本型ではなく [`ThumbnailMetrics`](#26-thumbnailmetrics外観から決まる寸法) が持ちます（設定に混ぜると「設定したのに効かない項目」が生まれます）。

### 2.4 `ThumbnailRange`（項目の範囲）

| メンバー | 種別 | 説明 |
| --- | --- | --- |
| `ThumbnailRange(int first, int last)` | ctor | 範囲を生成する（両端を含む） |
| `Empty` | static property | 該当なしの範囲（`First` = 0 / `Last` = -1） |
| `First` | property | 先頭の添字（含む） |
| `Last` | property | 末尾の添字（含む） |
| `IsEmpty` | property | 該当が無いかどうか（`Last < First`） |
| `Count` | property | 含まれる項目数（該当が無い場合は 0） |

### 2.5 `ThumbnailSelectionChangedEventArgs`（選択変更の引数）

| メンバー | 種別 | 説明 |
| --- | --- | --- |
| `PreviousIndex` | property | 変更前の添字（選択が無かった場合は -1） |
| `Index` | property | 変更後の添字（選択が無い場合は -1） |

- **変更前の添字を渡します**: 選択の見た目は選択中の項目にだけ付くため、UI は変更前と変更後の**両方**を描き直す必要があります。 変更前を渡さないと、UI が直前の選択を自前で覚えることになり、一覧の組み直し・項目の削除と組み合わさったときに取りこぼします（前の項目が選択中のまま残る不具合になります）。

### 2.6 `ThumbnailMetrics`（外観から決まる寸法）

| メンバー | 種別 | 説明 |
| --- | --- | --- |
| `SlotInset` | property | 画像の外側（外枠の内側）に確保する余白（片側。 影が切れない幅） |
| `LabelHeight` | property | 名前の行の高さ（文字が切れない 2 行ぶん + 上下の余白。 行内の下端揃えで名前の位置を揃える） |
| `Zero` | static property | 余白 0・名前の行 0 の寸法 |
| `ThumbnailMetrics(slotInset, labelHeight)` | ctor | 寸法を生成する（負の値と非数は 0） |

- **提示層のレイアウト解決へ渡します**（`options` の後ろの引数）。 省略すると 0 として扱います。
- **利用者が設定する値ではありません**: 提示層（`ThumbnailPresenter.ResolveMetrics`）が外観の影の広がりと文字サイズから求めて渡します。 設定（`ThumbnailOptions`）には混ぜません。
- **上下の余白は行の高さに含めます**: 含めないと、余白を増やした分だけ文字を置ける高さが減り、2 行目が切れます。
- **影を描かない外観**（`ThumbnailAppearance.ShowShadow` が false、または影の計画が null）では `SlotInset` は 0 になります（余白だけが残ると項目の間が不自然に空きます）。

### 2.7 `ThumbnailTextMeasure`（実寸の測定）

名前を折り返して描いたときの実寸を測る関数（デリゲート）です。 本層は描画 API を持たないため、UI 層が実装して渡します。

```csharp
public delegate EsSize ThumbnailTextMeasure(string text, double maxWidth, double fontSize, bool isBold);
```

| 引数 | 意味 |
| --- | --- |
| `text` | 測る文言 |
| `maxWidth` | 折り返す幅（DIP） |
| `fontSize` | 文字サイズ（DIP） |
| `isBold` | 太字で描くかどうか（幅が広い） |

- **戻り値**は折り返した後の実寸です（高さは全行の合計）。 名前行の高さもこの実寸で解決します。
- **描画する API と同じ API で測ります**（折り返しの位置は文字の送り幅に依存するため、測る API と描く API が違うと行数が一致しません）。 実装は各 UI の `Interop` の `TextMeasure`（AvaloniaUI / MewUI / WinUI 3）と WinForms 版コントロールが単一所有します。
- **純粋関数にします**（同じ入力には同じ寸法を返す）。 呼び出しの時点に依存する関数を渡すと、文言の決定が再現しなくなります。

### 2.8 `ThumbnailPriority`（生成の優先度）

サムネイル生成の優先度です（値が小さいほど先に実行します）。 一覧で**見えている項目**（`VisibleBand`）を先に実行し、見えていない項目（`BackgroundBand`）を後に回します。 帯の中は上方（`Index` の小さい方）が先です。

| メンバー | 種別 | 説明 |
| --- | --- | --- |
| `ThumbnailPriority(int band, int index)` | ctor | 帯と一覧内の位置から作る |
| `VisibleBand` / `BackgroundBand` | const | 見えている帯（0）/ 見えていない帯（1） |
| `Visible(int index)` / `Background(int index)` | static method | 見えている / 見えていない項目の優先度を作る |
| `FromRange(itemTop, itemBottom, viewportTop, viewportBottom, index)` | static method | 項目の表示範囲と可視領域の重なりから優先度を求める（一部でも重なれば見えている扱い。 端が一致するだけの場合は重ならない） |

### 2.9 `IThumbnailGenerationScheduler`（生成のスケジュール）

サムネイル生成を優先度付きで実行し、未実行の要求の優先度を変更できる公開契約です。

| メンバー | 種別 | 説明 |
| --- | --- | --- |
| `IsActive` | property | 表示中なら並列、非表示なら1件ずつ実行する |
| `PendingCount` | property | 未実行の要求の件数 |
| `Enqueue` | method | 優先度を指定または省略して生成要求を積む |
| `TryReprioritize` | method | 未実行の要求だけ優先度を変更する |
| `Clear` | method | 未実行の要求を捨て、実行中の世代へ中断を伝える |
| `ThumbnailRequest` | nested type | 積んだ生成要求の識別子 |
| `Compare(left, right)` | static method | 優先度の比較（小さいほど先） |

## 3. 使用例

```csharp
using EsUtil.Feature.Thumbnail;

// 画像の高さは幅を固定して縦横比から求める
var presenter = new ThumbnailPresenter();
var imageWidth = 96.0;
var heights = files.Select(f => presenter.ResolveImageHeight(imageWidth, f.PixelWidth, f.PixelHeight)).ToArray();

// 幅が未確定（0 以下）なら Presenter が 1 列で解く。確定後に呼び直す
var layout = presenter.ResolveLayout(availableWidth: 800, imageWidth, heights);

// 見えている項目だけを先に作る
var visible = layout.GetVisibleRange(scrollOffset, viewportHeight);
for (var i = visible.First; i <= visible.Last; i++)
{
    CreateTile(i, layout.GetSlot(i));
}

// 入力は一覧の位置から判定する（子要素のヒット テストに依存しない）
var index = layout.IndexAt(pointerPosition);
if (index >= 0)
{
    selection.TrySelect(index, layout.Count);
}
```

## 4. 座標系

- すべて **DIP** です。 物理ピクセルへの変換は UI 層が行います。
- 矩形の原点は**一覧の内容（スクロールする面）の左上**です。 スクロール位置は含みません（`GetVisibleRange` の `offsetY` として呼び出し側が渡します）。
- 添字は**並び順**です（0 が先頭）。

## 5. 制限事項

- **幅が未確定（`availableWidth` が 0 以下）の場合は折り返しません**。 幅の確定前の呼び出しは暫定の結果になります。
- **行の高さは行ごとに異なります**（その行の最大アイテム高さ）。 全体で 1 つの行の高さに揃えることはできません（下端揃えで名前の位置を揃えるため）。
- **本コアは画像を保持しません**。 画像の差し替え・解放は UI 層とホストが行います。
- **選択は単一選択だけ**です（複数選択は提供しません）。
