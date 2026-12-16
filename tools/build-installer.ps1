$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot\.."
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$resources = @('/resource:build\Null404.exe,Null404.exe','/resource:dist\Desinstalar-404.exe,Desinstalar-404.exe')
$common = @('/nologo','/codepage:65001','/r:System.Web.Extensions.dll','pc\Integrations.cs','pc\AgentSettings.cs','pc\Setup.cs')
& $compiler /target:exe /out:build\InstallerTests.exe /main:InstallerTests @resources @common pc\Cleanup.cs pc\Uninstall.cs tests\Installer.cs
if ($LASTEXITCODE) {throw 'Error compilando las pruebas del instalador'}
.\build\InstallerTests.exe
if ($LASTEXITCODE) {throw 'Error de integraciones'}
& $compiler /target:winexe /win32icon:pc\Null.ico /out:dist\Null404-Setup.exe @resources @common
if ($LASTEXITCODE) {throw 'Error compilando el instalador'}
foreach ($file in @('.\build\Null404.exe','.\dist\Null404-Setup.exe')) {
    $p = Start-Process -FilePath $file -ArgumentList '--test' -PassThru -Wait -WindowStyle Hidden
    if ($p.ExitCode) {throw "Error de prueba de $file"}
}
python tools/assets.py
if ($LASTEXITCODE) {throw 'Error generando assets.h'}
