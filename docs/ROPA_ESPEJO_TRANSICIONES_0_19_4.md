# Ropa 0.19.4 — espejos, postura y categorías

## Cambios

- El espejo se reserva antes de caminar hasta él y se libera al terminar, cancelar o fallar. La visita al probador ya no introduce al Sim en la cola nativa de un espejo cuya interacción sigue apuntando a otro objeto.
- Si falla el acceso, se libera el espejo antes de intentar otro. Solo se retiran los motivos de fallo creados por ese intento; no se elimina una cancelación del jugador.
- Se conserva el anclaje de la prenda que ya está en la mano al devolverla al perchero, evitando un segundo `ParentToSlot` que puede fallar en TS3.
- Al iniciar una escena individual se prepara la postura nativa. La limpieza retira únicamente las referencias de transición al driver que se va a liberar, sin tocar el de postura u otros drivers.
- Al salir normalmente de una escena individual se usa el puente a la postura nativa de pie que ya utilizaba el restaurante. Las pausas visibles entre gestos reanudan esa postura. En las escenas de pareja, cada participante reanuda su postura desde su propia interacción.
- Las tres escenas añadidas en 0.19.0 (espejo y devolución de prendas adulto/niño) reciben las mismas mezclas finitas de entrada/salida que el resto. No se alteran los CLIP, sus eventos ni la sincronización de los objetos.
- Las categorías se eligen en el menú de interacciones: `Probarse ropa… → Ropa formal`, etc. Se aplica también a comprar, comprar para otro Sim, sugerir, cambiarse y planear atuendo, en el probador y en el armario adquirido. Se elimina el diálogo genérico «Elegir ropa». El selector de prendas y el selector de destinatario se conservan.

## Evidencia

El ZIP `clothing_0_19_3/20261019_111517_531.zip` confirma aplicaciones/restauraciones exactas de atuendo, `TimedOut, ObjectInUse` al intentar otro espejo y una excepción al volver a anclar a la mano la prenda de devolución.

El código nativo de `Mirror.Route` introduce la interacción en `Mirror.Line`. La limpieza de `InteractionInstance.RemoveFromLine` solo retira al actor de la cola del objeto objetivo de esa interacción. El flujo anterior conservaba el perchero/probador como objetivo. El código nativo de `StandingPosture.Idle` y `BridgeOrigin` fundamenta la salida de animación.

Referencias locales: `research/clothing/native/Sims3.Gameplay.Objects.Decorations.Mirror.decompiled.cs`, `research/restaurant_native/InteractionInstance.cs`, `research/object_clone/Sim.cs`, `research/animations/StateMachineClient.cs`. Se consultó además el [tutorial del autor sobre estados de animación Jazz](https://modthesims.info/showthread.php?t=642029); los valores binarios se contrastan con el lector s3pi del proyecto y los recursos nativos.

## Prueba dentro del juego

1. Probarse una prenda distinta eligiendo la categoría en el menú del perchero o probador.
2. Dejar terminar la visita al espejo, el regreso al probador y la devolución de ropa.
3. Repetir con varios Sims y probar dos clientes a la vez con uno o dos espejos.
4. Observar entrada, pausas y salida de ojeo, espejo y devolución; comprobar también las interacciones de pareja del probador.
5. Ejecutar `ofbcloth dump`, cerrar la consola y dejar correr la simulación antes de usar `Recoger_diagnostico.cmd`.

Las pruebas locales ejecutan el código de producción con límites nativos simulados y validan los recursos con un lector independiente. No equivalen a verificar las transiciones dibujadas por TS3. La prueba visual sigue a cargo del usuario.
