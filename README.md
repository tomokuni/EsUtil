# EsUtil

![Release](https://github.com/tomokuni/EsUtil/actions/workflows/release.yml/badge.svg)
![Build](https://github.com/tomokuni/EsUtil/actions/workflows/build.yml/badge.svg?event=pull_request)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20(1809%2C%2017763)%2B-0078D6)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![AOT](https://img.shields.io/badge/AOT-Ready-00695C)
![Avalonia](https://img.shields.io/badge/UI-Avalonia-8D46D6)
![MewUI](https://img.shields.io/badge/UI-MewUI-00BFFF)
![WinUI3](https://img.shields.io/badge/UI-WinUI%203-0078D4)
![WinForms](https://img.shields.io/badge/UI-WinForms-512BD4)
![License](https://img.shields.io/badge/License-MIT-3DA639)

## 1. 概要

複数の Windows デスクトップ アプリで使い回す **UI 非依存の共通基盤** と、**再利用可能な UI コントロール** を提供するライブラリ群です。  
Avalonia UI / MewUI / WinUI 3 / WinForms の 4 つの UI 実装で、同じ計算結果と同じ見た目のコントロールを共有できます。

各プロジェクトは **NuGet パッケージ**として出力します。 公開済みのパッケージは [nuget.org のプロフィール](https://www.nuget.org/profiles/tomokuni) から一覧できます（各パッケージのリンクは §3 の表にあります）。

## 2. 使い方

**インストールとクイックスタートは各パッケージの `README.md` が持ちます**（本節は読み始める場所だけを示します。 手順をここへ書くと 2 か所になり、片方だけ直されて食い違います）。

| 使いたいもの | 読み始める場所 |
| --- | --- |
| 共通基盤（キーと入力・幾何・座標変換・画像・OS サービス） | [`EsUtil.Platform/Core/README.md`](EsUtil.Platform/Core/README.md) |
| ルーペ（拡大鏡） | [`EsUtil.Feature/Loupe/<UI>/README.md`](EsUtil.Feature/Loupe/AvaloniaUI/README.md) |
| マーキー（ドラッグ矩形） | [`EsUtil.Feature/Marquee/<UI>/README.md`](EsUtil.Feature/Marquee/AvaloniaUI/README.md) |
| サムネイル一覧 | [`EsUtil.Feature/Thumbnail/<UI>/README.md`](EsUtil.Feature/Thumbnail/AvaloniaUI/README.md) |
| ズームビュー（画像表示ビューポート） | [`EsUtil.Feature/ZoomView/<UI>/README.md`](EsUtil.Feature/ZoomView/AvaloniaUI/README.md) |
| 領域選択の複合コントロール（ドラッグ選択 + ハイライト表示 + ルーペ） | [`EsUtil.Feature/AreaSelector/<UI>/README.md`](EsUtil.Feature/AreaSelector/AvaloniaUI/README.md) |
| 画像表示と領域選択の複合コントロール（ズームビュー + 領域選択の薄い複合） | [`EsUtil.Feature/CropView/<UI>/README.md`](EsUtil.Feature/CropView/AvaloniaUI/README.md) |
| 注釈（枠線・吹き出し） | [`EsUtil.Feature/Annotation/<UI>/README.md`](EsUtil.Feature/Annotation/AvaloniaUI/README.md) |
| 書式付きの文字列（表示とその場編集・書式バー） | [`EsUtil.Feature/StyledText/<UI>/README.md`](EsUtil.Feature/StyledText/AvaloniaUI/README.md) |
| 複数列の配置 | [`EsUtil.Feature/ColumnPacking/<UI>/README.md`](EsUtil.Feature/ColumnPacking/AvaloniaUI/README.md) |
| 色選択（Avalonia UI / MewUI / WinUI 3） | [`EsUtil.Feature/ColorSelector/<UI>/README.md`](EsUtil.Feature/ColorSelector/AvaloniaUI/README.md) |
| 全角・半角・かなの変換 | [`EsUtil.Feature/ZenHan/Core/README.md`](EsUtil.Feature/ZenHan/Core/README.md) |
| 文字認識（OCR。 OneOCR と RapidOCR と Windows の OCR。 結果の重ね表示） | [`EsUtil.Feature/TextRecognition/Core/README.md`](EsUtil.Feature/TextRecognition/Core/README.md) · [`EsUtil.Feature/TextRecognition/OneOcr/README.md`](EsUtil.Feature/TextRecognition/OneOcr/README.md) · [`EsUtil.Feature/TextRecognition/RapidOcr/README.md`](EsUtil.Feature/TextRecognition/RapidOcr/README.md) · [`EsUtil.Feature/TextRecognition/AvaloniaUI/README.md`](EsUtil.Feature/TextRecognition/AvaloniaUI/README.md) |

`<UI>` は `AvaloniaUI` / `MewUI` / `WinUI3` / `WinForms` のいずれかです（リンク先は Avalonia UI 版。 色選択に WinForms 版はありません）。

### 2.1 リリース後のログ診断

ログの出力先と最小レベルは利用側のホスト アプリが所有します。 コントロールへ `ILogger` と `LogPrefix` を渡した後も、ホストのプロバイダーを実行中に切り替えられるようにします。

- 通常運用: `Debug` または `Information`
- 障害だけを確認: しきい値を `Warning` または `Error`へ上げる
- 原因を詳しく確認: 短時間だけしきい値を `Debug`へ下げる
- 入力・描画・座標の高頻度な値まで確認: 診断中だけ `Trace`へ下げる
- 診断が終わったら通常運用のしきい値へ戻す

ホストはプロバイダーに動的な最小レベル（例: Serilog の `LoggingLevelSwitch`）を持たせるか、既に渡したロガーへ安全に反映できる同等の仕組みを使います。 `Warning`へ上げても低レベルの行が出ないこと、`Trace`へ下げても詳細が出ること、通常レベルへ戻すと詳細が隠れることを確認してから運用します。

## 3. ソリューションとプロジェクト

リポジトリ直下のフォルダが**ソリューション フォルダ**であり、その直下のフォルダが**プロジェクト フォルダ**です（プロジェクトはソリューションの中にだけ置きます）。  
**使い方（インストール・クイックスタート）は各プロジェクトの `README.md` が持ちます**（版は nuget.org のバッジで示します。 公開前は「not found」と表示されます）。

**層の帰属（Core / Presenter / UI のどれに置くか）は [`EsUtil/README.md`](EsUtil/README.md) が、参照の許可範囲は [`.github/依存関係.md`](.github/依存関係.md) が単一所有します**（本節は分類だけを示します）。

### 3.1 `EsUtil`（共通基盤・機能層）

UI に依存しない層です。 4 つの UI 版が共有します。

ソリューション: [`EsUtil.slnx`](EsUtil/EsUtil.slnx)

| プロジェクト | 内容 | 版 |
| --- | --- | --- |
| [`EsUtil.Platform.Core`](EsUtil.Platform/Core/README.md) | キーと入力・幾何・座標変換・画像・OS サービス抽象 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Platform.Core.svg)](https://www.nuget.org/packages/EsUtil.Platform.Core) |
| [`EsUtil.Platform.Windows`](EsUtil.Platform/Windows/README.md) | `System.Drawing.Bitmap` との相互変換（Windows 専用） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Platform.Windows.svg)](https://www.nuget.org/packages/EsUtil.Platform.Windows) |
| [`EsUtil.Feature.Loupe.Core`](EsUtil.Feature/Loupe/Core/README.md) | 拡大表示の計算層（Core）+ 外観・描画計画（Presenter） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Loupe.Core.svg)](https://www.nuget.org/packages/EsUtil.Feature.Loupe.Core) |
| [`EsUtil.Feature.Marquee.Core`](EsUtil.Feature/Marquee/Core/README.md) | ドラッグ矩形の計算層（Core）+ 外観・描画計画（Presenter） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Marquee.Core.svg)](https://www.nuget.org/packages/EsUtil.Feature.Marquee.Core) |
| [`EsUtil.Feature.Thumbnail.Core`](EsUtil.Feature/Thumbnail/Core/README.md) | 折り返し配置の計算層（Core）+ 外観・影・描画計画（Presenter） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Thumbnail.Core.svg)](https://www.nuget.org/packages/EsUtil.Feature.Thumbnail.Core) |
| [`EsUtil.Feature.Annotation.Core`](EsUtil.Feature/Annotation/Core/README.md) | 注釈（枠線・吹き出し）の計算層（Core）+ 外観・描画計画（Presenter） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Annotation.Core.svg)](https://www.nuget.org/packages/EsUtil.Feature.Annotation.Core) |
| [`EsUtil.Feature.StyledText.Core`](EsUtil.Feature/StyledText/Core/README.md) | 書式付き文字列（折り返し・行と文字位置の対応・編集状態）の計算層（Core）+ 外観・書式バー（Presenter） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.StyledText.Core.svg)](https://www.nuget.org/packages/EsUtil.Feature.StyledText.Core) |
| [`EsUtil.Feature.ColorSelector.Core`](EsUtil.Feature/ColorSelector/Core/README.md) | 色選択の計算層（Core）+ 一覧の構成・表示テキスト・適用計画（Presenter） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ColorSelector.Core.svg)](https://www.nuget.org/packages/EsUtil.Feature.ColorSelector.Core) |
| [`EsUtil.Feature.ColumnPacking.Core`](EsUtil.Feature/ColumnPacking/Core/README.md) | 複数列の配置（最大列高さの最小化）の計算層 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ColumnPacking.Core.svg)](https://www.nuget.org/packages/EsUtil.Feature.ColumnPacking.Core) |
| [`EsUtil.Feature.ZenHan.Core`](EsUtil.Feature/ZenHan/Core/README.md) | 全角・半角・ひらがな・カタカナ・記号の相互変換 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ZenHan.Core.svg)](https://www.nuget.org/packages/EsUtil.Feature.ZenHan.Core) |
| [`EsUtil.Feature.ZoomView.Core`](EsUtil.Feature/ZoomView/Core/README.md) | ズーム・パン可能な画像表示ビューポートの状態管理・遷移計算・外観 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ZoomView.Core.svg)](https://www.nuget.org/packages/EsUtil.Feature.ZoomView.Core) |
| [`EsUtil.Feature.AreaSelector.Core`](EsUtil.Feature/AreaSelector/Core/README.md) | 領域選択の複合コントロール（ドラッグ選択 + ハイライト表示）の設定・状態・破線の幾何・付加情報ラベルの配置 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.AreaSelector.Core.svg)](https://www.nuget.org/packages/EsUtil.Feature.AreaSelector.Core) |
| [`EsUtil.Feature.CropView.Core`](EsUtil.Feature/CropView/Core/README.md) | 画像表示と領域選択の複合コントロール（ズームビュー + 領域選択の薄い複合）の設定・状態・内包コントロールへの値の解決 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.CropView.Core.svg)](https://www.nuget.org/packages/EsUtil.Feature.CropView.Core) |
| [`EsUtil.Feature.TextRecognition.Core`](EsUtil.Feature/TextRecognition/Core/README.md) | 文字認識（OCR）の計算層（Core）+ 外観・描画計画（Presenter） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.TextRecognition.Core.svg)](https://www.nuget.org/packages/EsUtil.Feature.TextRecognition.Core) |
| [`EsUtil.Feature.TextRecognition.OneOcr`](EsUtil.Feature/TextRecognition/OneOcr/README.md) | 文字認識（OneOCR / Snipping Tool の `oneocr.dll`）の `IOcrEngine` の実装 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.TextRecognition.OneOcr.svg)](https://www.nuget.org/packages/EsUtil.Feature.TextRecognition.OneOcr) |
| [`EsUtil.Feature.TextRecognition.RapidOcr`](EsUtil.Feature/TextRecognition/RapidOcr/README.md) | 文字認識（RapidOCR / ONNX Runtime）の `IOcrEngine` の実装 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.TextRecognition.RapidOcr.svg)](https://www.nuget.org/packages/EsUtil.Feature.TextRecognition.RapidOcr) |
| [`EsUtil.Feature.TextRecognition.Engines`](EsUtil.Feature/TextRecognition/Engines/README.md) | 文字認識のエンジンの選択と生成（OneOCR / RapidOCR / Windows の OCR）と RapidOCR の取得 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.TextRecognition.Engines.svg)](https://www.nuget.org/packages/EsUtil.Feature.TextRecognition.Engines) |

### 3.2 `EsUtil.Ui.AvaloniaUI`（Avalonia UI 版）

ソリューション: [`EsUtil.Ui.AvaloniaUI.slnx`](EsUtil.Ui.AvaloniaUI/EsUtil.Ui.AvaloniaUI.slnx)

| プロジェクト | 内容 | 版 |
| --- | --- | --- |
| [`EsUtil.Platform.AvaloniaUI`](EsUtil.Platform/AvaloniaUI/README.md) | Avalonia UI の型とコアの型の相互変換・描画の補助 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Platform.AvaloniaUI.svg)](https://www.nuget.org/packages/EsUtil.Platform.AvaloniaUI) |
| [`EsUtil.Feature.ColorSelector.AvaloniaUI`](EsUtil.Feature/ColorSelector/AvaloniaUI/README.md) | 色選択（色名・16 進・ピッカー） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ColorSelector.AvaloniaUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.ColorSelector.AvaloniaUI) |
| [`EsUtil.Feature.Loupe.AvaloniaUI`](EsUtil.Feature/Loupe/AvaloniaUI/README.md) | ルーペ（拡大鏡） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Loupe.AvaloniaUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.Loupe.AvaloniaUI) |
| [`EsUtil.Feature.Marquee.AvaloniaUI`](EsUtil.Feature/Marquee/AvaloniaUI/README.md) | マーキー（ドラッグ矩形） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Marquee.AvaloniaUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.Marquee.AvaloniaUI) |
| [`EsUtil.Feature.Thumbnail.AvaloniaUI`](EsUtil.Feature/Thumbnail/AvaloniaUI/README.md) | サムネイル一覧 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Thumbnail.AvaloniaUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.Thumbnail.AvaloniaUI) |
| [`EsUtil.Feature.TextRecognition.AvaloniaUI`](EsUtil.Feature/TextRecognition/AvaloniaUI/README.md) | 文字認識（OCR）の結果の重ね表示 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.TextRecognition.AvaloniaUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.TextRecognition.AvaloniaUI) |
| [`EsUtil.Feature.Annotation.AvaloniaUI`](EsUtil.Feature/Annotation/AvaloniaUI/README.md) | 注釈（枠線・吹き出し） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Annotation.AvaloniaUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.Annotation.AvaloniaUI) |
| [`EsUtil.Feature.StyledText.AvaloniaUI`](EsUtil.Feature/StyledText/AvaloniaUI/README.md) | 書式付き文字列の表示とその場編集（書式バー） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.StyledText.AvaloniaUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.StyledText.AvaloniaUI) |
| [`EsUtil.Feature.ColumnPacking.AvaloniaUI`](EsUtil.Feature/ColumnPacking/AvaloniaUI/README.md) | 複数列の配置（パネル） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ColumnPacking.AvaloniaUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.ColumnPacking.AvaloniaUI) |
| [`EsUtil.Feature.ZoomView.AvaloniaUI`](EsUtil.Feature/ZoomView/AvaloniaUI/README.md) | ズーム・パン可能な画像表示ビューポート | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ZoomView.AvaloniaUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.ZoomView.AvaloniaUI) |
| [`EsUtil.Feature.AreaSelector.AvaloniaUI`](EsUtil.Feature/AreaSelector/AvaloniaUI/README.md) | 領域選択の複合コントロール（ドラッグ選択 + ハイライト表示 + ルーペ） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.AreaSelector.AvaloniaUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.AreaSelector.AvaloniaUI) |
| [`EsUtil.Feature.CropView.AvaloniaUI`](EsUtil.Feature/CropView/AvaloniaUI/README.md) | 画像表示と領域選択の複合コントロール（ズームビュー + 領域選択の薄い複合） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.CropView.AvaloniaUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.CropView.AvaloniaUI) |

### 3.3 `EsUtil.Ui.MewUI`（MewUI 版）

ソリューション: [`EsUtil.Ui.MewUI.slnx`](EsUtil.Ui.MewUI/EsUtil.Ui.MewUI.slnx)

| プロジェクト | 内容 | 版 |
| --- | --- | --- |
| [`EsUtil.Platform.MewUI`](EsUtil.Platform/MewUI/README.md) | MewUI の型とコアの型の相互変換・描画の補助 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Platform.MewUI.svg)](https://www.nuget.org/packages/EsUtil.Platform.MewUI) |
| [`EsUtil.Feature.ColorSelector.MewUI`](EsUtil.Feature/ColorSelector/MewUI/README.md) | 色選択（色名・16 進・ピッカー） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ColorSelector.MewUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.ColorSelector.MewUI) |
| [`EsUtil.Feature.Loupe.MewUI`](EsUtil.Feature/Loupe/MewUI/README.md) | ルーペ（拡大鏡） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Loupe.MewUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.Loupe.MewUI) |
| [`EsUtil.Feature.Marquee.MewUI`](EsUtil.Feature/Marquee/MewUI/README.md) | マーキー（ドラッグ矩形） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Marquee.MewUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.Marquee.MewUI) |
| [`EsUtil.Feature.Thumbnail.MewUI`](EsUtil.Feature/Thumbnail/MewUI/README.md) | サムネイル一覧 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Thumbnail.MewUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.Thumbnail.MewUI) |
| [`EsUtil.Feature.TextRecognition.MewUI`](EsUtil.Feature/TextRecognition/MewUI/README.md) | 文字認識（OCR）の結果の重ね表示 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.TextRecognition.MewUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.TextRecognition.MewUI) |
| [`EsUtil.Feature.Annotation.MewUI`](EsUtil.Feature/Annotation/MewUI/README.md) | 注釈（枠線・吹き出し） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Annotation.MewUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.Annotation.MewUI) |
| [`EsUtil.Feature.StyledText.MewUI`](EsUtil.Feature/StyledText/MewUI/README.md) | 書式付き文字列の表示とその場編集（書式バー） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.StyledText.MewUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.StyledText.MewUI) |
| [`EsUtil.Feature.ColumnPacking.MewUI`](EsUtil.Feature/ColumnPacking/MewUI/README.md) | 複数列の配置（パネル） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ColumnPacking.MewUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.ColumnPacking.MewUI) |
| [`EsUtil.Feature.ZoomView.MewUI`](EsUtil.Feature/ZoomView/MewUI/README.md) | ズーム・パン可能な画像表示ビューポート | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ZoomView.MewUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.ZoomView.MewUI) |
| [`EsUtil.Feature.AreaSelector.MewUI`](EsUtil.Feature/AreaSelector/MewUI/README.md) | 領域選択の複合コントロール（ドラッグ選択 + ハイライト表示 + ルーペ） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.AreaSelector.MewUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.AreaSelector.MewUI) |
| [`EsUtil.Feature.CropView.MewUI`](EsUtil.Feature/CropView/MewUI/README.md) | 画像表示と領域選択の複合コントロール（ズームビュー + 領域選択の薄い複合） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.CropView.MewUI.svg)](https://www.nuget.org/packages/EsUtil.Feature.CropView.MewUI) |

### 3.4 `EsUtil.Ui.WinUI3`（WinUI 3 版）

ソリューション: [`EsUtil.Ui.WinUI3.slnx`](EsUtil.Ui.WinUI3/EsUtil.Ui.WinUI3.slnx)

| プロジェクト | 内容 | 版 |
| --- | --- | --- |
| [`EsUtil.Platform.WinUI3`](EsUtil.Platform/WinUI3/README.md) | WinUI 3 の型とコアの型の相互変換・描画の補助 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Platform.WinUI3.svg)](https://www.nuget.org/packages/EsUtil.Platform.WinUI3) |
| [`EsUtil.Feature.ColorSelector.WinUI3`](EsUtil.Feature/ColorSelector/WinUI3/README.md) | 色選択（色名・16 進・ピッカー） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ColorSelector.WinUI3.svg)](https://www.nuget.org/packages/EsUtil.Feature.ColorSelector.WinUI3) |
| [`EsUtil.Feature.Loupe.WinUI3`](EsUtil.Feature/Loupe/WinUI3/README.md) | ルーペ（拡大鏡） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Loupe.WinUI3.svg)](https://www.nuget.org/packages/EsUtil.Feature.Loupe.WinUI3) |
| [`EsUtil.Feature.Marquee.WinUI3`](EsUtil.Feature/Marquee/WinUI3/README.md) | マーキー（ドラッグ矩形） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Marquee.WinUI3.svg)](https://www.nuget.org/packages/EsUtil.Feature.Marquee.WinUI3) |
| [`EsUtil.Feature.Thumbnail.WinUI3`](EsUtil.Feature/Thumbnail/WinUI3/README.md) | サムネイル一覧 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Thumbnail.WinUI3.svg)](https://www.nuget.org/packages/EsUtil.Feature.Thumbnail.WinUI3) |
| [`EsUtil.Feature.TextRecognition.WinUI3`](EsUtil.Feature/TextRecognition/WinUI3/README.md) | 文字認識（OCR）の結果の重ね表示 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.TextRecognition.WinUI3.svg)](https://www.nuget.org/packages/EsUtil.Feature.TextRecognition.WinUI3) |
| [`EsUtil.Feature.Annotation.WinUI3`](EsUtil.Feature/Annotation/WinUI3/README.md) | 注釈（枠線・吹き出し） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Annotation.WinUI3.svg)](https://www.nuget.org/packages/EsUtil.Feature.Annotation.WinUI3) |
| [`EsUtil.Feature.StyledText.WinUI3`](EsUtil.Feature/StyledText/WinUI3/README.md) | 書式付き文字列の表示とその場編集（書式バー） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.StyledText.WinUI3.svg)](https://www.nuget.org/packages/EsUtil.Feature.StyledText.WinUI3) |
| [`EsUtil.Feature.ColumnPacking.WinUI3`](EsUtil.Feature/ColumnPacking/WinUI3/README.md) | 複数列の配置（パネル） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ColumnPacking.WinUI3.svg)](https://www.nuget.org/packages/EsUtil.Feature.ColumnPacking.WinUI3) |
| [`EsUtil.Feature.ZoomView.WinUI3`](EsUtil.Feature/ZoomView/WinUI3/README.md) | ズーム・パン可能な画像表示ビューポート | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ZoomView.WinUI3.svg)](https://www.nuget.org/packages/EsUtil.Feature.ZoomView.WinUI3) |
| [`EsUtil.Feature.AreaSelector.WinUI3`](EsUtil.Feature/AreaSelector/WinUI3/README.md) | 領域選択の複合コントロール（ドラッグ選択 + ハイライト表示 + ルーペ） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.AreaSelector.WinUI3.svg)](https://www.nuget.org/packages/EsUtil.Feature.AreaSelector.WinUI3) |
| [`EsUtil.Feature.CropView.WinUI3`](EsUtil.Feature/CropView/WinUI3/README.md) | 画像表示と領域選択の複合コントロール（ズームビュー + 領域選択の薄い複合） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.CropView.WinUI3.svg)](https://www.nuget.org/packages/EsUtil.Feature.CropView.WinUI3) |

### 3.5 `EsUtil.Ui.WinForms`（WinForms 版）

ソリューション: [`EsUtil.Ui.WinForms.slnx`](EsUtil.Ui.WinForms/EsUtil.Ui.WinForms.slnx)

| プロジェクト | 内容 | 版 |
| --- | --- | --- |
| [`EsUtil.Platform.WinForms`](EsUtil.Platform/WinForms/README.md) | WinForms の型とコアの型の相互変換・描画の補助 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Platform.WinForms.svg)](https://www.nuget.org/packages/EsUtil.Platform.WinForms) |
| [`EsUtil.Feature.Loupe.WinForms`](EsUtil.Feature/Loupe/WinForms/README.md) | ルーペ（拡大鏡） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Loupe.WinForms.svg)](https://www.nuget.org/packages/EsUtil.Feature.Loupe.WinForms) |
| [`EsUtil.Feature.Marquee.WinForms`](EsUtil.Feature/Marquee/WinForms/README.md) | マーキー（ドラッグ矩形） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Marquee.WinForms.svg)](https://www.nuget.org/packages/EsUtil.Feature.Marquee.WinForms) |
| [`EsUtil.Feature.Thumbnail.WinForms`](EsUtil.Feature/Thumbnail/WinForms/README.md) | サムネイル一覧 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Thumbnail.WinForms.svg)](https://www.nuget.org/packages/EsUtil.Feature.Thumbnail.WinForms) |
| [`EsUtil.Feature.TextRecognition.WinForms`](EsUtil.Feature/TextRecognition/WinForms/README.md) | 文字認識（OCR）の結果の重ね表示 | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.TextRecognition.WinForms.svg)](https://www.nuget.org/packages/EsUtil.Feature.TextRecognition.WinForms) |
| [`EsUtil.Feature.Annotation.WinForms`](EsUtil.Feature/Annotation/WinForms/README.md) | 注釈（枠線・吹き出し） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.Annotation.WinForms.svg)](https://www.nuget.org/packages/EsUtil.Feature.Annotation.WinForms) |
| [`EsUtil.Feature.StyledText.WinForms`](EsUtil.Feature/StyledText/WinForms/README.md) | 書式付き文字列の表示とその場編集（書式バー） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.StyledText.WinForms.svg)](https://www.nuget.org/packages/EsUtil.Feature.StyledText.WinForms) |
| [`EsUtil.Feature.ZoomView.WinForms`](EsUtil.Feature/ZoomView/WinForms/README.md) | ズーム・パン可能な画像表示ビューポート | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.ZoomView.WinForms.svg)](https://www.nuget.org/packages/EsUtil.Feature.ZoomView.WinForms) |
| [`EsUtil.Feature.AreaSelector.WinForms`](EsUtil.Feature/AreaSelector/WinForms/README.md) | 領域選択の複合コントロール（ドラッグ選択 + ハイライト表示 + ルーペ） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.AreaSelector.WinForms.svg)](https://www.nuget.org/packages/EsUtil.Feature.AreaSelector.WinForms) |
| [`EsUtil.Feature.CropView.WinForms`](EsUtil.Feature/CropView/WinForms/README.md) | 画像表示と領域選択の複合コントロール（ズームビュー + 領域選択の薄い複合） | [![NuGet](https://img.shields.io/nuget/v/EsUtil.Feature.CropView.WinForms.svg)](https://www.nuget.org/packages/EsUtil.Feature.CropView.WinForms) |

色選択（`ColorSelector`）は **WinForms 版だけありません**（WinForms には相当するコントロールがありません）。

## 4. ドキュメント

| 知りたいこと | 所有者 |
| --- | --- |
| 規約の索引と本リポジトリ固有の事実 | [`.github/copilot-instructions.md`](.github/copilot-instructions.md) |
| 参照の許可範囲（層構造）と依存関係 | [`.github/依存関係.md`](.github/依存関係.md) |
| ビルド・テスト・pack・検証の進め方 | [`.github/開発手順.md`](.github/開発手順.md) |
| 検証の手順と合否基準 | 汎用: [`.github/standards/verification.md`](.github/standards/verification.md) / 固有: [`.github/検証規約.md`](.github/検証規約.md) |
| リリースの手順（公開・タグ・SBOM・失敗時の復旧） | 汎用: [`.github/standards/release.md`](.github/standards/release.md) / 固有: [`.github/リリース規約.md`](.github/リリース規約.md) |
| 変更履歴 | [`CHANGELOG.md`](CHANGELOG.md) |
| 各プロジェクトの仕様 | `<ソリューション フォルダ>/<プロジェクト フォルダ>/docs/SPEC_API.md` / `SPEC_System.md`（例: `EsUtil.Feature/Loupe/AvaloniaUI/docs/SPEC_API.md`） |

## 5. 対応フレームワークと Native AOT

**対象フレームワークと、実行に必要な Windows の下限**です（値の所有者は各 `.csproj` の `<TargetFramework>`。 パッケージの `README.md` も同じ値を書きます）。 **本リポジトリの動作 OS は Windows だけです**（すべてのパッケージが Windows 向けの対象フレームワークです）。 **下限は対象フレームワークが持ちます**（`<SupportedOSPlatformVersion>` は書きません）。

| 区分 | 対象フレームワーク | 対象プロジェクト |
| --- | --- | --- |
| 共通基盤 | `net10.0-windows10.0.17763.0` | `EsUtil.Platform.Core` / `EsUtil.Platform.Windows` |
| 機能層 | `net10.0-windows10.0.17763.0` | `EsUtil.Feature.*` |
| Avalonia UI 層 | `net10.0-windows10.0.17763.0` | `EsUtil.Feature.*.AvaloniaUI` / `EsUtil.Platform.AvaloniaUI` |
| MewUI 層 | `net10.0-windows10.0.17763.0` | `EsUtil.Feature.*.MewUI` / `EsUtil.Platform.MewUI` |
| WinUI 3 層 | `net10.0-windows10.0.17763.0` | `EsUtil.Feature.*.WinUI3` / `EsUtil.Platform.WinUI3` |
| WinForms 層 | `net10.0-windows10.0.17763.0` | `EsUtil.Feature.*.WinForms` / `EsUtil.Platform.WinForms` |

- **Windows の下限は Windows 10 バージョン 1809（ビルド 17763）**です（Windows Server 2019 も同じビルド 17763）。
- WinUI 3 層が要求する Windows App Runtime は **2.0.1 以降**（`Directory.Packages.props` の `Microsoft.WindowsAppSDK` の版）です。 **ランタイムの MSIX も 17763 を要求します**（OS の下限とランタイムの下限は同じです）。
- **17763 の射影に無い API は、そのままでは呼べません**。 例: `GraphicsCaptureSession.IsCursorCaptureEnabled`（Windows 10 バージョン 2004 / ビルド 19041）と `IsBorderRequired`（Windows 11 / ビルド 22000）は**射影にメンバーが無い**ため、内部インターフェースを COM の IID で問い合わせて呼びます（**パッケージの対象フレームワークは 17763 のまま**です。 射影を上げると利用側のプロジェクトも同じ射影を要求するため、この手段を採ります）。 設定できるかは `WindowsGraphicsCaptureSupport.IsCursorCaptureSupported` / `IsBorderControlSupported` が返し、**設定できない環境**ではカーソルを写さない設定は GDI へ委譲し、枠は OS の既定どおり描かれます。 **ほかの API を含む一覧と手段**は [`.github/ビルド設定規約.md`](.github/ビルド設定規約.md) §5「17763 で使う Windows API と使用可能にした手法」にあります。
- **利用側のプロジェクトも `net10.0-windows10.0.17763.0` 以上にする**（NuGet の互換判定は**対象フレームワーク**で行われ、`<SupportedOSPlatformVersion>` は使われません）。

### 5.1 依存パッケージの下限（.NET 10）

**公開パッケージの依存下限は .NET 10 です**。 利用側に要求する .NET の版は、対象フレームワーク（`net10.0-windows10.0.17763.0`）と nuspec の依存が決めます。

| 依存 | nuspec に書かれる下限 | 理由 |
| --- | --- | --- |
| `Microsoft.Extensions.Logging.Abstractions` / `Microsoft.Extensions.Logging` | **10.0.0** | 本リポジトリが対象とする `net10.0` で動く最小の版。 上限にすると .NET 10 の利用者へ新しい版を強制する |
| `System.Drawing.Common` | **10.0.0** | 同上（本リポジトリは色の値型だけを使う） |

- **`PackageReference` の版は nuspec の依存下限になります**（範囲指定にしないため。 [`ビルド設定規約.md`](.github/ビルド設定規約.md) §4）。 したがって**ビルドに使う版も 10.0.0** にしています。 .NET 10 より新しい版へ上げると、**.NET 10 の利用者が `NU1605`（ダウングレード）で復元できなくなります**（機能上は新しい版でも動きますが、要求する版を上げない方針です）。
- **利用側が新しい版を参照しても問題ありません**。 NuGet の統合により、利用側の版（例: .NET 11 のアプリが参照する 11.0.0）で解決されます。 利用者の実行環境に要求するのは上の 2 つだけであり、**SDK の版は公開物に影響しません**。

### 5.2 Native AOT

| 層 | Native AOT | 根拠 |
| --- | --- | --- |
| 共通基盤・機能層 | **互換** | Win32 / WIC の呼び出しを **CsWin32 の生成物**（関数ポインター）で行い、D3D11 だけを `[LibraryImport]` で宣言する |
| Avalonia UI 層 | **互換** | サンプルを AOT で発行し、起動を確認 |
| MewUI 層 | **互換** | 同上 |
| WinUI 3 層 | **互換** | 同上（Windows App SDK 2.0.1 以降が Native AOT に対応） |
| WinForms 層 | **非対応** | **Windows Forms 自体がトリミング/AOT に対応しない**（`PublishAot` は `NETSDK1175` で失敗する） |

- **言語**: C# 14 / .NET 10。
- **プラットフォーム**: Windows のみ（すべてのパッケージが Windows 向けの対象フレームワーク。 `EsUtil.Platform.Core/src/Native/Win` 配下が Win32 / WIC を呼びます）。 `EsUtil.Platform.Core.Native` の I/F は**差し替え（DIP）とテストのため**に残しており、他の OS 向け実装を提供するものではありません。

## 6. テストまたは検証

テストは **xUnit v3 + Microsoft Testing Platform（MTP）** で、対象プロジェクトごとの `*.Tests`（日常の単体テスト）と `*.UiTests`（UI 操作テスト。 `uitests/`。 既定の検証では実行しない）に置いています。 **変更をコミットする前の検証は `pwsh -NoProfile -File .github/verify/verify.ps1` を 1 回実行**します（ビルド・テスト・文書・規約の走査を含みます）。 手順と合否基準は [`.github/検証規約.md`](.github/検証規約.md)、個別の実行方法は [`.github/開発手順.md`](.github/開発手順.md) が所有します。

## 7. 問い合わせと貢献

| 知りたいこと | 行き先 |
| --- | --- |
| 不具合・要望 | [Issues](https://github.com/tomokuni/EsUtil/issues) |
| 公開パッケージの利用方法 | 各パッケージの `README.md`（`<ソリューション フォルダ>/<プロジェクト フォルダ>/README.md`） |
| 開発への参加 | [`.github/copilot-instructions.md`](.github/copilot-instructions.md)（規約の索引）・[`.github/開発手順.md`](.github/開発手順.md)・[`.github/検証規約.md`](.github/検証規約.md) |
| ライセンス | MIT（[`LICENSE`](LICENSE)） |

## 8. ライセンス

[MIT License](LICENSE)
