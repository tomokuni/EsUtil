# EsUtil Desktop Automation

## 1. 概要

Loupeサンプルの実デスクトップ操作を、FlaUIとAppium 4 + WinCoreで検証するデスクトップE2Eです。FlaUIは既定の実デスクトップ UIUnitTest、AppiumはUnit/UIUnitTestで確認できない項目のフォールバックです。

## 2. 標準の実行

FlaUIを使う場合はNode.jsを必要としません。

```powershell
$env:ESUTIL_DESKTOP_FLAUI = "1"
dotnet test --project EsUtil/DesktopAutomation/uitests/EsUtil.DesktopAutomation.UiTests.csproj -c Debug --filter-method "*FlaUi*"
```

## 3. Appium 4 + WinCore

AppiumはUnitTest／UIUnitTestで確認できない項目だけを実行します。Node.jsを使うサーバーを別ターミナルで起動します。

```powershell
Set-Location EsUtil/DesktopAutomation/uitests
npm ci
npm run appium:serve
```

別ターミナルで実行します。

```powershell
$env:ESUTIL_DESKTOP_WINCORE = "1"
dotnet test --project EsUtil/DesktopAutomation/uitests/EsUtil.DesktopAutomation.UiTests.csproj -c Debug --filter-method "*Appium*"
```

## 4. テストまたは検証

FlaUIのテストはNode.jsを必要とせず、実デスクトップのWindowsセッションで実行します。Appium 4 + WinCoreはNode.jsサーバーを起動したときだけ実行します。

## 5. ドキュメント

- [`DesktopAutomation.Tests.cs`](uitests/DesktopAutomation.Tests.cs) — FlaUIとAppiumの実デスクトップテスト
- [`EsUtil.DesktopAutomation.UiTests.csproj`](uitests/EsUtil.DesktopAutomation.UiTests.csproj) — テストプロジェクト
- [`package.json`](uitests/package.json) — Appiumサーバーの依存と起動スクリプト

## 6. ライセンス

[MIT License](../../LICENSE)
