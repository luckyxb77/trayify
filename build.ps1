$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$out = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force -Path $out | Out-Null
& "$framework\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 "/out:$out\Trayify.exe" "/lib:$framework\WPF" /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:WindowsBase.dll "$PSScriptRoot\src\Trayify.cs"
if ($LASTEXITCODE) { throw 'Trayify build failed.' }
