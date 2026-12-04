# Guía de usuario de Voice Studio

## 1. Flujo de señal y cable virtual

Voice Studio procesa tu micrófono antes de enviarlo a Discord, OBS Studio o cualquier otra aplicación:

```text
Micrófono (ej. FIFINE K688)
   └─► Voice Studio (cadena DSP 48 kHz 32-bit float + Output Trim)
          ├─► Send to apps (ej. CABLE Input) ──► Discord / OBS recibe desde CABLE Output
          └─► Listen on (ej. Auriculares) ─────► Comparación privada A/B (Original vs. Procesado)
```

- **Send to apps** siempre recibe tu voz procesada (salvo cuando activas **Mute**, **Bypass all** o estás reproduciendo **Test 5s Loop**).
- **Listen on** controla únicamente lo que escuchas tú en tus auriculares. Bajar el volumen de auriculares a `0%` silencia tu retorno sin afectar a las demás aplicaciones.

## 2. Agregar y organizar plugins

- **Escanear o buscar:** Pulsa **+ Add / Scan Plugins** para buscar en las carpetas estándar de Windows (`VST3` y `VST2`) o seleccionar manualmente archivos `.vst3` / `.dll` x64.
- **Arrastrar y soltar:** Arrastra paquetes `.vst3` o archivos `.dll` directo al panel de **Signal Chain** para importarlos tras verificarlos en un proceso aislado (`--plugin-test`).
- **Controles rápidos:** Cada tarjeta muestra su orden (`01`..`NN`), interruptor directo **ON / OFF**, formato (`VST3` / `VST2`), latencia en milisegundos, botón de editor nativo y flechas ▲ / ▼ (o arrastre vertical).
- **Limpieza automática:** Al usar **Remove from chain**, Voice Studio elimina de `Data\Plugins\` los archivos del plugin que ya no se estén usando.

## 3. Calibrar tu voz con Test 5s Loop

1. Elige tus auriculares en **Listen on** y sube **Headphone Volume** (por ejemplo a `25%`–`50%`).
2. Pulsa **Start audio** y luego **Test 5s Loop**.
3. Habla normalmente hasta 5 segundos (o pulsa de nuevo el botón antes para iniciar el bucle al instante).
4. Mientras el bucle suena, abre tus editores (TDR Nova, Noise Gate, De-Esser, Compressor) y alterna entre **A Original (Dry)** y **B Processed (Wet)** sin necesidad de seguir hablando.
5. Pulsa **Stop 5s Loop** para volver a tu micrófono en vivo. Durante la reproducción del bucle, **Send to apps** envía silencio para no molestar en llamadas.

## 4. Perfiles, autoguardado y atajos

- **Menú Profiles:** Permite alternar rápidamente entre perfiles guardados en `Data\Profiles\`, importar `.json` externos, guardar copias o iniciar una cadena vacía.
- **Autoguardado:** Los cambios de orden, bypass, trim y editores se guardan automáticamente tras editar, al ocultar a la bandeja (`X`) y al salir limpiamente.
- **Atajos globales:** Desde **Settings** puedes activar `Ctrl+Shift+M` (silenciar micrófono) y `Ctrl+Shift+B` (bypass global).
- **Inicio automático con Windows:** Activa **Start with Windows**, **Start audio automatically** y **Start minimized to tray** en **Settings** o en la bandeja del sistema, manteniendo la app en una carpeta fija.
