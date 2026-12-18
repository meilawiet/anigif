# Install the pinned Windows x64 FFmpeg executable locally, without Python.
[CmdletBinding()]
param([string]$WheelPath)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$dir = Join-Path $PSScriptRoot 'tools\ffmpeg'
$target = Join-Path $dir 'ffmpeg.exe'
$exeHash = '3256173f3f8bffd7df12227c68adf68025edb1832273a9530688a7bb1ed8edec'
$wheelHash = 'c5d528e1daa9c17c71d7a600c31e1a0983ca739a20dd014159b2b7431b0b1ea7'
if (Test-Path -LiteralPath $target) {
    if ((Get-FileHash -LiteralPath $target).Hash -eq $exeHash) {
        Write-Output "FFmpeg is ready: $target"
        return
    }
    throw "A different FFmpeg already exists. Keep or relocate it before installing: $target"
}
$tmp = [IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot 'build-temp')).FullName
$id = [Guid]::NewGuid().ToString('N')
$download = Join-Path $tmp "$id.whl"
$staged = Join-Path $tmp "$id.exe"
$oldTemp = $env:TEMP
$oldTmp = $env:TMP
try {
    $env:TEMP = $env:TMP = $tmp
    if (-not $WheelPath) {
        $pkg = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $dir 'package.json') | ConvertFrom-Json
        if ($pkg.url -notlike 'https://files.pythonhosted.org/packages/*') { throw 'Unexpected package host' }
        Invoke-WebRequest -UseBasicParsing -Uri $pkg.url -OutFile $download -TimeoutSec 300
        $WheelPath = $download
    }
    if ((Get-FileHash -LiteralPath $WheelPath).Hash -ne $wheelHash) { throw 'FFmpeg package SHA-256 mismatch' }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $WheelPath).Path)
    try {
        $entry = $zip.GetEntry('imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe')
        if ($null -eq $entry -or $entry.Length -ne 105423872) { throw 'Unexpected FFmpeg archive' }
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $staged)
    } finally { $zip.Dispose() }
    if ((Get-FileHash -LiteralPath $staged).Hash -ne $exeHash) { throw 'FFmpeg binary SHA-256 mismatch' }
    [IO.File]::Move($staged,$target)
    Write-Output "FFmpeg installed: $target"
} finally {
    $env:TEMP = $oldTemp
    $env:TMP = $oldTmp
    if (Test-Path -LiteralPath $staged) { Remove-Item -LiteralPath $staged }
    if (Test-Path -LiteralPath $download) { Remove-Item -LiteralPath $download }
}