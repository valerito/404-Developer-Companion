$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot\.."
New-Item -ItemType Directory -Force dist | Out-Null
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /win32icon:pc\Null.ico /out:dist\Desinstalar-404.exe /r:System.Web.Extensions.dll pc\AgentSettings.cs pc\Cleanup.cs pc\Uninstall.cs
if ($LASTEXITCODE) {throw 'Error compilando el desinstalador'}
