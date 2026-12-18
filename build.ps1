param([string]$OutputName='AniGif.exe')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
$oldTemp = $env:TEMP
$oldTmp = $env:TMP
try {
    $env:TEMP = [IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot 'build-temp')).FullName
    $env:TMP = $env:TEMP
    $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    & "$fx\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /win32manifest:app.manifest /win32icon:assets\berry.ico /resource:assets\holo.png,Holo.png /resource:assets\berry.png,Berry.png "/out:$OutputName" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xaml.dll "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\WindowsBase.dll" Studio.cs StudioStyle.cs MoonLayout.cs FloatingRecorder.cs RecordingControls.cs RecordingPopup.cs CapturedFrames.cs GifWriter.cs EditModel.cs Renderer.cs EditorPanel.cs EditSession.cs GifFiles.cs EffectsPanel.cs Decorations.cs GifPacking.cs MediaCodec.cs MediaImport.cs
    if ($LASTEXITCODE -ne 0) { throw '编译失败' }
} finally {
    $env:TEMP = $oldTemp
    $env:TMP = $oldTmp
    Pop-Location
}