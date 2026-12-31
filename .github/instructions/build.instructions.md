---
applyTo: "**/*.csproj,**/*.props,**/*.targets,**/global.json,**/Directory.Packages.props,**/NuGet.config,**/.editorconfig,**/packages.lock.json,**/*.slnx,**/*.yml,**/*.yaml,**/*.ps1,.github/release-config.json,.config/dotnet-tools.json"
---

# ビルドと配布レビュー指示

- `Directory.Build.props` / `Directory.Packages.props` / `global.json`へ設定を重複せず、単一所有の位置を確認する。
- 対象フレームワークは `net10.0-windows10.0.17763.0`である。
- パッケージの変更があれば `packages.lock.json` と `verifyPackaging.ps1`の影響を確認する。
- EsUtil 内の同じリポジトリの参照は `ProjectReference`にする。第三者依存は `Directory.Packages.props`の版、`packages.lock.json`、nuspecの依存範囲を確認する。公開面へ影響する実行時依存は下限レンジへでき、ビルド専用・テスト専用・サンプル専用の依存は完全一致とする。
- ワークフローは公開しないジョブと承認したジョブを分ける。
- ビルド警告0件、テスト失敗0件、ドキュメント0件、パッケージ同封物の不足0件を確認する。
