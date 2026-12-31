<#
.SYNOPSIS
    配布対象の `packages.lock.json` を、現在の `Directory.Packages.props` に合わせて作り直す。

.DESCRIPTION
    `packages.lock.json` は配布対象の復元結果を固定する（規則は `.github/ビルド設定規約.md` の「パッケージの版と復元」）。

    **版を変えたときの更新は CI が行う**（`.github/workflows/locks.yml` が main 向け Pull Request で
    このスクリプトを実行し、差分があれば自動コミットする）。 このスクリプトは、その CI と、
    手元で先に直したいとき（fork の Pull Request など）が使う。

    更新しないと CI の `-p:RestoreLockedMode=true` が `NU1004` で失敗する。

    配布対象は `src/*.csproj` のみである。テスト・サンプル・`EsUtil.SampleKit`は復元せず lock を作らない。

.EXAMPLE
    pwsh -NoProfile -File .github/scripts/updateLocks.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
Set-Location $repoRoot

. (Join-Path $PSScriptRoot '..\verify\VerifyCommon.ps1')

$projects = @(git ls-files --cached --others --exclude-standard -- '*.csproj' |
    Where-Object {
        $_ -match '(^|[\\/])src[\\/][^\\/]+\.csproj$' -and
        $_ -notmatch '^EsUtil\.SampleKit[\\/]' -and
        $_ -notmatch '\.(Tests|UiTests|Sample|SampleKit)\.csproj$'
    } |
    Sort-Object)

if ($projects.Count -eq 0) { throw '配布対象の src プロジェクトを取得できません' }

foreach ($project in $projects) {
    Write-Host "lock を更新しています: $project"
    # --force-evaluate: 復元結果が最新でも評価し直す（lock の要求範囲だけが変わった場合に必要）
    & dotnet restore $project --force-evaluate -p:EsUtilVersionCheck=false
    if ($LASTEXITCODE -ne 0) { throw "lock の更新に失敗しました（$project、終了コード $LASTEXITCODE）" }
}

# lock と Directory.Packages.props の食い違いを、CI と同じ条件（ロック済みモード）で確かめる
foreach ($project in $projects) {
    & dotnet restore $project -p:RestoreLockedMode=true -p:EsUtilVersionCheck=false
    if ($LASTEXITCODE -ne 0) { throw "ロック済みモードの復元に失敗しました（$project、終了コード $LASTEXITCODE）" }
}

$changed = @(git status --porcelain -- '*/packages.lock.json' 'packages.lock.json')
Write-Host "lock を更新しました（変更 $($changed.Count) 件）。"
$changed | ForEach-Object { "  $_" }