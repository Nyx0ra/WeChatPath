param([switch]$Test,[string]$OutDir=$PSScriptRoot)
$ErrorActionPreference="Stop"
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$refs = @("/r:System.Runtime.WindowsRuntime.dll","/r:System.Runtime.dll","/r:System.Runtime.InteropServices.WindowsRuntime.dll","/r:$fx\WPF\WindowsBase.dll")
foreach($n in "Media","Foundation","Graphics","Globalization","Storage"){ $refs += "/r:$env:WINDIR\System32\WinMetadata\Windows.$n.winmd" }
$src=Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | Where-Object {$Test -or $_.Name -ne 'Tests.cs'} | Select-Object -ExpandProperty FullName
$opts=@('/nologo','/codepage:65001','/platform:x64','/optimize+','/warnaserror')
if ($Test) {
    $dest=Join-Path $OutDir 'Tests.exe'
    $opts+='/main:Tests'
} else {
    $dest=Join-Path $OutDir 'WeChatPath.exe'
    $opts+='/target:winexe'
    $opts+='/main:Program'
    if(Test-Path "$PSScriptRoot\icon.ico"){$opts+="/win32icon:$PSScriptRoot\icon.ico"}
}
& "$fx\csc.exe" @opts @refs "/out:$dest" @src
if ($LASTEXITCODE -ne 0){throw "Compilation failed"}
if($Test){& $dest; if($LASTEXITCODE -ne 0){throw "Test failed"}}
