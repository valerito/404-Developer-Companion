param([switch]$AssetsOnly)
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot\.."
New-Item -ItemType Directory -Force dist | Out-Null
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /lib:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF" /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:WindowsBase.dll /target:winexe /win32icon:pc\Null.ico /out:dist\Null404-Setup.exe /r:System.Web.Extensions.dll pc\Companion.cs pc\Activity.cs pc\Integrations.cs pc\AgentSettings.cs pc\Permissions.cs pc\DesktopAlerts.cs
if ($LASTEXITCODE) {throw 'Error de compilación de Windows'}
$p = Start-Process -FilePath '.\dist\Null404-Setup.exe' -ArgumentList '--test' -PassThru -Wait -WindowStyle Hidden
if ($p.ExitCode) {throw 'Error de pruebas de Windows'}
New-Item -ItemType Directory -Force build | Out-Null
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /out:build\InstallerTests.exe /r:System.Web.Extensions.dll pc\Integrations.cs pc\AgentSettings.cs pc\Cleanup.cs pc\Uninstall.cs /main:InstallerTests tests\Installer.cs
if ($LASTEXITCODE) {throw 'Error compilando las pruebas del instalador'}
.\build\InstallerTests.exe
if ($LASTEXITCODE) {throw 'Error de integraciones'}
.\tools\build-uninstaller.ps1
python tools/assets.py
if ($LASTEXITCODE) {throw 'Error generando assets.h'}
if ($AssetsOnly) {return}
arduino-cli compile --fqbn esp32:esp32:esp32c6:CDCOnBoot=cdc,PartitionScheme=huge_app,FlashSize=4M --output-dir build firmware/Null404
if ($LASTEXITCODE) {throw 'Error de compilación del firmware'}
Copy-Item build/Null404.ino.merged.bin dist/Null404.bin
Copy-Item build/Null404.ino.bin dist/Null404-app.bin
Get-FileHash -Path dist/Null404*,dist/Desinstalar-404.exe | ForEach-Object { $_.Hash.ToLower() + '  ' + (Split-Path -Leaf $_.Path) } | Set-Content dist/SHA256SUMS -Encoding ascii
python tests/check.py
if ($LASTEXITCODE) {throw 'Error de validación'}
