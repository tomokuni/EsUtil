# EsUtil.Feature.ZoomView.AvaloniaUI サンプルアプリケーション

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 実行方法](#2-実行方法)
- [3. 操作方法](#3-操作方法)
- [4. 検証項目（動作確認チェックリスト）](#4-検証項目動作確認チェックリスト)
- [5. 構成](#5-構成)
- [6. 使い方（初めての方向け）](#6-使い方初めての方向け)
- [7. ドキュメント](#7-ドキュメント)

## 1. 概要

`EsUtil.Feature.ZoomView.AvaloniaUI` の使い方を**動くアプリ**として確認するためのサンプルです（Avalonia UI）。

| 示すこと | 内容 |
| --- | --- |
| 画像の表示 | テスト画像を生成して `ZoomViewControl.Source` へ渡す |
| ズームとパン | ⊖⊕ による段階ズーム・Ctrl+ホイールのズーム・ドラッグとホイールのパン |
| スクロールバー | 表示可否・太さ・余白・枠の太さを `Appearance` で変える |
| 状態の通知 | `ZoomChanged` と `ViewportChanged` で状態表示を更新する |
| ログ | `Logger` と `LogPrefix` でログを表示する |

## 2. 実行方法

```powershell
dotnet run --project EsUtil.Feature/ZoomView/AvaloniaUI/sample/EsUtil.Feature.ZoomView.AvaloniaUI.Sample.csproj
```

リリース構成で実行する場合:

```powershell
dotnet run -c Release --project EsUtil.Feature/ZoomView/AvaloniaUI/sample/EsUtil.Feature.ZoomView.AvaloniaUI.Sample.csproj
```

## 3. 操作方法

| 操作 | 結果 |
| --- | --- |
| 「表示テーマ」を切り替える | サンプル共通の設定行で、背景とウィンドウの地色が切り替わる |
| 「スクロールバーを表示」を切り替える | オーバーレイのスクロールバーが表示・非表示になる |
| 「スクロールバーの太さ」「余白」「枠の太さ」を動かす | スクロールバーの見た目が変わる |
| 「中央寄せ」を切り替える | 画像がビューポートより小さい軸の配置が中央寄せ／左上寄せになる |
| 「ログ接頭辞」を変える | ライブラリのログの接頭辞が変わる（既定 `[ZoomView]`） |
| 「ズームイン（ZoomIn）」 | 次の段階レベルへ拡大する |
| 「ズームアウト（ZoomOut）」 | 前の段階レベルへ縮小する |
| 「Fit 表示（ZoomFit）」 | Fit 表示へ戻る |
| 「100% にする（ZoomPercent = 100）」 | 固定倍率 100% になる |
| 画像をドラッグする | パンする（スクロールバーの上ではサムのドラッグ） |
| Ctrl+ホイール | ポインタ位置を中心にズームする |
| ホイール | パンする（Shift 併用で横方向） |

## 4. 検証項目（動作確認チェックリスト）

- [ ] 起動直後にテスト画像が Fit 表示で収まる。
- [ ] 「ズームイン」で拡大し、状態表示のズーム率が変わる。
- [ ] Ctrl+ホイールでポインタ位置を中心に拡大する。
- [ ] ドラッグとホイールでパンし、スクロールバーのサムが追従する。
- [ ] 「Fit 表示」で画像が中央に収まる。
- [ ] 「スクロールバーを表示」を切り替えるとスクロールバーの表示が切り替わる。
- [ ] 「ログ接頭辞」を変えると、ズーム操作のログの先頭が変わる。

## 5. 構成

```text
sample/
├── App.axaml / App.axaml.cs        アプリケーションの入口（テーマ）
├── Program.cs                      エントリポイント
├── Imaging/TestImageFactory.cs     テスト画像の生成
├── Views/MainWindow.cs             サンプルの画面（設定パネル・ズームビュー・ログ）
└── app.manifest                    DPI 認識と対応 OS の宣言
```

## 6. 使い方（初めての方向け）

1. テスト画像が表示されたら、「ズームイン（ZoomIn）」を押して段階ズームを確かめます。
2. Ctrl+ホイールを回すと、ポインタ位置を中心に拡大されます。
3. 画像をドラッグするかスクロールバーのサムを動かすと、表示位置が変わります。
4. 「Fit 表示（ZoomFit）」で画像全体を収めます。
5. ログ レベルを `Debug` 以上にすると、ズーム操作のログが下のログ領域へ出力されます。

## 7. ドキュメント

- コントロールの使い方 … [`../README.md`](../README.md)
- API リファレンス … [`../docs/SPEC_API.md`](../docs/SPEC_API.md)
- システム仕様書 … [`../docs/SPEC_System.md`](../docs/SPEC_System.md)
