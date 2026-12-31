# Builds the program with the compiler that Windows brings along. -Main and -Out build a test instead.
param([string]$Main = 'App', [string]$Out = '', [string[]]$Add = @(), [string[]]$Skip = @(), [switch]$Lite)
$Skip = $Skip -split ','; $Add = $Add -replace '/', '\' -split ','; $Out = $Out -replace '/', '\'     # with powershell -File a list comes as one text
# -Lite: without alchemy. The code that plays it is not in that program.
$define = @(); if ($Lite) { $define = @('/define:LITE'); $Skip += 'Player.cs', 'Timing.cs' }
$f = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $m = "$env:WINDIR\System32\WinMetadata"
$facade = (Get-ChildItem "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\*\System.Runtime.dll","$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Runtime.InteropServices.WindowsRuntime\*\*.dll","$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Threading.Tasks\*\System.Threading.Tasks.dll").FullName
$refs = $facade + (@('Foundation','Graphics','Media','Globalization','Storage') | ForEach-Object { "$m\Windows.$_.winmd" }) | ForEach-Object { "/r:$_" }
$src = @(Get-ChildItem "$PSScriptRoot\src\*.cs","$PSScriptRoot\src\watch\*.cs","$PSScriptRoot\src\macro\*.cs","$PSScriptRoot\src\look\*.cs" | Where-Object { $Skip -notcontains $_.Name } | ForEach-Object { $_.FullName }) + @($Add | ForEach-Object { "$PSScriptRoot\$_" })
$kind = if ($Main -eq 'App') { 'winexe' } else { 'exe' }     # only the tests have a console
if (-not $Out) { $Out = if ($Lite) { 'Dao Protector Lite.exe' } else { 'Dao Protector.exe' } }
$icon = "$PSScriptRoot\src\icon.ico"; $art = if (Test-Path $icon) { @("/win32icon:$icon", "/resource:$icon,icon.ico") } else { @() }
$art += Get-ChildItem "$PSScriptRoot\src\theme\*.*" | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
& "$f\csc.exe" /nologo /optimize /platform:x64 "/target:$kind" "/out:$PSScriptRoot\$Out" "/main:$Main" $define $art $refs $src
exit $LASTEXITCODE
