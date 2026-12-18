# 404 — Developer Companion

**Null, un gato de escritorio para quien solo iba a cambiar un color.** Versión Devagotchi para la Waveshare ESP32-C6-LCD-1.47 y Windows 10/11 con .NET Framework 4.8. La presentación del primer arranque dura 28 segundos. Las siete comprobaciones aparecen cada dos segundos y la lista queda completa algo más de tres segundos. El diagnóstico de CSS, el porcentaje de IA y la descarga de un becario son una broma dibujada en la pantalla. No se analiza el PC.

## Instalar 404 en Windows con Web Serial

**[https://nullusb.compsaonline-3283.chatgpt.site](https://nullusb.compsaonline-3283.chatgpt.site)**

Si ya tienes a Null con el firmware instalado, solo necesitas un cable USB de datos y Chrome o Edge en el PC. El instalador está en la memoria de la placa. Puedes dejar la microSD fuera y seguir conectado a tu WiFi habitual.

1. Conecta Null al PC. Si 404 ya está abierto, haz clic derecho en el gato junto al reloj y elige **Salir** para liberar el puerto.
2. Abre el enlace de arriba, pulsa **Conectar con Null** y selecciona el puerto de la placa.
3. Null irá sacando el archivo de la caja a medida que se lea por USB. Cuando veas **SHA-256 ✓**, pulsa **Guardar instalador**.
4. Abre `Null404-Setup.exe` y pulsa **Instalar**. Tras la instalación, busca **USB verificado** en el menú del gato.

¿Sin Internet? Usa el [HTML local o la WiFi de la placa](#primera-conexión). Si partes de una placa nueva, empieza por [Preparar el regalo](#preparar-el-regalo).

## Actualizar una placa con 404

Cierra 404 con **Salir** en la bandeja. Si tienes una versión anterior de este repositorio, usa la imagen de aplicación a partir de **0x10000**. Así se conservan los datos de la placa y la marca del primer arranque. No borres la flash. Comprueba el COM y sustituye COM7 por el tuyo.

```powershell
python -m esptool --chip esp32c6 --port COM7 write-flash 0x10000 dist/Null404-app.bin
```

Después ejecuta el nuevo `dist/Null404-Setup.exe`. Si actualizaste la aplicación directamente, abre el acceso del escritorio. La placa y Windows deben estar actualizados para que funcione la detección. La copia antigua de la tarjeta se ignora al diferir de la integrada.

## Devagotchi

Deja el dispositivo en **NULL**. Windows envía una categoría por segundo y Null reacciona en la misma habitación. Con el botón derecho en el icono de la bandeja puedes desmarcar **Devagotchi · detectar actividad**.

| En el PC | En la pantalla |
| --- | --- |
| PhpStorm, VS Code, Visual Studio, Cursor, Rider y otros editores | Patas sobre las teclas y líneas de código |
| Chrome, Edge, Firefox y otros navegadores | Gafas y página en movimiento |
| Terminal, PowerShell, CMD | Tecleo y cursor parpadeante |
| Codex, Claude o ChatGPT en primer plano | Un robot se acerca a Null |
| Discord, Teams, Slack, WhatsApp | Auriculares con micrófono y burbuja |
| Spotify o VLC | Música, ecualizador y baile |
| Figma, Photoshop o Paint | Boina y pincel |
| GitHub Desktop, GitKraken o Sourcetree | Gráfico de ramas |
| 30 segundos sin actividad | Pausa para café |
| Dos minutos sin actividad o bloqueo de Windows | Siesta y monitor apagado |

Se reconoce la aplicación en primer plano por su proceso y se consulta el tiempo desde la última interacción. Se trata de una aproximación. Si estás leyendo en un editor, Null empieza tecleando. No registra teclas, títulos de ventanas, URLs ni contenido. No identifica qué web tienes abierta ni si Spotify reproduce música en segundo plano. Los estados de agentes en segundo plano y los commits requieren los hooks opcionales de abajo.

Null tiene **168 frases en 21 grupos**. Cada situación tiene ocho frases que se barajan por separado. Cuando vuelves al editor después de una reunión, Null sigue con las que aún le quedaban para ese contexto. Al reiniciar la placa empieza un nuevo reparto.

## Los siete aspectos de Null

Abre la ficha con doble clic en el gato de Windows y elige **Evolución**. La tarjeta resaltada muestra el aspecto actual y las estrellas marcan los rangos que ya conseguiste. Los siguientes se pueden ver sin tocar tu partida.

![Evolución de Null con datos simulados](docs/evolucion.png)

La credencial de Becario da paso al pañuelo de Junior, la pajarita de Senior, el traje azul de Arquitecto, la capa lunar de Maestro, el manto de fuego de Leyenda y el aura astral de Gato mítico. El aspecto depende de la XP guardada. La corona por las nueve medallas puede combinarse con cualquier rango.

## El gremio de Null

![Ficha, logros, guía y ejemplos de premios en la pantalla](docs/gremio.png)

*Vistas simuladas con datos de ejemplo. También puedes ver la [ficha de Windows](docs/ficha.png) y la [guía de XP](docs/guia.png).*

Haz **doble clic en el gato de la bandeja de Windows** para abrir la ficha en directo. En **Medallas** puedes consultar el nivel, el rango, la XP que falta y los nueve objetivos. **Guía de XP** explica las recompensas. También puedes abrir ambas pestañas desde el menú del botón derecho.

En la placa, da toques cortos a BOOT. Desde NULL pasarás por AGENTS y luego por **FICHA**, **LOGROS** y **GUIA XP**. Pulsa dos veces en GUIA XP para volver a Null.

| Acción | Recompensa |
| --- | --- |
| Un minuto acumulado en editor o terminal con detección activa | +1 XP |
| Aumento del contador de commits durante la conexión | +5 XP por actualización del contador |
| Terminar un Pomodoro de 25 minutos | +10 XP |
| Desbloquear una medalla nueva | +5 XP extra por medalla |

Cada 20 XP se sube un nivel. Los rangos empiezan en Becario (1), Junior (5), Senior (15), Arquitecto (30), Maestro (50), Leyenda (75) y Gato mítico (99). Cada premio aparece con su motivo. Al subir de nivel, Null salta sobre un pedestal y luce una corona. Los avisos de los agentes tienen prioridad y la celebración se reanuda al terminar.

| Colección | Primera medalla | Segunda medalla | Tercera medalla |
| --- | --- | --- | --- |
| Cafés | 3 · Barista | 10 · Doble carga | 30 · Café infinito |
| Pomodoros | 1 · Sin distracciones | 5 · Modo monje | 20 · Maestro zen |
| Commits | 1 · Primera rama | 10 · Revisor | 50 · Guardián de main |

La habitación gana una planta con 3 medallas, una copa con 6 y una corona con 9. **Los contadores anteriores cuentan para las medallas**, sin sumar XP retroactiva. Por ejemplo, si Null lleva dos cafés, dale otro con una doble pulsación en NULL y ganará Barista y 5 XP. La placa guarda el progreso en la flash interna y verifica cada escritura.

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

5. Prueba las pantallas. Justo antes de regalarlo, con 404 abierto en Windows y la placa conectada por USB, haz clic derecho en el gato, elige **Borrar progreso al reiniciar…** y confirma con **Sí**. Espera a que el menú muestre **Borrado pendiente al reiniciar** y desconecta la placa. Si cambias de opinión, elige **Cancelar borrado…** antes del próximo arranque y espera la confirmación. El aviso se mantiene en la placa aunque cierres 404.
6. Puedes incluir una nota con el regalo. «Enchúfame, espera medio minuto y sigue la pantalla. Mantén BOOT cuatro segundos para recuperar la WiFi».

## Guardado y reinicio

En un arranque normal, Null va directamente a la mascota. El menú del gato en Windows muestra los contadores comunicados por la placa. Si aparece **Error al guardar**, no des por guardados los cambios. La aplicación solo confirma la programación del borrado cuando la placa la ha verificado. El panel WiFi ya no puede rearmar la presentación.

El borrado se aplica una sola vez en el siguiente arranque de la placa, incluso si se pulsa RESET. Se reinician cafés, Pomodoros, XP, nivel y commits mostrados. El brillo vuelve al 35 %. Se mantienen la galería de la microSD, la instalación y las preferencias de Windows. La primera conexión tras el borrado toma el contador del PC como referencia para que los commits antiguos no vuelvan a sumar. La presentación queda marcada como vista al comenzar, incluso si se corta la alimentación durante la animación.

La primera actualización recupera los valores disponibles de la antigua NVS. En la distribución Huge APP de 4 MB, 404 reserva los primeros 64 KiB de la partición de datos `spiffs` para el progreso. No monta un sistema de archivos en ella. Solo inicia el registro sobre una partición vacía o con guardados de 404 reconocidos. Rota registros con suma de comprobación y conserva versiones previas. El reinicio es lógico y no borra físicamente toda la memoria. No formatees ni subas una imagen SPIFFS a esta partición.

## Primera conexión

### Cómo funciona Web Serial

La pantalla **INSTALAR** y la [tarjeta imprimible](tarjeta.html) muestran [la dirección del lector USB](https://nullusb.compsaonline-3283.chatgpt.site). En el primer arranque aparece tras la presentación. Si la presentación ya se vio, espera unos ocho segundos sin tocar BOOT y con la aplicación de Windows cerrada.

El [USB nativo del C6](https://docs.espressif.com/projects/esp-idf/en/stable/esp32c6/api-guides/usb-serial-jtag-console.html) funciona como puerto serie. Por eso no aparece una unidad de disco en el Explorador. El navegador pide permiso para leer el instalador de la placa y libera el puerto antes de ofrecer el archivo. El instalador carece de firma digital. Respeta las políticas del equipo.

- **Puerto ocupado o ausente.** Cierra 404 y los monitores serie. Comprueba el cable de datos y el puerto COM en el Administrador de dispositivos. Vuelve a pulsar **Conectar con Null**.
- **Sin Internet.** Si tienes una copia de [Instalar-404.html](dist/Instalar-404.html), ábrela desde el disco con Chrome o Edge y sigue los [pasos de instalación](#instalar-404-en-windows-con-web-serial).
- **Versión o huella incorrecta.** La página descarta el archivo si falla la comprobación. Usa el HTML de la misma versión que el firmware o descarga el instalador por la WiFi de Null.

### Alternativa por WiFi

Si no puedes abrir la página o el navegador no permite usar el puerto, pulsa dos veces BOOT en **INSTALAR** o mantenlo cuatro segundos y suelta desde cualquier pantalla normal. Conecta el PC a la WiFi `Null404-xxxx` con la clave temporal de la pantalla. Abre **http://192.168.4.1** y descarga el instalador. Solo se admite un cliente. Si la copia de la microSD difiere de la integrada, la placa sirve la integrada. Pulsa BOOT para cerrar el panel y vuelve a tu WiFi habitual. El panel también se cierra al cabo de diez minutos sin actividad.

### En Windows

1. Ejecuta el instalador y pulsa **Instalar**. Codex y Claude Code aparecen seleccionados. Puedes desmarcar los que no utilices. Crea un acceso directo en el escritorio y una carpeta en `%LOCALAPPDATA%\Null404`. Se queda en la bandeja del sistema. **Iniciar 404 al entrar en Windows** viene marcado en equipos nuevos y añade un acceso a la carpeta Inicio de tu usuario. Si actualizas, el instalador conserva la selección anterior. Para cambiarla, cierra 404 y vuelve a ejecutar el instalador, o usa **Configuración → Aplicaciones → Inicio** de Windows.
2. 404 busca automáticamente el puerto USB de Espressif. Si hay varias placas o no aparece la hora en el LCD, elige el COM desde la bandeja. La app recuerda el puerto y espera la línea `NULL404/1` antes de enviar datos cada segundo. Es una identificación de protocolo, sin autenticación criptográfica. Si cambias de puerto, vuelve a seleccionarlo. Para reprogramar, elige Desconectar.
3. Reinicia los agentes que ya estaban abiertos. Si Codex pide revisar los hooks, escribe **/hooks** en la CLI y acepta las entradas de Null404.exe que hayas comprobado. Prueba con una tarea. Es normal que AGENTS muestre idle cuando no hay actividad.
4. Para desinstalar, pulsa con el botón derecho en el gato y elige **Salir**. Busca **Desinstalar 404 Developer Companion** en Inicio y confirma. Si lo necesitas, también puedes abrir [Desinstalar-404.exe](dist/Desinstalar-404.exe). El desinstalador quita la aplicación, sus accesos de escritorio e Inicio, sus preferencias y sus entradas en Codex y Claude Code. Deja los demás ajustes, las copias de seguridad, url.txt, el contador de commits y la placa intactos. Reinicia los agentes que estuvieran abiertos. El propio desinstalador queda en `%LOCALAPPDATA%\Null404` y puedes borrarlo después.

### Comprobar la conexión

En la ficha y en el menú, **USB verificado** significa que la aplicación ha recibido una respuesta reciente a los datos del PC y puede leer la partida. La placa devuelve en `LINK1` el número del último mensaje de actividad que entendió. Con firmware anterior se muestra **USB conectado** si la placa envía su ficha, sin esta comprobación de ida y vuelta.

Si la comunicación se interrumpe, la aplicación vuelve a abrir el puerto al cabo de varios intentos sin respuesta. Mientras tanto, **Última ficha** indica que los datos son anteriores al corte. El archivo local `usb-status.txt` conserva solo el último estado de conexión y el puerto, sin datos de actividad.

* **Sin acceso** suele indicar que otro programa tiene abierto el COM. Cierra el monitor serie o la herramienta de grabación.
* Si persiste **Sin respuesta** y el reloj de la placa muestra guiones, desconecta el USB cinco segundos y vuelve a enchufarlo. Al volver a encender se aplicará cualquier borrado que hubieras dejado programado.
* Si elegiste **Desconectar**, pulsa **Buscar a Null por USB** en el menú de 404 para reanudar la búsqueda.

## Usar BOOT

| Gesto | Resultado |
| --- | --- |
| Pulsación breve | Siguiente pantalla |
| Doble pulsación | En FICHA y LOGROS avanza a la siguiente pantalla. En GUIA XP vuelve a Null. En RULETA gira, en FOCUS inicia o cancela el Pomodoro y en INSTALAR abre WiFi. En las demás pantallas da café a Null |
| Mantener 1–3 segundos y soltar | Volver a Null o abrir WiFi desde INSTALAR |
| Mantener 4 segundos y soltar | Abrir WiFi desde cualquier pantalla normal |
| Pulsar dentro del panel | Cerrar la red |

Null reacciona al uso de CPU y a los agentes. AGENTS muestra un robot por cliente y prioriza permisos pendientes sobre trabajo en marcha. SYSTEM muestra CPU y RAM. PRODUCTION comprueba una URL opcional. LOGROS cuenta cafés, Pomodoros de 25 minutos y commits. RULETA da consejos de dudosa utilidad. RELOJ usa la hora local del PC. GALERIA reproduce la última escena. INSTALAR abre el panel. TOKENS muestra datos opcionales de Claude Code.

La luz parpadea en ámbar si hace falta permiso. Rojo indica un fallo, azul indica trabajo y verde indica fin de turno. Un final de turno no garantiza que hayan pasado los tests. Tras cinco segundos sin datos USB, se descartan los estados activos. Los cafés y Pomodoros se conservan al reiniciar.

## Avisos y decisiones con BOOT

El icono de la cabeza de Null está en la bandeja de Windows. Los avisos de actividad y finalización aparecen unos segundos encima de la pantalla actual, incluida la galería. Las solicitudes de permiso tienen prioridad y activan la luz ámbar. Cuando acaba el aviso, se recupera la pantalla anterior.

1. Conecta el dispositivo por USB. Abre el menú con el botón derecho sobre Null y comprueba la conexión USB.
2. Si quieres responder a peticiones reales, activa **Permisos reales con BOOT** en ese mismo menú. La opción viene desactivada. Actívala solo para una placa de confianza. Se recuerda el puerto COM y el protocolo USB no autentica criptográficamente la placa. Desactiva la opción antes de conectar otro dispositivo al mismo puerto.
3. Ante una solicitud, comprueba los seis caracteres en la placa y en la ventana de Windows. Revisa toda la herramienta, sus parámetros y el directorio en el PC. Un toque breve rechaza la solicitud. Para aceptar solo esa operación, mantén BOOT dos segundos y suelta cuando se complete la barra. Una pulsación intermedia no toma una decisión.
4. Si tienes dudas, pulsa **Continuar en el agente** o deja pasar los 30 segundos. 404 no devuelve ninguna autorización en ese caso. No se crean permisos permanentes. Si hay otra petición en curso, la segunda se deja al agente.

La integración se limita a eventos PermissionRequest de [Codex](https://developers.openai.com/codex/hooks/) y [Claude Code](https://code.claude.com/docs/en/hooks). Los avisos de autenticación de Windows, la revisión de confianza de hooks y otros diálogos de la aplicación siguen en el PC. Se requiere una versión del cliente con soporte de estos hooks y una sesión local de Windows capaz de comunicar el hook con la bandeja. La solicitud pasa por una canalización local restringida al usuario y se muestra en memoria. Si el canal no está disponible o faltan datos, el agente mantiene su flujo normal.

Para actualizar desde la versión anterior, vuelve a ejecutar el instalador o usa **Conectar agentes…**. El instalador amplía el tiempo de espera del hook de permiso de 404 de 5 a 40 segundos en los JSON. Si tenías el comando en config.toml, comprueba ese tiempo de espera en la entrada de Null404 para PermissionRequest. En Codex revisa los cambios en /hooks y reinicia los clientes.

## Actividad de Codex en Windows

Si eliges Codex al instalar, 404 también sigue las marcas de las sesiones locales. Esto permite ver actividad aunque el cliente no entregue eventos a los hooks. Con la placa conectada y la sesión desbloqueada, abre el menú del gato y comprueba **Actividad local de Codex**. La fila **Sesiones de Codex** muestra el estado detectado por este lector. Desmarca la opción para detener la lectura. Los hooks y los avisos de escritorio se configuran aparte.

| Estado del lector | Indicación en la placa |
| --- | --- |
| thinking / working | Pensando o En marcha al iniciar el turno y LED azul durante la actividad |
| question | CODEX / Pregunta en PC y LED ámbar hasta que se detecta la respuesta |
| approval | CODEX / Revisa el PC y LED ámbar |
| done | CODEX / Turno listo durante unos segundos y estado done durante 15 segundos |
| idle | Sin actividad reciente |

El lector observa los archivos `rollout-*.jsonl` de `CODEX_HOME/sessions` o de `.codex/sessions` en el perfil. Al arrancar busca actividad reciente y después sigue los cambios. Lee bloques en memoria y analiza como máximo los primeros 640 bytes de cada registro para identificar el tipo, la hora, la herramienta y las marcas de respuesta. Estos prefijos pueden contener fragmentos de texto. No guarda copias ni envía contenido de la conversación al dispositivo. La placa recibe el estado y un indicador de pregunta. La lectura no cambia los permisos del cliente ni permite responder con BOOT.

Son marcas internas del cliente. El formato puede cambiar y las sesiones remotas sin registro local pueden no aparecer. Una pregunta o permiso sin una marca reconocible ni botones accesibles podría no generar aviso. Los estados de trabajo caducan tras diez minutos sin actividad. Si hay varias sesiones, se muestra la que necesita atención y después la que sigue activa.

## Avisos de Claude y ChatGPT de escritorio

Los diálogos para usar aplicaciones de Windows pueden aparecer sin emitir eventos de los agentes. En la instalación puedes activar **Avisos de escritorio**. En la bandeja, abre ese submenú para activar o desactivar Claude y ChatGPT/Codex por separado. La detección funciona con el USB conectado y la sesión desbloqueada.

404 consulta los nombres accesibles de los botones en ventanas visibles de esos procesos cada segundo y medio. Busca en una misma ventana combinaciones como «Rechazar» y «Permitir en esta sesión», o «Denegar» y «Permitir esta conversación». También reconoce variantes en inglés. El observador de ventanas no toma capturas, lee mensajes ni pulsa botones. A la placa se le envía el estado de atención del agente. ChatGPT usa el indicador CODEX. El aviso desaparece unos segundos después de que dejen de detectarse los botones.

El LED parpadea en ámbar y la pantalla muestra **Revisa el PC**. La decisión se toma en la ventana original. El botón BOOT solo puede resolver solicitudes recibidas por el canal de hooks con el código de verificación. Si la aplicación oculta el diálogo, cambia los textos o no expone botones accesibles, puede no detectarse. La indicación OK en el submenú solo significa que se encontraron botones en la ventana, no que todos sus diálogos sean accesibles.

## Conexión automática de los agentes

Con las opciones predeterminadas, el instalador añade cinco eventos de actividad por agente. No necesitas copiar ejemplos, editar JSON ni utilizar la terminal para seleccionar el puerto. Para reintentar la conexión o añadir otro agente, abre **Conectar agentes…** en la bandeja. Desmarcar una opción omite su configuración en esa ejecución. No elimina las integraciones existentes.

- **[Codex](https://developers.openai.com/codex/hooks/)**. Se usa el archivo de usuario de hooks en CODEX_HOME o, por defecto, en la carpeta .codex del perfil. También se reconocen las entradas de Null404 creadas por la configuración anterior en config.toml. Se respeta la revisión de confianza de Codex.
- **[Claude Code](https://code.claude.com/docs/en/hooks)**. Se combinan los eventos con settings.json en CLAUDE_CONFIG_DIR o en la carpeta .claude del perfil. Si los hooks están desactivados, se respeta esa elección. Está pensado para clientes nativos de Windows.
- **[Tokens y cuota](https://code.claude.com/docs/en/statusline)**. Si mantienes la casilla de cuota, 404 crea la línea de estado solo cuando no tienes una. Si ya hay otra, se conserva. Los datos de cuota dependen del cliente y la cuenta y caducan a los 30 minutos.

Al cambiar un archivo JSON existente, el instalador guarda una copia con sufijo .null404- seguido de un identificador y .bak en la misma carpeta. Estas copias pueden incluir datos privados de configuración. No las publiques. Si el formato de los ajustes no se puede interpretar, el instalador informa del problema y permite reintentarlo desde la bandeja. Los dos agentes se configuran de forma independiente.

### Opciones por proyecto

- **Git**. En el hook local `.git/hooks/post-commit` de los proyectos que elijas, usa la línea de abajo con Git Bash. Si creas el archivo, empieza con `#!/bin/sh`. Cada ejecución suma un commit. No recopila historial previo ni nombres de proyectos.
- **Producción**. Crea `url.txt` con una sola URL HTTP o HTTPS de un endpoint de salud de tu servicio. El PC hace un GET cada minuto, con un tiempo límite de cinco segundos. Un fallo de red también marca error. Elimina el archivo para desactivar las consultas.

```sh
"$LOCALAPPDATA/Null404/Null404.exe" --commit
```

Reinicia los clientes tras configurar los hooks. Los comandos de evento reciben JSON por entrada estándar. Guardan solo el estado y un identificador de sesión resumido con SHA-256. Se agrupan las sesiones por agente y los estados de actividad caducan a los diez minutos sin eventos. La placa recibe métricas numéricas, categoría de actividad, hora y estados, sin prompts, claves, rutas, URL ni texto de las tareas. Por defecto se decide en el PC. Si habilitas BOOT, también se envían el nombre corto de la herramienta y un identificador temporal a la placa.

## Panel y galería

La red temporal permite cambiar el brillo entre el 5 % y el 50 %, dar café y enviar una foto o GIF. Se limita el brillo siguiendo la [recomendación de Waveshare](https://docs.waveshare.com/ESP32-C6-LCD-1.47). El panel convierte en el navegador la imagen a 160 × 86, recorta por el centro y duplica los píxeles en pantalla. El límite es una escena de hasta 60 fotogramas a 10 fps. Para GIF se admiten hasta 16 MB y 4 megapíxeles por fotograma. Usa una tarjeta con al menos 4 MB libres. Se reservan los nombres null.tmp, null0.rgb y null1.rgb en la raíz.

La API solo está disponible durante la WiFi temporal. Usa la cabecera `X-Null: 404` para las llamadas de control. La clave WiFi es la barrera de acceso. El panel no se publica en la red de la oficina.

```sh
curl -H "X-Null: 404" http://192.168.4.1/api/status
curl -H "X-Null: 404" -d "light=25" http://192.168.4.1/api/settings
curl -H "X-Null: 404" -d "1" http://192.168.4.1/api/coffee
```

## Compilar y probar

Para desarrollar en Windows de 64 bits usa Python 3.10+, .NET Framework 4.8 con compilador C#, Arduino CLI y Node.js 22 o superior. Desde PowerShell en la raíz del repositorio:

```powershell
$index = "https://espressif.github.io/arduino-esp32/package_esp32_index.json"
arduino-cli core update-index --additional-urls $index
arduino-cli core install esp32:esp32@3.3.5 --additional-urls $index
arduino-cli lib install --no-deps "Adafruit BusIO@1.17.4" "Adafruit GFX Library@1.12.4" "Adafruit ST7735 and ST7789 Library@1.11.0" "ArduinoJson@7.4.2"
.\tools\build.ps1
node tests/gallery.js
node tests/usb.js
python tests/check.py
```

El script compila por separado la aplicación de bandeja, el desinstalador y el instalador. Comprueba en una carpeta temporal la instalación, la activación y desactivación del inicio automático y la retirada de los accesos. Incorpora el panel y el instalador con ambos ejecutables en `assets.h` y compila para ESP32C6 Dev Module con USB CDC activo y partición Huge APP. Para usar Arduino IDE, ejecuta primero `.\tools\build.ps1 -AssetsOnly` y abre `firmware/Null404/Null404.ino` con las mismas opciones. El panel incorpora [omggif 1.0.10](https://github.com/deanm/omggif) con su licencia incluida en web/omggif.js.

El paso `python tools/assets.py` genera tanto el HTML autónomo como los recursos de la placa a partir del mismo instalador. Si cambia el ejecutable, regenera los recursos, compila el firmware y publica el nuevo `dist/Instalar-404.html` como `index.html` en la misma URL. Comprueba que coincidan el tamaño y el SHA-256 del instalador en la placa y en el lector. El cliente solo solicita metadatos y bloques del instalador en flash, con el identificador de arranque de Null. Cada bloque lleva su posición y CRC-32. La comprobación final usa el SHA-256 fijado en el HTML. Si no coincide se descartan los datos. El servidor aloja la página. La transferencia del ejecutable es local y el navegador no lo ejecuta.

`node tests/usb.js` ejecuta el cliente del HTML generado con puertos simulados. Para comprobar los bytes con una placa física cierra 404, instala pyserial y usa `node tests/usb.js --port COM10` con el puerto correcto. Esta comprobación emplea un puente de pruebas de solo lectura y compara el archivo completo con el de dist. Comprueba el selector de permisos y la descarga en un navegador por separado.

La herramienta [Probar-BOOT.cmd](tests/Probar-BOOT.cmd) permite a desarrolladores verificar los hooks con dos solicitudes sintéticas y los permisos de BOOT habilitados. No se instala en el PC.

Las pruebas de Codex usan registros sintéticos e incluyen preguntas asíncronas, permisos, respuestas de otras herramientas, lectura parcial, interrupciones y caducidad. Para empaquetar una copia ya compilada, colócala en `build/Null404.exe`, ejecuta `tools/build-uninstaller.ps1` y luego `tools/build-installer.ps1`.

La prueba `tests/guild.cpp` se compila con C++14 y comprueba la variedad de frases, el ancho de pantalla, los umbrales de XP y medallas y la pausa de premios durante los avisos.

La prueba independiente `tests/progress.cpp` se compila con C++11 o posterior. Simula reinicios, cancelación, pérdida de alimentación, rotación y recuperación sin utilizar el ESP32.

Las pruebas de archivos verifican el chip, los hashes y checksums del arranque y la aplicación, la presencia del EXE exacto y el resumen del panel. Para validar físicamente comprueba orientación y colores del LCD, LED RGB, botón, conexión y reconexión USB, descarga con y sin tarjeta, reproducción de GIF y segundo arranque. Comprueba también los cambios entre editor, navegador, reposo y bloqueo de Windows.
