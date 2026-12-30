<#
.SYNOPSIS
    ソリューション単位でパッケージを作り、ローカル フィード（.nupkg/）へ出力する。

.DESCRIPTION
    本リポジトリの通常のビルドは ProjectReference であり、pack は要らない
    （.github/依存関係.md §1）。 本スクリプトは**未公開の版を利用側のアプリと
    パッケージング検証で試すとき**だけ使う。

    手順:
      1. ソリューション（EsUtil / EsUtil.Ui.<UI> の 5 つ）ごとのソースの指紋を
         前回の記録（buildScript/local-versions.json）と比べる。
         **変わったソリューションだけ**ローカル識別子の番号（local.<n>）を +1 する。
      2. 依存順に `dotnet pack` する。 ローカル識別子は `-p:VersionSuffix=local.<n>` で渡す
         （**Directory.Build.props の VersionPrefix は書き換えない**。 公開する版は人が決める）。
      3. pack したパッケージの展開済みキャッシュ（グローバル パッケージ フォルダ）を削除する。
         同じ識別子のまま中身を更新しても NuGet はキャッシュを使うため、削除しないと
         後続のプロジェクトが**古い DLL** を参照する（実測で必要と確認した手順）。
      4. 同じパッケージの**古い版の .nupkg を削除する**（.nupkg/ には各パッケージ 1 版だけを置く）。
      5. **pack に成功したソリューションだけ**ローカル識別子と指紋を記録する
         （失敗したソリューションの番号は消費しない）。

    公開する版（VersionPrefix）にローカル識別子は含めない。 公開の手順は
    .github/workflows/release.yml が持つ（`-` を含む版を拒否する）。

.PARAMETER Configuration
    pack の構成（既定 Release）。

.PARAMETER Only
    対象のソリューションを絞る（例: EsUtil.Ui.AvaloniaUI）。

.PARAMETER NoClean
    出力先（.nupkg/）の既存パッケージ（古い版）を削除しない（差分の確認用。 通常は指定しない）。

.PARAMETER NoBump
    ローカル識別子を +1 しない（記録の番号のまま pack する。 記録が無ければ 1）。

.PARAMETER WhatIf
    何も書き換えず、変更の有無と使う識別子を表示する。

.EXAMPLE
    pwsh -NoProfile -File buildScript/pack.ps1
.EXAMPLE
    pwsh -NoProfile -File buildScript/pack.ps1 -WhatIf
.EXAMPLE
    pwsh -NoProfile -File buildScript/pack.ps1 -Only EsUtil.Ui.AvaloniaUI
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release',
    [string]$Only = '',
    [switch]$NoClean,
    [switch]$NoBump,
    [switch]$WhatIf
)

$ErrorActionPreference = 'Stop'
$enc = [Text.UTF8Encoding]::new($false)
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

# MSBuild のノードを残さない（残したノードは obj/bin のファイルを 15 分開いたままにし、
# 次のビルドが MSB3026 / CS2012（別のプロセスが使用中）で落ちる。
# 規則は .github/検証規約.md §14。
$env:MSBUILDDISABLENODEREUSE = '1'
Set-Location $repoRoot

# ネイティブ コマンド（dotnet）の出力を UTF-8 として読む（規則の所有者は .github/検証規約.md §15）
. (Join-Path $PSScriptRoot '..\.github\verify\VerifyCommon.ps1')

# 同じソースを 2 つのプロセスが同時にビルドしないよう、ビルドを直列化する（検証と同じ名前の Mutex。
# 解放は最後の出力の直前）。 規則は .github/検証規約.md §14。
$buildLock = Enter-BuildLock

# ============================================================
# ソリューション（規則の所有者は .github/ビルド設定規約.md §4）
# ============================================================
# ソリューションはプロジェクト名から導出する（Directory.Build.props の VersionPrefix と同じ規則）。
function Get-SolutionName([string]$projectName) {
    if ($projectName -match '^EsUtil\.Feature\.[A-Za-z][A-Za-z0-9]*\.(?<ui>AvaloniaUI|MewUI|WinUI3|WinForms)$') {
        return "EsUtil.Ui.$($Matches['ui'])"
    }
    if ($projectName -match '^EsUtil\.Platform\.(?<ui>AvaloniaUI|MewUI|WinUI3|WinForms)$') {
        return "EsUtil.Ui.$($Matches['ui'])"
    }
    if ($projectName -match '^EsUtil\.SampleKit\.') { return '' }
    if ($projectName -match '^EsUtil\.(Platform|Feature)\.') { return 'EsUtil' }
    throw "ソリューションを判定できません: $projectName"
}

# 公開する版（人が決める値）を Directory.Build.props から読む（すべてのパッケージで 1 つ）。
function Get-VersionPrefix([string]$text) {
    $m = [regex]::Match($text, '<VersionPrefix>([^<]+)</VersionPrefix>')
    if (-not $m.Success) { throw 'Directory.Build.props に VersionPrefix がありません' }
    $value = $m.Groups[1].Value.Trim()
    if ($value -notmatch '^\d+\.\d+\.\d+$') { throw "Directory.Build.props の VersionPrefix が 3 桁の数値ではありません: $value" }
    return $value
}

# ソリューション フォルダは機能フォルダ（EsUtil.Feature）とは別に、5 本の検証ソリューションだけを持つ。
$solutionRoots = @(
    'EsUtil',
    'EsUtil.Ui.AvaloniaUI',
    'EsUtil.Ui.MewUI',
    'EsUtil.Ui.WinUI3',
    'EsUtil.Ui.WinForms'
)

# ============================================================
# 対象（本体プロジェクト）と依存順
# ============================================================
# テスト・サンプル・サンプル共通部品（`*.SampleKit`）は除く（いずれも配布しない）。
# **依存順**（ProjectReference の EsUtil.* が先）に並べる。
# 並べ替えの根拠は .github/依存関係.md §3。 対象の追加は .csproj を置くだけでよく、本スクリプトの一覧は触らない。
function Get-PackageProjects {
    $all = @(Get-ChildItem -Path $repoRoot -Directory |
        Where-Object { $_.Name -like 'EsUtil*' } |
        ForEach-Object { Get-ChildItem -Path $_.FullName -Recurse -File -Filter '*.csproj' } |
        Where-Object {
            $_.FullName -notmatch '[\\/](obj|bin)[\\/]' -and
            $_.Name -notmatch '\.(Tests|UiTests|Sample|SampleKit)\.csproj$' -and
            $_.BaseName -notmatch '^EsUtil\.SampleKit\.'
        })

    # 各プロジェクトが参照する同一リポジトリのプロジェクト（ファイル名 = プロジェクト名）
    $deps = @{}
    foreach ($file in $all) {
        $text = [IO.File]::ReadAllText($file.FullName)
        $deps[$file.BaseName] = @([regex]::Matches($text, '<ProjectReference\s+Include="[^"]*(?<p>EsUtil\.[^"\\]+)\.csproj"') |
            ForEach-Object { $_.Groups['p'].Value })
    }

    # 依存先が先に来る順へ並べる（依存関係の循環は規約違反のため、見つけたら止める）
    $ordered = [System.Collections.Generic.List[string]]::new()
    $visiting = [System.Collections.Generic.HashSet[string]]::new()
    $done = [System.Collections.Generic.HashSet[string]]::new()
    $visit = $null
    $visit = {
        param([string]$name)
        if ($done.Contains($name)) { return }
        if (-not $visiting.Add($name)) { throw "パッケージの依存関係が循環しています: $name" }

        foreach ($dep in $deps[$name]) {
            if ($deps.ContainsKey($dep)) { & $visit $dep }
        }

        [void]$visiting.Remove($name)
        [void]$done.Add($name)
        $ordered.Add($name)
    }

    # 名前順に走査して、同じ依存関係なら並びが安定するようにする
    foreach ($name in ($deps.Keys | Sort-Object)) { & $visit $name }

    $byName = @{}
    foreach ($file in $all) { $byName[$file.BaseName] = $file }

    foreach ($name in $ordered) {
        [pscustomobject]@{
            Name    = $name
            Solution   = Get-SolutionName $name
            Project = $byName[$name].FullName
        }
    }
}

# ============================================================
# ソースの指紋（ソリューション単位）
# ============================================================
# ソリューションのソリューション フォルダ配下の全ファイル（生成物を除く）から作る。
# ソリューションは同時に公開する単位であるため、1 プロジェクトの変更でソリューション全体を同じ識別子で作り直す。
function Get-SolutionFingerprint([string]$solution) {
    $solutionFile = Join-Path $repoRoot ("{0}/{0}.slnx" -f $solution)
    if (-not (Test-Path -LiteralPath $solutionFile)) { throw "ソリューションがありません: $solutionFile" }
    $slnxDir = Split-Path -Parent $solutionFile
    $files = [System.Collections.Generic.Dictionary[string, System.IO.FileInfo]]::new([System.StringComparer]::OrdinalIgnoreCase)
    foreach ($file in @(Get-Item -LiteralPath $solutionFile)) {
        $files[$file.FullName] = $file
    }
    $slnxText = [IO.File]::ReadAllText($solutionFile, $enc)
    foreach ($match in [regex]::Matches($slnxText, 'Project\s+Path="(?<path>[^"]+\.csproj)"')) {
        $project = [IO.Path]::GetFullPath((Join-Path $slnxDir $match.Groups['path'].Value))
        if (-not (Test-Path -LiteralPath $project)) { continue }
        $projectDir = Split-Path -Parent $project
        $projectName = Split-Path -Leaf $projectDir
        $root = if ($projectName -in @('src', 'tests', 'uitests', 'sample', 'docs')) {
            Split-Path -Parent $projectDir
        } else {
            $projectDir
        }
        foreach ($file in @(Get-ChildItem -LiteralPath $root -Recurse -File -ErrorAction SilentlyContinue |
                Where-Object { $_.FullName -notmatch '[\\/](obj|bin)[\\/]' })) {
            $files[$file.FullName] = $file
        }
    }
    $orderedFiles = @($files.Values | Sort-Object FullName)
    $sb = [Text.StringBuilder]::new()
    foreach ($file in $orderedFiles) {
        $relative = $file.FullName.Substring($repoRoot.Length + 1).Replace('\', '/')
        [void]$sb.Append($relative).Append(':').Append((Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash).Append("`n")
    }
    $bytes = [Text.Encoding]::UTF8.GetBytes($sb.ToString())
    return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
}

$feed = Join-Path $repoRoot '.nupkg'
$propsPath = Join-Path $repoRoot 'Directory.Build.props'
# 記録は buildScript/ に置いてコミットする（出力先 `.nupkg/` はコミットしないため）。
# 識別子は番号だけを持つ（公開する版は Directory.Build.props の VersionPrefix が持つ）。
$recordPath = Join-Path $PSScriptRoot 'local-versions.json'

$propsText = [IO.File]::ReadAllText($propsPath, $enc)
# 記録の形: { "suffix": <n>, "fingerprints": { "<ソリューション>": "<指紋>" } }
# **ローカル識別子はフィード全体で 1 つ**である。 ソリューションごとに変えると、同じフィードへ入れた
# パッケージの依存（ProjectReference の版）と実際のパッケージの版が食い違い、参照側の復元が
# NU1102 で失敗する。
$previousSuffix = 0
$recordedFingerprints = @{}
if (Test-Path -LiteralPath $recordPath) {
    $loaded = Get-Content -LiteralPath $recordPath -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($loaded.PSObject.Properties['suffix'] -and $null -ne $loaded.suffix) { $previousSuffix = [int]$loaded.suffix }
    if ($loaded.PSObject.Properties['fingerprints']) {
        foreach ($property in $loaded.fingerprints.PSObject.Properties) {
            $recordedFingerprints[$property.Name] = [string]$property.Value
        }
    }
}

$targets = if ($Only) {
    if ($solutionRoots -notcontains $Only) { throw "ソリューションがありません: $Only（候補: $($solutionRoots -join ', ')）" }
    @($Only)
}
else {
    @($solutionRoots | Sort-Object)
}

$locals = Invoke-NativeText 'dotnet' @('nuget', 'locals', 'global-packages', '--list')
$globalPackages = (($locals.Text + $locals.ErrorText) -split "`r?`n" |
        Where-Object { $_ -match 'global-packages:' } |
        Select-Object -First 1) -replace '^global-packages:\s*', ''

# 公開する版は 1 つである（指紋と変更の有無は、pack する単位であるソリューションごとに求める）。
# 識別子は「どれか 1 つでも変わったら」進める。
$publishVersion = Get-VersionPrefix $propsText
$states = [System.Collections.Generic.List[object]]::new()
$anyChanged = $false
foreach ($solution in $targets) {
    $fingerprint = Get-SolutionFingerprint $solution
    $previous = $recordedFingerprints[$solution]
    $isChanged = (-not $previous) -or ($previous -ne $fingerprint)
    if ($isChanged) { $anyChanged = $true }
    $states.Add([pscustomobject]@{ Solution = $solution; Prefix = $publishVersion; Changed = $isChanged; Fingerprint = $fingerprint })
}

$suffix = $previousSuffix
if ($anyChanged -and -not $NoBump) { $suffix += 1 }
if ($suffix -lt 1) { $suffix = 1 }

$plan = [System.Collections.Generic.List[object]]::new()
foreach ($state in $states) {
    $plan.Add([pscustomobject]@{
            Solution       = $state.Solution
            Prefix      = $state.Prefix
            Suffix      = $suffix
            Version     = "$($state.Prefix)-local.$suffix"
            Changed     = $state.Changed
            Fingerprint = $state.Fingerprint
        })
}

Write-Output "ローカル フィード: $feed"
Write-Output ''
Write-Output '===== 判定 ====='
foreach ($item in $plan) {
    $state = if ($item.Changed) { '変更あり' } else { '変更なし' }
    if ($item.Changed -and $NoBump) { $state = '変更あり（-NoBump のため据え置き）' }
    Write-Output ("{0,-28} {1,-24} 公開する版 {2} / ローカル {3}" -f $item.Solution, $state, $item.Prefix, $item.Version)
}
Write-Output ("ローカル識別子（フィード全体で共通）: local.{0}" -f $suffix)

if ($WhatIf) {
    Write-Output ''
    Write-Output '判定のみ（-WhatIf）: ローカル フィードの更新も記録の更新もしません。'
    exit 0
}

# ============================================================
# pack（依存順）
# ============================================================
# 取得元（NuGet.config）が `.nupkg/` を指すため、無いと復元が NU1301 で失敗する
if (-not (Test-Path -LiteralPath $feed)) { [void](New-Item -ItemType Directory -Path $feed) }

$projects = @(Get-PackageProjects)
$bySolution = @{}
foreach ($item in $plan) { $bySolution[$item.Solution] = $item }

$failedNames = [System.Collections.Generic.HashSet[string]]::new()
$packed = 0

# **ソリューションごとに 1 回 pack する**（プロジェクトごとに `dotnet pack` を起動すると
# 30 回のプロセス起動とビルド評価が積み上がる。
# ソリューションの全プロジェクトは同じ版（版の所有者は Directory.Build.props）なので、
# 版の上書きは 1 回で足りる。 MSBuild がソリューション内を並列に pack する。
# **ソリューション同士は並列にしない**: UI ソリューションは共通基盤を `ProjectReference` で参照するが
# 共通基盤をソリューションへ含まないため、同時に pack すると共有の `EsUtil/*/obj/Release` と
# `bin/Release` を書き合って `GenerateDepsFile` が「別のプロセスが使用中」で失敗する
# 。 出力をソリューションごとに隔離する案も試したが、参照先の
# 再ビルドが増えて直列より遅かった
# 構成の伝播を直した後は直列 18.9 秒）。 直列のままにする。
foreach ($item in $plan) {
    $solutionProjects = @($projects | Where-Object { $_.Solution -eq $item.Solution })
    if ($solutionProjects.Count -eq 0) { continue }

    $solution = Join-Path $repoRoot ("{0}/{0}.slnx" -f $item.Solution)
    $targetsToPack = if (Test-Path -LiteralPath $solution) { @($solution) } else { @($solutionProjects | ForEach-Object { $_.Project }) }

    foreach ($target in $targetsToPack) {
        $arguments = @('pack', $target, '-c', $Configuration, '-o', $feed, '--nologo',
            ('-p:VersionPrefix={0}' -f $item.Prefix),
            ('-p:VersionSuffix=local.{0}' -f $item.Suffix))
        $result = Invoke-NativeText 'dotnet' $arguments
        if ($result.ExitCode -eq 0) { continue }

        Write-Output ("FAIL  {0} {1}（終了コード {2}）" -f $item.Solution, $item.Version, $result.ExitCode)
        Write-Output ($result.Text + $result.ErrorText)
    }

    foreach ($project in $solutionProjects) {
        $expected = Join-Path $feed ("{0}.{1}.nupkg" -f $project.Name, $item.Version)
        if (-not (Test-Path -LiteralPath $expected)) {
            [void]$failedNames.Add($project.Name)
            Write-Output ("FAIL  {0} {1}（パッケージが作られていない）" -f $project.Name, $item.Version)
            continue
        }

        # 展開済みキャッシュを削除する（残すと後続が古い DLL を参照する。 実測）
        if ($globalPackages) {
            $cached = Join-Path $globalPackages ("{0}\{1}" -f $project.Name, $item.Version)
            if (Test-Path -LiteralPath $cached) { Remove-Item -LiteralPath $cached -Recurse -Force }
        }

        $packed += 1
        Write-Output ("OK    {0} {1}" -f $project.Name, $item.Version)
    }
}

# ============================================================
# 古い版の削除と記録（成功したソリューションだけ）
# ============================================================
if (-not $NoClean -and (Test-Path -LiteralPath $feed)) {
    foreach ($project in $projects) {
        if (-not $bySolution.ContainsKey($project.Solution)) { continue }
        $keep = "{0}.{1}.nupkg" -f $project.Name, $bySolution[$project.Solution].Version
        $keepSymbols = "{0}.{1}.snupkg" -f $project.Name, $bySolution[$project.Solution].Version
        $rxOwn = [regex]('^' + [regex]::Escape($project.Name) + '\.\d')
        Get-ChildItem -Path $feed -File |
            Where-Object { $rxOwn.IsMatch($_.Name) -and $_.Name -ne $keep -and $_.Name -ne $keepSymbols } |
            ForEach-Object {
                Write-Output ("削除  {0}" -f $_.Name)
                Remove-Item -LiteralPath $_.FullName -Force
            }
    }
}

foreach ($item in $plan) {
    $solutionProjects = @($projects | Where-Object { $_.Solution -eq $item.Solution })
    $anyFailed = @($solutionProjects | Where-Object { $failedNames.Contains($_.Name) }).Count -gt 0
    if ($anyFailed) { continue }
    $recordedFingerprints[$item.Solution] = $item.Fingerprint
}

$fingerprints = [ordered]@{}
foreach ($solution in ($recordedFingerprints.Keys | Sort-Object)) {
    $fingerprints[$solution] = $recordedFingerprints[$solution]
}
$json = ((ConvertTo-Json -InputObject ([ordered]@{ suffix = $suffix; fingerprints = $fingerprints }) -Depth 5) -replace "`r?`n", "`r`n")
[IO.File]::WriteAllText($recordPath, $json + "`r`n", $enc)

Write-Output ''
Exit-BuildLock $buildLock
if ($failedNames.Count -gt 0) {
    Write-Output ("失敗 {0} 件: {1}" -f $failedNames.Count, (@($failedNames) -join ', '))
    exit 1
}
Write-Output ("pack 完了: {0} パッケージ" -f $packed)
exit 0
