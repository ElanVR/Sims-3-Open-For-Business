# Restaurante 0.12.5 candidata

## Diagnóstico después del crash de 0.12.4

El usuario confirmó cierre de consola, congelamiento y crash un segundo después de ofbdine start 3. El volcado del 12/10/2026 08:14:34 registra ACCESS_VIOLATION leyendo 0x84 dentro de TS3W. La última traza fue ASSIGNED ArrivePodium de Marty Keaton (08:14:27). No existe informe START. El volcado no contiene la memoria del método administrado ejecutado: la llamada exacta que causó el acceso inválido no está identificada. No atribuirlo como hecho a un objeto, animación, cliente o falta de RAM.

El diagnóstico anterior construía el informe completo antes de escribir su primera confirmación: volvía a buscar objetos/slots, consultar nombres del catálogo, ejecutar Setup (que inicializa la carta), resolver Sims y preguntar por padres/manos/acciones. Esa ruta fue retirada del inicio y los informes.

- El callback de consola sólo guarda una solicitud administrada y conserva su delegado mediante referencia estática. No crea tareas ni escribe archivos ni consulta el mundo desde la consola.
- La solicitud se consume una sola vez en mantenimiento de modo Vivir, antes de Market.Tick; se descarta si pertenece a otra carga de mundo.
- START escribe una confirmación pequeña antes de cualquier snapshot. No ejecuta Setup ni recorre objetos/asientos/empleados.
- DUMP usa el modelo del mod y la última revisión de mesas que hizo el propio juego durante Setup/Reserve. Una línea CACHED puede ser anterior al cambio del mobiliario; not_observed_yet significa que aún no hay revisión guardada. No fuerza una nueva revisión desde el informe.
- Los informes no preguntan por padre/mano, no resuelven comensales y no consultan motivos del personal. Identifican cliente, actor, receta, plato y tarea por IDs y reconocimientos explícitos de la tarea.
- Hay trazas START_ACCEPTED / START_REPORT_WRITTEN y SNAPSHOT_BEGIN / SNAPSHOT_READY / SNAPSHOT_WRITTEN. Los errores administrados del observador invalidan PASS sin abortar la interacción.
- Al salir del mundo se limpian comandos/cachés sin intentar inspeccionar el mundo que desaparece.

**Reinicia TS3. No necesitas recolocar muebles. El primer grupo real activa automáticamente una observación de tres grupos; puedes probar sin escribir ningún comando.** El observador no crea clientes, no cobra, no mueve Sims y no completa tareas.

## Prueba y recogida

1. Abre el restaurante, convoca tres trabajadores distintos y deja correr el juego normalmente.
2. Observa llegada al podio, lectura de carta/elección, acompañamiento, sentarse y regreso del recepcionista.
3. Si se atasca, opcionalmente escribe `ofbdine dump`. Cierra la consola y deja el juego sin pausar: la solicitud se procesa en el siguiente mantenimiento, hasta dos minutos Sim.
4. Ejecuta Recoger_diagnostico.cmd antes de cerrar. Si hay crash, ejecútalo después del crash. El ZIP queda en D:\TS3_Modding_Diagnostics\restaurant_0_12_5.

Comandos opcionales: `ofbdine start 3`, `ofbdine status`, `ofbdine dump`, `ofbdine stop`, `ofbdine help`. Ya no es necesario start para probar. stop impide reactivación automática hasta un start explícito o una nueva carga.

PASS exige pago real, comida consumida, plato retirado y acciones nativas liberadas; una factura/comida invitada/abandono no cuentan como pago de contado. El diagnóstico sólo acredita grupos observados.

## Flujo y límites que conserva

Clientes nuevos: podio → carta original TS2/elección → seguir al recepcionista → sentarse → regresar el recepcionista al podio → mesera confirma el pedido → chef prepara → mesera sirve → cliente come → cuenta/limpieza. Grupos guardados anteriores siguen su flujo previo para conservar pedidos/platos.

Carta, podio, cocina y animaciones de consulta/tomar pedidos mantienen exactamente los recursos de 0.12.4. No se reconstruyeron caja, pago, bolsa o recursos de tienda aprobados.

Pendiente de TS3: confirmar que ya no crashea el comando y que el flujo del restaurante se completa. Se pasó compilación real y 45 suites locales; la nueva suite incluye 26 casos del observador de producción con consultas nativas hostiles, callback débil, generaciones, informes y resultado de pago. Estas pruebas no reproducen el motor nativo de TS3 y no prueban resuelto el crash.

El restaurante completo 1:1 sigue pendiente: gestos originales del recepcionista, bandejas/grupo, agua, carta sentada, expresiones/sonidos y otras diferencias en COBERTURA_Y_PENDIENTES.md.
