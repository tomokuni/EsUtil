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
$refMap = [ordered]@{}
$metadata = [ordered]@{}
if ($documents[0].metadata) {
    foreach ($property in $documents[0].metadata.PSObject.Properties) {
        if ($property.Name -ne 'component') {
            $metadata[$property.Name] = $property.Value
        }
    }
}
$metadata['timestamp'] = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')

# ルートと依存コンポーネントを先に集約し、bom-ref を正規キーへリマップする。
foreach ($document in $documents) {
    if ($document.metadata -and $document.metadata.component) {
        $root = $document.metadata.component
        $rootPurl = ''
        if ($root.PSObject.Properties.Name -contains 'purl') { $rootPurl = [string]$root.purl }
        $rootBomRef = ''
        if ($root.PSObject.Properties.Name -contains 'bom-ref') { $rootBomRef = [string]$root.'bom-ref' }
        $rootName = [string]$root.name
        $rootVersion = [string]$root.version
        $rootKey = if ($rootPurl) { $rootPurl } elseif ($rootBomRef) { $rootBomRef } else { "name:$rootName@$rootVersion" }
        if ($root.PSObject.Properties.Name -contains 'bom-ref') {
            $root.'bom-ref' = $rootKey
        } else {
            $root | Add-Member -NotePropertyName 'bom-ref' -NotePropertyValue $rootKey
        }
        if (-not $components.Contains($rootKey)) { $components[$rootKey] = $root }
        if ($rootBomRef) { $refMap[$rootBomRef] = $rootKey }
        if ($rootPurl) { $refMap[$rootPurl] = $rootKey }
    }

    foreach ($component in @($document.components)) {
        if ($null -eq $component) { continue }
        $name = [string]$component.name
        $version = [string]$component.version
        $purl = ''
        if ($component.PSObject.Properties.Name -contains 'purl') { $purl = [string]$component.purl }
        $bomRef = ''
        if ($component.PSObject.Properties.Name -contains 'bom-ref') { $bomRef = [string]$component.'bom-ref' }

        $key = if ($purl) { $purl } elseif ($bomRef) { $bomRef } else { "name:$name@$version" }
        if ($component.PSObject.Properties.Name -contains 'bom-ref') {
            $component.'bom-ref' = $key
        } else {
            $component | Add-Member -NotePropertyName 'bom-ref' -NotePropertyValue $key
        }
        if (-not $components.Contains($key)) { $components[$key] = $component }
        if ($bomRef) { $refMap[$bomRef] = $key }
        if ($purl) { $refMap[$purl] = $key }
    }
}

foreach ($document in $documents) {
    foreach ($dependency in @($document.dependencies)) {
        if ($null -eq $dependency) { continue }
        $ref = [string]$dependency.ref
        if (-not $ref) { continue }
        $refKey = if ($refMap.Contains($ref)) { [string]$refMap[$ref] } else { "ref:$ref" }

        $dependsOn = [ordered]@{}
        foreach ($value in @($dependency.dependsOn)) {
            if ($value) {
                $raw = [string]$value
                $dependsOnKey = if ($refMap.Contains($raw)) { [string]$refMap[$raw] } else { "ref:$raw" }
                $dependsOn[$dependsOnKey] = $dependsOnKey
            }
        }

        if (-not $dependencies.Contains($refKey)) {
            $dependencies[$refKey] = [ordered]@{
                ref = $refKey
                dependsOn = @()
            }
        }

        $existing = $dependencies[$refKey].dependsOn
        $combined = [ordered]@{}
        foreach ($value in @($existing)) { if ($value) { $combined[[string]$value] = [string]$value } }
        foreach ($value in @($dependsOn.Keys)) { if ($value) { $combined[$value] = $value } }
        $dependencies[$refKey].dependsOn = @($combined.Keys)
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
