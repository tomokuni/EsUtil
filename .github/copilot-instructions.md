# EsUtil の作業指示（Copilot 用）

本リポジトリの規約は**主題ごとに 1 文書**へ分けている。 本ドキュメントは**索引**であり、規則を重複して記載しない（規則の所有者は各文書である）。

## 1. リポジトリ固有の前提

- 本リポジトリは **UI 非依存の共通基盤と再利用可能な UI コントロールのライブラリ**である（実行ファイルを持たない）。
- 本体プロジェクトは **NuGet パッケージ**として出力し、**リリース時に nuget.org へ公開する**（**公開済み**。 利用側は `PackageReference` で参照する）。 リポジトリ内の相互参照は `ProjectReference` であり、パッケージの作成と公開の手順は [`../buildScript/pack.ps1`](../buildScript/pack.ps1) が単一所有する。
- 利用側（アプリ）は**プロジェクト参照**でも**パッケージ参照**でも参照できる。 プロジェクト参照のパスは `..\EsUtil\EsUtil\<プロジェクト>\src\<プロジェクト>.csproj`（UI 層は `..\EsUtil\EsUtil.Feature\<機能>\<UI>\src\<プロジェクト>.csproj`）。

## 2. 規約の一覧（主題ごとの所有者）

**汎用の規則（複数のリポジトリで同じ内容を使う規範）は `.github/standards/` が所有者であり、正本は本リポジトリである**（他リポジトリへは `.github/verify/syncStandards.ps1 -Target` で配る。 規則は [`standards/README.md`](standards/README.md)）。 次の表の各文書は、**汎用部分を `standards/` へ委ね、このリポジトリ固有の差分だけを持つ**。

| 主題 | 所有者 |
| --- | --- |
| コーディング（設計原則・記述スタイル・型設計・性能・非同期/UI・コメント・文章作法） | 汎用: [`standards/coding.md`](standards/coding.md) / 固有: [`コーディング規約.md`](コーディング規約.md) |
| 命名（名前空間・フォルダ・ファイル・型・メンバー・ログ名・テスト名・用語） | 汎用: [`standards/naming.md`](standards/naming.md) / 固有: [`命名規約.md`](命名規約.md) |
| テスト（xUnit v3 の 4 系・Microsoft Testing Platform・構造・網羅・ヘルパー・実行） | 汎用: [`standards/testing.md`](standards/testing.md) / 固有: [`テスト規約.md`](テスト規約.md) |
| ログ（レベル・接頭辞・所有者・書式・定義） | 汎用: [`standards/logging.md`](standards/logging.md) / 固有: [`ログ規約.md`](ログ規約.md) |
| ドキュメント（README / SPEC_API / SPEC_System の役割・配置・更新・記載範囲） | 汎用: [`standards/documentation.md`](standards/documentation.md) / 固有: [`ドキュメント規約.md`](ドキュメント規約.md) |
| 依存関係（パッケージ参照の許可範囲・層構造） | [`依存関係.md`](依存関係.md) |
| ビルド設定（MSBuild プロパティ・TFM・パッケージ出力） | 汎用: [`standards/build.md`](standards/build.md) / 固有: [`ビルド設定規約.md`](ビルド設定規約.md) |
| 例外処理（送出・捕捉・翻訳） | 汎用: [`standards/exceptions.md`](standards/exceptions.md) / 固有: [`例外処理規約.md`](例外処理規約.md) |
| コミット（メッセージ・ブランチ・タグ・版の上げ方） | 汎用: [`standards/commits.md`](standards/commits.md) / 固有: [`コミット規約.md`](コミット規約.md) |
| リファクタリングの指針（よくある指摘） | 汎用: [`standards/refactoring.md`](standards/refactoring.md) / 固有: [`リファクタリング指針.md`](リファクタリング指針.md) |
| 検証（ビルド・テスト・走査の手順と合否基準） | 汎用: [`standards/verification.md`](standards/verification.md) / 固有: [`検証規約.md`](検証規約.md) |
| リリース（公開・タグ・配布物・失敗時の復旧） | 汎用: [`standards/release.md`](standards/release.md) / 固有: [`リリース規約.md`](リリース規約.md) |
| 開発の進め方（前提・ビルド・変更の種類ごとの手順） | [`開発手順.md`](開発手順.md) |
| 層の帰属（Core / Presenter / UI のどれに置くか） | [`../EsUtil/README.md`](../EsUtil/README.md) |

**スキル（手順だけを持つ。 規則は上表が持つ）**: `.github/skills/dotnet-library-add-control` / `.github/skills/dotnet-library-layer-placement` / `.github/skills/dotnet-library-verify` / `.github/skills/dotnet-library-code-review`。

## 3. GitHub Copilot の動作に関する指示

- 回答は日本語で行う。
- GitHub 操作の許可範囲は [`コミット規約.md`](コミット規約.md) と [`リリース規約.md`](リリース規約.md) が所有する。
- ファイルや出力を生成・編集する場合、文字コードは UTF-8（BOM なし）を使う。
- C# / .NET の専門家の視点で回答する。
- **提案が複数ある場合は、おすすめ順で並べて提示する**。
- **作業の前に、対象の規約（上表）を読む**。 規約と実装が食い違う場合は、**規約を先に更新してから**実装を直す。
- **実測してから書く**（推測でドキュメント・規約を書かない）。
- **検証は `pwsh -NoProfile -File .github/verify/verify.ps1` を 1 回実行する**（合否基準は [`検証規約.md`](検証規約.md) が所有する。 手順を手作業で書き起こさない）。
- **UI 操作テスト（`uitests/`）は既定では実行しない**（UI を変更したとき・指示されたときだけ `pwsh -NoProfile -File .github/verify/verify.ps1 -UiTests` で実行する。 [`検証規約.md`](検証規約.md) §4）。
- **手動確認書（`uitests/SPEC_ManualTest.md`）の実施は AI モデルを基本とする**（画面キャプチャとキー・ポインターの自動入力で実施し、AI では実施できない項目だけ人が実施する場合がある。 規則の所有者は [`.github/standards/documentation.md`](standards/documentation.md) §12）。
- **パッケージへ影響する変更のあとは `pwsh -NoProfile -File .github/verify/verifyPackaging.ps1` を実行する**（パッケージ参照だけで復元・ビルド・起動できるかを確かめる。 合否基準は [`検証規約.md`](検証規約.md) §9）。 通常のビルドは `ProjectReference` のため pack は不要である（未公開の版を利用側のアプリで試すときだけ `pack.ps1` を使う。 判定だけ見るときは `-WhatIf`）。
- **リリースできる状態に整えるときは、版の確定と `CHANGELOG.md` の更新だけでなく、各ドキュメントとコード中のドキュメント コメント・コード コメントが陳腐化していないかを AI にてチェックする**（[`リリース規約.md`](リリース規約.md) §1。 ドキュメントの直し方は [`ドキュメント規約.md`](ドキュメント規約.md)、コメントの直し方は [`コーディング規約.md`](コーディング規約.md)）。
- **GitHub の Pull Request レビューには `MAI Code 2 Flash` を指定する**（[`リファクタリング指針.md`](リファクタリング指針.md) §3。 レビュー用のエージェント定義はリポジトリへ置かない）。
- **PR レビューとローカル差分レビューには同じ観点を使う**（`.github/skills/dotnet-library-code-review/SKILL.md`。 GitHub の PR レビューは head ブランチのリポジトリ指示とスキルを読み、ローカルレビューは作業ツリーの差分へ同じ指示と規約を適用する）。
- **レビューは差分だけを対象にする**（変更のない既存コードへ指摘しない。 High / Medium / Low の重大度、影響、ファイルと行、最小の修正案を示す）。
- **指摘は再現可能な不具合に限定する**（推測、好み、経緯、修正前の形、微細なスタイルだけの指摘はしない。 指摘できる根拠がない項目は「未確認」とする）。
- **レビュー後の報告は指摘と未確認だけを持つ**（指摘なしの場合は「指摘なし」とする。 テストや検証を省略した場合は省略箇所を明示する）。

## 4. このリポジトリ固有の事実

**本節は「このリポジトリの事実（〜である）」だけを持つ**。 規範（〜する）は各規約が所有する（分担は [`ドキュメント規約.md`](ドキュメント規約.md) が定める）。

### 4.1 構成

| 区分 | プロジェクト |
| --- | --- |
| 共通基盤 | `EsUtil.Platform.Core` |
| 共通基盤（Windows 専用） | `EsUtil.Platform.Windows` |
| ルーペ（コア + 提示層 / UI） | `EsUtil.Feature.Loupe.Core`（1 プロジェクト。 公開面は `src/` 直下、層の内部は `EsUtil.Feature/Loupe/Core/src/Core` / `EsUtil.Feature/Loupe/Core/src/Presenter`）/ `EsUtil.Feature.Loupe.<UI>` |
| マーキー（コア + 提示層 / UI） | `EsUtil.Feature.Marquee.Core`（1 プロジェクト。 公開面は `src/` 直下、層の内部は `EsUtil.Feature/Marquee/Core/src/Core` / `EsUtil.Feature/Marquee/Core/src/Presenter`）/ `EsUtil.Feature.Marquee.<UI>` |
| サムネイル一覧（コア + 提示層 / UI） | `EsUtil.Feature.Thumbnail.Core`（1 プロジェクト。 公開面は `src/` 直下、層の内部は `EsUtil.Feature/Thumbnail/Core/src/Core` / `EsUtil.Feature/Thumbnail/Core/src/Presenter`）/ `EsUtil.Feature.Thumbnail.<UI>` |
| ズームビュー（コア / UI） | `EsUtil.Feature.ZoomView.Core`（1 プロジェクト。 公開面は `src/` 直下。 状態管理・遷移計算・外観）/ `EsUtil.Feature.ZoomView.<UI>` |
| 領域選択の複合コントロール（ドラッグ選択 + ハイライト表示。 コア / UI） | `EsUtil.Feature.AreaSelector.Core`（1 プロジェクト。 公開面は `src/` 直下。 設定・状態・破線の幾何・付加情報ラベルの配置）/ `EsUtil.Feature.AreaSelector.<UI>` |
| 画像表示と領域選択の複合コントロール（ズームビュー + 領域選択の薄い複合。 コア / UI） | `EsUtil.Feature.CropView.Core`（1 プロジェクト。 公開面は `src/` 直下。 設定・状態・内包する領域選択コントロールへの値の解決）/ `EsUtil.Feature.CropView.<UI>` |
| 注釈（コア + 提示層 / UI） | `EsUtil.Feature.Annotation.Core`（1 プロジェクト。 公開面は `src/` 直下、層の内部は `EsUtil.Feature/Annotation/Core/src/Core` / `EsUtil.Feature/Annotation/Core/src/Presenter`）/ `EsUtil.Feature.Annotation.<UI>` |
| 色選択（コア + 提示層 / UI） | `EsUtil.Feature.ColorSelector.Core`（1 プロジェクト。 公開面は `src/` 直下、層の内部は `EsUtil.Feature/ColorSelector/Core/src/Core` / `EsUtil.Feature/ColorSelector/Core/src/Presenter`。 一覧のタブ構成・表示テキスト・適用計画・レイアウト計算）/ `EsUtil.Feature.ColorSelector.<UI>`（AvaloniaUI / MewUI / WinUI3） |
| 複数列の配置（計算のみ） | `EsUtil.Feature.ColumnPacking.Core` |
| 複数列の配置（Avalonia UI / MewUI / WinUI 3 のパネル） | `EsUtil.Feature.ColumnPacking.<UI>`（計算は `EsUtil.Feature.ColumnPacking.Core`） |
| 全角・半角・かなの変換 | `EsUtil.Feature.ZenHan.Core` |
| 文字認識（OCR。 OneOCR と RapidOCR と Windows の OCR） | `EsUtil.Platform.Core`（`Ocr.IOcrEngine` / `Ocr.OcrAvailabilityCache` / `Native.Win.WinOcrTextRecognizer`）/ `EsUtil.Feature.TextRecognition.Core`（計算層 + 提示層。 `OcrEngineChain` が順に試す）/ `EsUtil.Feature.TextRecognition.OneOcr`（Snipping Tool の `oneocr.dll` の実装）/ `EsUtil.Feature.TextRecognition.RapidOcr`（ONNX Runtime の実装。 モデルと DLL は要求されたときに取得する）/ `EsUtil.Feature.TextRecognition.<UI>`（結果の重ね表示。 描画計画を写し、文字の実寸を `ITextRecognitionTextMeasurer` として測る） |

- **`<UI>` は `AvaloniaUI` / `MewUI` / `WinUI3` / `WinForms`** である（UI 層は UI ごとのソリューションへ分かれる）。
- **ソリューションは 5 本**（`EsUtil/EsUtil.slnx` と `EsUtil.Ui.<UI>/EsUtil.Ui.<UI>.slnx`）。 `.slnx` は各ソリューション フォルダーの直下に置く。

**層の帰属（Core / Presenter / UI のどれに置くか）・名前空間とフォルダの関係は [`../EsUtil/README.md`](../EsUtil/README.md) と [`命名規約.md`](命名規約.md) が所有する**（本節は要約しない）。

| 知りたいこと | 所有者 |
| --- | --- |
| プロジェクト間の参照の許可 | [`依存関係.md`](依存関係.md) |
| 名前空間・フォルダ・アセンブリ名の対応 | [`命名規約.md`](命名規約.md) |
| ログの接頭辞 | [`ログ規約.md`](ログ規約.md) |
| 対象フレームワークの割り当て | [`ビルド設定規約.md`](ビルド設定規約.md) §5 |

### 4.2 事実

- **本体プロジェクトは同一リポジトリのプロジェクトを `ProjectReference` で参照する**（ビルドの `DEP0001`〜`DEP0007` が参照の向きを強制する）。 **Core と Presenter は 1 つの機能アセンブリ（`EsUtil.Feature.<機能>.Core`）に置き、公開面は `src/` 直下に置き、層の内部は `src/Core/` / `src/Presenter/` のフォルダと名前空間で分ける**（`verify.ps1` がコアから提示層への参照を検査する）。 テスト・サンプルも同じ形で参照する。 パッケージ参照（`PackageReference`）を使うのは本リポジトリの外の利用者だけである。
- **パッケージは `.nupkg/` へ出力し、リポジトリへコミットしない**（`.gitignore` が無視する）。 ローカル フィードは**未公開の版を試すためだけ**に使い、クローン直後の pack は不要である。
- **ローカル識別子の記録（`buildScript/local-versions.json`）はコミットする**（グループごとの `local.<n>` とソースの指紋を持つ。 `pack.ps1` が書く）。
- **バージョンはすべてのパッケージで 1 つ**。 値は `Directory.Build.props` の **`VersionPrefix` 1 行**が単一所有する。 `pack.ps1` が付けるのは**ローカル フィード専用の `VersionSuffix=local.<n>`** だけである（規則は [`ビルド設定規約.md`](ビルド設定規約.md) §4）。
- **文字コードは UTF-8（BOM なし）**で統一する（[`.editorconfig`](../.editorconfig) の `charset = utf-8`）。
- **作業ツリーの改行コードは CRLF**（[`.editorconfig`](../.editorconfig) の `end_of_line = crlf`。 リポジトリのブロブは [`.gitattributes`](../.gitattributes) が LF へ正規化する）。
- **生成した XML ドキュメントはパッケージへ同封する**（`CopyDocumentationFileToOutputDirectory` を `false` にすると `pack.ps1` が NU5026 で失敗する。 実測）。
- **`EsUtil.Feature.*.*` は利用側のプラットフォーム層を参照しない**。 変換・描画ヘルパーは同一 UI のプラットフォーム アダプター（`EsUtil.Platform.<UI>`）を参照し、アダプターに無い UI 固有の補助だけを各プロジェクトの `Internal/` へ `internal` でコピーして複製元を 1 行のコメントへ残す（[`依存関係.md`](依存関係.md) §4.1）。
- **CI は 5 ソリューションの検証を paths フィルタで回す**（`.github/workflows/build.yml`。 変更のあったソリューションだけを実行し、共通基盤を変えたときは全部を実行する）。 **実行契機は `main` 向け Pull Request だけ**である（push では実行しない。 理由と一覧は [`リリース規約.md`](リリース規約.md)）。
- **本リポジトリは利用側のデスクトップ アプリから使われる**。
