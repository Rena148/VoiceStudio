<div align="center">
  <br>
  <p>
    <img src="docs/brand/voicestudio-icon.png" width="112" height="112" alt="Icono de Voice Studio">
  </p>
  <h1>Voice Studio</h1>
  <p>
    <a href="README.md">English</a> · <b>Español</b>
  </p>
  <p>
    <b>Moldea tu voz. Mantenlo ligero.</b><br>
    Anfitrión nativo y ligero de efectos VST2/VST3 para micrófono en <b>Windows x64</b> — envía tu voz procesada hacia Discord u OBS y compara en tiempo real tu audio original frente al procesado, sin mezcladores pesados ni runtimes de navegador.
  </p>
  <p>
    <a href="#releases-y-descargas"><img alt="Versión 1.3.0" src="https://img.shields.io/badge/version-1.3.0-10b981?style=flat-square"></a>
    <img alt="Plataforma: Windows x64" src="https://img.shields.io/badge/Windows_x64-.NET_4.8-1e293b?style=flat-square">
    <a href="LICENSE"><img alt="Licencia: MIT" src="https://img.shields.io/badge/license-MIT-3a3a3a?style=flat-square"></a>
    <img alt="Sin telemetría · Offline" src="https://img.shields.io/badge/offline-no_telemetry-16a34a?style=flat-square">
  </p>
  <p>
    <a href="https://github.com/Rena148/VoiceStudio/releases/download/v1.3.0/VoiceStudio-v1.3.0-win-x64.zip"><img alt="Descargar VoiceStudio-v1.3.0-win-x64.zip" src="https://img.shields.io/badge/Download-VoiceStudio_v1.3.0_(win--x64.zip)-10b981?style=for-the-badge" height="40"></a>
    <a href="https://github.com/Rena148/VoiceStudio/archive/refs/tags/v1.3.0.zip"><img alt="Descargar Código Fuente ZIP" src="https://img.shields.io/badge/Source_Archive-.zip-334155?style=for-the-badge" height="40"></a>
  </p>
  <p>
    <sub>Paquete portátil para Windows x64 (~286 KiB, sin instalador) · <a href="#releases-y-descargas">Todas las versiones y archivos directos</a></sub>
  </p>
  <p>
    <a href="#caracter%C3%ADsticas">Características</a> ·
    <a href="#releases-y-descargas">Descargas</a> ·
    <a href="#inicio-r%C3%A1pido">Inicio rápido</a> ·
    <a href="#efectos-ab-y-ajustes">Efectos y Ajustes</a> ·
    <a href="#comportamiento-y-l%C3%ADmites">Comportamiento y límites</a> ·
    <a href="#compilaci%C3%B3n-y-pruebas">Compilación y pruebas</a> ·
    <a href="docs/GUIDE.es.md">Guía de usuario</a>
  </p>
</div>

<br>

<p align="center">
  <img src="docs/graphite.png" width="840" alt="Interfaz Studio Rack de Voice Studio 1.2.0 en Graphite / Mint con cadena de señales, vúmetros y comparación A/B">
  <br>
  <sub>Interfaz Studio Rack de Voice Studio 1.2.0 (Graphite / Mint) con vúmetros peak-hold, cadena VST2/VST3 ordenable, Output Trim y comparación privada A/B. La vista previa usa dispositivos y efectos de ejemplo.</sub>
</p>

<br>

<a id="características"></a>
<table>
  <tr>
    <td width="25%" valign="top">
      <h3>🎙️ WASAPI Baja Latencia</h3>
      Captura y reproducción en 32-bit float por eventos con conversión automática de frecuencia, nombres completos de dispositivos, IDs de endpoint y modo WinMM heredado.
    </td>
    <td width="25%" valign="top">
      <h3>🎛️ Cadena VST2 / VST3</h3>
      Procesa efectos x64 de arriba hacia abajo sin bloqueos al reordenar, botones directos ON/OFF, latencia individual, editores nativos y arrastrar y soltar.
    </td>
    <td width="25%" valign="top">
      <h3>🎧 A/B y Loop de 5s</h3>
      Compara <b>Original</b> vs. <b>Processed</b> en tus auriculares, o graba 5 segundos y reprodúcelos en bucle pasando por los efectos mientras Discord/OBS quedan en silencio.
    </td>
    <td width="25%" valign="top">
      <h3>🪶 Ligero y en Bandeja</h3>
      WinForms + GDI+ puros y un puente nativo en C++ (~286 KiB en ZIP). Incluye 3 temas oscuros, atajos globales, arranque seguro con Windows y bandeja del sistema.
    </td>
  </tr>
</table>

<br>

## Releases y descargas

Voice Studio es portátil y **no requiere instalador** (Windows x64 con .NET Framework 4.8 o superior). Extrae todo el archivo en una carpeta con permisos de escritura y mantén `VstBridge.dll` junto a `VoiceStudio.exe`.

| Opción de descarga | Qué incluye | Enlace |
|---|---|---|
| **Portátil Windows x64 (Recomendado)** | `VoiceStudio.exe`, `VstBridge.dll`, licencias e inicio rápido (~286 KiB) | [`VoiceStudio-v1.3.0-win-x64.zip`](https://github.com/Rena148/VoiceStudio/releases/download/v1.3.0/VoiceStudio-v1.3.0-win-x64.zip) |
| **Todas las versiones** | Notas de versión y lanzamientos anteriores | [GitHub Releases](https://github.com/Rena148/VoiceStudio/releases) |
| **Archivo de código fuente** | Código C# / C++ completo y suite de pruebas (MIT) | [`v1.3.0.zip`](https://github.com/Rena148/VoiceStudio/archive/refs/tags/v1.3.0.zip) |

> [!NOTE]
> Las instalaciones nuevas arrancan con la cadena vacía. Los plugins VST de terceros, cables virtuales (como VB-CABLE) y perfiles personales no se incluyen y conservan las licencias de sus autores.

## Inicio rápido

1. **Extraer y abrir:** Descomprime [`VoiceStudio-v1.3.0-win-x64.zip`](https://github.com/Rena148/VoiceStudio/releases/download/v1.3.0/VoiceStudio-v1.3.0-win-x64.zip) en una carpeta permanente y ejecuta `VoiceStudio.exe`.
2. **Agregar efectos:** Pulsa **+ Add / Scan Plugins** para buscar en las carpetas estándar de VST2/VST3 en Windows (o arrastra archivos `.vst3` / `.dll` directo a la cadena). Cada plugin pasa una prueba aislada antes de agregarse.
3. **Configurar la ruta:**
   - **Input Microphone:** elige tu micrófono físico (ej. FIFINE K688).
   - **Send to apps:** elige la entrada del cable virtual (ej. `CABLE Input`), o **Preview only** para escucharte primero en privado.
   - **Listen on:** elige tus auriculares para comparar en A/B, o **Off** si no quieres retorno en vivo.
4. **Conectar Discord / OBS:** Selecciona `CABLE Output` como dispositivo de entrada/micrófono en Discord, OBS o tu programa de streaming, manteniendo tus auriculares como salida.
5. **Guardar y minimizar:** Pulsa **Start audio**, guarda tu cadena en **Profiles** y cierra con la **X** para dejar el audio activo en la bandeja del sistema. Para cerrar por completo, haz clic derecho en el icono de la bandeja → **Exit (stop audio)**.

## Efectos, A/B y Ajustes

<p align="center">
  <img src="docs/settings.png" width="460" alt="Ventana Startup and Engine Settings de Voice Studio mostrando inicio con Windows, backend WASAPI, atajos globales y 3 temas oscuros">
  <br>
  <sub>Startup &amp; Engine Settings: inicio con Windows, arranque automático con espera de 60 s, atajos globales, motor de audio y selector de temas oscuros.</sub>
</p>

- **Control directo en cada tarjeta:** Enciende o apaga cada efecto (**ON / OFF**), abre su editor nativo desde el icono de sliders, reordena arrastrando o con ▲ / ▼ y ajusta **Output Trim** (`-24.0` a `+24.0 dB`).
- **Test 5s Loop:** Graba hasta 5 segundos de tu voz y reprodúcelos en bucle en vivo para calibrar tu EQ o compresor con calma; **Send to apps** recibe silencio automático durante la reproducción del bucle.
- **Bandeja y atajos globales:** `Ctrl+Shift+M` activa o desactiva **Mute** con rampa suave sin chasquidos, y `Ctrl+Shift+B` alterna **Bypass all**.
- **Perfiles en vivo.** Abre **Profiles** y elige una cadena guardada mientras el audio sigue activo. Guarda los cambios que quieras conservar antes de cambiar. La nueva cadena llena su búfer y entra con una transición de un bloque. Los perfiles antiguos que solo contienen Nova requieren detener el audio.
- **Tiempo por efecto.** La línea DSP de cada plugin indica su tiempo medio de procesamiento y el porcentaje que ocupa de un bloque de 10 ms. La cifra junto al formato muestra la latencia declarada por el efecto. Las mediciones se pausan en la bandeja.
- **Reconexión.** Si se pierde el dispositivo o se detiene la captura, Voice Studio busca el mismo identificador WASAPI o nombre único de WinMM tras 1, 2 y 4 segundos y después cada 5 segundos. Si Windows le asignó otro identificador, pulsa **Cancel retry**, actualiza la lista y selecciona el micrófono antes de iniciar el audio.
- **Perfiles portables:** Guarda configuraciones en `Data\Profiles\`. Al cargar un perfil desde otra carpeta o equipo, Voice Studio resuelve automáticamente los archivos de plugin coincidentes dentro de `Data\Plugins\`.

## Actualizar de versión

Haz una copia de tu carpeta `Data\` (`Last session.json`, `Startup.json`, `Profiles\` y `Plugins\`). Cierra Voice Studio desde la bandeja (**Exit (stop audio)**), reemplaza `VoiceStudio.exe` y `VstBridge.dll` con los del nuevo ZIP y vuelve a abrir `VoiceStudio.exe`. Los nombres truncados de WinMM de `Startup.json` de v1.1 migran automáticamente a WASAPI al iniciar.

## Comportamiento y límites

<details>
<summary>Ver detalles técnicos sobre motor de audio, aislamiento de plugins y almacenamiento</summary>

- El motor procesa a **48 kHz** en bloques de **480 muestras (10 ms)** usando **32-bit float** dentro de la cadena de plugins (con protección de pico a `-1 dBFS`).
- El backend predeterminado es **WASAPI shared-mode por eventos** (`AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM | EVENTCALLBACK`), compatible con dispositivos configurados a otras frecuencias en Windows; **WinMM Legacy** sigue disponible en **Settings**.
- Soporta un bus principal mono/estéreo (`IComponent` + `IAudioProcessor` en VST3; `VSTPluginMain` con chunks de estado en VST2). No soporta instrumentos MIDI, sidechains externos ni audio surround.
- Cada plugin se verifica una vez mediante `--plugin-test` en un subproceso aislado al importarlo; durante la ejecución en vivo corren dentro del proceso de audio.
- **Protección contra boot-loop:** El arranque automático marca `PendingAutoStart` y lo limpia tras 2.5 s de audio estable; si un plugin falla al iniciar con Windows, el siguiente arranque detiene el auto-inicio y muestra la ventana con aviso.
- Toda la configuración (`Data\`) es portátil junto al ejecutable; Voice Studio no realiza peticiones de red ni telemetría.

</details>

## Compilación y pruebas

Requisitos: **Windows x64**, **Windows PowerShell 5.1**, **Git**, **Visual Studio 2022 o superior** (Desarrollo de escritorio con C++) y el compilador de **.NET Framework 4.8** (`csc.exe`).

```powershell
./scripts/fetch-sdk.ps1
./scripts/build.ps1 -Design Graphite -SdkRoot .vendor/vst3sdk
./scripts/test.ps1
./scripts/package.ps1 -Design Graphite
```

El script del SDK descarga revisiones fijas oficiales de Steinberg. La compilación nativa usa el runtime estático (`/MT`) y genera `dist/Graphite` y `artifacts/VoiceStudio-v1.3.0-win-x64.zip`. Tras la primera compilación nativa puedes omitir `-SdkRoot` para reutilizar `VstBridge.dll`.

> [!IMPORTANT]
> Las pruebas automatizadas validan procesamiento float/PCM, picos, reproducción de loop de 5 s, enumeración WASAPI, portabilidad de perfiles, bandeja y dimensiones de interfaz, pero no certifican todos los plugins o tarjetas de sonido externas. Verifica la escucha y el envío real tras importar tus plugins.

## Documentación y licencia

- [User guide (English)](docs/GUIDE.md) · [Guía de usuario (Español)](docs/GUIDE.es.md)
- [Inicio rápido](QUICKSTART.md) · [Changelog](CHANGELOG.md) · [Reporte de validación](docs/VALIDATION.md)
- **Licencia:** [MIT](LICENSE) — Los componentes del SDK de Steinberg conservan su [aviso MIT](licenses/Steinberg-MIT.txt); consulta [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Los plugins VST y controladores virtuales conservan las licencias de sus fabricantes.
