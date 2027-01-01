<#
.SYNOPSIS
リポジトリの検証をすべて実行し、合否を要約する。

.DESCRIPTION
`.github/検証規約.md` が定める検証を順に実行し、各項目の合否と件数を表示する（不合格があれば終了コード 1）。
Copilot・CI・開発者が同じ手順を 1 コマンドで再現できるようにする（手作業の再実装をなくす）。

.PARAMETER Solution
対象のソリューション ファイル（既定: `.github/release-config.json` の `solutions`。 5 本すべて）。

.PARAMETER Configuration
ビルド構成（既定: Debug）。 CI は Release を渡す。

.PARAMETER Fix
自動修正できる項目を修正する（markdownlint --fix / dotnet format）。

.PARAMETER SkipTests
テストの実行を省略する（ビルドだけを素早く確かめるとき）。

.PARAMETER SkipBuild
ビルドを省略し、直前にビルドした出力を使う（文書だけを直したときの往復を短くする）。
テストは `--no-build` で実行するため、**一度もビルドしていないと失敗する**（先にビルドを 1 回実行する）。

.PARAMETER SkipFormat
コード スタイルの検査（`dotnet format`。 既定では省略する）を省略したものとして扱う。

.PARAMETER FullFormat
dotnet format による検査（警告以上のコード スタイル。 規則を足したときの確認用）を実行する（既定では省略し、ビルドと走査で代替する）。

.PARAMETER SkipPackage
NuGet の健全性（既知の脆弱性。 推移的依存を含む）の検査を省略する（ネットワークを使いたくないとき）。

.PARAMETER SkipRepoChecks
ソリューションに依存しないリポジトリ全体の検査（ビルド設定・パッケージの版・lock・アナライザー設定・
ログの有効判定・AOT の制約・Dependabot・層の参照・実行ファイルのアーキテクチャ）を省略する。
**CI の matrix はすべてのジョブで同じ検査を 5 回走らせないよう本スイッチを付け、`repo` ジョブが 1 回だけ実行する**。

.PARAMETER SkipPackaging
パッケージング（nuget の正しさ。 pack とパッケージ参照での復元・ビルド・起動）の検査を省略する。

.PARAMETER Coverage
テスト時にカバレッジを取得し、対象ファイルごとの被覆率を集計する（テスト規約の「カバレッジ 100% を目指す」の数値確認用）。

.PARAMETER FullBuild
`--no-incremental` を付けて**全プロジェクトを必ず作り直す**（既定は付けない）。
既定で付けない理由: MSBuild の最新性チェックは`.editorconfig` / `Directory.Build.props` / 参照の変更も入力に含むため
、CI の新規チェックアウト（`obj` が空）では
`--no-incremental` と結果が同じで、無駄に時間を使うだけだった。
**キャッシュを疑うときだけ**付ける。

.PARAMETER SkipDocs
文書とコードの走査（ビルド・テストと重ねて実行する独立した検査）を省略する。
**CI が走査を別のジョブへ分けたときに使う**（同じ走査を 2 回走らせないため）。 省略した検査は合否に含めない。

.PARAMETER NoRestore
`--no-restore` を付ける（呼び出し側が復元済みのとき。 CI は復元を別ステップで行う）。

.EXAMPLE
pwsh -NoProfile -File .github/verify/verify.ps1
.EXAMPLE
pwsh -NoProfile -File .github/verify/verify.ps1 -Fix
.EXAMPLE
pwsh -NoProfile -File .github/verify/verify.ps1 -Configuration Release -Solution EsUtil.slnx -NoRestore
#>
[CmdletBinding()]
param(
    # 既定は release-config.json の solutions（リポジトリごとに違うため、本文には書かない）
    [string[]]$Solution = @(),
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Debug',
    [switch]$Fix,
    [switch]$SkipBuild,
    [switch]$SkipTests,
    # UI 操作テスト（uitests/。 Category=UI）だけを実行する（既定では実行しない。 .github/検証規約.md §4）
    [switch]$UiTests,
    [switch]$SkipFormat,
    [switch]$FullFormat,
    [switch]$SkipPackage,
    [switch]$SkipPackaging,
    [switch]$SkipRepoChecks,
    [switch]$Coverage,
    [switch]$SkipDocs,
    [switch]$FullBuild,
    [switch]$NoRestore
)

$ErrorActionPreference = 'Stop'
$enc = [Text.UTF8Encoding]::new($false)
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path

# MSBuild のノードを残さない（残したノードは obj/bin のファイルを 15 分開いたままにし、
# 次のビルドが MSB3026 / CS2012（別のプロセスが使用中）で落ちる。
# 共有コンパイル（VBCSCompiler）は切らない（コールド ビルドが 6 倍遅くなる。 同上）。
# 規則は .github/検証規約.md §14。
$env:MSBUILDDISABLENODEREUSE = '1'
Set-Location $repoRoot

. (Join-Path $PSScriptRoot 'VerifyCommon.ps1')

# 同じソース（隣のリポジトリを含む）を 2 つのプロセスが同時にビルドしないよう、ビルドを直列化する。
# 取得は VerifyCommon.ps1 の Enter-BuildLock（名前は固定。 リポジトリをまたいで同じ鍵になる）。 解放は要約の直前で行う。
$buildLock = Enter-BuildLock

# 対象のソリューション ファイルは release-config.json が単一所有する（CI は検証するソリューションを渡す）
$repoConfig = Get-RepoConfig $repoRoot
if (-not $Solution -or $Solution.Count -eq 0) { $Solution = @($repoConfig.solutions) }
if ($Solution.Count -eq 0) { throw '.github/release-config.json の solutions が空です' }

# 各節の所要時間を記録する（どこに時間を使っているかを出力に残し、最適化を推測でやらないため）。
$scriptClock = [Diagnostics.Stopwatch]::StartNew()
$sectionClock = [Diagnostics.Stopwatch]::StartNew()
$sectionTimings = [System.Collections.Generic.List[string]]::new()
function Add-SectionTiming([string]$Name) {
    $sectionTimings.Add(("{0} {1:N1} 秒" -f $Name, $sectionClock.Elapsed.TotalSeconds))
    $sectionClock.Restart()
}

# `dotnet` を実行し、**出力と終了コード**を返す。 出力の文字列だけを見ると、CLI 自体の異常終了
# （引数の誤り・復元の失敗など、警告の形で出ないもの）を「警告 0 件」と読み替えてしまうため、
# 呼び出し側は終了コードも合否へ含める。
# 出力の復号は Invoke-NativeText（VerifyCommon.ps1）が所有する（`& dotnet` は環境によっては
# 日本語の出力を文字化けさせ、テストの件数を読めなくする）。
function Invoke-DotNet([string[]]$Arguments) {
    $result = Invoke-NativeText 'dotnet' $Arguments
    return [pscustomobject]@{ Text = $result.Text + $result.ErrorText; ExitCode = $result.ExitCode }
}

# 文書とコードの走査（5〜10 節）は .github/verify/verifyDocs.ps1 が所有する。
# 走査は 1 ファイルずつ読む独立した作業であり、ビルド・テストと重ねられる。
# **先に起動してからビルドへ進む**（起動が遅れると重ならない）。
# 自動修正（-Fix）のときは直列にする（修正と判定の順序が決まっているため。 重ねない）。
function Start-DocsVerification {
    $base = Join-Path ([IO.Path]::GetTempPath()) ("se_verify_docs_" + [Guid]::NewGuid().ToString('N'))
    $arguments = @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'verifyDocs.ps1'))
    if ($Fix) { $arguments += '-Fix' }

    # 実行中の PowerShell 自身を使う（`pwsh` の解決に依存しない）
    $pwsh = (Get-Process -Id $PID).Path
    $process = Start-Process -FilePath $pwsh -ArgumentList $arguments -WorkingDirectory $repoRoot -NoNewWindow -PassThru `
        -RedirectStandardOutput ($base + '.out') -RedirectStandardError ($base + '.err')
    return [pscustomobject]@{ Process = $process; OutFile = $base + '.out'; ErrFile = $base + '.err' }
}

# 走査の子プロセスと一時ファイルの後始末をする（回収済みなら何もしない。 二重に呼んでも安全）。
function Stop-DocsVerification($Background) {
    if ($null -eq $Background) {
        return
    }

    if (-not $Background.Process.HasExited) {
        $Background.Process.Kill()
        $Background.Process.WaitForExit()
    }

    foreach ($file in @($Background.OutFile, $Background.ErrFile)) {
        Remove-Item -LiteralPath $file -Force -ErrorAction SilentlyContinue
    }
}

# 走査の出力をそのまま出し、合否を取り込む。 完走の印（##DOCS-DONE）が無ければ不合格にする
# （走査の失敗を「違反 0 件」と読み替えないため）。
function Receive-DocsVerification($Background) {
    $Background.Process.WaitForExit()
    $lines = [System.Collections.Generic.List[string]]::new()
    foreach ($file in @($Background.OutFile, $Background.ErrFile)) {
        if (Test-Path -LiteralPath $file) { $lines.AddRange([IO.File]::ReadAllLines($file, $enc)) }
        Remove-Item -LiteralPath $file -Force -ErrorAction SilentlyContinue
    }

    $completed = $false
    foreach ($line in $lines) {
        if ($line -match '^##DOCS-DONE\s+(\d+)\s+(\d+)$') { $completed = $true; continue }
        Write-Output $line
        $m = [regex]::Match($line, '^(OK|FAIL|INFO)\s+([^\t]+)\t(.*)$')
        if (-not $m.Success) { continue }
        $mark = $m.Groups[1].Value
        $script:Results.Add([pscustomobject]@{
                Name   = $m.Groups[2].Value
                Ok     = ($mark -ne 'FAIL')
                Kind   = if ($mark -eq 'INFO') { 'Info' } else { 'Check' }
                Detail = $m.Groups[3].Value
            })
    }

    if (-not $completed) {
        Add-Result '文書とコードの走査' $false '走査を完了できなかった（.github/verify/verifyDocs.ps1 の起動または実行に失敗した）'
    }
}
# ネットワーク照会や MSBuild の評価は待ち時間が長いため、
# 背景へ投入して他の検査と重ねる。 `Start-Job`（PowerShell をもう 1 つ立ち上げる）より軽く、出力は一時ファイルへ書き出す。
function Start-BackgroundDotNet([string[]]$Arguments) {
    $base = Join-Path ([IO.Path]::GetTempPath()) ("se_verify_" + [Guid]::NewGuid().ToString('N'))
    $process = Start-Process -FilePath 'dotnet' -ArgumentList $Arguments -WorkingDirectory $repoRoot -NoNewWindow -PassThru `
        -RedirectStandardOutput ($base + '.out') -RedirectStandardError ($base + '.err')
    return [pscustomobject]@{ Process = $process; OutFile = $base + '.out'; ErrFile = $base + '.err' }
}

# 背景実行の完了を待ち、出力（標準出力 + 標準エラー）と終了コードを返す（一時ファイルは消す）
function Receive-BackgroundDotNet($Background) {
    $Background.Process.WaitForExit()
    $text = ''
    foreach ($file in @($Background.OutFile, $Background.ErrFile)) {
        if (Test-Path -LiteralPath $file) { $text += [IO.File]::ReadAllText($file, $enc) }
        Remove-Item -LiteralPath $file -Force -ErrorAction SilentlyContinue
    }
    return [pscustomobject]@{ Text = $text; ExitCode = $Background.Process.ExitCode }
}

# 設定に応じた共通引数（復元の有無は呼び出し側が決める）
$restoreArgs = if ($NoRestore) { @('--no-restore') } else { @() }

# 文書とコードの走査をここで起動する（ビルド・テストと重ねるため、結果を出す位置より先に始める）。
# -Fix のときは直列にする（修正と判定の順序が決まっているため）ので、ここでは起動しない。
$docsBackground = if ($Fix -or $SkipDocs) { $null } else { Start-DocsVerification }

# 途中で例外が出ても走査の子プロセスと一時ファイルを残さない（`break` で例外はそのまま伝える）。
trap {
    Stop-DocsVerification $docsBackground
    break
}

# ============================================================
# 1. ビルド（0 エラー / 0 警告。 IDE0005・書式・アナライザー・ドキュメントコメントを同時に検証する）
# ============================================================
if (-not $SkipBuild) {
    Write-Output '== 1. ビルド =='
    # 警告のエラー化は Directory.Build.props の TreatWarningsAsErrors が単一所有する（-warnaserror は付けない）。
    # これで素の `dotnet build` でも規約違反が終了コードに出る（スクリプトの引数に依存しない）。
    # ソリューションは複数ある（機能アセンブリと UI 層を分けている。 規則は .github/ビルド設定規約.md §1）。
    $buildWarnings = 0
    $buildErrors = 0
    $buildExit = 0
    $buildDetails = [System.Collections.Generic.List[string]]::new()
    $retriedBuild = $false
    foreach ($sln in $Solution) {
        # 既定は増分ビルド（最新性チェックは .editorconfig / Directory.Build.props / 参照も入力に含む）。
        # 全プロジェクトを作り直すのは -FullBuild のときだけ（規則は .github/検証規約.md §3）。
        $buildArgs = @('build', $sln, '-c', $Configuration, '-tl:off', '-v:q', '-p:EsUtilVersionCheck=false')
        if ($FullBuild) { $buildArgs += '--no-incremental' }
        # lock どおりに復元する（packages.lock.json と Directory.Packages.props が食い違えば NU1004 で失敗する）。
        # 復元を省略した場合（-NoRestore）も、呼び出し側が同じ指定で復元済みであることを前提にする。
        $buildArgs += '-p:RestoreLockedMode=true'
        $buildArgs += $restoreArgs
        $build = Invoke-DotNet $buildArgs
        # ファイル ロック（リポジトリの外のプロセスが同じ出力を使用中）で落ちた場合だけ 1 回やり直す。
        # 規則は .github/検証規約.md §14（やり直したことは合否の詳細へ残す）。
        if ($build.ExitCode -ne 0 -and (Test-TransientFileLock ($build.Text + $build.ErrorText))) {
            $build = Invoke-DotNet $buildArgs
            $retriedBuild = $true
        }

        $buildText = $build.Text
        $buildWarnings += ([regex]::Matches($buildText, 'warning ')).Count
        $buildErrors += ([regex]::Matches($buildText, ': error ')).Count
        if ($build.ExitCode -ne 0) { $buildExit = $build.ExitCode }
        foreach ($line in ($buildText -split "`r?`n" | Where-Object { $_ -match 'warning |: error ' })) { $buildDetails.Add($line.Trim()) }
    }
    Add-Result 'ビルド' ($buildWarnings -eq 0 -and $buildErrors -eq 0 -and $buildExit -eq 0) ("警告 $buildWarnings / エラー $buildErrors / 終了コード $buildExit" + $(if ($retriedBuild) { ' / ファイル ロックで 1 回やり直した' } else { '' }))
    $buildDetails | Select-Object -First 20 | ForEach-Object { "      $_" }
}
else {
    # 省略した検査は合否に含めない（-SkipBuild は文書だけを直したときの往復を短くする用途）
    Add-Info 'ビルド' '省略（-SkipBuild。 直前にビルドした出力を使う）'
}
Add-SectionTiming 'ビルド'


# 2. ビルド設定とリポジトリ全体の走査（ソリューションに依存しない。 CI では 1 ジョブが代表して実行する）
#    -SkipRepoChecks を付けると省略する（matrix の各ジョブでは省略し、`repo` ジョブが 1 回だけ実行する）
if (-not $SkipRepoChecks) {
    # ============================================================
    # 2. ビルド設定（単一所有と配布物へ XML を出さないこと）
    # ============================================================
    Write-Output '== 2. ビルド設定 =='
    $propsPath = Join-Path $repoRoot 'Directory.Build.props'
    $propsText = if (Test-Path -LiteralPath $propsPath) { [IO.File]::ReadAllText($propsPath, $enc) } else { '' }
    $missingProps = [System.Collections.Generic.List[string]]::new()
    foreach ($p in 'EnforceCodeStyleInBuild', 'GenerateDocumentationFile', 'AnalysisLevel', 'AnalysisMode', 'TreatWarningsAsErrors', 'IsPackable') {
        # 属性付きの宣言（`<IsPackable Condition="…">`）も「指定がある」と見なす
        if ($propsText -notmatch "<$p(\s|>)") { $missingProps.Add($p) }
    }
    # 本体プロジェクト（パッケージを作る対象）の一覧（§2 の版の検査が使う）
    $packableProjects = @(Get-ChildItem -Path $repoRoot -Directory |
            Where-Object { $_.Name -like 'EsUtil*' } |
            ForEach-Object { Get-ChildItem -Path $_.FullName -Recurse -File -Filter '*.csproj' } |
            Where-Object { $_.FullName -notmatch '[\\/](obj|bin)[\\/]' -and $_.Name -notmatch '\.(Tests|UiTests|Sample)\.csproj$' })
    # 公開する版（VersionPrefix）が 3 桁の数値か（すべてのパッケージで 1 つ。 規則は
    # .github/ビルド設定規約.md §4。 各 .csproj は値を持たない）。
    if ($propsText -notmatch '<VersionPrefix>\d+\.\d+\.\d+</VersionPrefix>') {
        $missingProps.Add('VersionPrefix（3 桁の数値）')
    }
    # 各 .csproj が重複して指定していないか（単一所有の確認）
    $duplicateProps = @(Get-ChildItem -Path $repoRoot -Directory |
            Where-Object { $_.Name -like 'EsUtil*' } |
            ForEach-Object { Get-ChildItem -Path $_.FullName -Recurse -File -Filter '*.csproj' } |
            Where-Object { $_.FullName -notmatch '[\\/](obj|bin)[\\/]' } |
            Where-Object { [IO.File]::ReadAllText($_.FullName) -match '<EnforceCodeStyleInBuild>|<GenerateDocumentationFile>|<AnalysisLevel>|<AnalysisMode>|<TreatWarningsAsErrors>|<Version>|<IsPackable>' })
    Add-Result 'ビルド設定' ($missingProps.Count -eq 0 -and $duplicateProps.Count -eq 0) "不足 $($missingProps.Count) / 重複 $($duplicateProps.Count)"
    $missingProps | ForEach-Object { "      Directory.Build.props に無い: $_" }
    $duplicateProps | ForEach-Object { "      重複指定: $($_.FullName.Substring($repoRoot.Length + 1))" }

    # 2a) パッケージの版の単一所有（Central Package Management）
    #     規則の所有者は .github/ビルド設定規約.md §8。
    #       - 版は Directory.Packages.props だけが持ち、各 .csproj は Version を書かない（NU1008）。
    #       - 完全一致または下限レンジを認める。
    #       - 浮動版・ワイルドカードは認めない。
    $packagesPropsPath = Join-Path $repoRoot 'Directory.Packages.props'
    $packagesPropsText = if (Test-Path -LiteralPath $packagesPropsPath) { [IO.File]::ReadAllText($packagesPropsPath, $enc) } else { '' }
    $packageIssues = [System.Collections.Generic.List[string]]::new()
    if ($packagesPropsText -notmatch '<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>') {
        $packageIssues.Add('Directory.Packages.props に ManagePackageVersionsCentrally=true が無い')
    }
    $packagesPropsXml = [xml][IO.File]::ReadAllText($packagesPropsPath, $enc)
    $transitivePinningNodes = [System.Collections.Generic.List[object]]::new()
    foreach ($propertyGroup in @($packagesPropsXml.Project.PropertyGroup)) {
        foreach ($node in @($propertyGroup.ChildNodes)) {
            if ($null -ne $node.Name -and $node.Name -eq 'CentralPackageTransitivePinningEnabled') {
                $transitivePinningNodes.Add([pscustomobject]@{
                    Condition = [string]$node.GetAttribute('Condition')
                    Value = [string]$node.InnerText.Trim()
                })
            }
        }
    }
    $publicPinningOk = @($transitivePinningNodes | Where-Object {
        $_.Condition -like "*!= 'true'" -and $_.Value -eq 'false'
    }).Count -eq 1
    $testPinningOk = @($transitivePinningNodes | Where-Object {
        $_.Condition -like "*== 'true'" -and $_.Value -eq 'false'
    }).Count -ge 1
    if (-not $publicPinningOk) {
        $packageIssues.Add('公開DLLはCentralPackageTransitivePinningEnabled=falseへする')
    }
    if (-not $testPinningOk) {
        $packageIssues.Add('テストとサンプルは推移依存の固定を行わない')
    }
    $publicAbstractions = [System.Collections.Generic.List[string]]::new()
    $privateAbstractions = [System.Collections.Generic.List[string]]::new()
    $privateLogging = [System.Collections.Generic.List[string]]::new()
    $privateSerilogLogging = [System.Collections.Generic.List[string]]::new()
    foreach ($itemGroup in @($packagesPropsXml.Project.ItemGroup)) {
        $isPublic = $itemGroup.Label -match '^公開DLL'
        $isPrivate = $itemGroup.Label -eq '非公開プロジェクト固定依存'
        foreach ($packageVersion in @($itemGroup.PackageVersion)) {
            if ($null -eq $packageVersion) { continue }
            $id = [string]$packageVersion.Include
            $version = [string]$packageVersion.Version
            if ($isPublic -and $id -eq 'Microsoft.Extensions.Logging.Abstractions') { $publicAbstractions.Add($version) }
            if ($isPrivate -and $id -eq 'Microsoft.Extensions.Logging.Abstractions') { $privateAbstractions.Add($version) }
            if ($isPrivate -and $id -eq 'Microsoft.Extensions.Logging') { $privateLogging.Add($version) }
            if ($isPrivate -and $id -eq 'Serilog.Extensions.Logging') { $privateSerilogLogging.Add($version) }
        }
    }
    if (@($publicAbstractions).Count -ne 1 -or $publicAbstractions[0] -ne '[10.0.0,)') {
        $packageIssues.Add('公開DLLのMicrosoft.Extensions.Logging.Abstractionsは下限レンジ[10.0.0,)へする')
    }
    if (@($privateAbstractions).Count -ne 1 -or $privateAbstractions[0] -ne '11.0.1') {
        $packageIssues.Add('非公開プロジェクトのMicrosoft.Extensions.Logging.Abstractionsは11.0.1へする')
    }
    if (@($privateLogging).Count -ne 1 -or $privateLogging[0] -ne '11.0.1') {
        $packageIssues.Add('非公開プロジェクトのMicrosoft.Extensions.Loggingは11.0.1へする')
    }
    if (@($privateSerilogLogging).Count -ne 1 -or $privateSerilogLogging[0] -ne '11.0.1') {
        $packageIssues.Add('非公開プロジェクトのSerilog.Extensions.Loggingは11.0.1へする')
    }
    foreach ($m in [regex]::Matches($packagesPropsText, '<PackageVersion\s+Include="(?<id>[^"]+)"\s+Version="(?<v>[^"]+)"')) {
        $id = $m.Groups['id'].Value
        $version = $m.Groups['v'].Value
        $isRange = $version -match '^\[(?<lower>\d+\.\d+\.\d+),\)$'
        if (-not $isRange -and $version -notmatch '^\d+\.\d+\.\d+$') {
            $packageIssues.Add(("{0}: 完全一致または下限レンジで書く: {1}" -f $id, $version))
        }
    }
    # .csproj と Directory.Build.props の PackageReference に Version を書いていないか
    $versionInReference = @(git ls-files --cached --others --exclude-standard -- '*.csproj' 'Directory.Build.props' |
            Where-Object { $_ -notmatch '[\\/](obj|bin)[\\/]' } |
            ForEach-Object {
                $fullPath = Join-Path $repoRoot $_
                if (-not (Test-Path -LiteralPath $fullPath)) { return }
                $text = [IO.File]::ReadAllText($fullPath, $enc)
                foreach ($m in [regex]::Matches($text, '<PackageReference(?<attrs>[^>]*)>')) {
                    if ($m.Groups['attrs'].Value -match 'VersionOverride|Include="(?<id>[^"]+)"[^>]*\sVersion=') {
                        "{0}: {1}" -f $_, $m.Value.Trim()
                    }
                }
            })
    foreach ($hit in $versionInReference) { $packageIssues.Add(("Version を書いている（Directory.Packages.props へ移す）: {0}" -f $hit)) }
    Add-Result 'パッケージの版' ($packageIssues.Count -eq 0) "違反 $($packageIssues.Count) 件"
    $packageIssues | Select-Object -First 10 | ForEach-Object { "      $_" }

    # 2b) 復元結果の固定（packages.lock.json は**配布するプロジェクト（src）だけ**が持つ。 規則は §8）
    #     lock が無いと、同じコミットでも復元した時点の依存で中身が変わる。 lock の一致はビルドの
    #     `-p:RestoreLockedMode=true`（§1）が NU1004 で検出する。
    #     テスト・サンプルは配布しないため対象外（持つと `ProjectReference` の版が書き込まれ、
    #     版を上げるたびに機械的な差分だけが大量に出る。 .github/ビルド設定規約.md §8）。
    $lockIssues = [System.Collections.Generic.List[string]]::new()
    foreach ($csproj in @(git ls-files --cached --others --exclude-standard -- '*.csproj')) {
        if ($csproj -match '[\\/](obj|bin)[\\/]') { continue }
        $isPackable = $csproj -notmatch '\.(Tests|UiTests|Sample|SampleKit)\.csproj$' -and
                      $csproj -notmatch '^EsUtil\.SampleKit[\\/]'
        $isSrc = (Split-Path $csproj -Parent) -match '(^|[\\/])src$'
        $lockPath = Join-Path $repoRoot (Join-Path (Split-Path $csproj -Parent) 'packages.lock.json')
        $hasLock = Test-Path -LiteralPath $lockPath
        if ($isPackable -and $isSrc -and -not $hasLock) { $lockIssues.Add("packages.lock.json が無い: $csproj（dotnet restore で作られる）") }
        if (-not $isPackable -and $hasLock) { $lockIssues.Add("配布しないプロジェクトが lock を持つ: $lockPath（削除する。 版を上げるたびに機械的な差分が出る）") }
    }
    Add-Result 'ロックファイル' ($lockIssues.Count -eq 0) "不備 $($lockIssues.Count) 件（配布する src のみ必須）"
    $lockIssues | Select-Object -First 10 | ForEach-Object { "      $_" }

    # 2b) アナライザー設定が .cs へ適用されているか
    #     `.editorconfig` の `dotnet_diagnostic.*` は「直前のセクション」に属する。 セクションを分け忘れると
    #     設定が `.cs` 以外（例: `[*.csproj]`）に属し、**設定が無効のまま「0 警告」になる**（実測で発生した）。
    $editorConfigPath = Join-Path $repoRoot '.editorconfig'
    $analyzerSectionIssues = [System.Collections.Generic.List[string]]::new()
    if (Test-Path -LiteralPath $editorConfigPath) {
        $section = ''
        $line = 0
        foreach ($text in [IO.File]::ReadAllLines($editorConfigPath, $enc)) {
            $line++
            if ($text -match '^\s*\[(?<pattern>.+)\]\s*$') { $section = $Matches['pattern']; continue }
            if ($text -match '^\s*dotnet_diagnostic\.[A-Za-z0-9]+\.[a-z_]+\s*=') {
                # 対象に .cs を含むセクションか。 次のいずれかなら `.cs` へ適用される:
                #   `*.cs`（ファイル パターン） / `src/X/src/**`（ディレクトリ配下） / `*` や `**`（全ファイル）
                # `*.csproj` や `*.cs-broken` のような取り違えは、いずれにも当たらず検出される（実測で確認）。
                $sectionOk = $true
                foreach ($part in $section.Replace('{', '').Replace('}', '').Split(',')) {
                    $p = $part.Trim()
                    if ($p -eq '*' -or $p -eq '**') { continue }
                    if ($p.EndsWith('.cs') -or $p.EndsWith('/**') -or $p.EndsWith('**')) { continue }
                    $sectionOk = $false
                }
                if (-not $sectionOk) {
                    $analyzerSectionIssues.Add(("{0}:{1}  {2}（セクション: [{3}]）" -f '.editorconfig', $line, $text.Trim(), $section))
                }
            }
        }
    }
    Add-Result 'アナライザー設定' ($analyzerSectionIssues.Count -eq 0) "無効なセクション $($analyzerSectionIssues.Count) 件"
    $analyzerSectionIssues | Select-Object -First 8 | ForEach-Object { "      $_" }

    # 2c) ログの有効判定を定義側で行っているか（呼び出し側で IsEnabled を書かない）
    #     判定はログ定義（<対象>LogMessage / AppLog）が単一所有する。 呼び出し側に書くと、レベルを変えるたびに
    #     全呼び出し元を直すことになり、雑音にもなる。
    #     --untracked: 新規ファイル（未コミット）も対象にする（無視対象の obj / bin は走査されない）。
    $callSiteGates = [System.Collections.Generic.List[string]]::new()
    foreach ($hit in @(git -c core.quotepath=false grep --untracked -n -E '\bIsEnabled\s*\(\s*LogLevel\.' -- 'EsUtil*' 2>$null)) {
        if ($hit -match '\\tests\\' -or $hit -match '\\uitests\\' -or $hit -match '/(tests|uitests)/') { continue }
        # ログ定義（*LogMessage.cs / AppLog.cs）と、記録用ロガーの実装は対象外
        if ($hit -match '(LogMessage|AppLog)\.cs:') { continue }
        $callSiteGates.Add($hit)
    }
    Add-Result 'ログの有効判定' ($callSiteGates.Count -eq 0) "呼び出し側の IsEnabled $($callSiteGates.Count) 件"
    $callSiteGates | Select-Object -First 8 | ForEach-Object { "      $_" }

    # 2d) WinUI 3 + Native AOT で起動できる形を保つ（managed コレクションを ItemsSource へ渡さない）
    #     WinRT へ managed コレクションを渡すと、AOT では CsWinRT が COM ラッパーを作れず
    #     起動時に `E_INVALIDARG`（0xC000027B）で落ちる。 一覧へは `Items.Add` で 1 件ずつ渡す
    #     （規則の所有者は .github/ビルド設定規約.md §6.1）。
    $itemsSourceAssignments = [System.Collections.Generic.List[string]]::new()
    foreach ($hit in @(git -c core.quotepath=false grep --untracked -n -E '\.ItemsSource\s*=' -- 'EsUtil.Feature/*/WinUI3' 2>$null)) {
        if ($hit -match '\\tests\\' -or $hit -match '\\uitests\\' -or $hit -match '/(tests|uitests)/') { continue }
        $itemsSourceAssignments.Add($hit)
    }
    Add-Result 'WinUI 3 の AOT 制約' ($itemsSourceAssignments.Count -eq 0) "ItemsSource への代入 $($itemsSourceAssignments.Count) 件"
    $itemsSourceAssignments | Select-Object -First 8 | ForEach-Object { "      $_" }

    # 2e) Dependabot の対象（版の単一所有である Directory.Packages.props のフォルダが列挙されているか）
    #     版は Central Package Management で 1 ファイルが持つため、依存の置き場所は 1 つである。
    #     プロジェクトのフォルダを列挙すると、Dependabot がフォルダごとに依存を解決して実行が長引き、
    #     時間切れで Pull Request が作られないことがある。
    #     規則の所有者は .github/検証規約.md §8。
    $dependabotPath = Join-Path $repoRoot '.github/dependabot.yml'
    $packagesPropsRelative = 'Directory.Packages.props'
    # 版のフォルダ（リポジトリ ルートなら '/'。 TrimEnd で '/' が空にならないよう長さで分ける）
    $packagesPropsDirectory = '/' + ([IO.Path]::GetDirectoryName($packagesPropsRelative) -replace '\\', '/')
    if ($packagesPropsDirectory.Length -gt 1) { $packagesPropsDirectory = $packagesPropsDirectory.TrimEnd('/') }
    if (-not (Test-Path -LiteralPath (Join-Path $repoRoot $packagesPropsRelative))) {
        Add-Result 'Dependabot の対象' $false "版の単一所有（$packagesPropsRelative）が無い"
    }
    elseif (-not (Test-Path -LiteralPath $dependabotPath)) {
        Add-Result 'Dependabot の対象' $false '.github/dependabot.yml が無い'
    }
    else {
        $dependabotText = [IO.File]::ReadAllText($dependabotPath, $enc)

        # **`package-ecosystem: "nuget"` のエントリの中だけを見る**（他のエコシステムの `directory` で
        # 通してしまわないため。 GitHub Actions の `directory: "/"` と取り違えると、NuGet の設定を
        # 別のフォルダへ変えても・削除しても検査が通ってしまう）。
        $dependabotLines = $dependabotText -split "`r?`n"
        $nugetStart = -1
        for ($i = 0; $i -lt $dependabotLines.Count; $i++) {
            if ($dependabotLines[$i] -match '^\s*-\s*package-ecosystem:\s*"nuget"\s*$') { $nugetStart = $i; break }
        }

        $listedDirectories = @()
        if ($nugetStart -ge 0) {
            $block = [System.Collections.Generic.List[string]]::new()
            for ($i = $nugetStart; $i -lt $dependabotLines.Count; $i++) {
                # 次の `- package-ecosystem:` で終わる（インデントは問わない）
                if ($i -gt $nugetStart -and $dependabotLines[$i] -match '^\s*-\s*package-ecosystem:') { break }
                $block.Add($dependabotLines[$i])
            }

            # 単数（`directory: "/"`）と複数（`- "/パス"`）の両方の書き方から拾う
            $listedDirectories = @([regex]::Matches(($block -join "`n"), '(?m)^\s*(?:-\s*|directory:\s*)"(?<path>/[^"]*)"\s*$') |
                    ForEach-Object {
                        $value = $_.Groups['path'].Value
                        if ($value.Length -gt 1) { $value.TrimEnd('/') } else { $value }
                    })
        }

        $hasNugetEcosystem = $nugetStart -ge 0
        $hasPackagesDirectory = $hasNugetEcosystem -and ($listedDirectories -contains $packagesPropsDirectory)
        Add-Result 'Dependabot の対象' $hasPackagesDirectory "nuget のエントリ $([int]$hasNugetEcosystem) 件 / 版のフォルダ $packagesPropsDirectory の登録 $([int]$hasPackagesDirectory) 件"
        if (-not $hasNugetEcosystem) {
            "      .github/dependabot.yml に package-ecosystem: `"nuget`" のエントリが無い（Dependabot は版を更新できない）"
        }
        elseif (-not $hasPackagesDirectory) {
            "      .github/dependabot.yml の nuget の directory に版のフォルダが無い: $packagesPropsDirectory（Dependabot は版を更新できない）"
        }
    }

    # 2e2) 生成のログを Information 以上にしない（ログ規約 §2）
    #     ファサード・提示層・コントロールの生成はプログラムが作るものであり、利用者の操作ではない。
    #     Information 以上にすると起動のたびに利用者のログへ出るため、Debug に落とす
    #     （規則の所有者は .github/ログ規約.md §2）。
    $creationLogViolations = [System.Collections.Generic.List[string]]::new()
    foreach ($logFile in @(Get-ChildItem -Path (Join-Path $repoRoot 'EsUtil*') -Recurse -Filter '*LogMessage.cs' -File -ErrorAction SilentlyContinue |
                Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' -and $_.FullName -notmatch '\\(ui)?tests\\' })) {
        $logLines = [IO.File]::ReadAllLines($logFile.FullName, $enc)
        for ($i = 0; $i -lt $logLines.Count; $i++) {
            if ($logLines[$i] -notmatch '\[LoggerMessage\(') { continue }
            $block = [System.Text.StringBuilder]::new()
            $start = $i
            while ($i -lt $logLines.Count) {
                [void]$block.AppendLine($logLines[$i])
                if ($logLines[$i] -match '\)\]') { break }
                $i++
            }

            $blockText = $block.ToString()
            if ($blockText -notmatch 'ファサードを作成しました|提示層を作成しました|コントロールを作成しました|を生成しました') { continue }
            if ($blockText -match 'LogLevel\.(Debug|Trace)') { continue }
            $relative = $logFile.FullName.Substring($repoRoot.Length).TrimStart('\', '/') -replace '\\', '/'
            $creationLogViolations.Add(("{0}:{1}  生成のログを Information 以上で定義している" -f $relative, ($start + 1)))
        }
    }
    Add-Result '生成ログのレベル' ($creationLogViolations.Count -eq 0) "生成のログが Information 以上 $($creationLogViolations.Count) 件"
    $creationLogViolations | Select-Object -First 8 | ForEach-Object { "      $_" }

    # 2f) 層の参照（Core → Presenter の禁止）
    #     Core と Presenter は 1 つのアセンブリへ統合したため、コアから提示層への参照はビルドの DEP0003
    #     （ProjectReference の検査）では検出できない。 コア側のソースを走査し、提示層の名前空間・型名を
    #     参照していれば不合格にする（規則は .github/依存関係.md §5・.github/検証規約.md §5.3）。
    $presenterTypes = @(
        'LoupePresenter', 'LoupeAppearance', 'LoupeDrawPlan', 'LoupeDrawLayer', 'LoupeLabelPlacement', 'LoupeTextPlacement',
        'LoupeCrosshairRects',
        'MarqueePresenter', 'MarqueeAppearance', 'MarqueeDrawPlan', 'MarqueeDrawLayer', 'MarqueeLabelPlacement',
        'MarqueeTextPlacement', 'MarqueeLabelPlacements',
        'ThumbnailPresenter', 'ThumbnailAppearance', 'ThumbnailDrawPlan', 'ThumbnailDrawLayer', 'ThumbnailHighlightKind',
        'ThumbnailLabelPlan', 'ThumbnailShadowPlan', 'ThumbnailShadowBand', 'ThumbnailShadowEdge', 'ThumbnailShadowSide',
        'ThumbnailShadowStop', 'IThumbnailShadowPlan',
        'AnnotationPresenter', 'AnnotationTypingStyle', 'AnnotationPanelAppearance', 'AnnotationPanelController',
        'AnnotationPanelKind', 'AnnotationPanelMetrics', 'AnnotationPanelPlacement', 'IAnnotationPanelHost',
        'AnnotationEditorLayout', 'AnnotationEditorText', 'AnnotationPaletteCatalog', 'AnnotationPaletteColor', 'AnnotationSelectionPresenter',
        'AnnotationCaretBlink', 'AnnotationCaretRect', 'AnnotationCompositionPreview', 'AnnotationEditingOutline',
        'AnnotationMarqueeMetrics', 'AnnotationTextLineIndex', 'AnnotationTextLineLayout', 'AnnotationBubbleEdgeCatalog',
        'ColorSelectorThemeColors', 'ColorSelectorThemeColor')
    $rxPresenterType = [regex]('\b(' + ($presenterTypes -join '|') + ')\b')
    # 公開面のファサードは提示層を成員として持つ（ファサードは層ではなく窓口のため、走査の対象外にする）
    $facadeTypes = @('AnnotationCore', 'ColorSelectorPresenter')
    $layerViolations = [System.Collections.Generic.List[string]]::new()
    foreach ($feature in @(
            @{ Name = 'EsUtil.Feature/Loupe/Core'; Namespace = 'EsUtil.Feature.Loupe.Presenter' },
            @{ Name = 'EsUtil.Feature/Marquee/Core'; Namespace = 'EsUtil.Feature.Marquee.Presenter' },
            @{ Name = 'EsUtil.Feature/Thumbnail/Core'; Namespace = 'EsUtil.Feature.Thumbnail.Presenter' },
            @{ Name = 'EsUtil.Feature/Annotation/Core'; Namespace = 'EsUtil.Feature.Annotation.Presenter' },
            @{ Name = 'EsUtil.Feature/ColorSelector/Core'; Namespace = 'EsUtil.Feature.ColorSelector.Presenter' })) {
        $srcRoot = Join-Path $repoRoot ($feature.Name + '/src')
        if (-not (Test-Path -LiteralPath $srcRoot)) { continue }

        # src/ 直下の公開型は公開面のファサードまたは可搬な値であり、提示層の内部型ではない。
        # 公開面へ移した型を Presenter 型として誤判定しないため、型名を走査して除外する。
        $publicRootTypes = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($file in @(Get-ChildItem -LiteralPath $srcRoot -File -Filter '*.cs')) {
            $rootText = [IO.File]::ReadAllText($file.FullName, $enc)
            foreach ($match in [regex]::Matches(
                    $rootText,
                    '(?m)^\s*public\s+(?:(?:sealed|partial|readonly|abstract|static|unsafe|ref)\s+)*(?:(?:record\s+)?(?:class|struct|interface|enum)|delegate)\s+([A-Za-z_]\w*)')) {
                [void]$publicRootTypes.Add($match.Groups[1].Value)
            }
        }

        # コア側のファイル = src/Core 配下と、提示層の型を宣言していない src 直下のファイル
        $coreFiles = [System.Collections.Generic.List[System.IO.FileInfo]]::new()
        foreach ($file in @(Get-ChildItem -LiteralPath (Join-Path $srcRoot 'Core') -Recurse -File -Filter '*.cs' -ErrorAction SilentlyContinue)) {
            $coreFiles.Add($file)
        }
        foreach ($file in @(Get-ChildItem -LiteralPath $srcRoot -File -Filter '*.cs')) {
            $declaration = [regex]::Match(
                [IO.File]::ReadAllText($file.FullName, $enc),
                '(?m)^\s*(?:(?:public|internal|private|protected|file|static|sealed|abstract|partial|readonly)\s+)*(?:class|struct|interface|enum|record(?:\s+(?:class|struct))?)\s+([A-Za-z_]\w*)')
            if ($declaration.Success) {
                $declaredType = $declaration.Groups[1].Value
                if ($presenterTypes -contains $declaredType -or $facadeTypes -contains $declaredType -or $publicRootTypes.Contains($declaredType)) {
                    continue
                }
            }
            $coreFiles.Add($file)
        }

        foreach ($file in $coreFiles) {
            $text = [IO.File]::ReadAllText($file.FullName, $enc)
            $violates = $text.Contains($feature.Namespace, [StringComparison]::Ordinal)
            if (-not $violates) {
                foreach ($match in $rxPresenterType.Matches($text)) {
                    $typeName = $match.Groups[1].Value
                    if (-not $publicRootTypes.Contains($typeName)) {
                        $violates = $true
                        break
                    }
                }
            }
            if ($violates) {
                $layerViolations.Add(("{0}: 提示層（{1}）を参照している" -f
                        $file.FullName.Substring($repoRoot.Length + 1).Replace('\', '/'), $feature.Namespace))
            }
        }
    }
    Add-Result '層の参照（Core → Presenter）' ($layerViolations.Count -eq 0) "違反 $($layerViolations.Count) 件"
    $layerViolations | Select-Object -First 8 | ForEach-Object { "      $_" }

    # 2g) 実行ファイルのアーキテクチャ（AnyCPU）
    #     アーキテクチャは固定しない（PlatformTarget / Prefer32Bit / RuntimeIdentifier を .csproj に書かない）。
    #     AnyCPU の exe は apphost をビルドしたマシンの RID で作られる。 RID が要る処理（自己完結の publish、
    #     WinUI 3 の MSIX ツール）はコマンド ラインの -r で渡す（csproj へ書くと復元とロック ファイルが
    #     RID ごとに分かれ、RID 無しの復元が NU1004 で失敗する）。
    #     判定は**コメントを除いた XML** で行う（コメントアウトした指定を「指定あり」と誤認しないため）。
    #     規則は .github/ビルド設定規約.md §5。
    $archIssues = [System.Collections.Generic.List[string]]::new()
    $archChecked = 0
    foreach ($rel in @(git ls-files --cached --others --exclude-standard -- '*/sample/*.csproj')) {
        $text = [IO.File]::ReadAllText((Join-Path $repoRoot $rel), $enc)
        $archChecked += 1
        $xml = [regex]::Replace($text, '(?s)<!--.*?-->', '')
        if ($xml -match '<Prefer32Bit>\s*true\s*</Prefer32Bit>' -or $xml -match '<PlatformTarget(\s[^>]*)?>') {
            $archIssues.Add(("{0}: アーキテクチャを固定している（TargetFramework だけで AnyCPU にする）" -f $rel))
        }
        elseif ($xml -match '<RuntimeIdentifiers?(\s[^>]*)?>') {
            $archIssues.Add(("{0}: RuntimeIdentifier を指定している（-r は publish のコマンド ラインで渡す）" -f $rel))
        }
    }
    Add-Result '実行ファイルのアーキテクチャ' ($archIssues.Count -eq 0) "対象 $archChecked 件 / 固定 $($archIssues.Count) 件"
    $archIssues | Select-Object -First 8 | ForEach-Object { "      $_" }

    # 2h) 汎用規約の同期（.github/standards のコピーが正本と一致しているか）
    #     規則は .github/standards/README.md。 指紋（standards.lock.json）と実ファイルを突き合わせる。
    $sync = Invoke-NativeText 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'syncStandards.ps1'), '-Check')
    $syncIssues = @($sync.Text -split "`r?`n" | Where-Object { $_ -match '^\s+(不足|不一致|余分|コピー先)' })
    Add-Result '汎用規約の同期' ($sync.ExitCode -eq 0) $(if ($sync.ExitCode -eq 0) { 'standards は正本と一致' } else { "ドリフト $($syncIssues.Count) 件" })
    $syncIssues | Select-Object -First 8 | ForEach-Object { "      $_" }
}
else {
    Add-Info 'リポジトリ全体の検査' '省略（-SkipRepoChecks。 CI の repo ジョブが代表して実行する）'
}


# ============================================================
# 3. テスト（全件合格。 -Coverage でカバレッジも集計する）
#    既定は日常の UnitTest（uitests/ の Category=UI を除く）。 -UiTests は UI 操作テストだけを実行する。
# ============================================================
if (-not $SkipTests) {
    Write-Output '== 3. テスト =='
    $coverageDir = Join-Path ([IO.Path]::GetTempPath()) ("se_cov_" + [Guid]::NewGuid().ToString('N'))
    $testLabel = if ($UiTests) { 'UI 操作テスト' } else { 'テスト' }
    $passed = 0
    $failed = 0
    $projects = 0
    $testExit = 0
    $testText = ''
    # UnitTest はソリューションごとに実行する。 UIUnitTest は選択したソリューションに含まれる
    # `.UiTests.csproj` を列挙して個別に実行する。 実GUIテストを見落とさないため、
    # ソリューションの文字列ではなくプロジェクトの存在で判定する。
    # **ビルドしていないプロジェクトは実行しない**: `--no-build` は他のソリューションの
    # UIUnitTest を対象にすると、ビルドされていない成果物を探して失敗する（CI の matrix は
    # ソリューションごとに 1 ジョブで、選択したソリューションだけをビルドする）。
    if ($UiTests) {
        $selectedProjects = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        foreach ($solutionPath in $Solution) {
            $solutionFull = [IO.Path]::GetFullPath((Join-Path $repoRoot $solutionPath))
            if (-not (Test-Path -LiteralPath $solutionFull)) { continue }
            $solutionDir = Split-Path $solutionFull -Parent
            foreach ($m in [regex]::Matches((Get-Content -LiteralPath $solutionFull -Raw), '<Project\s+Path="(?<p>[^"]+)"')) {
                $projectFull = [IO.Path]::GetFullPath((Join-Path $solutionDir ($m.Groups['p'].Value -replace '/', '\')))
                [void]$selectedProjects.Add($projectFull)
            }
        }

        $uiProjects = @(Get-ChildItem -Path $repoRoot -Recurse -File -Filter '*.UiTests.csproj' |
            Where-Object { $_.FullName -notmatch '[\\/](obj|bin)[\\/]' -and $selectedProjects.Contains($_.FullName) })
        foreach ($uiProject in $uiProjects) {
            $testArgs = @('test', '--project', $uiProject.FullName, '-c', $Configuration, '--no-build', '--filter-trait', 'Category=UI')
            if ($Coverage) {
                $testArgs += @('--results-directory-layout', 'per-module', '--coverage', '--coverage-output-format', 'cobertura', '--coverage-output', 'coverage.cobertura.xml', '--results-directory', $coverageDir)
            }
            $test = Invoke-DotNet $testArgs
            $testText += $test.Text + "`n"
            foreach ($m in [regex]::Matches($test.Text, '(?:合格|Passed|成功|Succeeded):\s*(\d+)', 'IgnoreCase')) { $passed += [int]$m.Groups[1].Value }
            foreach ($m in [regex]::Matches($test.Text, '(?:失敗|Failed):\s*(\d+)', 'IgnoreCase')) { $failed += [int]$m.Groups[1].Value }
            $projects++
            if ($test.ExitCode -ne 0) {
                $testExit = $test.ExitCode
                Write-Output ("      テストプロジェクト: {0}" -f $uiProject.FullName)
                ($test.Text -split "`r?`n" | Select-Object -First 40 | ForEach-Object {
                    if ($_.Trim()) { "      $_" }
                })
            }
        }
    } else {
        foreach ($sln in $Solution) {
            $testArgs = @('test', '--solution', $sln, '-c', $Configuration, '--no-build', '--filter-not-trait', 'Category=UI')
            if ($Coverage) {
                $testArgs += @('--results-directory-layout', 'per-module', '--coverage', '--coverage-output-format', 'cobertura', '--coverage-output', 'coverage.cobertura.xml', '--results-directory', $coverageDir)
            }
            $test = Invoke-DotNet $testArgs
            $testText += $test.Text + "`n"
            foreach ($m in [regex]::Matches($test.Text, '(?:合格|Passed|成功|Succeeded):\s*(\d+)', 'IgnoreCase')) { $passed += [int]$m.Groups[1].Value }
            foreach ($m in [regex]::Matches($test.Text, '(?:失敗|Failed):\s*(\d+)', 'IgnoreCase')) { $failed += [int]$m.Groups[1].Value }
            $projects += [regex]::Matches($test.Text, '\.dll \(net10\.0[^)]*\)').Count
            if ($test.ExitCode -ne 0) { $testExit = $test.ExitCode }
        }
    }
    Add-Result $testLabel ($failed -eq 0 -and $passed -gt 0 -and $testExit -eq 0) "合格 $passed / 失敗 $failed / $projects プロジェクト / 終了コード $testExit"
    Add-SectionTiming $testLabel
    if ($failed -gt 0) {
        # 失敗したテストの詳細を出す（名前だけでは原因を特定できない。 エラー メッセージとスタックを含める）。
        # 出力が長くなりすぎないよう、先頭の 3 件までにする。
        $lines = @($testText -split "`r?`n")
        $shown = 0
        for ($i = 0; $i -lt $lines.Count -and $shown -lt 3; $i++) {
            if ($lines[$i] -notmatch '^\s*(失敗|Failed)\s+\S') { continue }
            $shown++
            $end = [Math]::Min($i + 12, $lines.Count - 1)
            for ($j = $i; $j -le $end; $j++) {
                if ($lines[$j].Trim()) { "      $($lines[$j].Trim())" }
            }
            $i = $end
        }
    }

    if ($Coverage) {
        $files = @(Get-ChildItem -Path $coverageDir -Recurse -File -Filter 'coverage.cobertura.xml' -ErrorAction SilentlyContinue)
        if ($files.Count -eq 0) {
            Add-Result 'カバレッジ' $false 'レポートが生成されませんでした'
        }
        else {
            # 同じファイルが複数のテスト プロジェクトから出るため、行ごとに「被覆した実行があれば被覆」として集計する。
            # 生成コード（ソース ジェネレーターの出力・アセンブリ属性）は対象外にする
            $byFile = @{}
            foreach ($f in $files) {
                [xml]$doc = Get-Text $f.FullName
                foreach ($cls in $doc.coverage.packages.package.classes.class) {
                    $name = ([string]$cls.filename).Replace('\', '/')
                    if ($name -notmatch '/src/' -or $name -match '/obj/' -or $name -match '\.g\.cs$' -or $name -match '\.Designer\.cs$' -or $name -match 'AssemblyInfo\.cs$' -or $name -match 'AssemblyAttributes\.cs$') { continue }
                    if (-not $byFile.ContainsKey($name)) { $byFile[$name] = @{} }
                    foreach ($line in $cls.lines.line) {
                        $n = [string]$line.number
                        $hit = [int]$line.hits
                        if (-not $byFile[$name].ContainsKey($n) -or $byFile[$name][$n] -lt $hit) { $byFile[$name][$n] = $hit }
                    }
                }
            }
            $totalLines = 0
            $coveredLines = 0
            $uncovered = [System.Collections.Generic.List[string]]::new()
            foreach ($name in ($byFile.Keys | Sort-Object)) {
                $lines = $byFile[$name]
                $total = $lines.Count
                $covered = @($lines.Values | Where-Object { $_ -gt 0 }).Count
                $totalLines += $total
                $coveredLines += $covered
                if ($covered -lt $total) { $uncovered.Add(("{0}  {1}/{2}" -f $name, $covered, $total)) }
            }
            $rate = if ($totalLines -gt 0) { 100.0 * $coveredLines / $totalLines } else { 0 }
            # カバレッジは参考値（合否に含めない。 目標は テスト規約が定める）
            Add-Info 'カバレッジ' ("行被覆 {0:N2}%（{1}/{2}） 未達 {3} ファイル（生成コードを除く）" -f $rate, $coveredLines, $totalLines, $uncovered.Count)
            $uncovered | Select-Object -First 15 | ForEach-Object { "      $_" }
            if ($uncovered.Count -gt 15) { "      … 他 $($uncovered.Count - 15) ファイル" }
        }
        Remove-Item -Recurse -Force $coverageDir -ErrorAction SilentlyContinue
    }
}

# ============================================================
# 4. NuGet の健全性（既知の脆弱性。 推移的依存も含む）
# ============================================================
if (-not $SkipPackage) {
    Write-Output '== 4. NuGet の健全性 =='
    # 脆弱性は復元の NuGet 監査で検出する（推移的依存も対象。。 同じ結果を
    # `dotnet package list --vulnerable --include-transitive` で取ると 35 秒かかる）。
    # `--force-evaluate` は「復元は最新」と判定されたときにも監査を走らせるために付ける
    # （付けないと監査が省略され、0 件と誤判定する）。 監査は検査そのものなので、-NoRestore は適用しない。
    # 直接参照の脆弱性はビルドの復元でも検出される（`NuGetAuditMode` の既定は direct であり、
    # 警告は Directory.Build.props の TreatWarningsAsErrors でエラーになる）。 本節は推移的依存まで広げる。
    $auditText = ''
    $auditExit = 0
    foreach ($sln in $Solution) {
        $audit = Invoke-DotNet @('restore', $sln, '-p:NuGetAuditMode=all', '--force-evaluate')
        $auditText += $audit.Text + "`n"
        if ($audit.ExitCode -ne 0) { $auditExit = $audit.ExitCode }
    }
    $auditHits = @($auditText -split "`r?`n" | Where-Object { $_ -match 'NU19\d\d' })

    # 監査自体が失敗した場合（復元の失敗）に 0 件と誤判定しない（終了コードが 0 以外なら不合格にし、
    # NuGet のエラー（NU1xxx。 脆弱性の NU19xx を除く）の有無も見る）
    $auditFailed = $auditExit -ne 0 -or $auditText -match 'error NU1(?!9)\d\d'
    Add-Result 'NuGet の健全性' ($auditHits.Count -eq 0 -and -not $auditFailed) "脆弱性 $($auditHits.Count) 件（推移的依存を含む） / 終了コード $auditExit"
    $auditHits | Select-Object -First 10 | ForEach-Object { "      $($_.Trim())" }
    if ($auditFailed) {
        "      監査（復元）が失敗した"
        $auditText -split "`r?`n" | Where-Object { $_ -match 'error NU1' } | Select-Object -First 5 | ForEach-Object { "      $($_.Trim())" }
    }
}
Add-SectionTiming 'NuGet の健全性'


# ============================================================
# 4b. パッケージング（nuget の正しさ）
# ============================================================
# 通常のビルドは ProjectReference のため、パッケージの誤りはビルドでは検出されない
# （規則の所有者は .github/依存関係.md §1・§9）。 パッケージ参照だけの一時プロジェクトで
# 復元・ビルド・起動できるかを .github/verify/verifyPackaging.ps1 が確かめる
# （合否基準の所有者は .github/検証規約.md §9）。
if ($SkipPackaging) {
    Add-Info 'パッケージング' '省略（-SkipPackaging）'
}
else {
    Write-Output '== 4b. パッケージング =='
    $packagingResult = Invoke-NativeText 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'verifyPackaging.ps1'), '-Configuration', $Configuration)
    $packagingText = $packagingResult.Text + $packagingResult.ErrorText
    $packagingLines = @($packagingText -split "`r?`n" | Where-Object { $_ -match '^(OK|FAIL|INFO)  ' })
    foreach ($line in $packagingLines) { Write-Output $line }
    Add-Result 'パッケージング' ($packagingResult.ExitCode -eq 0) "終了コード $($packagingResult.ExitCode)"
    if ($packagingResult.ExitCode -ne 0) {
        @($packagingText -split "`r?`n" | Where-Object { $_ -notmatch '^(OK|FAIL|INFO)  ' } | Select-Object -First 20) |
            ForEach-Object { "      $_" }
    }
}
Add-SectionTiming 'パッケージング（pack と パッケージ参照での復元・ビルド・起動）'
# ============================================================
# 5〜10. 文書とコードの走査（.github/verify/verifyDocs.ps1。 上の Start-DocsVerification で起動済み）
# ============================================================
if ($docsBackground) {
    Receive-DocsVerification $docsBackground
}
elseif ($SkipDocs) {
    # 別のジョブ（.github/verify/verifyDocs.ps1）が実行する。 合否に含めない（二重計上しないため）
    Add-Info '文書とコードの走査' '省略（-SkipDocs。 CI の docs ジョブが .github/verify/verifyDocs.ps1 を実行する）'
}
else {
    # -Fix のときは直列で走らせる（修正と判定の順序を保つ）
    Receive-DocsVerification (Start-DocsVerification)
}
Add-SectionTiming '走査（背景で実行。 ビルド・テストと重なる）'

# ============================================================
# 11. コードスタイル（`dotnet format`。 既定では省略し、ビルドと走査で代替する）
# ============================================================
# **既定で省略する理由**: 同じことを 20 秒かけて確かめていた。 実測で次のように分担できる
# （規則の実効的な強制は「ビルド」と「走査」が担い、`dotnet format` は自動修正の手段として残す）。
#   - IDE / CA の規則（`IDE0044` / `IDE0055` / `CA1805` 等）は**ビルドが報告する**
#     （`EnforceCodeStyleInBuild` + `TreatWarningsAsErrors`。 書式（`IDE0055`）もビルドが出すことを実測で確認した）。
#   - **命名規則（`IDE1006`）だけはビルドが報告しない**
#     ビルドは 0 件だった）。 これは走査（`verifyDocs.ps1` の「フィールドとインターフェースの命名」）が
#     `.editorconfig` の 4 規則をそのまま検査する（同じ 4 件を検出することを実測で確認した）。
# `-FullFormat` を付けると従来どおり `dotnet format` を実行する（規則を足したときの確認に使う）。
if ($SkipFormat) {
    Add-Info 'コードスタイル（dotnet format）' '省略（-SkipFormat）'
}
elseif (-not $Fix -and -not $FullFormat) {
    Add-Info 'コードスタイル（dotnet format）' '省略（ビルドと走査で代替する。 命名規則は走査が検査する。 -FullFormat で実行）'
}
else {
    Write-Output '== 11. コードスタイル（dotnet format） =='
    if ($Fix) {
        # 自動修正してから判定する（修正した内容で合否を出す）。 修正自体の失敗は後段の判定では
        # 見えない（判定は修正後の状態を見るため）ので、ここで終了コードを確かめる。
        # `--severity warn` は style / analyzers だけが受ける（whitespace に渡すと引数の誤りになる）。
        $fixSteps = @(
            @('whitespace'),
            @('style', '--severity', 'warn'),
            @('analyzers', '--severity', 'warn')
        )
        $fixFailures = [System.Collections.Generic.List[string]]::new()
        foreach ($sln in $Solution) {
            foreach ($step in $fixSteps) {
                $fix = Invoke-DotNet (@('format') + $step + @($sln, '--no-restore'))
                if ($fix.ExitCode -ne 0) { $fixFailures.Add(("{0}（{1}: 終了コード {2}）" -f $step[0], $sln, $fix.ExitCode)) }
            }
        }
        Add-Result 'コードスタイルの修正' ($fixFailures.Count -eq 0) $(if ($fixFailures.Count -eq 0) { '3 段（whitespace / style / analyzers）' } else { $fixFailures -join ' / ' })
        # 修正した内容で判定するため、読み込みのキャッシュを捨てる
        Clear-FileCache
    }

    $fmtText = ''
    $fmtExit = 0
    foreach ($sln in $Solution) {
        $fmt = Invoke-DotNet @('format', 'style', $sln, '--verify-no-changes', '--severity', 'warn', '--no-restore')
        $fmtText += $fmt.Text + "`n"
        if ($fmt.ExitCode -gt 2) { $fmtExit = $fmt.ExitCode }
    }
    $fmtIssues = ([regex]::Matches($fmtText, ': (error|warning) (IDE|CA)\d+')).Count
    # 合否は「警告以上」の件数で判定する（引数の `--severity warn` と同じ基準。 情報レベルの提案は
    # ビルドが強制する範囲ではなく、改善の必要がない状態でも返るため合否に含めない）。
    # 実行自体の失敗（引数の誤り・復元の失敗等）は 2 以外の終了コードになるため、それだけを不合格にする。
    $fmtRunFailed = $fmtExit -gt 2
    Add-Result 'コードスタイル（dotnet format）' ($fmtIssues -eq 0 -and -not $fmtRunFailed) "警告以上 $fmtIssues 件"
    if ($fmtIssues -gt 0) { $fmtText -split "`r?`n" | Where-Object { $_ -match ': (error|warning) (IDE|CA)\d+' } | Select-Object -First 10 | ForEach-Object { "      $($_.Trim())" } }
    if ($fmtRunFailed) {
        "      実行に失敗した（終了コード $fmtExit）"
        $fmtText -split "`r?`n" | Where-Object { $_.Trim().Length -gt 0 } | Select-Object -First 5 | ForEach-Object { "      $($_.Trim())" }
    }
}

# ============================================================
# 要約
# ============================================================
Exit-BuildLock $buildLock
$failed = @($script:Results | Where-Object { $_.Kind -eq 'Check' -and -not $_.Ok })
Write-Output ''
Write-Output '===== 検証の要約 ====='
foreach ($r in $script:Results) {
    $mark = if ($r.Kind -eq 'Info') { 'INFO' } elseif ($r.Ok) { 'OK  ' } else { 'FAIL' }
    Write-Output ("{0}  {1}`t{2}" -f $mark, $r.Name, $r.Detail)
}
# どこに時間を使ったかを残す（走査はビルド・テストと重なるため、内訳の合計は実時間より長くなる）
Add-SectionTiming 'その他'
Write-Output ''
Write-Output ("INFO  所要時間`t実時間 {0:N1} 秒 / 内訳: {1}" -f $scriptClock.Elapsed.TotalSeconds, ($sectionTimings -join ' / '))
Write-Output ''
if ($failed.Count -eq 0) {
    $checks = @($script:Results | Where-Object { $_.Kind -eq 'Check' }).Count
    Write-Output "すべて合格（合否 $checks 項目）"
    exit 0
}
$names = ($failed | ForEach-Object { $_.Name }) -join ', '
Write-Output "不合格 $($failed.Count) 項目: $names"
exit 1
