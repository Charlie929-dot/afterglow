$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    & "$PSScriptRoot\desktop\build.ps1" -Preview
    npm.cmd run build
    if($LASTEXITCODE){throw 'Extension build failed'}
    $root=Join-Path $PSScriptRoot 'release'
    $stage=Join-Path $root ([Guid]::NewGuid().ToString('N'))
    $dest=Join-Path $stage 'Payload'
    New-Item -ItemType Directory -Path $dest -Force | Out-Null
    Copy-Item -Path Install.cmd,install.ps1,uninstall.ps1,README.md,LICENSE,agent.mjs -Destination $stage
    Copy-Item -Path build\Afterglow.exe,build\Bridge.exe,build\Checks.exe,build\Window.xaml,build\coast.png -Destination $dest
    Copy-Item -LiteralPath dist -Destination "$dest\Extension" -Recurse
    Copy-Item node_modules\@fontsource-variable\outfit\LICENSE "$stage\Outfit-LICENSE.txt"
    Copy-Item node_modules\lucide\LICENSE "$stage\Lucide-LICENSE.txt"
    $zip=Join-Path $root 'Afterglow-Windows-x64.zip'
    Compress-Archive -Path "$stage\*" -DestinationPath $zip -Force
    $hash=(Get-FileHash $zip).Hash
    [IO.File]::WriteAllText("$zip.sha256","$hash  Afterglow-Windows-x64.zip")
    Write-Output $hash
} finally {Pop-Location}
