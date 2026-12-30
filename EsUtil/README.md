# コントロールの層構成（Core / Presenter / UI）

![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)

本リポジトリのコントロールは、**UI 非依存のコアを複数の UI（AvaloniaUI / MewUI / WinUI3 / WinForms）で共有する**ために層を分けています。
本ドキュメントは「層の依存の向き」と「どこに何を置くか」の単一の説明です。 各層の中身は各プロジェクトの `README.md` / `SPEC_*.md` を参照してください。

## 1. 全体の階層

```mermaid
flowchart TB
    CTRL["UI 層<br/>EsUtil.Feature.Xxx.<UI>（機能ごとに Core と UI をまとめる）"]
    FEATURE["機能アセンブリ<br/>EsUtil.Feature.Xxx.Core<br/>Core（計算）+ Presenter（提示）"]
    PLAT["共通基盤<br/>EsUtil.Platform.Core（このリポジトリ以外でも使える値型・抽象）<br/>EsUtil.Platform.Windows（Windows 専用の相互変換）"]
    CTRL --> FEATURE
    FEATURE --> PLAT
```

**Core と Presenter は 1 つのアセンブリ（`EsUtil.Feature.<機能>.Core`）に置きます**（公開面は `src/` 直下に置き、層の内部は `src/Core/` と `src/Presenter/` のフォルダ・名前空間で分けます）。 同一アセンブリ内でも **Core から Presenter への参照は禁止**です（[`.github/依存関係.md`](../.github/依存関係.md) §5）。

**機能アセンブリの公開面はファサードを入口にします**。 補助の値型・列挙型・描画計画・デリゲートはファサードのメンバー型として残してよい一方、実装判断や内部の状態保持を目的にした型を公開面へ露出しません。

依存は常に上から下への一方向です（詳細は [`.github/依存関係.md`](../.github/依存関係.md)）。

## 2. コントロール層の 3 層

**Core（何を描くか・判断・計算） / Presenter（提示＝描画計画と外観） / UI（フレームワーク固有の描画と配線）** の 3 層です。 UI 層は機能アセンブリ（Core と Presenter）を参照し、**Presenter はコアの計算結果を使って描画計画を組み立てる**向きに依存します（コアは Presenter を参照しません）。

```mermaid
flowchart TB
    UI["UI 層<br/>EsUtil.Feature.Xxx.<UI>（機能ごとに UI をまとめる）<br/>入力の受付・描画（自 UI の API）・ラベル要素の配置・ホスト結線"]
    UB["Presenter<br/>提示（XxxPresenter：幾何＋外観 → 描画計画）<br/>＋ 外観（XxxAppearance）"]
    CORE["Core<br/>何を描くか（幾何）+ 計算<br/>（状態・値・純粋計算）"]
    UI --> UB
    UI --> CORE
    UB -->|幾何を受け取る| CORE
    CORE --> PC["EsUtil.Platform.Core<br/>Es* 値型・ICoordTransform・ICursorService"]
    UB --> PC
```

**Core は Presenter を参照しません**（描画 API も描画の抽象も知りません）。
**Presenter はコントロール化を前提としません**（ホイール操作・ビューポート連携・再描画のスケジューリングなど、組み込み先があるときにだけ必要な規則を持ちません）。

| 層 | 置くもの | 置かないもの | 依存先 | Loupe の例 |
| --- | --- | --- | --- | --- |
| **Core** | 「何を描くか」の判断・状態・設定の既定値と補正・純粋計算・**描画の幾何（切り出し領域・描画面）**・**コアが出力するログ定義** | 色・フォントサイズ・表示可否・UI フレームワークの型・**描画 API と描画の抽象**・コントロール化を前提とした処理（組み込み先の概念） | `EsUtil.Platform.Core` | `LoupeCore`（`ResolveLayout` / `ResolveGeometry`）/ `LoupeGeometry` / `LoupeOptions` / `LoupeLayout` |
| **Presenter** | **提示（`XxxPresenter`：幾何＋外観 → 描画計画（層の順序・装飾矩形・文言・配置））**・**外観（`XxxAppearance`：色・フォント・角丸・枠線の太さ・表示可否）**・**テキストを要素に写す配置計算（`XxxLabelPlan`）**・**本層が所有する設定の変更ログ** | コア単体でも成立する計算（選択・表示レイアウト）・UI フレームワークの型・**描画 API の抽象**・**コントロール化を前提とした処理**（入力の解釈・ビューポート連携・組み込み先の概念） | 同一アセンブリの `Core` / `EsUtil.Platform.Core` | `LoupePresenter` / `LoupeAppearance` / `LoupeDrawPlan` / `LoupeDrawLayer` |
| **UI** | 入力イベントの受付とコア型への変換・効果の適用・通知の公開イベントへの転送・**描画（自 UI の描画 API で描画計画を描く）**・ラベル要素の配置・**コントロール化を前提とした処理（ホイール操作・ビューポート連携）**・**本 UI が出力するログ定義** | 判断・計算・既定値（コアが単一所有する）・層の順序（Presenter がデータとして単一所有する） | `EsUtil.Feature.<機能>.Core` / `EsUtil.Platform.Core`（単独配布するため、コピーしたヘルパー以外で本リポジトリ外の層を参照しない。 [`.github/依存関係.md`](../.github/依存関係.md) §4.1） | `LoupeControl` / `LoupeContextPainter` / `LoupeSkiaPainter` |

## 3. どこに置くかを決める 3 つの問い

1. **単体でそのコントロールを使っても存在する概念か** — する なら **Core**。 例: 選択の判断・表示レイアウト・切り出し領域の計算。
2. **描画にだけ必要で、コアの計算・判断に入らないか** — そうなら **Presenter**（色・フォント・枠線の太さ・表示可否と、それを使って描画計画を組み立てる手順）。
3. **フレームワーク固有の機構か** — そうなら **UI**（入力の受付・描画 API の呼び出し・要素の配置・UI 型への写像）。 例: `DrawingContext` / `SKCanvas` の確保、`Border` + `TextBlock` の配置、カーソル型の写像。

> **「1 が成立するなら 1 が優先」**（Core に置けるものは Core に置く。 描画にだけ必要な設定と描画計画の解決だけが Presenter に残る）。
> **コントロール化を前提とした処理は UI へ置く**（ホイール操作・ビューポートの変化の追従・入力の解釈は、コントロールを何かへ組み込んで初めて必要になる）。

UI 層に残すのは「フレームワーク固有の型を使うもの」と「コントロール化を前提とした処理」です（入力の受付・効果の適用・通知の転送・描画・要素の配置・境界の 1 行変換・ホイール操作）。

## 4. 「何を描くか（幾何）は Core・どう見せるか（描画計画と外観）は Presenter・どう描くかは UI」

もっとも紛らわしい点です。 **Core は色もフォントサイズも描画 API も描画の抽象も持ちません**（描画にだけ必要なものであり、Core の計算・判断に入らないため）。 **Core が持つのは描画の幾何**（切り出し領域・描画面）です。 **その幾何と外観から描画計画（層の順序・装飾矩形・文言・配置）を組み立てるのが Presenter の `XxxPresenter`** であり、**実際に描くのは各 UI が自 UI の描画 API で行います**（`XxxContextPainter` / `XxxSkiaPainter`）。

**描画 API の抽象（キャンバスの抽象）は持ちません**。 UI フレームワークごとの描画モデル（即時描画 / リテインド / 描画プリミティブの違い）は抽象に集約しきれず、対象 UI が増えるたびに抽象が肥大するためです。 Presenter は**描画計画というデータ**を返し、UI がそれを自前の API で写します。

**テキスト（ラベル）は Presenter が文言・基準点・配置まで解決し、UI 層が扱いを決めます**。 **テキスト要素（`TextBlock` 等）として置くか canvas へ描くかは UI 層の判断**です。 Presenter は値（`XxxLabelPlacement`）を渡し、UI は要素として置くか文字として描くかを選びます（要素は親の描画より後に描かれるため常に最上位になります）。

| 何 | どこ | 理由 |
| --- | --- | --- |
| 描画の幾何（切り出し領域・描画面） | **Core** | 単体のルーペでも成立する計算である（描画面のサイズ・切り出し領域は選択に依存しない） |
| 描画計画（層の順序・装飾矩形・文言・配置）と外観（色・フォント・枠線の太さ・表示可否） | **Presenter** | 描画にだけ必要な設定・規則であり、コアの計算・判断に入らない。 コアに置くと色・フォントをコアへ持ち込むことになる |
| テキストを要素に写す配置計算（`XxxLabelPlan`） | **Presenter** | 実寸（描画 API 依存）から配置矩形を求める。 体裁値（内側余白・フォントサイズ・色・角丸）の所有も Presenter（`XxxAppearance`）である。 **UI 層が要素として置くか画像として描くかの選択は各 UI に残る** |
| 実際の描画（描画 API の呼び出し） | **UI** | 描画 API は UI フレームワーク固有であり、抽象で吸収しきれない |
| 描画面の確保（`DrawingContext` / `SKCanvas`） | **UI** | フレームワーク固有の機構（描画コールバック・再描画のスケジューリング）である |
| 注入・配線 | **UI** | コントロールの公開プロパティ（`Options` / `Appearance`）と入力イベントの配線はフレームワーク固有である |

**帰属の規則**: **計算（幾何・判断・状態）は Core、描画計画と外観（色・フォント・枠線の太さ・表示可否）は Presenter、描画 API の呼び出しと配線（コントロール化を前提とした処理を含む）は UI** です。 色とフォントをコアの設定値へ入れないのは、「何を描くか」の判断に使われないためです（描画の可否は色のアルファではなく外観の明示フラグが決めます）。

**描画計画のまとめ型**: 描画計画（`XxxDrawPlan`）は「フレーム 1 枚分」のまとめ型であり、Presenter から UI へ渡す唯一の描画契約です。 項目が複数の値を 1 つの概念としてまとめる場合にだけ専用型を作ります（単一のコレクションで足りる項目に型を作りません）。

アセンブリ参照の向きは `UI → 提示層（Presenter）→ Core` です（提示層は Core の幾何（`XxxGeometry`）を使うので Core を参照する）。 **逆向きの参照はありません**。

**コントロールを差し替えるには**: 描画計画の構成を変える場合は、それぞれの差し替え点を使います（`ThumbnailPresenter` は派生して `ResolveDrawPlan` を上書きできます。 `LoupeControl` / `MarqueeControl` は `DrawPlanResolver` で計画を差し替えられます。 `LoupePresenter` / `MarqueePresenter` / `TextRecognitionPresenter` は `sealed`、`ColorSelectorPresenter` は `static` のため派生できません）。 見た目だけを変える場合は外観（`XxxAppearance`）を差し替える。 コアの公開 API だけで描画計画を組み立てられるため、`XxxPresenter` を使わない独自実装も可能です。

## 5. UI 層が受け取る画像

**UI 層が拡大元・切り出し元の画像として受け取る型は、コアの具象型（`EsReadOnlyBitmap`）である**（4 つの UI（AvaloniaUI / MewUI / WinUI3 / WinForms）で同じ契約にする）。 コントロールは画素を読んで切り出すため、「読む入口を持つ型」を要求し、ホストがその型へ変換して渡す。

| 何 | 型 | 理由 |
| --- | --- | --- |
| 拡大元（切り出し元）の画像 | コアの具象型（`EsReadOnlyBitmap?`） | コントロールは画素を読む。 読む入口と「書き換えない」ことが型に現れている必要がある |
| 表示用の射影（ホストが表示に使っている自 UI の画像） | UI フレームワークの具象型（**省略可能な引数または任意プロパティ**） | ホストが既に持っている画像を「複製を作らないヒント」として渡すだけであり、省略しても描ける |

- **抽象（インターフェース）を新設しない**: 「この画像はコアの画像を取り出せるか」を `interface` で表すと、**実装の差し替え点ではないインターフェース**を作ることになる（[`コーディング規約.md`](../.github/コーディング規約.md) §5 「`interface` は実装の差し替え点であり、権利や状態の表明ではない。 権利は型（具象型）で表す」）。 画像の種類は**型（具象型）**で表し、未知の型から画素を取り出す仕組み（反射）を持たない（[`ビルド設定規約.md`](../.github/ビルド設定規約.md) 付録 A）。
- **表示用の射影を省略可能にする理由**: 射影は**表示にだけ**必要であり、コントロールが切り出しに要求するものではない（射影が無い経路（オフスクリーン描画）でも拡大元の画素から描ける）。 したがって必須の引数・必須のプロパティにしない。
- **表示用の射影は「寸法が拡大元と一致するときだけ」使う**: 描画 API は元矩形を画像の座標系で解釈するため、拡大元の座標系（ピクセル）と一致しない射影をそのまま使うと切り出す領域がずれる。 一致しない射影は**無視して拡大元から描く**（DPI の違いや指定漏れが誤った描画結果にならない）。
- **ホストは表示用の射影を変換して渡す**: UI の画像（表示境界の型）しか持たないホストは、コアの画像へ変換したものを拡大元として渡す（変換の責務が呼び出し側に現れる）。

## 6. コントロールごとの層

| コントロール | Core | Presenter | UI |
| --- | --- | --- | --- |
| `MarqueeControl` | あり | あり（提示 + 外観） | AvaloniaUI / MewUI / WinUI3 / WinForms |
| `ThumbnailControl` | あり（配置・選択・可視範囲） | あり（提示 + 外観 + 影） | AvaloniaUI / MewUI / WinUI3 / WinForms |
| `LoupeControl` | あり | あり（提示 + 外観） | AvaloniaUI / MewUI / WinUI3 / WinForms |
| `ZoomViewControl` | あり（状態管理・遷移計算・幾何） | なし（外観 `ZoomViewAppearance` はコアに置く） | AvaloniaUI / MewUI / WinUI3 / WinForms |
| `AreaSelectorControl` | あり（`EsUtil.Feature.AreaSelector.Core`。 設定・状態・破線の幾何・付加情報ラベルの配置） | あり（同アセンブリ。 子コントロールへ配る値とラベル配置） | AvaloniaUI / MewUI / WinUI3 / WinForms |
| `CropViewControl` | あり（`EsUtil.Feature.CropView.Core`。 設定・状態・内包する領域選択コントロールへの値の解決） | なし（`ZoomViewControl` と `AreaSelectorControl` を結線する薄い複合。 描画は `AreaSelectorControl` が単一所有する） | AvaloniaUI / MewUI / WinUI3 / WinForms |
| `AnnotationLayerControl` / `AnnotationEditorPanel` | あり | あり（提示 + 外観） | AvaloniaUI / MewUI / WinUI3 / WinForms |
| `TextRecognitionControl` | あり（`EsUtil.Feature.TextRecognition.Core`。 認識・描画計画・選択・語） | あり（`TextRecognitionPresenter`（計画・選択）と `ITextRecognizerFactory`（エンジンの生成）。 実装は `EsUtil.Feature.TextRecognition.Engines`） | AvaloniaUI / MewUI / WinUI3 / WinForms |
| `ColorSelectorControl` | `EsUtil.Feature.ColorSelector.Core`（一覧のタブ構成・表示テキスト・適用計画・レイアウト計算。 色名・色文字列の規則は `Platform.Core` の `Palette`） | あり（同アセンブリ。`ColorSelectorPresenter` がタブ・項目・表示テキスト・適用計画を解決する） | AvaloniaUI / MewUI / WinUI3 |
| `StyledTextControl` | `EsUtil.Feature.StyledText.Core`（書式・折り返し・行対応・編集状態（同アセンブリの `.Core.Editing`）。 提示層は同アセンブリの `.Presenter.Drawing` / `.Presenter.Formatting`） | あり（提示は同アセンブリ） | AvaloniaUI / MewUI / WinUI3 / WinForms |

**Core と Presenter の両方を持つ機能でも、プロジェクト（アセンブリ）は 1 つ**です（`EsUtil.Feature.<機能>.Core`。 公開面は `src/` 直下、層の内部は `src/Core/` と `src/Presenter/` で分ける）。

**コアだけを持つ機能**（提示層を必要としないもの）は、`EsUtil.Feature.<機能>.Core` の 1 パッケージだけを持ちます。 UI 層はこれを参照できます（[`.github/依存関係.md`](../.github/依存関係.md) §3）。

| 機能 | パッケージ | UI |
| --- | --- | --- |
| 複数列の配置（最大列高さの最小化） | `EsUtil.Feature.ColumnPacking.Core` | `EsUtil.Feature.ColumnPacking.AvaloniaUI` / `EsUtil.Feature.ColumnPacking.MewUI` / `EsUtil.Feature.ColumnPacking.WinUI3` |
| 全角・半角・かなの変換 | `EsUtil.Feature.ZenHan.Core` | なし（UI を持たない） |

**コントロール化を前提とした処理は UI が持ちます**: ホイール操作（どの入力がズーム・パンかを決める）・ビューポートの変化の追従・組み込み先の概念は、コントロールを何かへ組み込んで初めて必要になるためです。

## 7. 各層のドキュメント

| コントロール | 機能アセンブリ（Core / Presenter） |
| --- | --- |
| Marquee | [`EsUtil.Feature.Marquee.Core`](../EsUtil.Feature/Marquee/Core/README.md)（[Core API](../EsUtil.Feature/Marquee/Core/docs/SPEC_API.md) / [Presenter API](../EsUtil.Feature/Marquee/Core/docs/SPEC_Presenter_API.md)） |
| Loupe | [`EsUtil.Feature.Loupe.Core`](../EsUtil.Feature/Loupe/Core/README.md)（[Core API](../EsUtil.Feature/Loupe/Core/docs/SPEC_API.md) / [Presenter API](../EsUtil.Feature/Loupe/Core/docs/SPEC_Presenter_API.md)） |
| ZoomView | [`EsUtil.Feature.ZoomView.Core`](../EsUtil.Feature/ZoomView/Core/README.md)（[API](../EsUtil.Feature/ZoomView/Core/docs/SPEC_API.md) / [System](../EsUtil.Feature/ZoomView/Core/docs/SPEC_System.md)） |
| AreaSelector | [`EsUtil.Feature.AreaSelector.Core`](../EsUtil.Feature/AreaSelector/Core/README.md)（[API](../EsUtil.Feature/AreaSelector/Core/docs/SPEC_API.md) / [System](../EsUtil.Feature/AreaSelector/Core/docs/SPEC_System.md)） |
| CropView | [`EsUtil.Feature.CropView.Core`](../EsUtil.Feature/CropView/Core/README.md)（[API](../EsUtil.Feature/CropView/Core/docs/SPEC_API.md) / [System](../EsUtil.Feature/CropView/Core/docs/SPEC_System.md)） |
| Thumbnail | [`EsUtil.Feature.Thumbnail.Core`](../EsUtil.Feature/Thumbnail/Core/README.md)（[Core API](../EsUtil.Feature/Thumbnail/Core/docs/SPEC_API.md) / [Presenter API](../EsUtil.Feature/Thumbnail/Core/docs/SPEC_Presenter_API.md)） |
| Annotation | [`EsUtil.Feature.Annotation.Core`](../EsUtil.Feature/Annotation/Core/README.md)（[API](../EsUtil.Feature/Annotation/Core/docs/SPEC_API.md) / [System](../EsUtil.Feature/Annotation/Core/docs/SPEC_System.md)） |
| ColorSelector | [`EsUtil.Feature.ColorSelector.Core`](../EsUtil.Feature/ColorSelector/Core/README.md)（[API](../EsUtil.Feature/ColorSelector/Core/docs/SPEC_API.md) / [System](../EsUtil.Feature/ColorSelector/Core/docs/SPEC_System.md)） |
| ColumnPacking | [`EsUtil.Feature.ColumnPacking.Core`](../EsUtil.Feature/ColumnPacking/Core/README.md)（Core のみ） |
| ZenHan | [`EsUtil.Feature.ZenHan.Core`](../EsUtil.Feature/ZenHan/Core/README.md)（Core のみ） |
| StyledText | [`EsUtil.Feature.StyledText.Core`](../EsUtil.Feature/StyledText/Core/README.md)（Core + Presenter） |
| TextRecognition | [`EsUtil.Feature.TextRecognition.Core`](../EsUtil.Feature/TextRecognition/Core/README.md)（[API](../EsUtil.Feature/TextRecognition/Core/docs/SPEC_API.md) / [System](../EsUtil.Feature/TextRecognition/Core/docs/SPEC_System.md)） / [`EsUtil.Feature.TextRecognition.Engines`](../EsUtil.Feature/TextRecognition/Engines/README.md) / [`EsUtil.Feature.TextRecognition.OneOcr`](../EsUtil.Feature/TextRecognition/OneOcr/README.md) / [`EsUtil.Feature.TextRecognition.RapidOcr`](../EsUtil.Feature/TextRecognition/RapidOcr/README.md) / [`EsUtil.Feature.TextRecognition.AvaloniaUI`](../EsUtil.Feature/TextRecognition/AvaloniaUI/README.md)（認識と結果の重ね表示） |

UI 層は [`EsUtil.Feature.ColorSelector.AvaloniaUI`](../EsUtil.Feature/ColorSelector/AvaloniaUI/README.md) / [`EsUtil.Feature.ColorSelector.MewUI`](../EsUtil.Feature/ColorSelector/MewUI/README.md) / [`EsUtil.Feature.ColorSelector.WinUI3`](../EsUtil.Feature/ColorSelector/WinUI3/README.md) /
[`EsUtil.Feature.Marquee.AvaloniaUI`](../EsUtil.Feature/Marquee/AvaloniaUI/README.md) / [`EsUtil.Feature.Marquee.MewUI`](../EsUtil.Feature/Marquee/MewUI/README.md) / [`EsUtil.Feature.Marquee.WinUI3`](../EsUtil.Feature/Marquee/WinUI3/README.md) / [`EsUtil.Feature.Marquee.WinForms`](../EsUtil.Feature/Marquee/WinForms/README.md) /
[`EsUtil.Feature.Loupe.AvaloniaUI`](../EsUtil.Feature/Loupe/AvaloniaUI/README.md) / [`EsUtil.Feature.Loupe.MewUI`](../EsUtil.Feature/Loupe/MewUI/README.md) / [`EsUtil.Feature.Loupe.WinUI3`](../EsUtil.Feature/Loupe/WinUI3/README.md) / [`EsUtil.Feature.Loupe.WinForms`](../EsUtil.Feature/Loupe/WinForms/README.md) /
[`EsUtil.Feature.Thumbnail.AvaloniaUI`](../EsUtil.Feature/Thumbnail/AvaloniaUI/README.md) / [`EsUtil.Feature.Thumbnail.MewUI`](../EsUtil.Feature/Thumbnail/MewUI/README.md) / [`EsUtil.Feature.Thumbnail.WinUI3`](../EsUtil.Feature/Thumbnail/WinUI3/README.md) / [`EsUtil.Feature.Thumbnail.WinForms`](../EsUtil.Feature/Thumbnail/WinForms/README.md) /
[`EsUtil.Feature.ZoomView.AvaloniaUI`](../EsUtil.Feature/ZoomView/AvaloniaUI/README.md) / [`EsUtil.Feature.ZoomView.MewUI`](../EsUtil.Feature/ZoomView/MewUI/README.md) / [`EsUtil.Feature.ZoomView.WinUI3`](../EsUtil.Feature/ZoomView/WinUI3/README.md) / [`EsUtil.Feature.ZoomView.WinForms`](../EsUtil.Feature/ZoomView/WinForms/README.md) /
[`EsUtil.Feature.AreaSelector.AvaloniaUI`](../EsUtil.Feature/AreaSelector/AvaloniaUI/README.md) / [`EsUtil.Feature.AreaSelector.MewUI`](../EsUtil.Feature/AreaSelector/MewUI/README.md) / [`EsUtil.Feature.AreaSelector.WinUI3`](../EsUtil.Feature/AreaSelector/WinUI3/README.md) / [`EsUtil.Feature.AreaSelector.WinForms`](../EsUtil.Feature/AreaSelector/WinForms/README.md) /
[`EsUtil.Feature.CropView.AvaloniaUI`](../EsUtil.Feature/CropView/AvaloniaUI/README.md) / [`EsUtil.Feature.CropView.MewUI`](../EsUtil.Feature/CropView/MewUI/README.md) / [`EsUtil.Feature.CropView.WinUI3`](../EsUtil.Feature/CropView/WinUI3/README.md) / [`EsUtil.Feature.CropView.WinForms`](../EsUtil.Feature/CropView/WinForms/README.md) /
[`EsUtil.Feature.TextRecognition.AvaloniaUI`](../EsUtil.Feature/TextRecognition/AvaloniaUI/README.md) / [`EsUtil.Feature.TextRecognition.MewUI`](../EsUtil.Feature/TextRecognition/MewUI/README.md) / [`EsUtil.Feature.TextRecognition.WinUI3`](../EsUtil.Feature/TextRecognition/WinUI3/README.md) / [`EsUtil.Feature.TextRecognition.WinForms`](../EsUtil.Feature/TextRecognition/WinForms/README.md)（文字認識（OCR）の結果の重ね表示）
[`EsUtil.Feature.StyledText.AvaloniaUI`](../EsUtil.Feature/StyledText/AvaloniaUI/README.md) / [`EsUtil.Feature.StyledText.MewUI`](../EsUtil.Feature/StyledText/MewUI/README.md) / [`EsUtil.Feature.StyledText.WinUI3`](../EsUtil.Feature/StyledText/WinUI3/README.md) / [`EsUtil.Feature.StyledText.WinForms`](../EsUtil.Feature/StyledText/WinForms/README.md) / [`EsUtil.Feature.Annotation.AvaloniaUI`](../EsUtil.Feature/Annotation/AvaloniaUI/README.md) / [`EsUtil.Feature.Annotation.MewUI`](../EsUtil.Feature/Annotation/MewUI/README.md) / [`EsUtil.Feature.Annotation.WinUI3`](../EsUtil.Feature/Annotation/WinUI3/README.md) / [`EsUtil.Feature.Annotation.WinForms`](../EsUtil.Feature/Annotation/WinForms/README.md)、
共通基盤は [`EsUtil.Platform.Core`](../EsUtil.Platform/Core/README.md) / [`EsUtil.Platform.Windows`](../EsUtil.Platform/Windows/README.md) を参照してください。

## 8. 名前空間とフォルダ

名前空間とフォルダの対応表・`Control` を除く短縮名の制約（CS0118）・アセンブリ名の規則は [`.github/命名規約.md`](../.github/命名規約.md) が単一所有します。 本ドキュメントは層の帰属（Core / Presenter / UI のどれに置くか）だけを扱います。

## 9. 状態の所有者（コントロール別）

**UI コントロールが持つ状態は、原則として Presenter（または Core）が所有します**。 UI は入力の受付と描画だけを行い、状態の変更は API を呼びます。 状態を UI が持つと、4 つの UI 版で挙動がずれ、単体テストで仕様を固定できません。

### 9.1 状態の 3 分類

| 分類 | 所有者 | 例 | 判定 |
| --- | --- | --- | --- |
| **仕様の状態**（UI をまたいで同じ意味を持つ値） | **Presenter / Core**（公開 API と通知で操作する） | 選択中の注釈・選択範囲・変更履歴・表示レイアウト・本文の編集状態・選択中の色・直近に使ったタブ | 4 UI で同じ値になるべきか（Yes なら Presenter） |
| **入力の状態**（その UI の入力機構に属する値） | **UI** | ポインター キャプチャ・ホバー中の位置・ドラッグ中フラグ・フォーカス・IME の変換中文字列・キャレット点滅タイマー | 値を他 UI と共有する意味があるか（No なら UI） |
| **提示資源**（フレームワークが所有するもの） | **UI** | `DrawingContext` / `SKCanvas` / 要素・ウィンドウ・DPI・再描画のスケジューリング | ライブラリが値として持てるか（No なら UI） |

- **仕様の状態はプロパティに副作用を持たせない**（`set` で別の操作を起こさない）。 変更は意図を表すメソッド（`Select` / `TryApplyStyle` / `BeginChange`）で行い、結果は通知で受け取る。
- **入力の状態を API へ出さない**（外から書けると、入力機構と食い違った状態を作れる）。 ただし**入力の結果として確定した値**（選択範囲・キャレット位置など）は仕様の状態であるため API に出す。

### 9.2 コントロール別の判定

| コントロール | 仕様の状態（Presenter / Core） | UI が持つ状態（理由） |
| --- | --- | --- |
| `MarqueeControl` | `MarqueeSession` / `MarqueeState`（対話の進行・選択矩形・スナップショット） | ポインター キャプチャ・カーソルの実体・再描画の予約（入力機構と描画資源のため） |
| `ThumbnailControl` | 選択（`ThumbnailSelection`）・配置と可視範囲（`ThumbnailLayout`）・外観 | ホバー中の項目（ポインターの位置そのもの）・スクロール位置（スクロール バーの機構） |
| `LoupeControl` | 拡大中心・倍率・種類・余白（`LoupeCore` / `LoupeOptions`）・外観 | 描画面・表示用の射影（ホストが渡す画像と描画資源） |
| `ZoomViewControl` | ズーム率・Fit 状態・オフセット・外観・スクロールバー（`ZoomViewCore`） | ポインター キャプチャ・DPI の実効倍率・描画面（入力機構と描画資源） |
| `AreaSelectorControl` | 設定・モード（`Select` / `Highlight`）と `ShowLoupe` から導出する状態・選択矩形・ハイライト矩形・ルーペ中心（`AreaSelectorOptions` / `AreaSelectorChildValues` / 内包する `MarqueeControl` / `LoupeControl`） | 内包コントロールの生成と重なり順・描画先・DPI スケーリング（入力機構と描画資源） |
| `CropViewControl` | 設定（`IsSelectionEnabled` / `ShowLoupe`）から導出する状態・内包する領域選択コントロールへの値・ズーム（`CropViewOptions` / `CropViewChildValues` / 内包する `ZoomViewControl` / `AreaSelectorControl`） | 内包コントロールの生成と重なり順・描画先・DPI スケーリング（入力機構と描画資源） |
| `AnnotationLayerControl` / `AnnotationEditorPanel` | 文書・選択・変更履歴・本文の編集状態・既定値（`AnnotationEditSession`）・外観 | ポインター キャプチャ・ドラッグ中フラグ・IME の変換中文字列・キャレット点滅タイマー |
| `TextRecognitionControl` | 描画計画・外観・選択の範囲・語の判定（`TextRecognitionPresenter` / `TextRecognitionTextMap`）・認識（`TextRecognitionCore`） | エンジンの生成（`ITextRecognizerFactory` の実装を渡す）・文字の実寸の測定（`ITextRecognitionTextMeasurer`）・ポインター キャプチャ・ドラッグ中フラグ・押した位置の追跡 |
| `ColorSelectorControl` | 選択中の色・直近に使ったタブ（分類タブ・カラーピッカーのタブ） | 一覧の開閉・入力途中のテキスト（コントロール化を前提とした処理と入力機構） |

**判定の補足**:

- **一覧の開閉は UI が持ちます**（「コントロールを何かへ組み込んだときに初めて必要になる」ため。 §6）。 ただし**開いたときに選ばれるタブ**は仕様の状態であるため、API で指定・取得でき、変更を通知します。
- **入力途中のテキスト（検証前の文字列）は UI が持ちます**。 確定した値（`SelectedColor` 等）だけを仕様の状態として扱います。
- **IME は UI が持ちます**（ライブラリが変換を制御できないため）。
