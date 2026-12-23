# Pago 0.11.6 — recuperación del protocolo nativo

## Qué se comparó

Se extrajeron y decompilaron los DLL de los paquetes reales 0.9.6, 0.10.0 y 0.11.5. Los paquetes, hashes y diferencias están en `D:/TS3_Modding_Diagnostics/comparison_0_9_6_to_0_11_5`. La comparación anterior se documenta en `COMPARACION_PAGO_0_9_6_A_0_11_5.md`.

La 0.9.6 usaba `ShoppingRegister.BuyWithRegister`, con la misma clase de interacción para cliente y cajero, roles maestro/receptor y la animación nativa `social_askFor`. El usuario confirmó que allí podía pagar. El código de `Market` es idéntico entre 0.9.6 y 0.10.0: el primer cambio relevante estuvo en la interacción y las animaciones.

| Parte | 0.9.6 | Cambio posterior | Candidata 0.11.6 |
|---|---|---|---|
| Pareja | Misma clase, roles inversos de BuyWithRegister | Dos clases distintas desde 0.11.0 | Misma clase Checkout, base BuyWithRegister |
| Ruta del cajero | Ruta nativa sobre la superficie | Protocolo propio | Ruta nativa heredada |
| Animación | `social_askFor`, pareja x/y | Clips porteados y esperas adicionales | Clips aprobados con una única escena adquirida por el maestro |
| Fin de animación | Retorno de la solicitud nativa | También exige cuatro eventos del billete | Retorno nativo, validación de actores y reserva |
| Billetes | No usa los props porteados actuales | Parent al mostrarlos, esperas por callbacks | Parent oculto antes de vincular el grafo; callbacks de visibilidad |
| Venta | Validación de mercancía y fondos | Barrera visual antes de la venta | Transacción validada existente, una única llamada del maestro |

Estas diferencias explican dónde cambió el diseño. No demuestran por sí solas una causa única de todos los fallos ni del crash nativo anterior.

## Implementación

1. Publicar la reserva y la identidad de la acción antes de añadirla a la cola, porque TS3 ejecuta `Test()` durante la inserción.
2. Crear el receptor con la misma definición, invertir Actor/Target, asignar `IsMaster=false` y enlazar ambas acciones.
3. Encaminamiento del cliente; publicación de Started, Target y rol Initiator; `StartSync` y espera de Routed.
4. Receptor: `StartSync`, resolución de la caja reservada, ruta nativa del cajero, publicación de Routed y `DoLoop` hasta que termine el maestro.
5. Maestro: adquirir un controlador, vincular ambos Sims, caja y dos billetes; entrar ambos Sims en el grafo.
6. Ejecutar Start, los ciclos de artículos y Money con el orden de `AnimateJoinSims`: x sin espera, y con espera. El grafo contiene los clips de Sims y objetos de cada fase.
7. Ejecutar Exit y disponer el controlador y props. Comprobar cancelación, identidad de cesta y reserva; ejecutar una sola transacción validada.
8. Ambas mitades: `FinishLinkedInteraction(IsMaster)` y `WaitForSyncComplete`, fuera de los bloques CLR `finally`. Sólo el maestro libera la reserva. La cola nativa limpia los datos de sincronización tras Run.

Los eventos TS2 201/202/301/302 muestran y ocultan el dinero del cliente/cajero. No son la transferencia del presupuesto. Ahora se registran como evidencia visual sin autorizar ni impedir por sí solos una transacción. El retorno normal de Money sigue siendo necesario: cancelaciones, excepciones SACS, cesta cambiada, inventario que rechaza mercancía y fondos insuficientes impiden el cobro.

Los dos billetes se anclan ocultos a LeftHand del cliente y RightHand del cajero antes de `SetActor`. Sus callbacks no cambian parent durante los clips. Se desvinculan y destruyen después de disponer el driver. El diagnóstico diferencia `moneyFinished`, `visualCashComplete`, eventos ausentes y fallos de props.

## Fuentes primarias revisadas

- Código local de TS3: `research/object_clone/ShoppingRegister.cs`, clase BuyWithRegister; `research/animations/StateMachineClient.cs`, Acquire/SetActor/RequestState; decompilaciones de InteractionInstance, InteractionQueue, SocialInteraction y TattooChair guardadas en la carpeta de comparación.
- Grafo y CLIP originales de PillowFight: pareja de Sims y props, eventos nativos de attach/visibilidad y limpieza desde la interacción. Extracción local documentada en la misma carpeta.
- Código/eventos TS2 de la caja y conversión del proyecto: 201/202/301/302 son visibilidad del dinero.
- [Tutorial de JAZZ y actores de Lyralei](https://db.modthesims.info/showthread.php?t=642029): asignación de actores y secuencia de entrada, reproducción y salida.
- [Tutorial de JAZZ de Simoro](https://simlogical.com/ContentUploadsRemote/uploads/1240/).
- [Tutorial del autor sobre props en CLIP](https://db.modthesims.info/showthread.php?t=668206).

Se conservaron los 433 recursos de modelos, texturas, rigs, clips, JAZZ y UI de 0.11.5. Esta candidata sustituye el script.

## Verificación y límites

Compilación contra las referencias reales de TS3, pruebas de producción con dobles del motor, reflexión del DLL y auditoría del código nativo. Las pruebas cubren sincronización, rechazo de cola/ruta, interrupciones, reserva, transacción única, reintento, segundo comprador y limpieza de props. Los informes exactos se adjuntan al paquete.

No se ejecutó TS3 para esta candidata. No se acredita todavía el funcionamiento del planificador CPP, rutas reales ni apariencia de cada fotograma. La confirmación requiere pagos reales con `ofbtest start 3`; un PASS financiero no certifica por sí solo la calidad visual de los props.
