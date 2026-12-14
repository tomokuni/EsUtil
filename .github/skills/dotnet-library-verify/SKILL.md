---
name: dotnet-library-verify
description: ライブラリの変更を検証するときの順序（規約を読む → 1 コマンドを 1 回 → 不合格を所有者へ振り分け → 報告）。「検証して」「コミット前の確認」「ビルドが通らない」「テストが落ちる」「パッケージを確かめる」のときに使う。合否基準とオプションの規則は持たず、このリポジトリの検証規約を指す。
---

# 検証の順序（規則は持たない）

規則の所有者は `.github/standards/verification.md` と `.github/検証規約.md` である（汎用の原則 / EsUtil 固有のコマンド・合否・パッケージの検査）。 規則をここへ写さない。

## 手順

1. `.github/standards/verification.md` と `.github/検証規約.md` の合否基準・オプション・検証の順序を読む。
2. `git -c core.quotepath=false status --short` で変更を見る（未追跡の新規ファイルも対象）。
3. `pwsh -NoProfile -File .github/verify/verify.ps1` を 1 回実行する。 オプションは検証規約の表から選ぶ（**既定は引数なし**）。 変更の種類ごとの省略は規約が定めていないため、スキルでは決めない。
4. 不合格は下の表で所有者へ振り分け、所有者の節を読んで直す（検査を自分で組み直さない）。
5. 報告する。

## 不合格 → 所有者

| 不合格の項目 | 所有者 |
| --- | --- |
| ビルドの警告（CS / CA / IDE / BUILD / DEP） | `.github/ビルド設定規約.md` / `.github/依存関係.md` |
| 記述スタイル・型設計・コメント | `.github/コーディング規約.md`（汎用は `.github/standards/coding.md`） |
| 命名 | `.github/命名規約.md` |
| 層の帰属・層をまたぐ参照 | 構成文書（`README.md`）/ `.github/依存関係.md` |
| 文書（体裁・リンク・陳腐化・記載範囲） | `.github/ドキュメント規約.md`（汎用は `.github/standards/documentation.md`） |
| テストの欠落・命名・可視性 | `.github/テスト規約.md`（汎用は `.github/standards/testing.md`） |
| ログ定義（レベル・接頭辞・書式） | `.github/ログ規約.md` |
| 捕捉した例外の記録 | `.github/例外処理規約.md`（汎用は `.github/standards/exceptions.md`） |
| パッケージの中身・同封物 | `.github/検証規約.md` のパッケージの節 |
| 汎用規約のドリフト | `.github/standards/README.md` |

## 報告の形

- 実行したコマンド（付けたオプションを含む）。
- 合否（件数）と所要時間（スクリプトが出した内訳をそのまま示す）。
- **省略した検査**（付けた省略の一覧。 省略を合格として報告しない）。
- 不合格の項目と所有者。
