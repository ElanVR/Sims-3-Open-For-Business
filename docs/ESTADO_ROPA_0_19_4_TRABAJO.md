# Candidata 0.19.4 — instalada, pendiente de prueba en TS3

## Solicitud y evidencia

Usuario confirmó que 0.19.3 ya muestra la ropa elegida. ZIP: `D:/TS3_Modding_Diagnostics/clothing_0_19_3/20261019_111517_531.zip`. Problemas nuevos: espejos se bloquean para clientes posteriores; T pose al iniciar/finalizar animaciones; categorías deben ser hojas del menú de interacciones.

Auditoría ZIP: `research/clothing/diagnostic_20261019_111517_531.json`. Aplicación/restauración de ropa exacta, fallo de espejo `TimedOut, ObjectInUse`, excepción al devolver prenda ya parentada. Native Mirror.Route usa Mirror.Line.WaitForTurn(owner); SimQueue toma owner.Target (perchero/probador), retiene al primer Sim hasta RemoveFromQueue. InteractionInstance.Cleanup solo retira la cola del objetivo original. Referencias nativas de Mirror, SimQueue e InteractionInstance quedan en research/clothing/native y research/restaurant_native.

## Implementado

- ClothingMirrorUse nuevo: reserva nativa antes de ruta, usa RoutingSlot_0 sin introducir un owner ajeno en Mirror.Line; using libera en éxito/fallo/cancelación. Alternativa de espejo limpia solo los exit reasons de ruta nuevos, conserva cancelación.
- ClothingAnimationSession conserva el parent de prendas ya en mano al devolverlas.
- ClothingAnimationHandoff nuevo: postura nativa de pie al iniciar escenas individuales; RestaurantAnimationBridge.Exit al terminar; IdleBetweenPhases durante pausas visibles. Forget retira únicamente orígenes asociados al driver que va a destruirse. Sin yield en Dispose. La pareja reanuda cada actor desde su propia interacción tras sincronización.
- ClothingCategoryMenu nuevo: categorías en GetPath/AddInteractions de probar, comprar/para otro, sugerir, guardar/cambiar/planear en probador y armario adquirido. Se eliminó ChooseCategory del código productivo. Se mantienen el selector de prendas y el selector de destinatario. Restricciones originales y EP8 conservadas, compatibilidad con acciones guardadas sin categoría.
- Tres JAZZ de extensión (Mirror, Return, ReturnChild) reciben blends finitos de 8 frames con tope de un tercio del CLIP. Sin cambiar CLIP/eventos/actores/estados/edges ni carry.

## Pruebas y paquete

- Assembly 0.19.4.0 compilada contra local_refs.
- 45 suites locales PASS, gate final `build/clothing_0_19_4_tests.json` / `build/clothing_0_19_4_stamp.json`.
- Booth flow 318 comprobaciones, incluye cuatro clientes consecutivos, reserva simultánea, espejo alternativo, cancelación, devolución ya parentada, inicio/pausa/salida de postura y limpieza de bridge sin afectar al ajeno.
- Menús: 329 comprobaciones ejecutando métodos productivos de las cinco familias de definiciones. Selección exacta UI->outfit 22 comprobaciones conservadas. Todas las regresiones de caja/restaurante/bolsa/armario/retirada PASS.
- Tres JAZZ: 46 chunks parseados y roundtrip con s3pi independiente, siete Play; cambios limitados a blends.
- Release: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.4`.
- SHA256: `1afbdd7bded2da2475484dfc3e8d22b1e60d23c0d1a19b853e6e88fd489ffe4f`.
- 1724 recursos: cambia solo el script y los 3 JAZZ. 1720 recursos idénticos a 0.19.3. No nuevos meshes/rig/CLIP/UI. No se modificaron pagos/restaurantes/transacciones.
- **Instalada 0.19.4**, tras comprobar que ya no quedaban procesos TS3/TS3W. SHA verificado del paquete copiado: `1afbdd7bded2da2475484dfc3e8d22b1e60d23c0d1a19b853e6e88fd489ffe4f`. Paquete anterior 0.19.3, SHA `67e39b6cda49de0d69d0d06e741b77d9a6e4793b9943e5afe6bb92eeb830fa8b`. Registro en el release: `installation.json`.

## Siguiente paso

El usuario respondió «cerrado»; seguían TS3W PID 7456 y 15812 tras esperar el cierre normal. Se solicitó terminarlos desde el Administrador de tareas y respondió «listo». Se comprobó ausencia de procesos, se copió únicamente el paquete, se verificó SHA256 y se registró installation.json. No se controló Windows/TS3, no se terminaron procesos mediante herramientas y no se tocaron partidas ni cachés. Pendiente la prueba visual del usuario.

No se ha ejecutado TS3. El usuario hace las pruebas visuales. Prueba: categoría en menú de interacciones, varios clientes consecutivos/al mismo tiempo, espejo, restauración/devolución, observar transiciones y usar ofbcloth dump y colector clothing_0_19_4. Documentación: docs/ROPA_ESPEJO_TRANSICIONES_0_19_4.md (LEEME del release).
