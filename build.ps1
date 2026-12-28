# Builds bin\TimeoutTray.exe (portable) with the C# compiler that ships with Windows,
# and bin\TimeoutTray-Setup.exe (installer) if Inno Setup 6 is installed.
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

$iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if ($iscc) {
    & $iscc /Qp "$PSScriptRoot\setup\TimeoutTray.iss"
    if ($LASTEXITCODE) { throw 'Setup build failed.' }
    Write-Host "Built $bin\TimeoutTray-Setup.exe"
} else {
    Write-Host 'Skipped the installer, because Inno Setup 6 is not installed.'
}

if ($Test) {
    & $csc $options /target:exe /main:Tests "/out:$bin\Tests.exe" "$PSScriptRoot\src\*.cs" "$PSScriptRoot\tests\*.cs"
    if ($LASTEXITCODE) { throw 'Test build failed.' }
    & "$bin\Tests.exe"
    if ($LASTEXITCODE) { throw 'Tests failed.' }

    if (!$iscc) { return }
    $folder = "$env:TEMP\TimeoutTray setup test"
    $shortcut = "$([Environment]::GetFolderPath('Programs'))\TimeoutTray.lnk"
    $uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\TimeoutTray_is1'
    $runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
    if ((Test-Path $uninstallKey) -or (Get-ItemProperty $runKey).TimeoutTray) {
        Write-Host 'Skipped the setup test, because it would change your installed TimeoutTray or its startup option.'
        return
    }
    $setup = Start-Process "$bin\TimeoutTray-Setup.exe" "/VERYSILENT /SUPPRESSMSGBOXES /TASKS=startup `"/DIR=$folder`"" -Wait -PassThru
    if ($setup.ExitCode -or !(Test-Path $shortcut) -or !(Test-Path $uninstallKey) -or
        (Get-ItemProperty $runKey).TimeoutTray -ne "`"$folder\TimeoutTray.exe`"" -or
        (Get-FileHash "$folder\TimeoutTray.exe").Hash -ne (Get-FileHash "$bin\TimeoutTray.exe").Hash) { throw 'Install test failed.' }
    # Uninstalling must also work while the app is running.
    Start-Process "$folder\TimeoutTray.exe"
    Start-Sleep 1
    Start-Process "$folder\unins000.exe" '/VERYSILENT /SUPPRESSMSGBOXES' -Wait
    for ($i = 0; $i -lt 20 -and (Test-Path $folder); $i++) { Start-Sleep -Milliseconds 500 }
    if ((Test-Path $folder) -or (Test-Path $shortcut) -or (Test-Path $uninstallKey) -or
        (Get-ItemProperty $runKey).TimeoutTray) { throw 'Uninstall test failed.' }
    Write-Host 'Setup test passed.'
}
