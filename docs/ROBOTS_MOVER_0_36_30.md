# Robots de la mesa de robótica: «No se puede mover objeto en uso», 0.36.30

## Qué pasaba
- **Qué se ve:** los robots fabricados en la mesa de robótica (Hidrobot, Limpiabot, Centinela, Munchiebot) no se podían mover en modo Comprar. Salía «No se puede mover objeto en uso» aunque estuvieran apagados y nadie los usara. Solo se movían con `moveobjects on`.
- **Dónde:** pasaba al hacer clic en la base y también en el cuerpo del robot.
- **Alcance:** el resto de productos de las mesas no tenía el problema.

## Cómo decide TS3 si un objeto se puede mover (IL de `Sims3GameplaySystems`)
1. **Entrada:** `LotManager.HandToolAllowUserPickup`. Con `moveobjects on` (`sAlwaysAllowUserToMoveObjects`) devuelve `true` sin comprobar nada más. Por eso con ese truco sí se movían.
2. **Si no, `GameObject.HandToolAllowUserPickupBase`.** Rechaza el objeto si:
   - `IsSafeToDelete()` es falso: algún Sim figura en su lista de uso, o un objeto contenido está en uso;
   - o, en modo Comprar, el propio script del objeto contesta `false` en `HandToolAllowUserPickup()`.
3. **Los objetos contenidos no votan.** Las sillas de la hoguera (`FirePit+FirePitChair`) contestan siempre `false` y la hoguera se mueve igualmente. Por eso el cuerpo del robot, que también contesta siempre `false`, no bloquea su base.

## Causa
La base del robot (`WorkbenchRobotDock`) exigía tres cosas para dejarse mover:
- que estuviera apagado;
- que no tuviera ningún trabajo en curso (`RobotBusy=false`);
- que el cuerpo estuviera colocado en su ranura.

**Cómo se quedaba bloqueada:**
- **Al apagarlo, el cuerpo vuelve a la base caminando.** Si esa vuelta falla o se interrumpe, el cuerpo se queda fuera. Pasa con:
  - una ruta bloqueada (`ROBOT_HOME_BLOCKED`);
  - un fallo de animación en mitad del trabajo;
  - guardar y cargar a mitad de camino.
- **El planificador repite la vuelta sin fin.** Con el robot apagado y el cuerpo fuera, `WorkbenchRobotWorker.Pulse` programa una vuelta a casa en cada pulso, y eso pone `RobotBusy=true`.
- **Resultado:** la base contestaba «en uso» siempre.

## Comparación con TS2
- **En TS2:** el robot es un solo objeto. Apagado y sin nadie usándolo, se mueve en modo Comprar.
- **En el port:** son dos objetos, la base y el cuerpo. Lo que cuenta es la base, y basta con lo mismo que en TS2: apagado y sin uso. No es una adaptación nueva.

## Corrección (`WorkbenchObjects.cs`)
**Cuándo se puede mover la base** (`PickupAllowed`):
- apagada (`!Powered`);
- y sin un viaje de comida del Munchiebot en curso (`!FoodTripAway`).

Siguen valiendo las reglas comunes de los productos de mesa: que no se esté fabricando (`InProgress`) y que no lo use ningún Sim (`User`), por ejemplo uno que lo esté reparando o encendiendo. Vender sigue la misma regla.

**Al recogerla** (`OnHandToolPickup` → `Stow`):
- primero se suspende el robot como ya se hacía (`ReleasePose` → `WorkbenchRobots.Suspend`): se cancela el trabajo y la ruta;
- después, si el cuerpo estaba fuera, se coloca en su ranura de la base, visible, y se libera `RobotBusy`;
- queda la traza `ROBOT_STOWED_FOR_PICKUP`.

**Al cargar la partida:** la base y el cuerpo vacían su lista de uso (`ClearUseList`), igual que las mesas de trabajo. Ningún Sim usa el cuerpo directamente.

**Encendido:** el robot encendido sigue sin poder moverse, como antes.

**El cuerpo:** sigue sin poder recogerse por separado, igual que las sillas de la hoguera de TS3. Para mover el robot hay que hacer clic en la base.

**Diagnóstico:** si la base vuelve a negarse, el registro guarda `ROBOT_PICKUP_REFUSED` (como mucho una vez cada 5 s) con:
- `powered`;
- `foodTrip`;
- `inProgress`;
- `user`;
- `useCount`;
- `busy`;
- `bodyDocked`.

## Comprobaciones
- **`tools/verify_robot_pickup_03630.py`:**
  - comprueba la regla nueva en el código real;
  - reproduce el estado del fallo (apagado, cuerpo fuera, vuelta a casa pendiente): con la regla antigua no se mueve (control); con la nueva, sí;
  - comprueba que un robot encendido sigue sin poder moverse;
  - el empaquetador la ejecuta antes de empaquetar.
- **Gate:** compilación + 59 suites PASS.

## Release 0.36.30 (instalada)
- Paquete: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.30/Elanvr_OpenForBusiness_TS3.package`, SHA `8a5ada908570c30cd7bb20c21d3e45e6d4104bb9a41e837fdedda05fd90e5a45`.
- Contenido: 8183 recursos.
  - Reemplazada: solo la DLL.
  - El resto es idéntico byte a byte a 0.36.29.
- No hay DLL en Overrides.
- Respaldo: 0.36.29. Instalada con TS3 cerrado. Partidas sin tocar; el `scriptCache` se apartó y no se borró.
- Fuentes cambiadas: `Bootstrap` y `WorkbenchObjects`. Los hardlinks están intactos.
- Scripts: `tools/package_robot_pickup_03630.py` y `tools/install_robot_pickup_03630.py`.

## Validación en el juego: confirmada
El usuario confirmó el 4 de diciembre de 2026 que un robot apagado ya se mueve en modo Comprar.
