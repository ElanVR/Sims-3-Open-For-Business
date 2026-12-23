# Restaurante 0.36.19 — la espera del podio solo cuenta en la cola, como en TS2

Continúa `RESTAURANTE_COLA_PODIO_0_36_18.md`. Con 0.36.18 el anfitrión ya recibía a los clientes por orden de llegada. Quedaban dos diferencias con TS2 en cómo se cuenta la espera finita.

## Qué mostró el banco con 0.36.18 (ejecución `20261203_093143`)
- **Bruno se fue mientras lo recibían:** se marchó cuando el anfitrión ya lo estaba recibiendo (`RECEPTION_WAIT_EXPIRED` con `stage=Reception`). El mod seguía sumando sondeos de espera durante la recepción, y Bruno llegó al límite a mitad del saludo.
- **Ana perdió espera caminando:** sus 10 minutos de camino desde la calle hasta el podio contaron como espera. Agotó el límite 10 minutos antes de que el anfitrión quedara libre.

## Cómo lo hace TS2 (`7FDFFE55:2004 Interaction - Be Seated`)
1. Primero, `2006 Queue - Add to Seating Queue` y `Route to Slot` al podio. El contador `Local[1]` aún no ha empezado.
2. El bucle de espera hace `Idle` y `Wait For Notify`. Si nadie lo avisa, `Local[1] ++ < 45` (sin dueño) o `< 150` (con dueño). Al agotarse, el cliente sale de la cola y se va.
3. Si el anfitrión lo avisa (saludo), pasa a la rama social, con su propio límite de 10 sondeos (`Local[3] ++ < 10`), que el mod ya tenía. En esa rama `Local[1]` no avanza.
4. Cuando el anfitrión lo ha sentado (`Dining - Find Controller` encuentra el controlador), `2007 Remove From Seating Queue` y la interacción termina. La espera de la cola ya no puede agotarse.
5. Si la ruta al podio falla, el bucle empieza igualmente: la espera cuenta aunque no haya llegado.

## Cambio (`RestaurantReception.AdvanceWait`)
- **Durante la recepción** (`Stage == Reception` con el anfitrión reservado), los sondeos de la cola se detienen. No se reinician: si el anfitrión tiene que dejar al grupo (necesidad urgente o salir del solar), el grupo vuelve a `WaitingHost` y la cuenta sigue donde estaba.
- **Antes de llegar al podio** no se cuenta. La cuenta empieza cuando el grupo entra en la cola (`PodiumQueued`, 0.36.18) o cuando falla la ruta al podio (`NativeFailures` de un comensal que aún no está en el podio).
- Los límites 45/150 y la ventana de 10 sondeos del saludo no cambian.

Pruebas nuevas en `tests/RestaurantFlowTests.cs` (`PodiumQueueCase`):
- un grupo recibido no agota la espera aunque pasen 60 sondeos;
- la cuenta se conserva y se reanuda al volver a la cola;
- caminar hacia el podio no cuenta;
- una ruta fallida sí empieza la espera, que termina en el sondeo 45.

RestaurantFlowTests tiene ahora 605 aserciones.

## Banco: veredicto según las reglas de TS2
Con un solo anfitrión, cada recepción tarda unos 26–40 minutos de simulación: saludo, carta en el podio, acompañar a la mesa y volver. Cuatro grupos NPC que llegan en ~45 minutos superan la espera finita original, y en TS2 también se irían.

Por eso el banco ya no exige que todos coman:
- **Fallo:** un NPC que se va por otra causa, o que se va después de que lo adelante alguien que llegó más tarde (`left_overtaken_by`).
- **Salida válida:** un NPC que se va por la espera original de la cola (`SERVICE_QUEUE_WAIT_LEFT`, `cycles=45`) sin que lo adelanten (`left_after_original_wait`).
- **Mínimo:** al menos la mitad de los grupos NPC (los del banco y los que trae el reclutador del mod) tienen que comer y pagar.
- **Jugador:** el Sim activo y su acompañante tienen que comer y pagar siempre.

`SERVICE_RECEIVED` registra cuándo entra en la cola y cuándo lo reciben.

## Banco con 0.36.19
| Ejecución | Jugador + acompañante | NPC que comen y pagan | NPC que se van | Orden |
|---|---|---|---|---|
| `20261203_095001` | sí (2 platos, «Pedir para…») | Ana, Dario, Bruno | Carla, cuarta en la cola, por la espera original | correcto; Bruno, recibido el último, ya no se va |
| `20261203_100310` | sí | Ana, Dario | Bruno y Carla, por la espera original (45 sondeos) | correcto; nadie se adelanta |
| `20261203_101631` | sí | Ana, Dario | Bruno, por la espera original; Carla, atascada comiendo | correcto |

En `20261203_100310` el veredicto todavía no contaba a Dario, que llegó con el reclutador del mod; con el veredicto final el resultado es 2 de 4.

La ejecución final `20261203_101631` terminó en FAIL por tiempo. Bruno siguió en el solar después de irse de la cola y se comió el plato servido de Carla. Carla reintentó comer sin fin, y el usuario vio el juego «trabado». Además, el camarero no podía recoger porque el banco no tenía fregadero. Se corrige en 0.36.20: `RESTAURANTE_PLATO_RESERVADO_0_36_20.md`.

En todas, la producción se restauró sola (SHA de 0.36.19) y la partida base quedó sin cambios.

## Paquete
- Base: 0.36.18 exacta (`c552ec32…`).
- Solo cambia la DLL (0.36.19.0). Los otros 8174 recursos son idénticos byte a byte.
- Un único `.package`, sin DLL en Overrides.
- Gate: `compile.py` + 59 suites PASS.
- SHA-256: `3d6d633e22ec9efb4b2900976c0348ca24e2f331a0778aeacfef028993023fce`.
- Instalada con TS3 cerrado. Respaldo: 0.36.18.

## Límites
- La duración de cada recepción (26–40 min) depende sobre todo del acompañamiento: el anfitrión camina a la mesa y el cliente lo sigue (10–22 min). No se ha medido contra TS2 en tiempo de juego.
- El mod sondea la espera cada ~1,8 minutos de simulación, así que 45 sondeos son unos 80 minutos.
- Los clientes de una sola persona esperan todos en el mismo punto delante del podio. Si está ocupado, la ruta falla y se reintenta (Bruno, 5 intentos en `20261203_095001`). Como en TS2, una ruta fallida ya cuenta como espera.
- Los planos de bandeja del banco junto al fogón a veces quedan tapados por el lateral del fogón. Es un fallo del encuadre del laboratorio.
