# Builds bin\TimeoutTray.exe with the C# compiler that ships with Windows.
# -Test also builds and runs the tests, which briefly change and then restore your power and screen saver settings.
param([switch]$Test)

$ErrorActionPreference = 'Stop'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$bin = "$PSScriptRoot\bin"
$options = '/nologo', '/optimize', '/warnaserror', "/win32manifest:$PSScriptRoot\src\app.manifest",
    "/win32icon:$PSScriptRoot\src\app.ico", "/resource:$PSScriptRoot\src\app.ico,app.ico",
    '/reference:System.Windows.Forms.dll', '/reference:System.Drawing.dll'
New-Item -ItemType Directory -Force $bin | Out-Null

& $csc $options /target:winexe "/out:$bin\TimeoutTray.exe" "$PSScriptRoot\src\*.cs"
if ($LASTEXITCODE) { throw 'Build failed. If TimeoutTray is running, exit it first.' }
Write-Host "Built $bin\TimeoutTray.exe"

if ($Test) {
    & $csc $options /target:exe /main:Tests "/out:$bin\Tests.exe" "$PSScriptRoot\src\*.cs" "$PSScriptRoot\tests\*.cs"
    if ($LASTEXITCODE) { throw 'Test build failed.' }
    & "$bin\Tests.exe"
    if ($LASTEXITCODE) { throw 'Tests failed.' }
}
