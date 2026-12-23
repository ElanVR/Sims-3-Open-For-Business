# Restaurante: el personal no plegaba el paraguas, 0.36.29

Viene de `RESTAURANTE_BANDEJA_0_36_28.md`. En el banco `hired_restaurant` con la 0.36.28 (ejecución `20261204_103128`) llovió y el restaurante dejó de funcionar.

## Qué pasaba en el juego
- **Paraguas abiertos:** con Seasons, el personal y los clientes caminaban con el paraguas abierto (`posture=HoldingUmbrella`). La camarera lo llevaba en 133 de 151 lecturas.
- **Pedidos:** cada «Tomar pedidos» fallaba al instante (`exit=CanceledByScript`).
- **Resultado:** ningún grupo llegó a pedir (`ordered=0`, `npcFed=0/4`) y todos se fueron (`AUTO_WAIT_EXHAUSTED`).

## Causa
- **El paraguas cuenta como objeto en la mano.** El paso de pedir comprueba que la camarera tenga las manos libres con `Sim.IsHoldingAnything()`. Esa función mira las dos manos y cuenta el paraguas como un objeto más (IL de `Sims3GameplaySystems`).
- **Afectaba a casi todo el servicio.** La misma comprobación está en:
  - la carta del cliente;
  - el saludo del recepcionista;
  - la bandeja;
  - las escenas de cocina;
  - el reparto de tareas al cocinero y al camarero, que ni siquiera llegaba a encargarles nada.
- **La caja ya lo resolvía.** Pliega el paraguas antes de cobrar desde la 0.36.23 (`FoldUmbrella`). El restaurante no lo hacía.

## Comparación con TS2
- TS2 no tiene paraguas, y todos los pasos de su restaurante necesitan las manos libres: carta, libreta, bandeja, platos y propina.
- Para replicarlo en TS3, el personal y los comensales cierran el paraguas mientras están en el flujo del restaurante. Es la misma adaptación que ya hace la caja, extendida al restaurante, y usa los mecanismos nativos de TS3:
  - **`IInteractionPreventsRoutingWithUmbrellaSometimes`:** si la interacción actual del Sim la implementa y `CanStartUsingUmbrella()` devuelve `false`, `Umbrella.ShouldStartUsingUmbrella` no abre el paraguas al caminar. TS3 la usa, por ejemplo, en `CloudRay.PanicAboutCloud`.
  - **`Umbrella.PopUmbrellaPostureIfNecessary(sim, false)`:** pliega un paraguas ya abierto con la animación de salida (`StopHoldingUmbrella` → estado `Exit`). Es síncrono. Los sociales nativos (`SocialInteractionA.PutAwayUmbrellaIfNecessary`) lo usan con los dos Sims.
- Los clientes siguen usando el paraguas al llegar al solar y al irse, porque eso no forma parte del flujo del restaurante.

## Corrección
**Interacciones cambiadas.** Implementan la interfaz y pliegan el paraguas al empezar:

| Interacción | Fichero | Qué hace |
|---|---|---|
| `RestaurantNativeAction` | `RestaurantNative.cs` | pedidos, cocina, pase, servicio, limpieza, recepción, carta, sentarse, comer |
| `RestaurantDiningWait` | `RestaurantNative.cs` | espera en la mesa |
| `RestaurantGreeting` | `RestaurantPeers.cs` | saludo en el podio; pliega el del recepcionista y el del cliente, como los sociales nativos |
| `RestaurantPeerAction` | `RestaurantPeers.cs` | bandeja y propina; las dos partes |
| `RestaurantBatchAction` | `RestaurantService.cs` | preparar y servir la bandeja de la mesa |
| `RestaurantChefDuty` | `RestaurantChefDuty.cs` | puesto del cocinero |
| `RestaurantHostDuty` | `RestaurantHostDuty.cs` | puesto del recepcionista |

**Reparto de tareas.** Usa `RestaurantNative.HandsBusy`, que ignora solo el paraguas: cualquier otro objeto en la mano sigue bloqueando. Hace falta un helper propio porque `Sim.IsHoldingAnythingBesidesUmbrella` es privado. Se usa en:
- `RestaurantChefDuty.MaintainOne`;
- el encargo de cocinar en `RestaurantNative`;
- la preparación y el servicio de la bandeja en `RestaurantService`.

**Traza.** Cada plegado queda en el registro como `RESTAURANT_UMBRELLA_FOLDED; sim=<id>`.

## Comprobaciones
- **`tools/verify_restaurant_umbrella_03629.py`:**
  - comprueba en el código real las 7 interacciones, el plegado nativo y el reparto;
  - reproduce el caso del registro: con la regla antigua, el paraguas bloquea el pedido (control); después de plegarlo, ya no;
  - el empaquetador la ejecuta antes de empaquetar.
- **`RestaurantChefDutyTests`:** compila `RestaurantChefDuty.cs` entero, así que recibe dobles neutros de la interfaz y de `RestaurantNative`. No hay paraguas en ese doble.
- **Gate:** compilación + 59 suites PASS.

## Release 0.36.29 (instalada)
- Paquete: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.29/Elanvr_OpenForBusiness_TS3.package`, SHA `4a307e959d97dba34f869ebead9fecc4e6c19302c6ec0632b4db4717e15cab63`.
- Contenido: 8183 recursos.
  - Reemplazada: solo la DLL.
  - El resto es idéntico byte a byte a 0.36.28.
- No hay DLL en Overrides.
- Respaldo: 0.36.28. Instalada con TS3 cerrado. Partidas sin tocar; el `scriptCache` se apartó y no se borró.
- Fuentes cambiadas: `Bootstrap`, `RestaurantNative`, `RestaurantPeers`, `RestaurantService`, `RestaurantChefDuty` y `RestaurantHostDuty`. Los hardlinks están intactos.
- Scripts: `tools/package_restaurant_umbrella_03629.py` y `tools/install_restaurant_umbrella_03629.py`.

## Banco en el juego con la 0.36.29 (ejecución `20261204_112640`): PASS
**Volvió a llover** (`PrecipitationPutUpUmbrella` en el registro), así que la prueba cubre justo el caso que fallaba.

**Pedidos y comida:**
- Todos los grupos pidieron, comieron y pagaron: `npcFed=3/3`, sin `AUTO_WAIT_EXHAUSTED`.

**El paraguas:**
- El personal solo lo llevó fuera del flujo del restaurante:
  - al llegar y al irse (`GoToLot`, `GoHome`);
  - en el lavavajillas nativo de TS3 (`UseDishwasher`), una acción autónoma del empleado.
- Ninguna lectura muestra al personal con el paraguas dentro de una acción del restaurante.
- La clienta Carla llegó con él abierto a una acción del restaurante y se plegó: `RESTAURANT_UMBRELLA_FOLDED` ×1.

**Otros resultados:**
- Sin errores del mod (`source="ERROR"`: 0). «Convocar empleados» funcionó a la primera (0 `EMP_CALL_RETRY`).
- Producción restaurada con su SHA y la partida base sin cambios.
- Los `ScriptError` de la ejecución son:
  - marcadores de progreso del banco;
  - registros de corrección de NRaas al cargar (`ClothingParcel` fuera del mundo, ya anotado aparte).

**Dos fallos sueltos que se recuperaron solos.** No tienen relación con el paraguas: ninguno de los dos Sims llevaba nada en la mano.
- **`FAIL BrowseMenu` (grupo 1).** Ya aparecía en las ejecuciones `20261204_003753` y `20261204_010340`.
- **`FAIL Clean` (grupo 6).** Se repitió a los 3 minutos y terminó en `DONE Clean`.

**La entrega de bandeja de la 0.36.28 no se ha comprobado en el juego.**
- **Por qué:** esta vez el servicio fue con la bandeja de mesa (`RestaurantBatchAction`) y no hubo ninguna `RestaurantPeerAction`.
- **Estado:** queda pendiente hasta que el banco pase por una entrega con escena a dos.

## Pendiente
- Ver en el juego una entrega de bandeja con escena a dos (`DropTray`) para confirmar la corrección de la 0.36.28.
- Revisar los `ClothingParcel` fuera del mundo.
