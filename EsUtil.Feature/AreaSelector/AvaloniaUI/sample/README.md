# EsUtil.Feature.AreaSelector.AvaloniaUI サンプルアプリケーション

## 目次 <!-- omit from toc -->

- [1. 概要](#1-概要)
- [2. 実行方法](#2-実行方法)
- [3. 操作方法](#3-操作方法)
- [4. 検証項目（動作確認チェックリスト）](#4-検証項目動作確認チェックリスト)
- [5. 構成](#5-構成)
- [6. 使い方（初めての方向け）](#6-使い方初めての方向け)
- [7. ドキュメント](#7-ドキュメント)

## 1. 概要

`EsUtil.Feature.AreaSelector.AvaloniaUI` の使い方を**動くアプリ**として確認するためのサンプルです（AvaloniaUI）。

| 示すこと | 内容 |
| --- | --- |
| 画像上での選択 | テスト画像の上へ重ねた `AreaSelectorControl` をドラッグして選択矩形を作る |
| ルーペ | ポインター位置の拡大と、ルーペ画像上の選択矩形の破線 |
| モード切替 | `Select`（ドラッグ選択 + ルーペ）/ `Highlight`（ハイライト表示のみ） |
| 付加情報ラベル | `OperationTextProvider` / `InfoTextProvider` の文言を表示する |
| 状態の通知 | `ConfirmRequested` / `CancelRequested` で状態表示を更新する |
| ログ | `Logger` と `LogPrefix` でログを表示する |

## 2. 実行方法

```powershell
dotnet run --project EsUtil.Feature/AreaSelector/AvaloniaUI/sample/EsUtil.Feature.AreaSelector.AvaloniaUI.Sample.csproj
```

リリース構成で実行する場合:

```powershell
dotnet run -c Release --project EsUtil.Feature/AreaSelector/AvaloniaUI/sample/EsUtil.Feature.AreaSelector.AvaloniaUI.Sample.csproj
```

## 3. 操作方法

| 操作 | 結果 |
| --- | --- |
| 「表示テーマ」を切り替える | サンプル共通の設定行で、背景とウィンドウの地色が切り替わる |
| 「動作モード」を選ぶ | `Select`（ドラッグ選択 + ルーペ）と `Highlight`（ハイライト表示のみ）が切り替わる |
| 「ルーペを表示」を切り替える | `Select` のときのルーペの表示が切り替わる |
| 「ルーペのオフセット」を動かす | ルーペの表示位置がカーソルから離れる |
| 「操作ラベルを表示」「情報ラベルを表示」を切り替える | 付加情報ラベルの表示が切り替わる |
| 「暗転マスクを表示」を切り替える | 暗転マスクの表示が切り替わる |
| 「ログ接頭辞」を変える | ライブラリのログの接頭辞が変わる（既定 `[AreaSelector]`） |
| 画像をドラッグする | 選択矩形を作成・移動・リサイズする |
| Enter / Escape | 確定要求 / キャンセル要求 |
| 「選択矩形を設定（SetSelection）」 | 固定の選択矩形を設定する |
| 「選択をクリア（ClearSelection）」 | 選択を解除する |
| 「確定を要求（RequestConfirm）」「キャンセルを要求（RequestCancel）」 | 公開メソッドで確定・キャンセルを要求する |
| 「ルーペを破棄（ClearLoupe）」 | ルーペの拡大元画像と中心を解放する |

## 4. 検証項目（動作確認チェックリスト）

- [ ] 起動直後にテスト画像と暗転マスクが表示される。
- [ ] ドラッグで選択矩形が作成され、ルーペがポインターへ追従する。
- [ ] ルーペ画像上に選択矩形の 2 色の破線が表示される。
- [ ] `Select` と `Highlight` を切り替えると選択矩形・ルーペの表示が切り替わる。
- [ ] 「操作ラベルを表示」「情報ラベルを表示」を切り替えると付加情報ラベルの表示が切り替わる。
- [ ] 「選択矩形を設定」「選択をクリア」で選択状態が変わる。
- [ ] 「ログ接頭辞」を変えると、ログの先頭が変わる。

## 5. 構成

```text
sample/
├── App.axaml / App.axaml.cs        アプリケーションの入口（テーマ）
├── Program.cs                      エントリポイント
├── Imaging/TestImageFactory.cs     テスト画像の生成
├── Views/MainWindow.cs             サンプルの画面（設定パネル・画像・ログ）
└── app.manifest                    DPI 認識と対応 OS の宣言
```

## 6. 使い方（初めての方向け）

1. テスト画像が表示されたら、画像の上をドラッグして選択矩形を作ります。
2. ルーペがポインターへ追従し、ルーペ画像上に選択矩形の破線が描かれます。
3. 「動作モード」を `Highlight` に切り替えて、ハイライト表示のみ（入力なし）になることを確かめます。
4. 「操作ラベルを表示」「情報ラベルを表示」を切り替えて、付加情報ラベルの表示を確かめます。
5. ログ レベルを `Debug` 以上にすると、モード変更と操作のログが下のログ領域へ出力されます。

## 7. ドキュメント

- コントロールの使い方 … [`../README.md`](../README.md)
- API リファレンス … [`../docs/SPEC_API.md`](../docs/SPEC_API.md)
- システム仕様書 … [`../docs/SPEC_System.md`](../docs/SPEC_System.md)
