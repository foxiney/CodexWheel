#requires -Version 5.1
<#
.SYNOPSIS
Build CodexWheel offline with the Windows .NET Framework C# compiler.
.PARAMETER Test
Run the tests as both 32-bit and 64-bit processes on a 64-bit OS.
.PARAMETER Package
Run the tests and create the Windows ZIP and SHA-256 checksums in dist.
#>
[CmdletBinding()]
param(
    [switch] $Test,
    [switch] $Package
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
    throw 'Build CodexWheel on Windows with .NET Framework 4.8.'
}
$framework = if ([Environment]::Is64BitOperatingSystem) { 'Framework64' } else { 'Framework' }
$compiler = Join-Path $env:WINDIR "Microsoft.NET\$framework\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw "The .NET Framework compiler was not found at $compiler"
}

$obj = Join-Path $PSScriptRoot 'obj'
$dist = Join-Path $PSScriptRoot 'dist'
$app = Join-Path $obj 'CodexWheel.exe'
$exe = Join-Path $dist 'CodexWheel.exe'
[void] [IO.Directory]::CreateDirectory($obj)
[void] [IO.Directory]::CreateDirectory($dist)

$options = @('/nologo', '/langversion:5', '/codepage:65001', '/optimize+', '/warn:4', '/warnaserror+')
$sources = @(Get-ChildItem -LiteralPath "$PSScriptRoot\src" -Filter '*.cs' -File | Sort-Object Name |
    Select-Object -ExpandProperty FullName)
$appOptions = @('/target:winexe', '/platform:anycpu', "/out:$app",
    "/win32icon:$PSScriptRoot\assets\CodexWheel.ico", "/win32manifest:$PSScriptRoot\src\app.manifest")

& $compiler @options @appOptions @sources
if ($LASTEXITCODE -ne 0) { throw "Application build failed (exit $LASTEXITCODE)." }

if ($Test -or $Package) {
    $tests = @(Get-ChildItem -LiteralPath "$PSScriptRoot\tests" -Filter '*.cs' -File | Sort-Object Name |
        Select-Object -ExpandProperty FullName)
    $platforms = @('x86')
    if ([Environment]::Is64BitOperatingSystem) { $platforms += 'x64' }
    foreach ($platform in $platforms) {
        $runner = Join-Path $obj "WheelTests.$platform.exe"
        & $compiler @options /target:exe /main:WheelTests "/platform:$platform" "/out:$runner" @sources @tests
        if ($LASTEXITCODE -ne 0) { throw "Test build failed for $platform (exit $LASTEXITCODE)." }
        & $runner
        if ($LASTEXITCODE -ne 0) { throw "Tests failed for $platform (exit $LASTEXITCODE)." }
    }
}

Copy-Item -LiteralPath $app -Destination $exe -Force
Write-Host "Built $exe"
if (-not $Package) { return }

$info = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
$version = '{0}.{1}.{2}' -f $info.FileMajorPart, $info.FileMinorPart, $info.FileBuildPart
$zip = Join-Path $dist "CodexWheel-v$version-windows.zip"
$docs = @('README.md', 'README.en.md', 'LICENSE', 'docs/panel-zh.png', 'docs/panel-en.png', 'docs/TESTING.md')
foreach ($entry in $docs) {
    if (-not (Test-Path -LiteralPath "$PSScriptRoot\$entry" -PathType Leaf)) {
        throw "Missing required package file: $entry"
    }
}

# Keep the archive independent of any other files in the working tree or dist.
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$stream = [IO.File]::Create($zip)
try {
    $archive = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create)
    try {
        [void] [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $exe, 'CodexWheel.exe')
        foreach ($entry in $docs) {
            [void] [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, "$PSScriptRoot\$entry", $entry)
        }
    } finally { $archive.Dispose() }
} finally { $stream.Dispose() }

$checksums = foreach ($file in @($zip, $exe)) {
    $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
    '{0}  {1}' -f $hash, [IO.Path]::GetFileName($file)
}
[IO.File]::WriteAllText("$dist\SHA256SUMS.txt", ($checksums -join "`n") + "`n", [Text.Encoding]::ASCII)
Write-Host "Packaged $zip"
$checksums
