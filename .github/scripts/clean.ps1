<#
.SYNOPSIS
    ビルドとテストが生成した中間ファイル・成果物を削除する。

.DESCRIPTION
    bin / obj / TestResults / coverage / .nupkg / artifacts / .work を削除する。
    ソース、Git の履歴、VS Code の設定、ローカル版の記録は削除しない。
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path

$rootTargets = @(
    '.nupkg',
    'artifacts',
    'TestResults',
    'coverage',
    '.work'
)

$removed = [System.Collections.Generic.List[string]]::new()
foreach ($name in $rootTargets) {
    $path = Join-Path $repoRoot $name
    if (Test-Path -LiteralPath $path) {
        Remove-Item -LiteralPath $path -Recurse -Force
        $removed.Add($path)
    }
}

$directoryNames = @('bin', 'obj', 'TestResults', 'coverage')
$directories = @(Get-ChildItem -LiteralPath $repoRoot -Directory -Recurse -Force |
    Where-Object {
        $_.FullName -notmatch '[\\/]\.git([\\/]|$)' -and
        $_.Name -in $directoryNames
    })

foreach ($directory in @($directories | Sort-Object FullName -Descending)) {
    if (-not (Test-Path -LiteralPath $directory.FullName)) { continue }
    Remove-Item -LiteralPath $directory.FullName -Recurse -Force
    $removed.Add($directory.FullName)
}

Write-Host "中間ファイルを削除しました（$($removed.Count) 件）"
