# Estado al terminar la candidata 0.19.1

19 de octubre de 2026. Solicitud activa: corregir la pausa/cierre al elegir Ropa adquirida y portar los tres selectores originales de TS2.

## Resultado instalado

- Versión compilada: **0.19.1.0**, contra `local_refs` reales.
- Distribución: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.1`.
- Paquete instalado en `D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package`.
- SHA256 instalado y de distribución: `b406f8c81649ed282a51c6235cbacc7095e7e7fcd78fef43d152cc3099d4055f`.
- TS3/TS3W no estaban ejecutándose al sustituirlo. Copia comprobada por hash. No se modificaron partidas ni cachés; no se controló el juego ni se ejecutó retirada.

## Causas corregidas

`AskFirstUse` importaba todos los Sims mediante reconstrucción `SimBuilder`. Ahora solo guarda elección y difiere el registro de accesos; no importa el mundo. La importación se limita al hogar cuyo armario se abre y usa metadatos `SimOutfit.Parts/GetPartPreset`. El catálogo carga pestañas por demanda y diseños al seleccionarlos. Se añadió diagnóstico de contadores y tiempo.

ScriptError real de `2026-10-19 07:44:54` mostraba `Child → ClearImages → Choose`: ModalDialog nativo destruye la raíz antes de que vuelva StartModal. La limpieza actual desasocia antes de Dispose y no consulta hijos de la raíz destruida.

## UI y límites

Tres layouts nuevos, procedentes de EP3 `8C159255/251/250`, con marcos, estados, iconos y controles originales. Compra con filtros y cesta propia de borrador; solo el pago existente concede las prendas. Selección de prendas de otra edad/sexo produce licencias del hogar, nunca un cuerpo incompatible.

**Aún no hay un maniquí 3D interactivo**: la vista previa usa miniaturas nativas TS3. No afirmar que el aspecto es 1:1 completo ni que se validó el renderer del juego. No se abre CAS en modo adquirido.

## Verificación

- `tools/verify_clothing_0_19_1.py`: **40 suites PASS**, con todas las 38 regresiones de la 0.19.0.
- Colección: 45 comprobaciones; 300 Sims externos/3000 atuendos ignorados al activar/importar el hogar, cero constructores nativos de apariencia en la migración.
- Flujo de diálogos: 22 comprobaciones, cierre nativo simulado que anula la raíz antes de volver, paginación, scroll, compra/quitar/cancelación, miniaturas acotadas.
- Assets: 1480 comprobaciones de fuentes originales, transparencia, estados recortados, geometría y resolución de recursos.
- Empaquetado con lectura independiente: **1724 recursos**, 108 nuevos (105 PNG y 3 layouts); los **1615 recursos anteriores distintos del script** siguen idénticos. Modelos/rigs/CLIP/JAZZ/precios aprobados preservados.
- No se ejecutó TS3. Pendiente prueba del usuario, especialmente tiempos/memoria reales y aspecto con su resolución/catálogo.

Instrucciones de prueba y diagnóstico: `docs/ROPA_RENDIMIENTO_UI_0_19_1.md`. Usar `ofbcloth dump`, cerrar la consola y dejar correr la simulación; recoger ZIP con el script de la nueva distribución.

No hay que volver a elegir el modo si la partida ya guardó su preferencia. Se conservan las licencias adquiridas y atuendos existentes. La base 0.19.0 sigue archivada intacta para recuperación.
