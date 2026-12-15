param([string]$Out = (Join-Path $PSScriptRoot '..\build'),[switch]$Preview,[switch]$Isolated)
$ErrorActionPreference='Stop'
$fx=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$compiler=Join-Path $fx 'csc.exe'
if(!(Test-Path $compiler)){throw 'Windows x64 and .NET Framework 4.8 are required.'}
New-Item -ItemType Directory -Force -Path $Out | Out-Null
$Out=(Resolve-Path $Out).Path
Push-Location $PSScriptRoot
try {
    $options=@('/nologo','/codepage:65001','/optimize+','/r:System.Web.Extensions.dll')
    if($Isolated){$options+='/define:ISOLATED_TEST'}
    & $compiler @options /target:winexe "/out:$Out\Afterglow.exe" "/lib:$fx\WPF" /r:WindowsBase.dll /r:PresentationCore.dll /r:PresentationFramework.dll /r:System.Xaml.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /win32icon:sunset.ico Engine.cs Desktop.cs Ocean.cs
    if($LASTEXITCODE){throw 'Desktop compilation failed'}
    & $compiler @options /target:exe "/out:$Out\Bridge.exe" Engine.cs Bridge.cs
    if($LASTEXITCODE){throw 'Browser host compilation failed'}
    Copy-Item -Path Window.xaml,coast.png -Destination $Out -Force
    & $compiler @options /target:exe "/out:$Out\Checks.exe" Engine.cs Checks.cs
    if($LASTEXITCODE){throw 'Test compilation failed'}
    & "$Out\Checks.exe"
    if($LASTEXITCODE){throw 'Native tests failed'}
    if($Preview){
        foreach($lang in 'zh','en'){
            $dest=Join-Path (Split-Path $PSScriptRoot) "preview-desktop-$lang.png"
            $p=Start-Process "$Out\Afterglow.exe" -WindowStyle Hidden -ArgumentList "--preview $lang ""$dest""" -Wait -PassThru
            if($p.ExitCode){throw "Preview failed. See $dest.error"}
        }
    }
} finally {Pop-Location}
