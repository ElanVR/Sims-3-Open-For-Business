# Salida de clientes con compras pendientes — 0.33.5

La visita comercial ya enviaba a pagar a quien terminaba de comprar o tenía necesidades bajas. El fallo estaba en las salidas que imponía otra parte del motor: GoHome podía llegar con prioridad UserDirected y Autonomous=false. CustomerDuty preservaba esas acciones, el cliente salía del solar y VisitLifecycle devolvía sus artículos al retirar una visita ya fuera del negocio.

## Evidencia de la sesión

Se conservaron OFBDebug_Export_C168A28E.xml y OFBDebug_Export_27094526.xml antes de modificarlos. El parser lee entradas multilínea completas. La primera captura contiene 41325 entradas y la anterior 3823. Se identifican cuatro salidas con compras pendientes y sin expiración de paciencia de caja, entre ambas capturas.

En la última, Gus Hart (377) conservaba dos artículos y seguía en WaitingForCheckout cuando ejecutaba GoHome, Autonomous=false, UserDirected; terminó fuera y fue retirado con left_business_lot. Ayesha Ansari (329) presenta la misma combinación con dos artículos. Homero Lápida (246) sale hacia WorkInRabbitHole con la bolsa todavía en la mano. El caso 134 aparece en la captura anterior. Estas observaciones no equivalen a afirmar que todo GoHome del registro sea incorrecto.

Hay además un error de Clothing browse/SACS en el registro, conservado en la auditoría. No se atribuye automáticamente a estas salidas ni se modifica el sistema de animación en esta reparación.

## Comportamiento corregido

El observador síncrono de colas que ya utiliza el mod consulta CustomerDeparture. Para un cliente NPC retenido por un negocio, dentro del mismo solar y con artículos sin pagar, intercepta GoHome, GoToLot y VisitCommunityLot, incluidos sus subtipos de otros mods. También conserva una salida laboral WorkInRabbitHole; esta tiene preferencia sobre una orden genérica de volver a casa.

Se conserva la definición, el destino, la prioridad y los flags originales en VisitData.Departure, asociados al mismo recibo. La acción cancelada no se vuelve a ejecutar: después del pago se crea una instancia nativa nueva. Los callbacks y el estado de ruta de la instancia cancelada no se reciclan.

La entrada en caja se solicita mediante Bootstrap.Defer, fuera del callback síncrono de la cola. Usa el BeginCheckout existente: no salta por delante de otros compradores, no cobra de forma ficticia y no reinicia la paciencia, las reservas o el reloj de espera si ya estaba en fila. La intención de salir queda marcada para que el cliente no vuelva a elegir otra compra después del cobro.

Al retirar la visita se libera primero su rol comercial y se retoma la salida conservada. Una salida laboral no recibe además un GoHome que la sustituya. Los callbacks tardíos verifican generación, visita, solar y recibo. Una limpieza de compras no liquidadas descarta la intención conservada; no la trata como una compra pagada.

## Límites deliberados

- Las órdenes de la unidad doméstica activa y de clientes seleccionables conservan el control del jugador.
- No se interceptan movimientos internos del mismo solar, visitas sin compras ni clientes que ya pagaron.
- Se respetan acciones no cancelables, Sims en llamas, fallecidos y emergencias presentes en la cola.
- Se conserva la paciencia original y el abandono autorizado si nadie atiende la caja. La corrección no obliga a esperar indefinidamente ni convierte un fallo de cobro en una venta.
- Si el motor resetea o traslada al Sim fuera del solar, no se le teletransporta de vuelta ni se le cobra a distancia.

## Alcance de la entrega

Cambian Bootstrap, BusinessSession, BusinessUseRules y OFBDebug; se añade CustomerDeparture. Son 209 fuentes. El paquete conserva 5122 recursos y sustituye únicamente S3SA: los otros 5121 recursos, incluidas las 23 STBL, permanecen idénticos a 0.33.4. No hay textos nuevos visibles al jugador. Los extras, escenas de megáfono, ventas, bolsas, paciencia, precios, transferencias e inventarios conservan sus fuentes anteriores.

Las trazas nuevas son CUSTOMER_DEPARTURE_DEFERRED, CUSTOMER_DEPARTURE_CHECKOUT y CUSTOMER_DEPARTURE_RESUMED. La instantánea VISIT incluye deferredDeparture y departureReceiptMatches.

## Verificación

verify_customer_departure_0335.py ejecuta la política real, el observador real de colas y los métodos reales Remove y BeginCheckout en una frontera de motor controlada. Incluye salidas no autónomas, repetición, destino comunitario derivado, trabajo, rechazo, emergencias, cambio de recibo/mundo y callbacks reentrantes. Cinco controles negativos vuelven a introducir fallos y deben ser rechazados. Se ejecuta además el gate general de 59 suites.

Estas pruebas no ejecutan rutas, animaciones, transacciones ni serialización binaria de TS3. La prueba en juego pendiente debe confirmar que el cliente se pone en fila con su bolsa, paga mediante el cajero y luego se marcha. La candidata conserva respaldo y no modifica las partidas.
