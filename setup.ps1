param(
    [Parameter(Mandatory)][string]$Shortcut,
    [string]$Title,
    [switch]$StartAtLogin,
    [switch]$CheckOnly
)
$ErrorActionPreference = 'Stop'
$item = Get-Item -LiteralPath $Shortcut
if ($item.Extension -ne '.lnk') { throw 'Choose an Edge app shortcut (.lnk).' }
$shell = New-Object -ComObject WScript.Shell
$original = $shell.CreateShortcut($item.FullName)
if ((Split-Path $original.TargetPath -Leaf) -notin 'msedge_proxy.exe','msedge.exe' -or
    $original.Arguments -notmatch '(^|\s)--app-id=[a-p]{32}(\s|$)' -or
    !(Test-Path -LiteralPath $original.TargetPath -PathType Leaf)) {
    throw 'Choose the original shortcut of an installed Microsoft Edge web app.'
}
if (!$Title) { $Title = $item.BaseName }
$Title = $Title.Trim()
if (!$Title -or $Title.Length -ge 1023 -or $Title -match '[\r\n]') { throw 'Provide a single window title.' }
$folder = Join-Path $env:LOCALAPPDATA "Trayify\$($item.BaseName)"
$name = "Trayify - $($item.BaseName).lnk"
$links = @(Join-Path ([Environment]::GetFolderPath('Desktop')) $name)
if ($StartAtLogin) { $links += Join-Path ([Environment]::GetFolderPath('Startup')) $name }
foreach ($path in @($folder) + $links) {
    if (Test-Path -LiteralPath $path) { throw "Already exists. Move or rename it first. $path" }
}
if ($CheckOnly) { Write-Output 'Shortcut validation passed.'; return }
& "$PSScriptRoot\build.ps1"
New-Item -ItemType Directory -Path $folder | Out-Null
Copy-Item -LiteralPath "$PSScriptRoot\bin\Trayify.exe" -Destination $folder
Copy-Item -LiteralPath $item.FullName -Destination (Join-Path $folder 'Original.lnk')
Set-Content -LiteralPath (Join-Path $folder 'title.txt') -Value $Title -Encoding UTF8
foreach ($path in $links) {
    $link = $shell.CreateShortcut($path)
    $link.TargetPath = Join-Path $folder 'Trayify.exe'
    $link.WorkingDirectory = $folder
    if ($original.IconLocation) { $link.IconLocation = $original.IconLocation }
    if ($path -ne $links[0]) { $link.Arguments = '--tray' }
    $link.Save()
}
Write-Output "Open $($links[0])"
