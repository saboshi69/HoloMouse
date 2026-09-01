param(
    [Parameter(Mandatory = $true)][string]$PublishDirectory,
    [Parameter(Mandatory = $true)][string]$OutputPath
)

$ErrorActionPreference = 'Stop'
$publish = (Resolve-Path -LiteralPath $PublishDirectory).Path
$files = @(Get-ChildItem -LiteralPath $publish -Recurse -File | Sort-Object Name)
if ($files.Count -eq 0) {
    throw 'The publish directory is empty.'
}
if ($files | Where-Object { $_.DirectoryName -ne $publish }) {
    throw 'The MSI currently requires a flat publish directory. Keep SatelliteResourceLanguages set to en-US.'
}
if (-not ($files | Where-Object Name -eq 'HoloMouse.exe')) {
    throw 'The publish directory does not contain HoloMouse.exe.'
}
if (-not ($files | Where-Object Name -eq 'HoloMouse.spdx.json')) {
    throw 'Generate the SPDX SBOM before building the MSI.'
}

$lines = [Collections.Generic.List[string]]::new()
$lines.Add('<Include xmlns="http://wixtoolset.org/schemas/v4/wxs">')
foreach ($file in $files) {
    $id = switch ($file.Name) {
        'HoloMouse.exe' { 'HoloMouseExecutable'; break }
        'HoloMouse.spdx.json' { 'HoloMouseSbom'; break }
        default { 'Payload_' + ($file.Name -replace '[^A-Za-z0-9_.]', '_') }
    }
    $name = [Security.SecurityElement]::Escape($file.Name)
    $lines.Add("  <File Id=`"$id`" Source=`"`$(var.PublishDir)\$name`" KeyPath=`"no`" />")
}
$lines.Add('</Include>')

$parent = Split-Path -Parent $OutputPath
if ($parent) { New-Item -ItemType Directory -Force -Path $parent | Out-Null }
[IO.File]::WriteAllLines([IO.Path]::GetFullPath($OutputPath), $lines, [Text.UTF8Encoding]::new($false))
