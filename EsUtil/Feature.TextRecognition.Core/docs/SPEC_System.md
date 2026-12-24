# EsUtil.Feature.TextRecognition.Core システム仕様書

文字認識（OCR）の UI 非依存の計算層と提示層の内部仕様です。

## 目次 <!-- omit from toc -->

- [1. システム概要](#1-システム概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
  - [3.1 依存方向](#31-依存方向)
  - [3.2 認識の流れ](#32-認識の流れ)
  - [3.3 重ね表示の流れ](#33-重ね表示の流れ)
- [4. コンポーネント構成](#4-コンポーネント構成)
- [5. 依存関係](#5-依存関係)
- [6. 例外処理ポリシー](#6-例外処理ポリシー)
- [7. テスト方針](#7-テスト方針)
- [8. 設計判断](#8-設計判断)

## 1. システム概要

**OS の呼び出し（何で認識するか）と、認識の手順・結果の扱い（どう組み立てるか）を分けています**。 OS の呼び出しは `EsUtil.Platform.Core` の `ITextRecognizer`（実装 `WinOcrTextRecognizer`）が持ち、本層は「言語の選択・縮小・行の文字列の組み立て・位置の写像・保存・描画計画」を持ちます。

本層は UI フレームワークの型を使いません。 4 つの UI は `TextRecognitionPresenter` が返す描画計画（DIP の矩形）を自前の描画 API で写すだけです。

## 2. 技術スタック

| 項目 | 内容 |
| --- | --- |
| 対象フレームワーク | `net10.0-windows10.0.17763.0` |
| 言語 | C# 14（.NET 10。 レコード・コレクション式） |
| OCR | `Windows.Media.Ocr`（`EsUtil.Platform.Core.Native.Win.WinOcrTextRecognizer`） |
| JSON | `System.Text.Json` のソース生成（Native AOT / トリミング対応） |
| ログ | `Microsoft.Extensions.Logging.Abstractions`（定義だけを持つ） |
| テスト | xUnit v3 + MTP（`tests/`） |
| Native AOT | `IsAotCompatible=true`（解析警告 0 件をビルドで検査） |

## 3. アーキテクチャ

### 3.1 依存方向

```mermaid
flowchart TB
    UI["利用側の UI<br/>（描画計画を写す）"]
    PRE["TextRecognitionPresenter / TextRecognitionAppearance<br/>（提示層）"]
    CORE["TextRecognitionCore<br/>＋ 言語選択・行の組み立て・位置の写像・JSON<br/>（コア）"]
    PLAT["EsUtil.Platform.Core<br/>ITextRecognizer / WinOcrTextRecognizer<br/>EsReadOnlyBitmap / EsRect"]
    UI --> PRE
    UI --> CORE
    PRE --> CORE
    CORE --> PLAT
    PRE --> PLAT
```

**コアから提示層への参照はありません**（`src/Core/` は `TextRecognitionPresenter` を参照しません）。 層の分離は名前空間とフォルダ（計算層は `src/Core/`、提示層の公開型は `src/` 直下）で維持します。

### 3.2 認識の流れ

```mermaid
sequenceDiagram
    participant H as 利用側
    participant C as TextRecognitionCore
    participant L as TextRecognitionLanguageSelection
    participant R as ITextRecognizer
    participant B as TextRecognitionDocumentBuilder

    H->>C: RecognizeAsync(image)
    C->>R: GetAvailability()
    C->>L: Select(languages, preferred)
    alt 言語が無い
        C-->>H: null（記録: Warning）
    else 言語がある
        opt 長辺が上限を超える
            C->>C: image.Resize(上限)（元画像は変更しない）
        end
        C->>R: RecognizeAsync(image, language)
        R-->>C: TextRecognitionResult（単語と位置）
        C->>B: Build(lines, 倍率, 元画像の寸法)
        B-->>C: 行の文字列と元画像ピクセルの位置
        C-->>H: TextRecognitionDocument（記録: Debug）
    end
```

### 3.3 重ね表示の流れ

```mermaid
sequenceDiagram
    participant H as 利用側の UI
    participant P as TextRecognitionPresenter

    H->>P: ResolveDrawPlan(document, imageDisplayRect)
    P->>P: 行の外接矩形を表示座標へ写す（余白は元画像ピクセル）
    P->>P: 表示矩形の内側へ収める
    P->>P: 行の高さから元文字の大きさを決め、ハイライトへ収まらない場合だけ縮小する
    P->>P: 選択の範囲を行ごとの矩形へ分解する（TextRecognitionTextMap）
    P-->>H: TextRecognitionDrawPlan（Lines / SelectionRects / BorderThickness）
```

## 4. コンポーネント構成

| 型 | 層 | 内容 |
| --- | --- | --- |
| `TextRecognitionCore` | コア（公開面） | 認識・保存・読み込み・書式の窓口。 言語の選択と縮小の手順を持つ（エンジンの生成は `ITextRecognizerFactory` の実装が行う）。 |
| `OcrEngineChain` / `OcrEngineAttempt`（内部） / `OcrEngineAttemptOutcome` | エンジン実装 / コア契約 | 複数のエンジンを優先順に試し、試行の結果を残す。 |
| `TextRecognitionDocument` / `TextRecognitionDocumentLine` | コア（公開面） | 結果と行（文字列・位置・単語）。 |
| `TextRecognitionJson`（内部） | コア（`src/Core/Internal/`） | `<画像名>.ocr.json` の書式とパス。 |
| `TextRecognitionOptions` | コア（公開面） | 優先する言語と前処理の調整値。 |
| `TextRecognitionLanguageSelection` | コア（`src/Core/Language/`） | 優先タグから使う言語を選ぶ。 |
| `TextRecognitionDocumentBuilder` | コア（`src/Core/Text/`） | 位置の写像と行の組み立て。 |
| `OcrImagePreparation` / `OcrImageScaler` / `OcrPreparedImage` | コア（`src/Core/Imaging/`） | 小さい文字のための拡大・縮小・余白の計算と画像の生成（PowerToys と同じ方針）。 |
| `OcrTextFormatter` | コア（`src/Core/Formatting/`） | 言語ごとの行の組み立て・1 行・表（TSV）。 |
| `TextRecognitionJsonContext` | コア（`src/Core/Internal/`） | JSON のソース生成コンテキスト。 |
| `TextRecognitionPresenter` / `TextRecognitionDrawPlan` / `TextRecognitionDrawLine` / `TextRecognitionAppearance` | 提示層（公開面） | 結果・選択・表示矩形・実測を持ち、描画計画（行ごとの文字と大きさ・選択の矩形を含む）と外観を解決する。 |
| `ITextRecognizerFactory` | コア（公開面） | エンジンを選び、生成する手段の契約（実装は `EsUtil.Feature.TextRecognition.Engines` またはホスト）。 |
| `TextRecognitionTextMap` / `TextRecognitionTextRange` / `TextRecognitionTextPosition` | 提示層（公開面） | 文字ごとの位置と選択（押した位置・語・範囲の文字列）。 |
| `TextRecognitionLogMessage` | ログ（`src/Logging/`） | 認識・保存・読み込み・エンジンの試行のログ定義。 |

**画像の位置以外を覆わない理由**: 全面を半透明のマスクで覆うと画像が灰色になり、元の画像を確かめられません。 重ねるのは行の下地と文字だけにします。

## 5. 依存関係

- 参照してよいプロジェクトは `EsUtil.Platform.Core` だけです（[`.github/依存関係.md`](../../../.github/依存関係.md) §3・§5）。
- **エンジンの実装（OneOCR / RapidOCR）は参照しません**（生成は `ITextRecognizerFactory` の実装が行い、実装は `EsUtil.Feature.TextRecognition.Engines` が持ちます）。 Windows の OCR だけを使う利用者へ ONNX Runtime を配布しないためです。
- 本層から UI 層・利用側のアプリへは参照しません。
- `Windows.Media.Ocr` を使うのは `EsUtil.Platform.Core` だけです（本層は `ITextRecognizer` の抽象だけを参照します）。

## 6. 例外処理ポリシー

- **回復できる失敗は値で返します**（言語が無い・結果が得られない → `null`。 取れなかった理由はログ）。
- **取り消しは呼び出し側へ伝えます**（`OperationCanceledException` を再スロー）。
- **保存の失敗は記録して再スローします**（保存の可否はアプリが利用者へ伝える）。
- 文字列・結果の読み込みは、壊れたファイルでも例外を投げず `false` を返します（記録は Warning）。
- 共通方針は [`.github/例外処理規約.md`](../../../.github/例外処理規約.md) に従います。

## 7. テスト方針

- **純粋な計算はすべて単体テストで固定します**（言語の選択・行の組み立て・位置の写像・エンジンの試行の順序・描画計画・JSON の往復）。
- **OS の OCR を呼ぶ確認は `EsUtil.Platform.Core` のテストが行います**（言語が無い環境は `Assert.SkipUnless` で読み飛ばす）。
- 実画面の認識（日本語・英数字の精度）は手動で確認します（OS の言語に依存するため、単体テストでは固定できません）。

## 8. 設計判断

- **OS の OCR を採用する**: 追加のモデル・ネイティブ DLL が無く、完全にローカルで動き、Native AOT の配布物でも動くためです。
- **行の文字列を本層が組み立てる**: OS の `OcrResult.Text` は日本語を空白で連結するためです（そのままでは「文 字 認 識」になる）。
- **マスクを矩形の一覧にする**: 穴あきの図形（偶数・奇数規則の塗り）は UI ごとに API が異なるためです。 矩形の一覧なら 4 つの UI が同じ見た目になります。
- **結果を JSON に残す**: 画像を開き直したときに表示を再現でき、認識結果を他の処理から参照できるようにするためです。 形式は本層が単一所有します。
- **位置を元画像ピクセルで持つ**: 表示倍率に依存せず、後から別の倍率で開いても位置が変わりません。
