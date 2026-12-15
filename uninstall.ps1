$ErrorActionPreference='Stop'
$base=Join-Path $env:LOCALAPPDATA 'Afterglow'
$dir=Join-Path $base 'Desktop'
$exe=Join-Path $dir 'Afterglow.exe'
if(!(Test-Path -LiteralPath $exe)){throw 'Afterglow desktop is not installed.'}
if((Get-Item -LiteralPath $dir).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected redirected app folder.'}
$proc=Get-Process Afterglow -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq $exe}
if($proc){
    Start-Process $exe -ArgumentList '--quit' -WindowStyle Hidden -Wait
    foreach($p in $proc){if(!$p.WaitForExit(10000)){throw 'Please quit Afterglow first.'}}
}
foreach($vendor in 'Google\Chrome','Microsoft\Edge','Chromium','Google\Chrome for Testing'){
    $key="HKCU:\Software\$vendor\NativeMessagingHosts\org.afterglow.desktop"
    if((Test-Path $key) -and (Get-Item $key).GetValue('') -eq "$dir\host.json"){Remove-Item -LiteralPath $key}
}
$shell=New-Object -ComObject WScript.Shell
foreach($folder in 'Desktop','Programs'){
    $file=Join-Path ([Environment]::GetFolderPath($folder)) 'Afterglow.lnk'
    if((Test-Path -LiteralPath $file) -and $shell.CreateShortcut($file).TargetPath -eq $exe){Remove-Item -LiteralPath $file}
}
$run='HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if((Get-Item $run).GetValue('Afterglow') -eq """$exe"" --tray"){Remove-ItemProperty -LiteralPath $run -Name Afterglow}
if((Resolve-Path -LiteralPath $dir).Path -ne (Join-Path $env:LOCALAPPDATA 'Afterglow\Desktop')){throw 'Unexpected path'}
Remove-Item -LiteralPath $dir -Recurse -Force
Write-Output 'Desktop removed. Personal data and browser profiles retained. Remove the extension in your browser.'
