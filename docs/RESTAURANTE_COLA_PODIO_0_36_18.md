# Restaurante 0.36.18 — cola del podio como en TS2 y servicio completo en el juego

## Qué se probó
El banco de pruebas tiene un escenario nuevo, `restaurant`, que recorre en el juego todo el flujo del restaurante, con NPC y con el Sim activo:

1. Busca el solar comunitario libre más cercano y monta un restaurante público: podio, 2 fogones y 4 mesas con 2 sillas cada una.
2. El mod crea solo el personal NPC (anfitrión, camarero y un chef por fogón) al llegar el Sim activo. Es la ruta pública normal.
3. El Sim activo pide mesa en el podio con el menú circular real («Pedir mesa»). Después, «Pedir para mí» y «Pedir para…» al camarero (receta del menú), «Terminar de pedir», come y paga la cuenta en el podio. Todo pasa por los menús nativos, como si el jugador hiciera clic.
4. Cuatro clientes NPC de un hogar con casa propia (Ana, Carla, Bruno y Dario) se admiten cada 30 s reales. Con hambre, van al solar, hacen cola en el podio, los reciben, los sientan, piden, comen y pagan.
5. Un director de cámara elige el plano según lo que pasa: podio, anfitrión, chef de lado, bandeja, comer, sentado o vista general. Cada plano se registra como `CAMERA_SHOT`.

Pasa solo si el Sim activo y todos los NPC admitidos comen y pagan.

## Fallo encontrado (ejecución `20261203_084830`, 0.36.17)
| Grupo | Llega al podio | Recibido | Resultado |
|---|---|---|---|
| Sim activo | 3489 | 3513 | come y paga |
| Ana | ≈3497 | — | se va a los 45 ciclos (3583) |
| Bruno | ≈3503 | — | se va a los 45 ciclos (3593) |
| Dario | ≈3511 | 3547 | come y paga |
| Carla | ≈3515 | 3577 | come y paga |

(minutos de simulación)

El anfitrión atendió a Dario y Carla, que llegaron después, mientras Ana y Bruno esperaban. Ana y Bruno agotaron la espera finita original de recepción (`7FDFFE55:2004`: 45 sondeos en un restaurante público, 150 en uno con dueño) y se fueron.

**Causa.**
- `RestaurantFlow.Tick` ordenaba los grupos con `List.Sort`, que no es estable: entre grupos de la misma prioridad el orden cambiaba de un tick a otro.
- Cualquier grupo presente en el podio podía tomar al anfitrión en cuanto este estaba en su puesto. Ganaba el que se procesaba antes en ese tick, no el que llevaba más tiempo esperando.

## Cómo lo hace TS2
El podio guarda una sola cola (array 0 del objeto):
- `7FDFFE55:2006 Queue - Add to Seating Queue`: el cliente que llega se añade al final.
- `7FDFFE55:2008 Queue - Get Next Person`: primero recorre la cola buscando el primer Sim **seleccionable** (`Selectable: Is Sim Selectable?`). Si no hay ninguno, devuelve la posición 0, es decir, quien llegó antes. Las entradas que ya no son un Sim válido se quitan.
- `7FDFFE55:2007` quita de la cola al que se va.

El anfitrión atiende a una persona cada vez.

## Cambio
- `RestaurantParty.PodiumQueued`: momento en que el grupo queda presente en el podio. Equivale a añadirse a la cola (2006). Es 0 si el grupo no está en la cola. Al cargar la partida se vuelve a 0 y el grupo vuelve a ponerse en la cola cuando llega, igual que ya se reiniciaba `AtPodium`.
- `RestaurantReception.QueueHead` (2008): un grupo solo toma al anfitrión si va primero en la cola del mismo podio. Orden: primero el grupo del jugador (seleccionable), luego la llegada más antigua y, en empate, el id. Mientras el anfitrión está recibiendo a otro grupo, no queda libre para nadie más.
- La espera finita (45/150) no cambia; la regla B2 de 0.36.3 se mantiene.
- `RestaurantFlow.Tick`: el orden del servicio es determinista (prioridad y, en empate, id).
- Arranque: la notificación «Versión X cargada» leía la versión con `Assembly.GetName()`, que en TS3 lanzaba `NullReferenceException` en cada carga (registrado en todas las ejecuciones del banco). Ahora usa la constante `Bootstrap.VersionText`.

Prueba nueva en `tests/RestaurantFlowTests.cs` (`PodiumQueueCase`):
- se atiende a quien llegó antes aunque su id sea mayor;
- un solo grupo recibe al anfitrión;
- el Sim seleccionable pasa delante de los NPC;
- la llegada añade su hora a la cola;
- al recargar, el grupo sale de la cola.

Con el código anterior la prueba falla: los dos grupos toman al anfitrión a la vez.

## Banco: cambios
- El acompañante del Sim activo es ahora el otro adulto de la familia («Bench waiter»). TS3 no deja formar grupo con un niño: `GroupingSituation.CanStartGroupingSituation` devuelve false si alguno de los dos es niño o menor. Por eso en la primera ejecución el grupo quedó vacío y «Pedir para…» no se probó.
- El informe exige que el acompañante esté en el grupo, haya pedido y haya comido.

## Revisión del vídeo (ejecución `20261203_084830`)
Se sacaron cuadros en cada `CAMERA_SHOT`:
- Podio: el Sim activo y los NPC esperan de pie frente al podio de TS2.
- Carta sentado: el Sim activo lee la carta en la silla, con los codos fuera (0.36.17).
- Anfitrión: espera detrás del podio.
- Chef: remueve la olla en el fogón.
- Bandeja: la camarera lleva la campana con el brazo levantado y sirve bajándola a la mesa.
- Comer: los comensales comen sentados; la niña bebe el vaso.

No se ve ninguna pose en T ni ninguna transición rota. Los planos de bandeja junto al fogón a veces quedan tapados por el lateral del fogón (cuadros grises). Es un fallo del encuadre del banco, no del mod.

## Paquete
- Base: 0.36.17 exacta (`0cfa4a21…`).
- Solo cambia la DLL (0.36.18.0). Los otros 8174 recursos son idénticos byte a byte.
- Un único `.package`, sin DLL en Overrides.
- Gate: `compile.py` + 59 suites PASS (RestaurantFlowTests: 437 aserciones).
- SHA-256: `c552ec32651c336a1aa89441c5a444a1d60807cacc7fab90a4a6e5581fea7f6f`.
- Instalada con TS3 cerrado. Respaldo: 0.36.17.

## Banco con 0.36.18 (ejecución `20261203_093143`)
- El primer intento (`20261203_092514`) no llegó a ejecutar el escenario. TS3 se cerró al montar el escenario con una excepción en `d3d9.dll` / `ApexRadiance.asi` y solo 40 MB de memoria virtual libre en el proceso de 32 bits. Es un fallo gráfico: el mod no aparece en la pila. El reintento funcionó.
- El grupo del jugador tiene 2 comensales («Bench chef» y «Bench waiter»). «Pedir para mí» y «Pedir para…» funcionan: `ordered=2; served=2; eaten=2`, y la cuenta queda pagada.
- **Orden de recepción correcto:** 1 → 2 → 3 → 5, el orden de llegada al podio.
- Dario y Carla comen y pagan.
- Ana, cuarta en la cola, agotó la espera antes de que el anfitrión quedara libre.
- Bruno se fue mientras el anfitrión ya lo estaba recibiendo (`stage=Reception`). Se corrige en 0.36.19.
- La notificación de versión ya no lanza excepción (0 `LiveTask: System.NullReferenceException`; antes, 1 en cada ejecución).

## Límites
- Un anfitrión necesita unos 30 minutos de simulación por recepción (saludo, carta en el podio y acompañar a la mesa), como la coreografía original. Con muchas llegadas seguidas, alguno puede agotar la espera finita, también en TS2. Ahora se atiende antes a quien más espera, en lugar de dejar que lo adelanten los que llegan después.
- El banco no tiene barra; los asientos de barra no se probaron en este servicio.
