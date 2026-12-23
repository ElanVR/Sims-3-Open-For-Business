> Paquete instalado actual: **0.18.0**, con negocios mixtos. Ver `ESTADO_NEGOCIOS_MIXTOS_ACTUAL.md` y `NEGOCIOS_MIXTOS_0_18_0.md`. Conserva los recursos de animación de 0.17.5; la validación en TS3 de esta candidata sigue pendiente.

> Paquete instalado actual 0.17.5: lógica de pago conservada y mezcla de los cuatro JAZZ de caja ajustada; sus CLIP/eventos siguen exactos. Ver ESTADO_ANIMACIONES_ACTUAL.md para los cambios de postura/restaurante y la prueba visual pendiente. La confirmación histórica de pago de 0.11.7 que sigue abajo no certifica esta mezcla nueva.

# Estado del pago — 11 de octubre de 2026

Instalada **0.11.7** a las 2026-10-11T15:41:41. La prueba real del usuario de las 15:53 pasó: 3 pagos, 3 limpiezas y 0 fallos. El usuario confirmó también que la animación se ve bien y todo funciona. La validación observada sigue limitada a esos tres ciclos; otros escenarios no están establecidos.

- Paquete: `D:\Sims 3 Saves\Los Sims 3\Mods\Packages\Elanvr_OpenForBusiness_TS3.package`
- SHA256: `bdbf56e00faf4602e1442a0ca6667cf1d0b5c2e116a4aeed72f9a3c4945615ad`
- Recibo: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.11.7/instalacion.json`
- Respaldo anterior: `D:\TS3_Modding_Backups\OFB_0.11.6_a_0.11.7_20261011_154141\Elanvr_OpenForBusiness_TS3_0.11.6.package`
- scriptCache archivada; sin control de Windows ni del juego.

La prueba real 0.11.6 del ZIP `D:/TS3_Modding_Diagnostics/manual_0_11_6/20261011_122037_464.zip` no pasó: 5 intentos, 2 cobros de §81 (Lisa/Fiona), 5 limpiezas. Dorie tuvo HigherPriorityNext al final de Money y dos rutas fallidas posteriores. Los dos cobros reportaron originalGoodsTransferred=False; el diagnóstico antiguo no distingue purga NPC real de falso negativo de ParentInventory. Fiona tuvo retorno temprano de Money y cuatro eventos del billete posteriores a Exit. Los xcpt son del crash anterior de las 09:07; no prueban crash nuevo de 0.11.6.

0.11.7 mantiene el par BuyWithRegister de 0.9.6. Las escenas de pago usan ahora un controlador x con fases unilaterales de objeto, siguiendo el código y JAZZ nativos de TattooChair. Se cambiaron exclusivamente cinco bits por cada uno de los cuatro grafos; los CLIP, meshes, rigs, texturas y los otros 429 recursos se conservaron byte a byte.

Clientes NPC reservados usan CriticalNPCBehavior, con cancelación explícita y emergencias respetadas. Mercancías NPC pasan por almacenamiento familiar autenticado o TryToAddTemporary nativo para evitar la purga de objetos del inventario personal. Toda la cesta debe conservar las referencias originales antes del dinero. Diagnóstico nuevo: ITEM_TRANSFER, membresía real de contenedores, acciones/prioridades pendientes y captura de escena después de Reset/Dispose.

34 suites fuera del juego pasadas: 534 assertions de clases de pago; 113 de mercancías; 15 de diagnóstico de identidad; 353 de grafos/relojes de CLIP; 50 de auditoría nativa; resto de reglas, UI, empleados, bolsa y persistencia. La DLL compilada y empaquetada tiene SHA256 50756f1ce0b327a7d5b6ff052d8432b5b0e60493bc703dc2c7573f11e06a3470. Estas verificaciones no ejecutan el planificador CPP, las rutas reales ni el render de TS3. No declarar solucionado el pago sin prueba runtime.

El usuario hará las pruebas. No controlar Windows ni el juego. Comando: `ofbtest start 3`; ante atasco: `ofbtest dump` y `ofbtest stop`. Recopilador en `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.11.7/Recoger_diagnostico.cmd`, destino `D:/TS3_Modding_Diagnostics/manual_0_11_7`. Informe de cambios: `PAGO_0_11_7_DIAGNOSTICO_REAL.md`. Instrucciones: `DIAGNOSTICO_PAGO_0_11_7.md`.

Nota de auditoría: `verify_trade_synchronization.py` conserva la auditoría histórica bilateral de los recursos locales 0.11.6. La candidata 0.11.7 se genera desde el paquete 0.11.6 con `checkout_object_graphs.py`, verificada por `tests/verify_checkout_object_graphs.py` y empaquetada mediante `build_checkout_0_11_7.py`. No regenerar movimientos ni usar el empaquetador histórico script-only para esta candidata.

## Validación real recibida

ZIP `D:/TS3_Modding_Diagnostics/manual_0_11_7/20261011_155358_924.zip`: Beau Andrews §81/1 producto; Arlo Bunch §81/1; Justine Keaton §162/2. Total §324/4 objetos originales almacenados en sus hogares. Todos los eventos del dinero precedieron el final de Money. Ambos roles, visita y estado de bolsa se liberaron en cada compra. Observador sin errores, ningún archivo xcpt incluido. Cajero Pablo Martinez (29207), grafo Low en los tres ciclos. No inferir variantes High/Child, cajero ajeno al hogar, reintentos, persistencia o estabilidad general.

Resultado detallado: `RESULTADO_PAGO_0_11_7.md`; evidencia estructurada `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.11.7/VALIDACION_PAGO_0_11_7.json`. El manifest de la versión registra ahora runtime_pass=True con ese alcance. El recibo de instalación conserva su estado histórico anterior a la prueba. No cambiar ni reconstruir este paquete sólo por este informe exitoso.

El usuario confirmó explícitamente la calidad visual y el funcionamiento de la 0.11.7: «la animación se ve muy bien! todo funciona genial!». Conservar esta implementación como base para continuar el port; no regenerar sus movimientos ni reemplazar el pago sin una necesidad concreta.
