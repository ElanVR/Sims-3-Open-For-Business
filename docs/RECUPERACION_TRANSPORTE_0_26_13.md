# Recuperación del transporte de prendas — candidata 0.26.13

## Fallo confirmado de la 0.26.12

El usuario rechazó la caminata de las candidatas anteriores. En la 0.26.12, además, el Sim se detenía después de recoger las prendas. El registro real conserva `GetClothes nativeComplete=True`, seguido de `resume native garment carry after rack scene disposal` y una `SacsTimeoutException` al solicitar `Carry` desde `ResumeCarryAfterScene`.

El método nativo `StateMachineClient.RequestState` usa un timeout predeterminado de **60 minutos Sim**. El límite de 150 ticks escrito después de esa llamada no podía limitarla mientras seguía esperando dentro del método nativo. La espera nueva introducida en 0.26.12 queda retirada.

El JAZZ extraído del paquete contiene la transición `Enter → Carry`; no declara una transición `Carry → Carry`. La 0.26.12 solicitaba otra vez el estado que ya estaba activo, con `kNoRedundancyProtection | kRequestEnsureAnimation`. El registro confirma el timeout en esa operación. La ausencia de una transición propia, por sí sola, no demuestra todo el comportamiento del solver nativo.

La secuencia del juego es más pequeña: `CarrySystem.EnterWhileHolding` adquiere el controlador, enlaza el Sim y el objeto, ejecuta `EnterState("x", "Enter")` y solicita `Carry` normalmente. La DLL real de la **0.26.6**, cuya caminata confirmó el usuario, iniciaba ese transporte después de liberar la escena anterior.

## Corrección de la candidata

Se conserva la máscara temprana exigida por el usuario: desde la recogida hasta terminar de entrar al probador; se retira dentro y vuelve a prepararse dentro antes de salir para devolver la ropa. La devolución sigue retirándola desde el evento 101 de `PutBack`.

Después de liberar completamente la escena corporal anterior, justo antes de caminar en cada dirección, se sustituye el controlador de transporte y se ejecuta de nuevo la inicialización nativa **`Enter → Carry` en un controlador nuevo**. Ya no se fuerza `Carry → Carry` sobre el controlador anterior. En el recorrido completo hay dos transportes tempranos y dos controladores nuevos para caminar.

La sustitución conserva la misma prenda, su padre en la mano derecha y su visibilidad. Primero libera el controlador anterior y elimina su registro de uso de la prenda; esto es necesario porque `EnterWhileHolding` vuelve a llamar a `AddToUseList`, cuyo método nativo no elimina duplicados. La inicialización nueva para caminar puede recibir únicamente el origen de standing ya completado; la preparación temprana continúa aislada del relevo corporal.

`ClothingAnimationHandoff` queda idéntico al de 0.26.12 para conservar las otras transiciones que el usuario confirmó corregidas. Solo cambian `ClothingFittingJourney` y la versión del mod. El paquete sustituye únicamente S3SA y conserva **3941 recursos** de modelos, clips, grafos, materiales, texturas, swatches, rutas, cortinas y UI. El controlador del preview 3D aceptado también conserva sus bytes.

## Evidencia y validación

La etapa aislada es `D:/TS3_Modding_Build/OFB/clothing_recovery_0_26_13`. `native_carry_contract.json` documenta los estados del JAZZ empaquetado, hashes, métodos nativos y la traza real del timeout. Las reproducciones de la candidata anterior se incluyen en la evidencia cuando existen; no se inventa una reproducción del solver C++.

El gate exige:

- Las **59 suites** completas de regresión y sus entradas vigentes.
- **1395 comprobaciones** del flujo gestionado de probadores: límites de ambas caminatas, driver nuevo, registro de uso, cancelación, eventos ausentes, visibilidad y limpieza.
- **36 comprobaciones** de ciclo de vida y del contrato de inicialización nativo.
- **230 comprobaciones** de planificar/cambiar atuendo en una etapa aislada.
- El escenario aislado de toldos anterior/actual: la 0.22.1 reproduce el fallo y la implementación actual supera el escenario.
- Solo dos fuentes de producción modificadas, relevo corporal y preview aceptados idénticos, y los 3941 recursos ajenos a S3SA idénticos al paquete instalado 0.26.12.

El empaquetador comprueba los hashes de fuentes, pruebas, herramientas, documentación y evidencias después del gate. El instalador exige que TS3 esté cerrado, respalda paquete y caché, comprueba sus hashes y sustituye el paquete de forma atómica. No controla el juego ni modifica partidas.

**Las pruebas gestionadas no demuestran el brazo dibujado ni la fluidez en TS3.** La candidata queda pendiente de la prueba visual del usuario, que prefiere comprobar el juego personalmente. La 0.26.12 se registra como rechazada por el fallo nativo capturado, no como una corrección visual válida.
