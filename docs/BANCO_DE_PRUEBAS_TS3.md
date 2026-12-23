# Banco de pruebas en el juego (OFB Test Bench)

Prueba las interacciones reales en TS3 sin abrir ninguna partida tuya:
- carga una copia desechable de una partida;
- crea sus propios Sims y objetos;
- ejecuta los escenarios;
- graba vídeo y archiva los logs;
- cierra el juego sin guardar.

## Uso (con TS3 cerrado)
```
PYTHONUTF8=1 python tools/run_test_bench.py --scenarios cook,pickup_carry [--base-save "Testing Island.sims3"] [--keep-fixture]
```
**Mundo limpio.** Se prepara una sola vez, con TS3 cerrado:
```
PYTHONUTF8=1 python tools/run_test_bench.py --prepare-world
```
1. Carga una copia de «Testing Island».
2. La familia activa se queda solo con «Bench chef» y «Bench waiter».
3. Elimina el resto de hogares no especiales y todos los demás Sims instanciados.
4. Arrasa todos los solares, también el de la familia: los Sims esperan en la calle mientras tanto.
5. Guarda la partida con `OptionsModel.SaveGame` y el runner la promueve a `Saves/Elanvr_OFB_TestWorld.sims3`.

Desde entonces las pruebas usan ese mundo por defecto: copian el mundo limpio y reutilizan sus dos Sims. `--base-save` permite usar otra partida.

Escenarios:
- `cook`, equivalente a `cook1,cook2,cook3`: el chef cocina las tres variantes en el fogón del banco, una detrás de otra. En el restaurante cada mesa reproduce solo una.
- `simmer`: el guiso de TS2 (sazonar, remover, probar), repetido `RestaurantRules.ChefLoopCount` veces según la habilidad de cocina real del chef. Son 10 repeticiones (~42 s) con habilidad 0–3.
- `prepare`: como en producción, primero el guiso y después el emplatado (cocinar v1).
- En los pasos del chef la cámara se coloca de lado (`CAMERA_CHEF`) y el camarero se aparta del encuadre.
- `pickup_carry`: el camarero recoge la bandeja con la campana, entra la pose de llevar, camina unos 4,5 m y la suelta.
- `restaurant` (`--timeout 3600`): servicio completo en un restaurante público real.
  - Monta en el solar comunitario libre más cercano un podio, 2 fogones y 4 mesas con 2 sillas cada una. El mod crea solo el personal NPC (anfitrión, camarero y un chef por fogón).
  - Monta también un punto de lavado, porque la recogida nativa de TS3 (`ServingContainer_CleanUp`) lo necesita. Prueba fregaderos de pie y lavavajillas en varias posiciones; en ese solar los fregaderos de pie fallan en `PlaceAtGoodLocation` y entra `DishwasherCheap`.
  - El Sim activo y su acompañante adulto hacen todo con los menús nativos, emulando el clic: «Pedir mesa», «Pedir para mí», «Pedir para…» (receta), «Terminar de pedir», comer y «Pagar la cuenta».
  - Cuatro NPC con casa propia (Ana, Carla, Bruno y Dario) se admiten cada 30 s reales y hacen el recorrido completo: cola del podio, recepción, mesa, pedido, comida y pago.
  - Un director de cámara cambia de plano según lo que ocurre (`CAMERA_SHOT`).
  - Registra `SERVICE_PARTY` en cada cambio de estado, `SERVICE_RECEIVED` (entrada en la cola y recepción), `SERVICE_QUEUE_WAIT_LEFT`, `SERVICE_LINGER` (NPC liberado que sigue en el solar 30 min de simulación después), `SERVICE_DEPARTURE` (al final, por NPC liberado: en el solar y con `GoHome` en la cola) y `SERVICE_REPORT` al final. Tope de 50 min reales.
  - Veredicto, según las reglas de TS2:
    - el Sim activo y su acompañante comen y pagan;
    - cada grupo NPC (los del banco y los del reclutador del mod) come y paga, o se va solo por la espera original de la cola (45/150 sondeos), sin que lo adelante nadie que llegó después;
    - al menos la mitad de los grupos NPC completa la comida;
    - ningún NPC liberado se queda en el solar (en TS2 se va).
  - El acompañante no puede ser un niño: TS3 no forma grupo (`GroupingSituation`) con niños.
- `shop`, `clothing`, `salon`, `owned`, `ticket`, `pets` y `workbench` (0.36.23, `--timeout 9500` para todos juntos): el resto de negocios de Abren Negocios. Detalle en `docs/BANCO_NEGOCIOS_0_36_23.md`.
  - `shop`: tienda pública (mostrador con caja y dos estanterías con objetos del juego base). El Sim activo pulsa «Comprar», paga en caja y el banco comprueba que el cobro sea el precio exacto.
  - `clothing`: tienda de ropa pública (tres percheros, probador y caja). Solo NPC: la compra del jugador abre CAS.
  - `salon`: peluquería pública (dos sillones, un estilista por sillón).
  - `owned`: negocio en el solar de la familia activa; el dueño marca la mercancía, abre con el cartel y atiende la caja, todo desde el menú circular.
  - `ticket`: recinto con Electrón-Ticket y cartel en el solar de casa (negocio de tipo recinto). El dueño abre; los NPC compran el boleto en la máquina. Veredicto: al menos un NPC con boleto y los ingresos suben.
  - `pets` (requiere ¡Vaya fauna!): tienda pública con las vitrinas de gato y de perro y caja. Solo NPC: la compra del jugador abre el selector de mascota.
  - `workbench` (`--timeout` +30 min reales): mesas de juguetes, flores y robots en el solar de casa. El Sim activo fabrica en cada una con el pedido asignado del mod (sin los cuadros de texto de nombre y descripción); el banco comprueba el cobro del coste y que el producto acabe en el inventario de la familia.
  - Cada escenario de negocio empieza con las necesidades del Sim activo repuestas (`BENCH_RESTED`) y al terminar retira sus objetos, su negocio y devuelve a sus clientes a casa (`SHOP_TEARDOWN`), solo en la copia desechable.
  - En todos, cuatro NPC con casa propia (Elena, Sofía, Marco y Tomás) llegan de forma escalonada. Sofía es niña y se omite de noche.
  - Registra `SHOP_VISIT_*`, `SHOP_PAID`, `SHOP_CHECKOUT_*`, `SHOP_LINGER`, `SHOP_LEFT_LOT`, `SHOP_OWNED_*` y `SHOP_REPORT`. Tope: 12 min reales por escenario desde que el personal está listo.
  - Veredicto: quien lleva artículos a caja los paga; nadie queda atascado en la cola 120 min de simulación; quien termina se va del solar; al menos un NPC compra o recibe el servicio; en `owned`, el dueño trabaja y los ingresos suben.

Salida en `D:/TS3_Modding_Diagnostics/test_bench/<run>/`:
- `run.json`: resultado, `production_restored`, `base_save_unchanged`, tiempos.
- `bench.mp4`: la ventana de TS3 desde que el banco está listo (READY) hasta el resultado (RESULT).
- `contact_sheet.png`: un cuadro por segundo.
- `logs/`: `OFBDebug_Export_*.xml`, con todos los eventos `BENCH` y las trazas del mod, y el informe `<OFB_Bench>` en ScriptError.
- `Elanvr_OpenForBusiness.dll`, `*.lab.cs` y `lab_manifest.json`, para reproducir el laboratorio exacto.
- `handoff_strip.png`, si ejecutas `python tools/bench_handoff_frames.py <carpeta> [antes] [después] [fps]`: cuadros alrededor del final de recoger, para revisar la transición. Imprime los eventos en tiempo de vídeo. Ojo: `CARRY_WALK` se registra cuando la ruta **termina**.

Si la grabación falla, `run.json` lo indica con `video_ok=false` y el runner avisa con `WARNING: no video recorded`. La ventana se recorta a dimensiones pares, porque libx264 las exige (en una ejecución la ventana medía 815x604).

## Cómo funciona
1. **Laboratorio, nunca release.** `tools/build_test_bench.py` compila:
   - las fuentes de producción de `src/`, sin tocarlas en disco;
   - `automation/TestBench.cs`.

   En memoria añade dos ganchos en Bootstrap, `Bench.Boot()` y `Bench.OnReady()`, y un sustituto de prueba (ver más abajo).

   El paquete de laboratorio es una copia byte a byte del paquete instalado: añade al final la DLL nueva y un índice nuevo. Los otros 8174 recursos conservan sus bytes y su offset. Se construye en unos 20 s.
2. **El runner** (`tools/run_test_bench.py`):
   - exige TS3 cerrado y que el paquete instalado sea `current_release.json`;
   - copia la partida base a `Elanvr_OFB_Auto_<run>.sims3` y verifica los hashes;
   - guarda el paquete de producción y anota `ACTIVE_RUN.json`;
   - instala el laboratorio, aparta `scriptCache.package` y lanza `TS3W.exe`.

   **Fallos de arranque.** A veces TS3 no arranca y muestra un aviso como «No se puede iniciar el juego · El dispositivo 0 no puede ejecutar este título». El runner busca cuadros de mensaje (`#32770`) del propio proceso hasta que llega READY. También trata como fallo que el proceso termine antes de READY o que READY no llegue en `--ready-timeout` segundos (480 por defecto). En cualquiera de esos casos:
   - cierra a la fuerza solo ese TS3;
   - aparta su scriptCache;
   - anota el motivo en `run.json` → `startup_failures`;
   - vuelve a lanzar el juego, hasta `--attempts` intentos (3 por defecto).

   TS3W tiene la marca de compatibilidad «ejecutar como administrador». El banco lanza solo este proceso con `__COMPAT_LAYER=RunAsInvoker` y no modifica esa configuración.
3. **Dentro del juego** (`TestBench.cs`):
   - desde el menú principal carga la copia;
   - activa OFBDEBUG y crea su escenario a 3 m del Sim activo: el fogón, la bandeja con la campana, y un hogar «OFB Test Bench» con un chef y un camarero sin autonomía;
   - coloca la cámara;
   - ejecuta cada paso como una interacción `BenchAction` en la cola del Sim, con prioridad CriticalNPC;
   - destruye lo que creó, escribe `RESULT` y sale con `TransitionToGameStateQuitNoCheck`, sin guardar.
4. **Al final, siempre:**
   - detiene solo su propio proceso, si sigue abierto;
   - restaura el paquete de producción y verifica su SHA256;
   - aparta el scriptCache del laboratorio;
   - borra la copia de la partida, comprueba que la partida base no cambió y escribe `run.json`;
   - borra los dos `.package` de 750 MB de la carpeta de la ejecución.

   Si algo se interrumpe, la siguiente ejecución, con TS3 cerrado, recupera la producción desde `ACTIVE_RUN.json`.

## Sustitutos de prueba (solo en el laboratorio)
`BenchAction` sustituye a `RestaurantBatchAction`, que necesita una mesa viva y personal asignado. La postura de la bandeja solo conserva la pose de llevar mientras la interacción en curso sea del restaurante (`RestaurantTrayPosture.Keeps`). Por eso el laboratorio añade en memoria `|| action is BenchAction` a esa comprobación (`STAND_INS` en `build_test_bench.py`; si el ancla cambia, el build falla). Sin él, el banco no ejecuta la misma lógica de postura que producción.

## Sims del banco: en la familia activa de la copia
Un hogar creado con `Household.Create()` no queda registrado en el mundo. El juego elimina sus Sims a los 50–57 s de crearlos: `STATE_REMOVED` del chef y del camarero a la vez. Si eso ocurre en mitad de un paso, aparece como `error=reset`. Fue lo que pasó en las ejecuciones 20261202_093022 y 20261202_100949; la 20261202_095747 pasó solo porque terminó antes.

Por eso el chef y el camarero se añaden a la familia activa de la copia. Solo se usa un hogar propio si la familia tiene más de 6 miembros, y el log lo indica (`FIXTURE_HOUSEHOLD`).

## Imagen limpia
Cada segundo, durante la ejecución:
- **Ventanas modales.** El banco cierra cualquier ventana modal: `UIManager.GetModalWindow()` se oculta y se termina el modo modal. El caso típico es «Guiones de modificación encontrados»: el menú principal la muestra en `MainMenu.DoModContentCheck` → `ModInfoDialog` y se quedaba encima del mundo cargado. Cada cierre se anota como `DIALOG_DISMISSED`.
- **Sims en el encuadre.** La familia de la partida queda sin autonomía (`VIEW_FREEZE`). Cualquier Sim de pie en el pasillo de la cámara o en la zona de trabajo se coloca detrás del fogón (`VIEW_CLEAR`). Solo afecta a la copia, que nunca se guarda.
- **Objetos en el encuadre.** Se ocultan los objetos del solar que quedan a menos de 1,4 m de la línea entre la cámara y el fogón, como vitrinas, plantas o lámparas (`VIEW_HIDE`). El cursor del ratón no se graba (`-draw_mouse 0`).

## Resultados
- **Cocinar (`cook`)**: las tres variantes pasan en el mundo limpio (ejecución 20261202_111150).
- **Recoger → llevar (`pickup_carry`)**: el banco encontró que con 0.36.12 la bandeja iba a la cadera durante todo el trayecto. Se compararon cinco variantes en el juego; la elegida está en 0.36.13 (`docs/RESTAURANTE_LLEVAR_BANDEJA_0_36_13.md`, ejecución 20261202_113656).
- **Vistas laterales (0.36.16)**: en `podium`, el adulto mantiene el bucle `Read` 2,5 s con la cámara a su derecha y 2,5 s a su izquierda (marcas `browse_side_right/left`), para ver los codos. En `seated`, la carta y su hueco se graban de lado, desde el lado contrario a la otra silla (marca `camera_side`, vuelve con `camera_front`), para ver muslos y rodillas. Si la restauración final falla (WinError 1117 en `20261202_170236`), restaura desde la copia del release comprobando el SHA, aparta `scriptCache.package`, borra la copia `Elanvr_OFB_Auto_*` y cierra `ACTIVE_RUN.json`.
- **Clientes (`podium,seated`)**: `podium` = carta en el podio, adulto y niño, cámara frontal diagonal. `seated` = dos comensales en una mesa; el principal lee la carta, toma 3 sorbos y deja el vaso, y bebe el agua servida. Tras cada escena espera 5 s sin `LoopIdle`, como el bucle real de mesa. Cámara de frente al otro lado de la mesa. 0.36.14 dejaba al Sim congelado en ese hueco (ejecución 20261202_145021); 0.36.15 pasa al idle de la silla (`mode=seated_idle`, ejecución 20261202_150205). Ver `docs/RESTAURANTE_CLIENTES_SIN_TPOSE_0_36_15.md`.
- **Chef (`prepare,cook2,cook3`)**: con la cámara lateral, 0.36.13 mostraba los brazos en cruz (pose en T) al tapar el plato en v2 y v3 (ejecución 20261202_121126). Está corregido en 0.36.14 (`docs/RESTAURANTE_COCINAR_SIN_TPOSE_0_36_14.md`, ejecución 20261202_125402).
- **Restaurante completo (`restaurant`)**: con 0.36.17 (ejecución 20261203_084830) el Sim activo, Dario y Carla comieron y pagaron. Ana y Bruno se fueron sin que los recibieran: el anfitrión atendía a grupos que llegaron después. Corregido en 0.36.18 con la cola del podio de TS2 (`docs/RESTAURANTE_COLA_PODIO_0_36_18.md`).
  - Con 0.36.18 (`20261203_093143`) el orden ya es correcto, pero Bruno se fue en mitad de su recepción. Desde 0.36.19 la espera solo cuenta mientras el grupo está en la cola (`docs/RESTAURANTE_ESPERA_PODIO_0_36_19.md`).
  - Con 0.36.19 (`20261203_095001`, `20261203_100310`), el Sim activo, su acompañante y los NPC recibidos comen y pagan. Con un solo anfitrión, el 4.º de la cola puede irse por la espera original, sin que nadie lo adelante.
  - Con 0.36.19 (`20261203_101631`) Bruno, ya fuera de la cola, siguió en el solar y se comió el plato servido de Carla; el camarero tampoco podía recoger porque no había punto de lavado. Corregido en 0.36.20 (`docs/RESTAURANTE_PLATO_RESERVADO_0_36_20.md`).
  - Con 0.36.20 (`20261203_112822`) el plato reservado y la recogida funcionan (4 recogidas, ningún fallo), pero el `GoHome` de los NPC liberados nunca entra en la cola y el reclutador los vuelve a admitir. Corregido en 0.36.21 (`docs/RESTAURANTE_SALIDA_CLIENTES_0_36_21.md`).
  - Con 0.36.21 (`20261203_120035`) el test nativo de `GoHome` pasa pero la cola lo rechaza. Con 0.36.22 los clientes se van con `LeaveForHome`; `20261203_140356` es el **primer PASS** del servicio completo (`docs/RESTAURANTE_SALIDA_CLIENTES_0_36_22.md`). `SERVICE_LINGER` reinicia su reloj al salir del solar (`SERVICE_LEFT_LOT`): el reclutador puede traer de vuelta a un cliente antiguo como grupo nuevo.
  - Una ejecución (`20261203_092514`) no llegó a empezar el escenario: TS3 se cerró en `d3d9.dll` / `ApexRadiance.asi`, con 40 MB de memoria virtual libre. El runner restauró la producción y el reintento funcionó.
- **Negocios (`shop,clothing,salon,owned,ticket,pets,workbench`)**: ver `docs/BANCO_NEGOCIOS_0_36_23.md`.
- **Los ScriptError del banco** (`OFB_BenchProgress`, `<OFB_Bench>`) son el canal de progreso y de informe del banco, no excepciones del mod. El `NRaas.ErrorTrap` de cada ejecución es el informe de referencias de la partida de prueba (894 líneas `UNHANDLED Reference`, idéntico en todas).
- **Arranque**: en la ejecución 20261202_113656 el primer intento mostró el aviso «dispositivo 0» y el segundo no llegó a READY en 480 s. El tercero pasó sin intervención.

## Limitaciones
- Usa la ventana real del juego, 1024x768 en ventana. No toques el ratón ni el teclado mientras graba.
- El arranque de TS3 y la carga de «Testing Island» tardan unos 3 minutos. Cada ejecución completa tarda unos 5 minutos.
- La lista de escenarios queda fijada en la DLL de cada ejecución. Para un escenario nuevo hay que añadirlo en `TestBench.cs`, en `BuildPlan` y en `Fixture`, y en `SCENARIOS` de `build_test_bench.py`.
- El escenario `restaurant` monta un restaurante público real, con personal NPC, clientes NPC y el Sim activo, pero en un solar vacío al aire libre y sin barra. No cubre restaurantes con dueño ni con empleados contratados.
