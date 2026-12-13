<#
.SYNOPSIS
汎用規約（`.github/standards`）の指紋を更新し、コピーとのドリフトを検出する。

.DESCRIPTION
`.github/standards/README.md` が定める同期の手順を実行する（規則の本文は同文書が所有する）。

- 対象は `.github/standards/*.md` だけである（スキルと検証スクリプトはリポジトリごとの手順を持つため対象外）。
- `standards.lock.json` へ各ファイルの SHA-256 を記録する。
- `-Check` は、指紋と現在のファイルの不一致、および `-Target` のコピーとの不一致を報告する（終了コード 1）。
- `-Target` を指定すると、本フォルダの文書と指紋をコピー先へ書き込む。

.PARAMETER Target
コピー先のリポジトリ ルート（複数指定できる）。

.PARAMETER Check
書き換えずに、ドリフトだけを報告する（検証から呼ぶ）。

.EXAMPLE
pwsh -NoProfile -File .github/verify/syncStandards.ps1 -Check

.EXAMPLE
pwsh -NoProfile -File .github/verify/syncStandards.ps1 -Target <コピー先のリポジトリ ルート>
#>
[CmdletBinding()]
param(
    [string[]]$Target = @(),
    [switch]$Check
)

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$standardsDir = Join-Path $repoRoot '.github\standards'
$lockPath = Join-Path $standardsDir 'standards.lock.json'

if (-not (Test-Path -LiteralPath $standardsDir)) {
    Write-Host "汎用規約のフォルダがありません: $standardsDir"
    exit 1
}

# フォルダ配下の Markdown の指紋（ファイル名順で安定させる）
function Get-StandardsHashes([string]$Path) {
    # 改行は LF へ正規化してから測る（作業ツリーの改行は OS と .gitattributes で変わるため、生のバイト列では環境ごとに指紋が変わる）
    $hashes = [ordered]@{}
    foreach ($file in (Get-ChildItem -LiteralPath $Path -File -Filter '*.md' | Sort-Object Name)) {
        $bytes = [Text.UTF8Encoding]::new($false).GetBytes(([IO.File]::ReadAllText($file.FullName, [Text.UTF8Encoding]::new($false))).Replace("`r`n", "`n").Replace("`r", "`n"))
        $hashes[$file.Name] = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
    }

    return $hashes
}

function Compare-Hashes($Expected, $Actual) {
    $problems = [System.Collections.Generic.List[string]]::new()
    foreach ($name in $Expected.Keys) {
        if (-not $Actual.Contains($name)) {
            $problems.Add("不足: $name")
            continue
        }

        if ($Expected[$name] -ne $Actual[$name]) {
            $problems.Add("不一致: $name")
        }
    }

    foreach ($name in $Actual.Keys) {
        if (-not $Expected.Contains($name)) {
            $problems.Add("余分: $name")
        }
    }

    return $problems
}

$current = Get-StandardsHashes $standardsDir

if ($Check) {
    $problems = [System.Collections.Generic.List[string]]::new()
    if (-not (Test-Path -LiteralPath $lockPath)) {
        $problems.Add("指紋がありません: $lockPath")
    }
    else {
        $lock = Get-Content -LiteralPath $lockPath -Raw | ConvertFrom-Json
        $expected = [ordered]@{}
        foreach ($property in $lock.files.PSObject.Properties) {
            $expected[$property.Name] = [string]$property.Value
        }

        foreach ($problem in (Compare-Hashes $expected $current)) {
            $problems.Add($problem)
        }
    }

    foreach ($targetRoot in $Target) {
        $targetDir = Join-Path $targetRoot '.github\standards'
        if (-not (Test-Path -LiteralPath $targetDir)) {
            $problems.Add("コピー先に汎用規約がありません: $targetRoot")
            continue
        }

        $targetHashes = Get-StandardsHashes $targetDir
        foreach ($problem in (Compare-Hashes $current $targetHashes)) {
            $problems.Add("コピー先 $targetRoot : $problem")
        }
    }

    if ($problems.Count -eq 0) {
        Write-Host '汎用規約は同期しています'
        exit 0
    }

    $problems | ForEach-Object { Write-Host "  $_" }
    Write-Host "汎用規約のドリフト $($problems.Count) 件（正本を直したら -Target で配り、-Check で確かめる）"
    exit 1
}

# 指紋の更新と配布
$lockText = [ordered]@{
    version   = 1
    generator = 'syncStandards.ps1'
    files     = $current
} | ConvertTo-Json -Depth 4

$utf8 = [System.Text.UTF8Encoding]::new($false)
[System.IO.File]::WriteAllText($lockPath, $lockText + "`r`n", $utf8)

foreach ($targetRoot in $Target) {
    $targetDir = Join-Path $targetRoot '.github\standards'
    if (-not (Test-Path -LiteralPath $targetRoot)) {
        throw "コピー先がありません: $targetRoot"
    }

    New-Item -ItemType Directory -Force -Path $targetDir | Out-Null
    foreach ($file in (Get-ChildItem -LiteralPath $standardsDir -File -Filter '*.md')) {
        Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $targetDir $file.Name) -Force
    }

    [System.IO.File]::WriteAllText((Join-Path $targetDir 'standards.lock.json'), $lockText + "`r`n", $utf8)
    Write-Host "汎用規約を配布しました: $targetRoot"
}

Write-Host "汎用規約の指紋を更新しました（$($current.Count) ファイル）"
exit 0