# Cobro y acceso a la caja — 0.5.3

## Problema reportado

El cliente intenta «Pagar compra», muestra que no puede llegar y no se sitúa frente a la caja. La captura muestra espacio alrededor del mostrador. La causa concreta dentro de esa partida aún debe confirmarse con una nueva prueba.

## Investigación del código original

`ShoppingRegister.BuyWithRegister.RouteCustomerToRegister` busca al cliente en un cono de 30 grados, a entre 0,7 y 1 metro de la posición de la caja. Usa la orientación del objeto, su posición elevada sobre la encimera y restringe la búsqueda a la habitación asignada a la caja.

El cajero, en cambio, llega mediante `Counter.RouteToObjectOnSurface`, que usa los puntos de trabajo de la superficie. Por tanto, las dos rutas se calculaban con referencias distintas. Un destino bloqueado en ese cono no implica que todo el espacio alrededor esté bloqueado.

## Corrección

- Se conserva el punto de trabajo nativo del cajero y la sincronización cliente/cajero del juego.
- El cliente busca espacio al lado opuesto al cajero, usando como centro la posición de la encimera a nivel de suelo.
- Primer intento: cono frontal de 30 grados y distancia de 1 a 1,45 metros.
- Segundo intento, si la primera planificación falla: cono de 60 grados y distancia de 1 a 1,9 metros. Sigue limitado al lado del cliente.
- Se elimina la restricción a la habitación del objeto elevado. Los obstáculos, puertas y demás restricciones de tránsito siguen a cargo del planificador nativo.
- No se ejecuta una ruta cuya planificación ya falló. Tampoco se teletransportan Sims ni se ignoran objetos que bloquean el paso.
- Si falla o se cancela el cobro, se cancela únicamente la interacción enlazada de ese cobro en el cajero y se liberan sus reservas. La compra sigue pendiente; la transacción existente solo paga y transfiere mercancía tras completar el proceso.
- Si ninguno de los dos destinos es viable, se escribe `Checkout route unavailable` en un diagnóstico con posición de caja/encimera, cliente/cajero y el bloqueador comunicado por TS3.

## Prueba recomendada

1. Reinicia con 0.5.3. Puedes conservar la caja y el negocio actuales.
2. Deja al menos una casilla accesible a cada lado útil de la encimera. Observa que el cajero llega a su puesto con «Atender caja».
3. Deja que un cliente elija mercancía y pague. Debe acercarse al lado opuesto al cajero y completar el cobro una sola vez.
4. Comprueba que el cajero vuelve a atender y que el siguiente cliente puede pagar.
5. Si sigue fallando, envía una captura de la caja y el mostrador vistos desde arriba; el diagnóstico de ruta permite examinar el bloqueador real.

Las pruebas externas ejecutan la lógica de dirección y selección de rutas con sustitutos del planificador. Incluyen rotaciones, altura de superficie, primer intento bloqueado, bloqueo total, cancelación y objetos eliminados. No reproducen las colisiones, las animaciones ni el tránsito de la partida real.

## Fuentes locales interpretadas

Se guardó una lectura del código de tu instalación en `work/ofb_port/research/object_clone`: `ShoppingRegister.cs`, `Counter.cs`, `SurfaceUtil.cs`, `SurfaceSlot.cs`, `Route.cs` y `RoutePlanResult.cs`. La instalación original del juego no se modificó.
