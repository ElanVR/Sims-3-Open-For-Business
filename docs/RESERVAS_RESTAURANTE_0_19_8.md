# 0.19.8 — reservas de mesa y servicio sin bucles

## Causas revisadas

El diagnóstico `restaurant_0_19_7/20261019_155059_357.zip` registra 33 rechazos nativos. El grupo 2 conserva la misma bandeja lista y repite `DropTray` tras los eventos de recogida. Los otros grupos esperan con pedidos pendientes. El dump muestra ocupación física; no identifica al ocupante de cada silla, por lo que no demuestra por sí solo qué Sim ajeno provocó el conflicto descrito.

El código tenía tres defectos comprobables:

1. La reserva lógica solo excluía a otros grupos del restaurante. No reservaba las sillas en la lista nativa de uso.
2. El accidente de bandeja dirigía al camarero 0,9 m delante del Sim sentado. Este mira hacia la mesa: el punto solicitado quedaba dentro de su huella.
3. Una entrega fallida reintentaba el mismo accidente sin límite y devolvía siempre la misma bandeja a la cocina.

## Cambios

- Las mesas de comedor reservan sus sillas mediante la lista nativa de uso de TS3. Cada comensal conserva acceso a su silla. Las plazas sobrantes quedan reservadas para su grupo. En barras se reserva únicamente el taburete asignado.
- No se inventa un ocupante en `SitData.ContainedSim`: se conserva la distinción entre reserva y postura sentada. La referencia del mod se libera al finalizar, cancelar, cambiar de mesa o salir del mundo, conservando las referencias nativas y las de otros Sims.
- Un conflicto anterior al servicio puede trasladar al grupo a otra mesa libre. Se conserva el pedido, el precio, los platos preparados y la bandeja. No se interrumpe una acción nativa en marcha para recolocar al grupo.
- Una obstrucción que persiste 20 minutos de simulación permite cancelar el grupo y liquidar únicamente lo que realmente recibió. Una persona en una silla sobrante no cancela una comida ya servida.
- El camarero busca el lateral más cercano de la silla y prueba el otro si el primero está bloqueado. Valida el plan antes de ejecutar la ruta y orienta al camarero hacia el cliente. No teletransporta Sims ni cambia la posición de la mesa.
- Tras dos intentos fallidos de accidente sin aplicar su efecto, conserva la comida e intenta servir normalmente. Cuatro rechazos consecutivos de entrega cierran la recuperación y liberan el servicio, sin marcar comida no entregada como servida ni cobrarla.

El arreglo se aplica al controlador compartido: negocios privados, comunitarios con propietario y comunitarios sin propietario. La contratación NPC de 0.19.7 se mantiene.

## Verificación

Pruebas con los métodos productivos de reserva, elección de mesas, mantenimiento de sillas, recuperación y rutas; dobles para el motor nativo. Se contrastan mesas completas y barras, guardado/carga y referencias tras reset, conflictos con personas y platos ajenos, traslado sin perder pedidos, conservación de la postura sentada, dos grupos independientes, cancelación, salida del mundo y acceso lateral bloqueado. La suite de bandejas verifica el presupuesto de reintentos y que una colocación física válida se conserva tras una cancelación tardía.

El paquete sustituye solo el script y conserva byte a byte los recursos gráficos de 0.19.7. No se ejecutó TS3 en las pruebas locales.

## Prueba en el juego

En el restaurante habitual, pedir mesa y dejar que varios grupos completen pedido, comida, cuenta y limpieza. Observar si los Sims ajenos ocupan sillas de una mesa reservada y si el camarero puede llegar a sus laterales. Un pedido ya bloqueado puede cambiar de mesa; si no hay ningún destino posible se cancelará sin cobrar comida no servida.

Si vuelve a fallar: `ofbdine dump`, cerrar la consola y dejar correr el mantenimiento. Después usar `Recoger_diagnostico.cmd`. Las trazas nuevas son `SEAT_CONFLICT`, `SEAT_CONFLICT_RELOCATED`, `DROP_ROUTE_FALLBACK`, `ServiceRoute` y `RepeatedNativeRefusal`.
