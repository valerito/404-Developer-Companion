param([switch]$AssetsOnly)
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot\.."
New-Item -ItemType Directory -Force build,dist | Out-Null
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /lib:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF" /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:WindowsBase.dll /target:winexe /win32icon:pc\Null.ico /resource:firmware\Null404\looks.h,looks.h /out:build\Null404.exe /r:System.Web.Extensions.dll pc\Companion.cs pc\Progress.cs pc\UsbWatch.cs pc\Guild.cs pc\Activity.cs pc\Integrations.cs pc\AgentSettings.cs pc\Permissions.cs pc\DesktopAlerts.cs pc\CodexSessions.cs
if ($LASTEXITCODE) {throw 'Error de compilación de Windows'}
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /out:build\CodexTests.exe pc\CodexSessions.cs tests\CodexSessions.cs
if ($LASTEXITCODE) {throw 'Error compilando las pruebas de Codex'}
.\build\CodexTests.exe
if ($LASTEXITCODE) {throw 'Error leyendo eventos locales de Codex'}
.\tools\build-uninstaller.ps1
.\tools\build-installer.ps1
if ($AssetsOnly) {return}
arduino-cli compile --fqbn esp32:esp32:esp32c6:CDCOnBoot=cdc,PartitionScheme=huge_app,FlashSize=4M --output-dir build firmware/Null404
if ($LASTEXITCODE) {throw 'Error de compilación del firmware'}
Copy-Item build/Null404.ino.merged.bin dist/Null404.bin
Copy-Item build/Null404.ino.bin dist/Null404-app.bin
Get-FileHash -Path dist/Null404*,dist/Desinstalar-404.exe,dist/Instalar-404.html | ForEach-Object { $_.Hash.ToLower() + '  ' + (Split-Path -Leaf $_.Path) } | Set-Content dist/SHA256SUMS -Encoding ascii
python tests/check.py
if ($LASTEXITCODE) {throw 'Error de validación'}
