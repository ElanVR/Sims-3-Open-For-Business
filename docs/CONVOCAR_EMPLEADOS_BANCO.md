# «Convocar empleados»: la primera orden que «descartaba TS3»

Viene de `BANCO_EMPLEADOS_0_36_24.md`, que anotó: «La primera orden la descarta TS3 antes de ejecutarse». Esta revisión busca la causa.

## Conclusión
**No es un fallo del mod.** El banco de pruebas cancelaba su propia orden. El mod no cambia y no hay versión nueva: sigue instalada la 0.36.27.

## Pruebas
Hay tres registros reales con `EMP_CALL_RETRY`: `OFBDebug_Export_17F82E98.xml`, `6DF3A7A2.xml` y `E97BC1BD.xml`. Los tres muestran la misma secuencia en el mismo minuto de juego:

1. `SERVICE_TELEPORT; sim=Bench chef`. `Teleport()` del banco llama a `InteractionQueue.CancelAllInteractions()` sobre el dueño y lo coloca.
2. `CLICK; convocar_empleados`, en el mismo fotograma. El banco encola la orden con `InteractionQueue.Add`.
3. El volcado de estado muestra al dueño con `exit=-5652481`: la cancelación seguía pendiente.
4. No hay ningún `BUSINESS_SIGN`, ni de ruta fallida ni de resultado. La orden se canceló junto con la cola antes de ejecutarse.
5. A los 60 s, `EMP_CALL_RETRY; owner=idle`. La repetición funciona: `BUSINESS_SIGN; command=1; called=3; onDuty=True`.

**El resto de órdenes funciona a la primera:**
- las «Convocar empleados» posteriores en otros solares, sin teletransporte previo;
- las órdenes al personal.

**Un jugador no puede reproducirlo:** tendría que pulsar el menú en el mismo fotograma en que se cancela toda la cola de su Sim.

**Comparación con TS2:** «Call Employees» en TS2 convoca al personal al ejecutarse la interacción. `Market.CallStaff` hace lo mismo y no cambia.

## Cambio (solo en el banco, `automation/TestBench.cs`; no va en el paquete)
- Antes de pulsar «Convocar empleados», el banco espera a que el dueño esté libre, sin interacción actual y con la cola vacía, en dos pasos seguidos separados por 1 s. Si no se libera antes del plazo, el escenario falla con «owner never idle before Convocar empleados».
- `EMP_CALL_RETRY` se mantiene como red de seguridad. Si vuelve a aparecer, ya indica un problema real.
- El paquete de laboratorio compila: `tools/build_test_bench.py`, ejecución `compilecheck_03627`.

## Validación en el juego (banco `hired_restaurant`, ejecución `20261204_095553`, mod 0.36.27)
**«Convocar empleados»: corregido.**
- `CLICK; convocar_empleados` → `BUSINESS_SIGN; command=1; called=3; onDuty=True` a la primera, con 0 `EMP_CALL_RETRY`.
- Los tres empleados llegaron y se asignaron. El negocio abrió.
- Sin errores del mod (`source="ERROR"`: 0).
- Producción restaurada con su SHA. La partida base no cambió.

**El escenario terminó en FAIL por otra causa, sin relación con este cambio:**
- **Comida no servida:** Carla y Bruno pagaron sin que se les sirviera (`npcFed=1/3`).
- **Camarera atascada:** Paula, con la bandeja de la mesa 1 (`RestaurantTrayPosture`, `RestaurantPeerAction`), se quedó quieta en (443,55; 169,11) desde el minuto 3693 hasta el 3768. Entonces `FAIL DropTray` (`SynchronizationFailed`) y ese pedido se perdió.
- **Escenario distinto:** el lavabo del banco no se pudo colocar (`SERVICE_PLACE_FAIL; sink` ×14). En la ejecución 0.36.24 que pasó sí estaba colocado.
- **Pendiente:** averiguar si el atasco es del banco o del reparto con bandeja. El vídeo está en `D:/TS3_Modding_Diagnostics/test_bench/20261204_095553/bench.mp4`.

## Otra cosa vista en los registros de hoy (sin investigar)
- **Qué se vio:** NRaas ErrorTrap (`ScriptError_…08-59-53…xml`, con 0.36.25) informa de 10 objetos `ClothingParcel` del mod fuera del mundo («Out of World Object Found»).
- **Posible causa:** paquetes de ropa que se crean y no se destruyen.
- **Estado:** pendiente de revisar aparte.
