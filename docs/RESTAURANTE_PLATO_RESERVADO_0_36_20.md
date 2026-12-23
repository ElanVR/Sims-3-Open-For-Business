# Restaurante 0.36.20 — el plato servido es solo de su comensal, como en TS2

Continúa `RESTAURANTE_ESPERA_PODIO_0_36_19.md`.

## Qué se vio (ejecución `20261203_101631`, 0.36.19)
El usuario vio el juego «trabado»: solo cambiaba la cámara y nadie hacía nada. No estaba congelado; tres cosas lo dejaron en bucle:

1. **Bruno se comió el plato de Carla.**
   - Bruno dejó la cola del podio a los 45 sondeos (3625). Es una salida válida en TS2, pero no se fue del solar.
   - A los 150 minutos, con mucha hambre (prioridad autónoma +3532), la autonomía de TS3 cogió el plato recién servido de Carla (3775, `EatHeldFood`) y se lo comió.
   - Desde el primer intento de comer de Carla, `EAT_GATE` da `parent=False; slot=False`, y a partir de 3804 también `empty=True`.
   - Carla reintentó `Eat` cada ~4 minutos hasta el final (sim 5093). El grupo 3 se quedó en `Eating`.
2. **El camarero no podía recoger.**
   - El solar del banco no tenía fregadero ni lavavajillas. La recogida nativa de TS3 (`ServingContainer_CleanUp`) los necesita, y el diseño aprobado en 0.12.8 también («necesita un punto de lavado utilizable»).
   - `Clean` falló 139 veces, y en ninguna ejecución del banco llegó a completarse.
   - Los grupos pagados no se liberan hasta que se recoge su mesa: Ana y Dario pagaron hacia 3673/3711 y no se fueron hasta medianoche, al cerrar (4323).
3. **El `GoHome` de Bruno desapareció.**
   - `BusinessSession.Remove` lo añade al liberar el grupo, pero dos minutos después Bruno ya no lo tenía en la cola.
   - El registro no dice por qué. Bruno siguió en el solar incluso después de que Ana y Dario se fueran.

## Cómo lo hace TS2
El plato del restaurante es el objeto de comida `7F3C9675`:
- `2003 Interaction - Eat - TEST` falla si `0102 In Use?` o `2066 Test - Dish - In Use?`.
- `2005 Interaction - Clean Up - TEST` falla también con `2066 Test - Dish - In Use?` y con `205D Test - In Another Sim's Hand?`.

Un plato servido está en uso por su comensal: ningún otro Sim puede comérselo ni recogerlo.

## Cambio
- `RestaurantService.ForeignDish`: un plato reservado para un comensal (`RestaurantDiner.Plate` de un grupo no liberado) solo lo pueden usar ese comensal y el personal asignado (camarero o chef).
- `BusinessUseRules` recibe esa regla:
  - Los menús nativos de un plato reservado se envuelven con `Guard`. Ni la autonomía ni el jugador pueden elegir el plato de otra mesa.
  - La recogida nativa (`CleanUp`) no se envuelve, porque el camarero la busca por nombre.
  - El observador de colas, que ya existía, quita cualquier acción ajena que llegue sin pasar por el test, recogida incluida.
  - Las acciones del propio mod quedan exentas.
- `BusinessSession.Remove` registra `VISIT_SEND_HOME` (si `GoHome` entró en la cola) o `VISIT_SEND_HOME_SKIPPED`, para encontrar la causa en la próxima ejecución.

Pruebas nuevas en `tests/BusinessUseRulesTests.cs`:
- otro Sim no puede comer ni coger un plato reservado; el comensal sí;
- la regla no depende de la restricción de tienda abierta;
- las acciones del mod quedan exentas;
- la comida no reservada sigue siendo nativa;
- el menú se envuelve y el test rechaza a la autonomía ajena;
- el observador quita la acción ajena;
- sin regla registrada, el comportamiento es el nativo.

## Banco
- Se monta un punto de lavado junto a los fogones, que la recogida nativa necesita. Se prueban, por orden, `SinkPedestalModerate`, `SinkPedestalTraditional`, `DishwasherCheap` y `DishwasherExpensive`, en varias posiciones.
  - Los fregaderos de pie fallan siempre en `PlaceAtGoodLocation` en ese solar.
  - El lavavajillas barato sí se coloca.
  - Si no se puede colocar ninguno, el escenario falla en el montaje (`objects sink=false`).
- `SERVICE_LINGER` registra a un NPC liberado que sigue en el solar 30 minutos después, con su interacción actual, la cabeza de la cola y el motivo de salida.

## Banco con 0.36.20
| Ejecución | Resultado |
|---|---|
| `20261203_112231` | No llegó a servir: el banco aún solo probaba fregaderos de pie y ninguno se pudo colocar (`SERVICE_PLACE_FAIL; what=sink`). |
| `20261203_112822` | El jugador, su acompañante, Ana, Carla y Bruno comen y pagan. Dario se va de la cola por la espera original (45 sondeos). FAIL por el problema de abajo. |

En `20261203_112822`:
- **Plato reservado:** nadie se come el plato de otro. No hay `EAT_GATE` fallidos y todos los comensales servidos comen.
- **Recogida:** `Clean` se completa 4 veces y no falla ninguna (antes: 139 fallos y ningún éxito). Los grupos pagados se liberan 15–20 minutos después de pagar, no a medianoche.
- **Nuevo fallo:** todos los NPC liberados registran `VISIT_SEND_HOME; queued=False`.
  - TS3 rechaza el `GoHome` nativo en su test, así que no entra en la cola.
  - Los clientes se quedan en el solar (`SERVICE_LINGER` de Dario, Ana, Carla y Bruno).
  - El reclutador del mod volvió a admitir a Dario (grupo 6) y a Ana (grupo 7) como clientes nuevos.
  - El grupo 6 seguía esperando la comida cuando terminó el escenario: `npcFed=4/6`.
- Se corrige en 0.36.21: `RESTAURANTE_SALIDA_CLIENTES_0_36_21.md`.
- La producción se restauró sola (SHA de 0.36.20) y la partida base quedó sin cambios.
- Los `ScriptError` de la ejecución son los mismos de siempre: marcas de progreso del banco y el informe de referencias de ErrorTrap de la partida de prueba (894 líneas, idéntico en todas las ejecuciones).

## Paquete
- Base: 0.36.19 exacta (`3d6d633e…`).
- Solo cambia la DLL (0.36.20.0). Los otros 8174 recursos son idénticos byte a byte.
- Un único `.package`, sin DLL en Overrides.
- Gate: `compile.py` + 59 suites PASS. BusinessUseRulesTests: 54 comprobaciones.
- SHA-256: `37a84cb2e30f348d3e289a5314153fb6d4758822a07ba963e5715bb929233bec`.
- Instalada con TS3 cerrado. Respaldo: 0.36.19.

## Límites
- No hay recuperación si un plato reservado se pierde de otro modo, porque en TS2 no puede pasar. Si hiciera falta, sería una adaptación nueva.
