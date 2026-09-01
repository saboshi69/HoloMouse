param(
    [Parameter(Mandatory = $true)][string]$PublishDirectory,
    [Parameter(Mandatory = $true)][string]$OutputPath,
    [Parameter(Mandatory = $true)][string]$Version
)

$ErrorActionPreference = 'Stop'
$publish = (Resolve-Path -LiteralPath $PublishDirectory).Path
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$resolvedOutput = [IO.Path]::GetFullPath($OutputPath)
$sourceFiles = @(Get-ChildItem -LiteralPath $publish -Recurse -File |
    Where-Object { $_.FullName -ne $resolvedOutput } |
    Sort-Object FullName)

$files = @()
$verificationHashes = @()
for ($index = 0; $index -lt $sourceFiles.Count; $index++) {
    $file = $sourceFiles[$index]
    $relativeName = $file.FullName.Substring($publish.Length).TrimStart('\').Replace('\', '/')
    $sha1 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA1).Hash.ToLowerInvariant()
    $sha256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    $verificationHashes += $sha1
    $safeName = $relativeName -replace '[^A-Za-z0-9.-]', '-'
    $files += [ordered]@{
        fileName = './' + $relativeName
        SPDXID = "SPDXRef-File-$($index + 1)-$safeName"
        checksums = @(
            [ordered]@{ algorithm = 'SHA1'; checksumValue = $sha1 },
            [ordered]@{ algorithm = 'SHA256'; checksumValue = $sha256 }
        )
        licenseConcluded = 'NOASSERTION'
        copyrightText = 'NOASSERTION'
    }
}

$verificationText = ($verificationHashes | Sort-Object) -join ''
$verificationBytes = [Text.Encoding]::UTF8.GetBytes($verificationText)
$verificationDigest = [Security.Cryptography.SHA1]::Create().ComputeHash($verificationBytes)
$verificationCode = ([BitConverter]::ToString($verificationDigest)).Replace('-', '').ToLowerInvariant()

$packages = @()
$seenPackages = @{}
$packageJson = dotnet list (Join-Path $repo 'HoloMouse.sln') package --include-transitive --format json | ConvertFrom-Json
foreach ($project in $packageJson.projects) {
    foreach ($framework in $project.frameworks) {
        $dependencies = @($framework.topLevelPackages) + @($framework.transitivePackages)
        foreach ($dependency in $dependencies) {
            $packageKey = "$($dependency.id)@$($dependency.resolvedVersion)"
            if ($seenPackages.ContainsKey($packageKey)) { continue }
            $seenPackages[$packageKey] = $true
            $packages += [ordered]@{
                name = $dependency.id
                SPDXID = 'SPDXRef-Package-' + (($dependency.id + '-' + $dependency.resolvedVersion) -replace '[^A-Za-z0-9.-]', '-')
                versionInfo = $dependency.resolvedVersion
                downloadLocation = 'https://www.nuget.org/packages/' + $dependency.id + '/' + $dependency.resolvedVersion
                filesAnalyzed = $false
                licenseConcluded = 'NOASSERTION'
                licenseDeclared = 'NOASSERTION'
                copyrightText = 'NOASSERTION'
            }
        }
    }
}

$holoMousePackage = [ordered]@{
    name = 'HoloMouse'
    SPDXID = 'SPDXRef-Package-HoloMouse'
    versionInfo = $Version
    downloadLocation = 'https://github.com/saboshi69/HoloMouse'
    filesAnalyzed = $true
    packageVerificationCode = [ordered]@{ packageVerificationCodeValue = $verificationCode }
    licenseConcluded = 'MIT'
    licenseDeclared = 'MIT'
    copyrightText = 'Copyright (c) 2026 HoloMouse contributors'
}

$relationships = @([ordered]@{
    spdxElementId = 'SPDXRef-DOCUMENT'
    relationshipType = 'DESCRIBES'
    relatedSpdxElement = 'SPDXRef-Package-HoloMouse'
})
$relationships += @($files | ForEach-Object {
    [ordered]@{
        spdxElementId = 'SPDXRef-Package-HoloMouse'
        relationshipType = 'CONTAINS'
        relatedSpdxElement = $_.SPDXID
    }
})
$relationships += @($packages | ForEach-Object {
    [ordered]@{
        spdxElementId = 'SPDXRef-Package-HoloMouse'
        relationshipType = 'DEPENDS_ON'
        relatedSpdxElement = $_.SPDXID
    }
})

$document = [ordered]@{
    spdxVersion = 'SPDX-2.3'
    dataLicense = 'CC0-1.0'
    SPDXID = 'SPDXRef-DOCUMENT'
    name = "HoloMouse-$Version"
    documentNamespace = "https://github.com/saboshi69/HoloMouse/sbom/$Version/$([guid]::NewGuid())"
    creationInfo = [ordered]@{
        created = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
        creators = @('Tool: HoloMouse-Generate-Sbom.ps1', 'Organization: HoloMouse contributors')
    }
    packages = @($holoMousePackage) + $packages
    files = @($files)
    relationships = @($relationships)
}

$parent = Split-Path -Parent $OutputPath
if ($parent) { New-Item -ItemType Directory -Force -Path $parent | Out-Null }
$json = $document | ConvertTo-Json -Depth 12
[IO.File]::WriteAllText([IO.Path]::GetFullPath($OutputPath), $json, [Text.UTF8Encoding]::new($false))
