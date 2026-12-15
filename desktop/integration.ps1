# Interactive Windows acceptance check. Uses a private test instance and a disposable window.
param([switch]$Pinned)
$ErrorActionPreference='Stop'
if($Pinned){$env:AG_TEST_PIN='1'}
$work=Join-Path ([IO.Path]::GetTempPath()) ("afterglow-check-"+[Guid]::NewGuid().ToString('N'))
$env:AFTERGLOW_INBOX=$work
$env:AFTERGLOW_KEYS=Join-Path $work 'keys'
$agent=Join-Path $PSScriptRoot '..\agent.mjs'
& "$PSScriptRoot\build.ps1" -Out $work -Isolated
$now=[DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
$id=[guid]::NewGuid().ToString('N')
$state=@{english=$true;apps=@('agtestwindow');end=$now+600000;requests=@(@{id=$id;at=$now;target='agtestwindow';minutes=5;text='integration test'})}
$state|ConvertTo-Json -Depth 5|Set-Content -LiteralPath "$work\state.json" -Encoding UTF8
node $agent pair
if($LASTEXITCODE){throw 'pair failed'}
$app=Start-Process "$work\Afterglow.exe" -WindowStyle Hidden -ArgumentList '--tray' -PassThru
try{
    Start-Sleep -Seconds 3
    if(!(Test-Path "$work\policy.json")){throw 'No policy heartbeat'}
    $policy=Get-Content "$work\policy.json" -Raw | ConvertFrom-Json
    if($policy.until -ne $state.end){throw 'Desktop timeline not published'}
    @'
using System;
using System.Windows.Forms;
class Target {
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [STAThread] static int Main(){
    var w=new Form{Text="Afterglow guard test",Width=320,Height=120,TopMost=true};
    var t=new Timer{Interval=250};int n=0;bool blocked=false;
    t.Tick+=delegate {
        if(w.WindowState==FormWindowState.Minimized){blocked=true;w.Close();}
        else if(++n>45)w.Close();
        else if(n==1){w.Hide();w.Show();w.Activate();}
        if(n%4==0)System.IO.File.AppendAllText(Environment.GetEnvironmentVariable("AFTERGLOW_INBOX")+"\\target.log", " foreground="+(GetForegroundWindow()==w.Handle)+" "+w.WindowState);
    };
    t.Start();Application.Run(w);
    if(blocked)System.IO.File.WriteAllText(Environment.GetEnvironmentVariable("AFTERGLOW_INBOX")+"\\minimized","ok");
    return blocked?0:1;
 }
}
'@ | Set-Content "$work\target.cs"
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /r:System.Windows.Forms.dll "/out:$work\AGTestWindow.exe" "$work\target.cs"
    $window=Start-Process "$work\AGTestWindow.exe" -WindowStyle Hidden -PassThru
    $shell=New-Object -ComObject WScript.Shell
    Start-Sleep -Milliseconds 800
    $null=$shell.AppActivate($window.Id)
    if(!$window.WaitForExit(18000) -or !(Test-Path "$work\minimized")){Get-Content "$work\target.log";throw 'Test window was not minimized. Keep this desktop unlocked and foreground.'}
    $msg=@{jsonrpc='2.0';id=1;method='tools/call';params=@{name='afterglow_reply';arguments=@{id=$id;minutes=2;reply='Approved'}}}|ConvertTo-Json -Depth 6 -Compress
    $response=$msg | node $agent mcp | ConvertFrom-Json
    if($response.error){throw $response.error.message}
    if($response.result.isError){throw $response.result.content[0].text}
    Start-Sleep -Seconds 3
    $saved=Get-Content "$work\state.json" -Raw | ConvertFrom-Json
    if($saved.allow -ne 'agtestwindow' -or $saved.pass -lt ($now+90000) -or $saved.requests[0].answer -ne 'Approved'){
        $response|ConvertTo-Json -Depth 5
        $saved|Select-Object allow,pass,requests|ConvertTo-Json -Depth 4
        Get-ChildItem $work -Filter '*.json' | Select-Object Name
        throw 'Signed approval did not arrive'
    }
    Write-Output "PASS isolated window minimization and MCP signed grant. Pinned test window = $Pinned"
}finally{
    if(!$app.HasExited){
        Start-Process "$work\Afterglow.exe" -ArgumentList '--quit' -WindowStyle Hidden -Wait
        if(!$app.WaitForExit(6000)){throw 'Client did not exit'}
    }
    if((Resolve-Path $work).Path -eq $work -and (Split-Path $work -Parent) -eq [IO.Path]::GetTempPath().TrimEnd('\') -and (Split-Path $work -Leaf) -match '^afterglow-check-[a-f0-9]{32}$'){
        Remove-Item -LiteralPath $work -Recurse -Force
    }
}
