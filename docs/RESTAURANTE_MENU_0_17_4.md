# Restaurante 0.17.4 — el plato confirmado no vuelve a pedirse

## Qué mostró el registro

El cliente activo confirmó Hamburguesa. El registro conserva `recipe=Hamburger`, GUID1813000737 y precio55, pero mantiene `menuReviewed=False`, stage Reception y repetidos FAIL/BEGIN BrowseMenu. Evidencia compacta: `research/restaurant_menu_0_17_4/findings.json`, extraída de los ScriptError de la sesión del 16/10/2026.

La selección de comida se guardaba dentro del diálogo, pero la revisión de carta sólo se daba por finalizada si también terminaba correctamente la interacción con la animación de guardar la carta. Al fallar esa parte, el controlador veía la revisión pendiente y volvía a abrir el selector aunque el plato ya estuviera elegido. El registro no permite distinguir todavía cuál fue el motivo nativo exacto de la interrupción posterior; no se afirma que fuera un fallo de malla o de animación.

## Corrección

- El resultado del diálogo confirma el plato y reconoce la revisión de la carta inmediatamente, después de validar visita, comensal y plato. Una cancelación posterior de la animación no revoca esa elección. No se finge que la animación terminó ni se cobra o sirve comida por confirmar el menú.
- El recepcionista espera a que se libere la tarea de revisar la carta antes de empezar a acompañar al grupo. Luego se mantienen los pasos físicos de acompañar, sentarse y tomar el pedido.
- Un pedido anterior que ya conservaba un plato pero había perdido el reconocimiento se recupera sin volver a abrir el selector. Se conserva su precio; no se vuelve a sortear ni a cotizar.
- Cancelar el diálogo inicial no produce una cadena de ventanas: el Sim queda esperando su elección. Puedes usar «Restaurante… → Elegir plato» cuando quieras continuar. No se inventa un plato ni una factura.
- Se incluyen trazas MENU_SELECTION_CONFIRMED/CANCELLED/REFUSED/RESUMED y MENU_CLOSE_BEGIN/END para distinguir elección y cierre de escena.

## Verificación

Siete suites específicas: decisiones y clientes, controlador de recepción/contabilidad, reglas del restaurante, diagnóstico, metadatos nativos, rondas adicionales y ciclos de agua/cocina. Ejecutan métodos reales del mod con los límites del motor simulados. Hay casos de End fallido después de confirmar, reintento sin segundo diálogo, recuperación de una elección de la versión anterior, cancelar y elegir después, grupos, comensal retirado y cambio de mundo durante el diálogo.

La candidata se compila con las bibliotecas reales de TS3. El package se lee de nuevo al empaquetarlo y conserva idénticos sus 1601 recursos ajenos al script. Se mantienen todas las correcciones de insignias de 0.17.3, así como las mallas, animaciones, caja, bolsas y probadores. No se modifican partidas. Las pruebas locales no ejecutan TS3 ni certifican el comportamiento final del simulador.

## Prueba

Reinicia TS3 después de instalar. Puedes reutilizar la partida y probar tanto el cliente pendiente como una visita nueva.

1. Con un Sim activo, pide mesa y confirma un plato una vez.
2. Comprueba que no vuelve a abrirse la carta, el recepcionista lo acompaña y el Sim se sienta para que el camarero tome el pedido.
3. Para registrar la prueba, Ctrl + Mayús + C → `ofbdine start 3` → Enter; cierra la consola.
4. Si falla, ejecuta `ofbdine dump`, cierra la consola y deja avanzar unos segundos. Ejecuta `Recoger_diagnostico.cmd` del release 0.17.4 y envía el ZIP de `D:\TS3_Modding_Diagnostics\restaurant_0_17_4`.

No hace falta recolocar el podio ni la cocina. Se conserva 0.17.3 como respaldo. El resultado dentro del juego queda pendiente de esta prueba.
