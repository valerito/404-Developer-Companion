# 404 — Developer Companion

**Null, un gato de escritorio para quien solo iba a cambiar un color.** Primera versión para la Waveshare ESP32-C6-LCD-1.47 y Windows 10/11 con .NET Framework 4.8. El primer arranque dura unos 20 segundos. El diagnóstico de CSS, el porcentaje de IA y la descarga de un becario son una broma dibujada en la pantalla. No se analiza el PC.

## Preparar el regalo

1. Descarga el repositorio completo o los archivos de [dist](dist). Verifica los hashes de [SHA256SUMS](dist/SHA256SUMS) con `Get-FileHash .\dist\Null404*`.
2. Opcionalmente, copia [Null404-Setup.exe](dist/Null404-Setup.exe) en la raíz de una microSD FAT32 e insértala con la placa apagada. La galería necesita la tarjeta. El instalador también está incluido en la memoria flash.
3. Conecta la placa por USB-C con un cable de datos. Identifica su puerto COM en el Administrador de dispositivos. Cierra programas que lo tengan abierto. **Grabar la imagen reemplaza el firmware y puede borrar los ajustes anteriores.** Haz copia si los necesitas.
4. Desde la raíz del proyecto, con Python y esptool 5, sustituye COM7 por tu puerto y ejecuta lo siguiente.

```powershell
python -m pip install "esptool>=5,<6"
python -m esptool --chip esp32c6 --port COM7 write-flash 0x0 dist/Null404.bin
```

La imagen combinada empieza en **0x0**. Incluye arranque, particiones y aplicación. Si no entra en modo descarga, mantén BOOT, pulsa y suelta RESET y suelta BOOT. Al terminar pulsa RESET sin mantener BOOT.

5. Prueba las pantallas y el panel WiFi. Justo antes de regalarlo, abre el panel y elige **Preparar la sorpresa**. Espera al mensaje de confirmación y desconecta la placa. El siguiente encendido repetirá el nacimiento de Null. El ajuste se guarda en NVS.
6. Si lo regalas con una tarjeta, basta con indicar «Enchúfame, espera 20 segundos y sigue la pantalla. Mantén BOOT cuatro segundos para recuperar la WiFi».

## Primera conexión

El [USB nativo del C6](https://docs.espressif.com/projects/esp-idf/en/stable/esp32c6/api-guides/usb-serial-jtag-console.html) es un periférico fijo de serie y JTAG. La tarjeta permanece en la placa y Windows no la monta como unidad. La entrega del instalador funciona sin Internet.

1. Conecta el PC a la WiFi `Null404-xxxx` con la clave temporal que aparece en el LCD. Acepta permanecer en la red sin Internet. Abre **http://192.168.4.1** por HTTP. Solo se admite un cliente. El panel se cierra tras diez minutos de inactividad o al pulsar BOOT.
2. Descarga el instalador. Si la copia de la tarjeta difiere de la integrada, la placa sirve la integrada. En equipos sin WiFi usa directamente el archivo de la carpeta dist o un lector de tarjetas. El ejecutable carece de firma digital. Verifica su SHA-256 frente al repositorio de confianza y respeta las políticas del equipo.
3. Pulsa BOOT para cerrar el panel y vuelve a tu WiFi habitual. Ejecuta el instalador y confirma. Crea un acceso directo en el escritorio y una carpeta en `%LOCALAPPDATA%\Null404`. Arranca en la bandeja del sistema. No instala servicios ni se inicia solo con Windows.
4. Haz clic derecho en el icono de 404 y selecciona el COM del C6. La app recuerda ese puerto y espera la línea `NULL404/1` antes de enviar datos cada segundo. Es una identificación de protocolo, sin autenticación criptográfica. Si cambias de puerto, vuelve a seleccionarlo. Para reprogramar, elige Desconectar.
5. Para desinstalar, sal desde la bandeja, retira las integraciones que hayas añadido, elimina el acceso directo y, si ya no los necesitas, los datos de esa carpeta.

## Usar BOOT

| Gesto | Resultado |
| --- | --- |
| Pulsación breve | Siguiente pantalla |
| Doble pulsación | Café para Null, girar la ruleta, iniciar o cancelar el Pomodoro, o abrir WiFi en INSTALAR |
| Mantener 1–3 segundos y soltar | Volver a Null o abrir WiFi desde INSTALAR |
| Mantener 4 segundos y soltar | Abrir WiFi desde cualquier pantalla normal |
| Pulsar dentro del panel | Cerrar la red |

Null reacciona al uso de CPU y a los agentes. AGENTS muestra un robot por cliente y prioriza permisos pendientes sobre trabajo en marcha. SYSTEM muestra CPU y RAM. PRODUCTION comprueba una URL opcional. LOGROS cuenta cafés, Pomodoros de 25 minutos y commits. RULETA da consejos de dudosa utilidad. RELOJ usa la hora local del PC. GALERIA reproduce la última escena. INSTALAR abre el panel. TOKENS muestra datos opcionales de Claude Code.

La luz parpadea en ámbar si hace falta permiso. Rojo indica un fallo, azul indica trabajo y verde indica fin de turno. Un final de turno no garantiza que hayan pasado los tests. Tras cinco segundos sin datos USB, se descartan los estados activos. Los cafés y Pomodoros se conservan al reiniciar.

## Integraciones opcionales

Abre la carpeta de configuración desde la bandeja. La instalación genera ejemplos con la ruta absoluta de tu ejecutable. **Combina** las claves con los ajustes que ya tengas. Conserva los hooks existentes. El instalador no modifica los agentes ni los proyectos.

- **[Codex](https://developers.openai.com/codex/hooks/)**. Integra `codex.example.json` en `~/.codex/hooks.json` o su equivalente bajo CODEX_HOME. Revisa y habilita los hooks de confianza desde el cliente. Necesitas una versión que admita esos eventos y ejecute los comandos en Windows.
- **[Claude Code](https://code.claude.com/docs/en/hooks)**. Combina `claude.example.json` con `~/.claude/settings.json`. En Windows con Git Bash usa las rutas con barras normales del ejemplo. En WSL o contenedores hay que adaptar la invocación.
- **[Tokens y cuota](https://code.claude.com/docs/en/statusline)**. Si no tienes una línea de estado personalizada, incorpora también `usage.example.json` a los ajustes de Claude Code. Si ya tienes una, pasa el mismo JSON de entrada a `Null404.exe --usage` y conserva tu salida. Se muestran tokens de entrada y salida de la última sesión comunicada y porcentaje consumido en cinco horas cuando existe. Los datos caducan a los 30 minutos. No se calcula gasto en euros ni cuota de Codex.
- **Git**. En el hook local `.git/hooks/post-commit` de los proyectos que elijas, usa la línea de abajo con Git Bash. Si creas el archivo, empieza con `#!/bin/sh`. Cada ejecución suma un commit. No recopila historial previo ni nombres de proyectos.
- **Producción**. Crea `url.txt` con una sola URL HTTP o HTTPS de un endpoint de salud de tu servicio. El PC hace un GET cada minuto, con un tiempo límite de cinco segundos. Un fallo de red también marca error. Elimina el archivo para desactivar las consultas.

```sh
"$LOCALAPPDATA/Null404/Null404.exe" --commit
```

Reinicia los clientes tras configurar los hooks. Los comandos de evento reciben JSON por entrada estándar. Guardan solo el estado y un identificador de sesión resumido con SHA-256. Se agrupan las sesiones por agente y los estados de actividad caducan a los diez minutos sin eventos. La placa recibe métricas numéricas, hora y estados, sin prompts, claves, rutas, URL ni texto de las tareas. Las solicitudes se aprueban en el PC.

## Panel y galería

La red temporal permite cambiar el brillo entre el 5 % y el 50 %, dar café, rearmar la broma y enviar una foto o GIF. Se limita el brillo siguiendo la [recomendación de Waveshare](https://docs.waveshare.com/ESP32-C6-LCD-1.47). El panel convierte en el navegador la imagen a 160 × 86, recorta por el centro y duplica los píxeles en pantalla. El límite es una escena de hasta 60 fotogramas a 10 fps. Para GIF se admiten hasta 16 MB y 4 megapíxeles por fotograma. Usa una tarjeta con al menos 4 MB libres. Se reservan los nombres null.tmp, null0.rgb y null1.rgb en la raíz.

La API solo está disponible durante la WiFi temporal. Usa la cabecera `X-Null: 404` para las llamadas de control. La clave WiFi es la barrera de acceso. El panel no se publica en la red de la oficina.

```sh
curl -H "X-Null: 404" http://192.168.4.1/api/status
curl -H "X-Null: 404" -d "light=25" http://192.168.4.1/api/settings
curl -H "X-Null: 404" -d "1" http://192.168.4.1/api/coffee
curl -H "X-Null: 404" -d "1" http://192.168.4.1/api/replay
```

## Compilar y probar

Requisitos de desarrollo en Windows 64 bits: Python 3, .NET Framework 4.8 con compilador C#, Arduino CLI y Node.js para las pruebas de galería. Desde PowerShell en la raíz del repositorio:

```powershell
$index = "https://espressif.github.io/arduino-esp32/package_esp32_index.json"
arduino-cli core update-index --additional-urls $index
arduino-cli core install esp32:esp32@3.3.5 --additional-urls $index
arduino-cli lib install --no-deps "Adafruit BusIO@1.17.4" "Adafruit GFX Library@1.12.4" "Adafruit ST7735 and ST7789 Library@1.11.0" "ArduinoJson@7.4.2"
.\tools\build.ps1
node tests/gallery.js
python tests/check.py
```

El script genera el instalador, lo comprueba, incorpora el panel y el EXE en `assets.h` y compila para ESP32C6 Dev Module con USB CDC activo y partición Huge APP. Para usar Arduino IDE, ejecuta primero `.\tools\build.ps1 -AssetsOnly` y abre `firmware/Null404/Null404.ino` con las mismas opciones. El panel incorpora [omggif 1.0.10](https://github.com/deanm/omggif) con su licencia incluida en web/omggif.js.

Las pruebas de archivos verifican el chip, los hashes y checksums del arranque y la aplicación, la presencia del EXE exacto y el resumen del panel. Para validar físicamente comprueba orientación y colores del LCD, LED RGB, botón, conexión y reconexión USB, descarga con y sin tarjeta, reproducción de GIF y segundo arranque. Este paquete inicial no está validado en una placa real.
