# EsUtil.Ui.AvaloniaUI.TextRecognition サンプルアプリケーション

文字認識コントロール（`TextRecognitionControl`）の動作確認用サンプルです。 サンプル共通の `SampleKit`（左: プロパティ設定 / 右上: 画像と重ね表示 / 右下: ログ）を使います。

## 1. 実行

```powershell
# 引数を省くと同封の sample-text.png を使う
dotnet run --project EsUtil.Ui.AvaloniaUI/TextRecognition/sample/EsUtil.Ui.AvaloniaUI.TextRecognition.Sample.csproj

# 画像を指定する
dotnet run --project EsUtil.Ui.AvaloniaUI/TextRecognition/sample/EsUtil.Ui.AvaloniaUI.TextRecognition.Sample.csproj -- <画像のパス>
```

## 2. 確認できること

- **文字認識**: 「文字認識」を押すと、画像の上の同じ位置に認識した文字が重なります（**画像の位置以外は覆いません**）。
- **文字の選択**: 文字の上をドラッグすると選んだ範囲が選択色で塗られ、ダブルクリックで語を選べます（「全選択」「選択解除」もあります）。
- **エンジン**: 「エンジン」で自動（OneOCR → RapidOCR → Windows の OCR の順に試す）と個別の指定を切り替えられます。 実際に使うエンジンは状態の表示で確かめられます。
- **外観**: 認識ハイライト色・テキスト色・枠線色・ハイライト余白・角丸・枠線の太さを変えられます（色は `ColorSelectorControl` で透明度を含め選べます）。
- **保存と読み込み**: 結果を `<画像名>.ocr.json` へ保存し、読み込みで再現できます。
- **取得**: 「1 行で取得」で 1 行に畳んだ文字列を確認できます。

## 3. 手動確認書

確認の項目と手順は [`uitests/SPEC_ManualTest.md`](../uitests/SPEC_ManualTest.md) が所有します。
