# Restaurante: la bandeja que no llegaba a la mesa, 0.36.28

Viene de `CONVOCAR_EMPLEADOS_BANCO.md`. El banco `hired_restaurant` (ejecución `20261204_095553`, mod 0.36.27) terminó en FAIL: dos clientes NPC pagaron sin que se les sirviera.

## Qué pasaba en el juego
**Camarera:**
- Paula recoge la bandeja de la mesa 1 en el fogón y camina hasta la mesa.
- Se queda parada a un metro, con la bandeja en la mano, unos 75 minutos de juego (del minuto 3693 al 3768).
- Al final la entrega falla (`FAIL DropTray`, `SynchronizationFailed`), la bandeja vuelve a la cocina y ese pedido se pierde.

**Clientes:** Carla, y después Bruno en la mesa 2, acaban pagando sin comer (`npcFed=1/3`).

## Causa
Entregar la bandeja es una escena a dos (`RestaurantPeerAction`): la camarera es la iniciadora y el comensal tiene que ejecutar su parte sentado. El orden de los hechos:

1. **Minuto 3679,6.** Al despachar la entrega, `RestaurantPeers.Dispatch` llama a `FinishWait`, que libera la espera de mesa del comensal (`RestaurantDiningWait`).
2. **Mientras tanto.** La camarera tarda unos 10 minutos en llegar al fogón y recoger la bandeja. En ese hueco, la espera liberada termina y `MaintainWait` encola una espera nueva, porque la etapa `ReadyToServe` está en su lista.
3. **Minuto 3691.** La camarera añade la parte del comensal con `AddNext`. Queda en `queue[1]`, detrás de la espera nueva, que nadie ha liberado.
4. **Hasta el minuto 3768.** El registro muestra a Carla todo ese tiempo con `RestaurantDiningWait` en `queue[0]` y `RestaurantPeerAction` en `queue[1]`, bebiendo del vaso en bucle (`GLASS_SIP`).

Es una carrera de tiempos. Si la camarera tarda poco en recoger la bandeja, no se produce; por eso la ejecución 0.36.24 pasó.

## Comparación con TS2
- **El bucle de espera.** `Dining - Small Loop` (`7FDFFE55:206C`) llama en cada vuelta a `Subqueue - Check` (`2032`). Esa comprobación cede el bucle cuando en la cola espera un social de «Food - Social» (`0x6F4D7D09`) o «Booth - Social» (`0xAF6C1193`). En el port ya está hecho con `RestaurantDiningSocials.HasPendingFor`.
- **La entrega.** En TS2 la camarera deja la bandeja sin acción del comensal.
- **En el port.** La entrega es una escena a dos ya aprobada, así que la espera tiene que ceder también a esa parte del comensal. Es la misma idea que la comprobación de TS2, aplicada a la escena del port. No es una adaptación nueva para el jugador.

## Corrección (`RestaurantNative.cs`)
- **`PeerQueued(actor, party)`:** indica si en la cola del comensal hay una `RestaurantPeerAction` de su grupo.
- **Dónde se usa:**
  - `SeatedCurrent` deja de valer en cuanto la hay, así que el bucle de TS2 (`SmallLoop`) y el bucle simple terminan;
  - `WaitLoop` también termina, para el camino de `DoLoop`.
- **Resultado:** la espera suelta el vaso con su clip, termina, y la parte del comensal se ejecuta a continuación. Si `MaintainWait` vuelve a encolar una espera, queda detrás.
- `FinishWait` en el despacho no cambia.

## Comprobaciones
- **`tools/verify_restaurant_peer_yield_03628.py`:**
  - comprueba que el código real usa `PeerQueued` en `SeatedCurrent` y en `WaitLoop`;
  - reproduce la secuencia del registro: con la regla antigua, la segunda espera sigue (control); con la nueva, termina;
  - el empaquetador la ejecuta antes de empaquetar.
- **Suites `RestaurantServiceCycle` y `RestaurantAnimationBridge`:** extraen `SeatedCurrent` del código real. Sus dobles no simulan la cola de interacciones, así que reciben un `PeerQueued` neutro (`false`), igual que el `PuckText` de la 0.36.25.
- **Gate:** compilación + 59 suites PASS.

## Release 0.36.28 (instalada)
- Paquete: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.28/Elanvr_OpenForBusiness_TS3.package`, SHA `d0abb31d69ba19112ffd610d9642585e08214931bad42a191a9217706fdd1bd1`.
- Contenido: 8183 recursos.
  - Reemplazada: solo la DLL.
  - El resto es idéntico byte a byte a 0.36.27.
- No hay DLL en Overrides.
- Respaldo: 0.36.27. Instalada con TS3 cerrado. Partidas sin tocar; el `scriptCache` se apartó y no se borró.
- Fuentes cambiadas: `Bootstrap` y `RestaurantNative`. Los hardlinks están intactos.
- Scripts: `tools/package_restaurant_peer_03628.py` y `tools/install_restaurant_peer_03628.py`.

## Banco en el juego con la 0.36.28 (ejecución `20261204_103128`): no concluyente
**El escenario dio FAIL, pero no por la bandeja: llovió.**
- **El paraguas:** el personal y los clientes sacaron el paraguas (`posture=HoldingUmbrella`). Lo llevaba la camarera en 133 de 151 lecturas; en la ejecución anterior, en ninguna.
- **Los pedidos:**
  - con el paraguas abierto, cada `TakeOrder` falla al instante (`exit=CanceledByScript`);
  - ningún grupo llegó a pedir (`ordered=0`, `npcFed=0/4`) y se rindieron (`AUTO_WAIT_EXHAUSTED`);
  - no hubo ninguna entrega de bandeja, así que esta ejecución no confirma ni descarta la corrección.
- **Lo que sí funcionó:** «Convocar empleados» volvió a funcionar a la primera (0 `EMP_CALL_RETRY`). Sin errores del mod. Producción restaurada con su SHA y la partida base sin cambios.

## Fallo nuevo encontrado: el personal del restaurante no pliega el paraguas
- **Comparación:** la caja ya lo pliega antes de cobrar (`FoldUmbrella`, 0.36.23). Las acciones del personal del restaurante (`RestaurantNativeAction`) no lo hacen.
- **Efecto:** con Seasons, en un restaurante al aire libre bajo la lluvia, no se toman pedidos.
- **Estado:** corregido en la 0.36.29, ver `RESTAURANTE_PARAGUAS_0_36_29.md`.

## Pendiente
- ~~Corregir el paraguas del personal del restaurante.~~ Hecho en la 0.36.29.
- Repetir `hired_restaurant` sin lluvia para confirmar que todas las mesas reciben su bandeja.
