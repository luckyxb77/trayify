$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$out = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force -Path $out | Out-Null
& "$framework\csc.exe" /nologo /target:winexe "/win32icon:$PSScriptRoot\assets\Trayify.ico" /optimize+ /codepage:65001 "/out:$out\Trayify.exe" "/lib:$framework\WPF" /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:WindowsBase.dll /r:PresentationCore.dll /r:PresentationFramework.dll /r:System.Xaml.dll /r:Microsoft.CSharp.dll "$PSScriptRoot\src\*.cs"
if ($LASTEXITCODE) { throw 'Trayify build failed.' }
