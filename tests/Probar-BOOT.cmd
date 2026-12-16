@echo off
setlocal
title 404 - Prueba del boton BOOT
set "app=%LOCALAPPDATA%\Null404\Null404.exe"
if not exist "%app%" (
  echo Instala y abre 404 antes de iniciar la prueba.
  pause
  exit /b 1
)
set "id=null404-demo-%RANDOM%-%RANDOM%"
echo PRUEBA LOCAL. No se ejecutan comandos de agentes.
echo Abre 404 y activa Permisos reales con BOOT en la bandeja.
echo Revisa que el codigo de la ventana y el de la placa coincidan.
echo.
echo 1. CODEX. Manten BOOT dos segundos y suelta para aceptar.
echo {"session_id":"%id%","hook_event_name":"PermissionRequest","tool_name":"PRUEBA-404","tool_input":{"simulacion":"Hola de Codex. Sin acciones reales."},"cwd":"Prueba local"}| "%app%" --hook codex | more
echo.
echo Se espera un resultado con allow. Si queda en blanco no hubo decision.
echo {"session_id":"%id%","hook_event_name":"Stop"}| "%app%" --hook codex
echo.
echo 2. CLAUDE. Cuando aparezca la nueva solicitud, da un toque corto para rechazar.
timeout /t 4 /nobreak >nul
echo {"session_id":"%id%","hook_event_name":"PermissionRequest","tool_name":"PRUEBA-404","tool_input":{"simulacion":"Hola de Claude. Sin acciones reales."},"cwd":"Prueba local"}| "%app%" --hook claude | more
echo.
echo Se espera un resultado con deny. Si queda en blanco no hubo decision.
echo {"session_id":"%id%","hook_event_name":"Stop"}| "%app%" --hook claude
pause
