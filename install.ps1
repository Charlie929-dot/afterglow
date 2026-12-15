[CmdletBinding()]
param([switch]$CheckOnly,[switch]$NoStart,[switch]$DesktopOnly)
$ErrorActionPreference='Stop'
$base=Join-Path $env:LOCALAPPDATA 'Afterglow'
$dest=Join-Path $base 'Desktop'
$exe=Join-Path $dest 'Afterglow.exe'
$bundle=Join-Path $PSScriptRoot 'Payload'
if(!(Test-Path "$bundle\Afterglow.exe")){
    $bundle=Join-Path $PSScriptRoot 'build'
    & "$PSScriptRoot\desktop\build.ps1" -Out $bundle
    if(!$DesktopOnly -and (Get-Command npm.cmd -ErrorAction SilentlyContinue)){
        Push-Location $PSScriptRoot
        try{
            Remove-Item Env:npm_config_allow_scripts -ErrorAction SilentlyContinue
            npm.cmd ci --include=dev --ignore-scripts --no-audit --no-fund
            if($LASTEXITCODE){throw 'npm ci failed. For desktop without browser integration use -DesktopOnly.'}
            npm.cmd run build
            if($LASTEXITCODE){throw 'Extension build failed'}
        }finally{Pop-Location}
    }
    $extension=Join-Path $PSScriptRoot 'dist'
}else{
    & "$bundle\Checks.exe"
    if($LASTEXITCODE){throw 'Native checks failed'}
    $extension=Join-Path $bundle 'Extension'
}
$include=(!$DesktopOnly -and (Test-Path "$extension\manifest.json"))
if($CheckOnly){Write-Output "PASS native package. Browser files present $include";return}
if(Test-Path $exe){
    $running=Get-Process Afterglow -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq $exe}
    if($running){
        Start-Process -FilePath $exe -ArgumentList '--quit' -WindowStyle Hidden -Wait
        foreach($item in $running){if(!$item.WaitForExit(10000)){throw 'Exit Afterglow from the tray before updating.'}}
    }
}
New-Item -ItemType Directory -Path $dest -Force | Out-Null
foreach($file in 'Afterglow.exe','Window.xaml','coast.png'){
    Copy-Item -LiteralPath (Join-Path $bundle $file) -Destination $dest -Force
}
# Version the host file so active Chrome sessions can finish with the old host.
if($include){
    $hash=(Get-FileHash "$bundle\Bridge.exe").Hash.Substring(0,16)
    $hostExe=Join-Path $dest "Bridge-$hash.exe"
    if(!(Test-Path $hostExe)){Copy-Item "$bundle\Bridge.exe" $hostExe}
    $target=Join-Path $dest 'Extension'
    New-Item -ItemType Directory -Path $target -Force | Out-Null
    Copy-Item "$extension\*" $target -Recurse -Force
    $config=Join-Path $dest 'host.json'
    $manifest=@{name='org.afterglow.desktop';description='Afterglow desktop rules';path=$hostExe;type='stdio';allowed_origins=@('chrome-extension://cpbhboneelailpjhnboofgnefgkhhdbg/')}
    [IO.File]::WriteAllText($config,($manifest|ConvertTo-Json),(New-Object Text.UTF8Encoding($false)))
    foreach($vendor in 'Google\Chrome','Microsoft\Edge','Chromium','Google\Chrome for Testing'){
        $key="HKCU:\Software\$vendor\NativeMessagingHosts\org.afterglow.desktop"
        New-Item -Path $key -Force | Out-Null
        Set-Item -LiteralPath $key -Value $config
    }
}
Copy-Item -Path "$PSScriptRoot\agent.mjs","$PSScriptRoot\uninstall.ps1","$PSScriptRoot\LICENSE" -Destination $dest -Force
$shell=New-Object -ComObject WScript.Shell
foreach($folder in 'Desktop','Programs'){
    $file=Join-Path ([Environment]::GetFolderPath($folder)) 'Afterglow.lnk'
    $lnk=$shell.CreateShortcut($file)
    if((Test-Path -LiteralPath $file) -and $lnk.Description -notin 'Afterglow focus browser','Afterglow desktop'){
        Write-Warning "Preserving unrelated $file"
        continue
    }
    $lnk.TargetPath=$exe
    $lnk.Arguments=''
    $lnk.WorkingDirectory=$dest
    $lnk.Description='Afterglow desktop'
    $lnk.IconLocation="$exe,0"
    $lnk.WindowStyle=1
    $lnk.Save()
}
if(!$NoStart){Start-Process -FilePath $exe}
Write-Output "Installed $exe"
Write-Output "Browser integration included $include"
