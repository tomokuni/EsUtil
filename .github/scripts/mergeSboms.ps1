<#
.SYNOPSIS
    複数のソリューション SBOM をリリース全体の 1 ファイルへ集約する。

.DESCRIPTION
    components と dependencies をプロジェクト/解決単位で重複を避けながら統合する。
    ソリューションごとのファイルは診断用に InputDirectoryへ残す。

.PARAMETER InputDirectory
    ソリューションごとの *.sbom.cdx.json があるフォルダー。

.PARAMETER Output
    集約後の SBOM の出力先。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$InputDirectory,

    [Parameter(Mandatory)]
    [string]$Output
)

$ErrorActionPreference = 'Stop'
$enc = [Text.UTF8Encoding]::new($false)

$inputRoot = (Resolve-Path -LiteralPath $InputDirectory).Path
$outputFullPath = [IO.Path]::GetFullPath($Output)
$outputDirectory = [IO.Path]::GetDirectoryName($outputFullPath)
if (-not (Test-Path -LiteralPath $outputDirectory)) {
    [void](New-Item -ItemType Directory -Path $outputDirectory -Force)
}

$files = @(
    Get-ChildItem -LiteralPath $inputRoot -File -Filter '*.sbom.cdx.json' |
        Where-Object { $_.FullName -ne $outputFullPath }
)
if ($files.Count -eq 0) { throw "集約対象の SBOM がありません: $inputRoot" }

$documents = [System.Collections.Generic.List[object]]::new()
$specVersion = ''
foreach ($file in $files) {
    $json = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($json.bomFormat -ne 'CycloneDX') { throw "CycloneDX ではない SBOM です: $($file.FullName)" }
    if (-not $specVersion) { $specVersion = [string]$json.specVersion }
    if ([string]$json.specVersion -ne $specVersion) {
        throw "SBOM の specVersion が一致しません: $($file.Name)（$($json.specVersion) / $specVersion）"
    }
    $documents.Add($json)
}

$components = [ordered]@{}
$dependencies = [ordered]@{}
$metadata = [ordered]@{}
if ($documents[0].metadata) {
    foreach ($property in $documents[0].metadata.PSObject.Properties) {
        if ($property.Name -ne 'component') {
            $metadata[$property.Name] = $property.Value
        }
    }
}
$metadata['timestamp'] = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')

foreach ($document in $documents) {
    foreach ($component in @($document.components)) {
        if ($null -eq $component) { continue }
        $name = [string]$component.name
        $version = [string]$component.version
        $purl = ''
        if ($component.PSObject.Properties.Name -contains 'purl') { $purl = [string]$component.purl }
        $bomRef = ''
        if ($component.PSObject.Properties.Name -contains 'bom-ref') { $bomRef = [string]$component.'bom-ref' }

        $key = if ($purl) { "purl:$purl" } elseif ($bomRef) { "ref:$bomRef" } else { "name:$name@$version" }
        if (-not $components.Contains($key)) { $components[$key] = $component }
    }

    foreach ($dependency in @($document.dependencies)) {
        if ($null -eq $dependency) { continue }
        $ref = [string]$dependency.ref
        if (-not $ref) { continue }

        $dependsOn = [ordered]@{}
        foreach ($value in @($dependency.dependsOn)) {
            if ($value) { $dependsOn[[string]$value] = [string]$value }
        }

        if ($dependencies.Contains($ref)) {
            foreach ($value in @($dependency.dependsOn)) {
                if ($value) { $dependsOn[[string]$value] = [string]$value }
            }
        } else {
            $dependencies[$ref] = [ordered]@{
                ref = $ref
                dependsOn = @()
            }
        }

        $existing = $dependencies[$ref].dependsOn
        $combined = [ordered]@{}
        foreach ($value in @($existing)) { if ($value) { $combined[[string]$value] = [string]$value } }
        foreach ($value in @($dependsOn.Keys)) { if ($value) { $combined[$value] = $value } }
        $dependencies[$ref].dependsOn = @($combined.Keys)
    }
}

$aggregate = [ordered]@{
    bomFormat = 'CycloneDX'
    specVersion = $specVersion
    serialNumber = "urn:uuid:$([guid]::NewGuid().ToString())"
    version = 1
    metadata = [pscustomobject]$metadata
    components = @($components.Values)
    dependencies = @($dependencies.Values)
}

$jsonText = $aggregate | ConvertTo-Json -Depth 100
[IO.File]::WriteAllText($outputFullPath, $jsonText + "`n", $enc)

Write-Output "集約 SBOM を作成しました: $outputFullPath（components $($components.Count) 件 / dependencies $($dependencies.Count) 件）"
