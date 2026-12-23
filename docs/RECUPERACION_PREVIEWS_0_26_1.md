# Recuperación de las vistas previas — 0.26.1

La 0.26.0 produjo un bloqueo y cierre al usar las nuevas vistas 3D. Esta entrega retira el visor experimental de comprar ropa, cambiar estilo y escoger uniforme y restaura los retratos anteriores, sus cámaras y los mismos controles. **El visor 3D incrustado queda pendiente.**

## Evidencia del cierre

Windows registró el cierre de `TS3W.exe` el 22/10/2026 a las 21:18:19, con `0xc0000005` dentro de `dbgcore.dll`. El volcado `TS3W.exe.47292.dmp` conserva una repetición masiva de la dirección de retorno `TS3W.exe+0x97099a`. La instrucción anterior llama recursivamente a la misma función nativa; también se conserva un registro compatible con desbordamiento de pila `0xc00000fd`.

El error de `dbgcore` ocurre mientras se intenta registrar el cierre. No demuestra por sí solo cuál de las llamadas gestionadas originó el problema. No hay una excepción del controlador 3D registrada. El análisis no atribuye el fallo a memoria insuficiente ni a otros mods.

`D:/TS3_Modding_Build/OFB/sim_preview_0_26_1/crash_dump.json` contiene el hash del volcado, módulos y direcciones candidatas de la pila; estas últimas no son una traza desenrollada con símbolos.

## Corrección

- Restauración exacta de los tres layouts y los dos controladores de diálogo anteriores a 0.26.0.
- Retirada del controlador de escena y su proxy de la compilación. Su fuente se conserva en `research/sim_preview_3d_20261022/withdrawn_0_26_0/`.
- Los menús ya no crean `BabyMakerSceneWindow`, `GameSim` ni tareas de sustitución de modelos para el preview.
- Los filtros, cesta, selección exacta de prendas, biblioteca y asignación de uniformes conservan el flujo previo.
- Conservación byte a byte de los otros 3938 recursos del paquete, incluidos swatches y animación de la plataforma.

## Verificación y límites

Compilación contra las DLL locales del juego; pruebas de selección, confirmación, cancelación, filtros para otra edad, cesta y liberación de imágenes; pruebas de uniformes/necesidades y regresión general. Los dobles de UI ahora rechazan los controles de escena de CAS en estos diálogos: ya no pueden aceptarlos como una ventana de imagen corriente.

La equivalencia con los recursos estables demuestra que se eliminó la ruta introducida en 0.26.0; no sustituye una prueba dentro del juego. No se ejecutó TS3 ni se modificaron partidas. Antes de volver a integrar 3D hay que demostrar un ciclo completo de apertura, cambio de prenda y cierre con el render real fuera de CAS.
