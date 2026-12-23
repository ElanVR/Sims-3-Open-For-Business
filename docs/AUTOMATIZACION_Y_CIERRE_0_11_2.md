# Pruebas autónomas y cierre — 0.11.2 candidata

El controlador temporal está separado del mod de juego. Carga únicamente una copia con nombre `Elanvr_OFB_Auto_*.sims3` mediante el modelo nativo del menú principal. El archivo original se copia y verifica por SHA256 antes de empezar y se vuelve a comprobar al terminar. No se guarda ninguna partida durante la ejecución.

En esa copia, el controlador abre un negocio existente, convoca empleados y dirige al dueño al solar. Si no hay cajero, encola la interacción real de trabajar en caja para el dueño. Selecciona NPCs reales de otros hogares, priorizando los IDs registrados de Christopher y Victoria cuando existen. Los dirige al negocio, prepara una cesta con el código de recogida de producción y ejecuta la cola y pago normales. La decisión aleatoria de compra se omite para aislar la prueba de pago; no se simula el motor, las animaciones, el inventario ni el cobro.

Cada cliente recibe un diagnóstico filtrado por su ID. El éxito requiere su compra real completada, un solo débito/crédito, transferencia de la mercancía original y limpieza de la pareja y bolsa. Se necesitan tres casos; cualquier caso fallido detiene la ejecución. Una prueba bloqueada por falta de caja, negocio o mercancía es **BLOCKED**, no PASS.

Se solicita el cierre nativo sin guardar solamente si sigue cargada la copia identificada. El proceso externo espera la salida. Un plazo agotado termina sólo el PID creado por ese controlador. Si no hay evidencia de una solicitud de cierre nativo, el cierre queda **INCONCLUSIVE**, no FAIL: terminar el proceso por un plazo no reproduce el error de salida del usuario. No se cierra una sesión de TS3 preexistente. Al terminar se retira el paquete temporal de pruebas y se conserva archivado en D:.

## Cierre del mod

Antes de limpiar se ponen `Ready=false` y se invalida la generación. Así ninguna tarea vieja ni salida de bolsa debe pedir una animación que suspende mientras desaparece el mundo. Cada componente se limpia de forma independiente, con trazas de inicio/fin; un error del HUD no impide limpiar sesiones, alarmas y suscriptores. Se evita mostrar notificaciones del diagnóstico durante la descarga. Esto endurece el cierre y permite localizar un bloqueo, pero no demuestra por sí solo la causa del cierre defectuoso comunicado.

## Ejecución local

```powershell
python work/ofb_port/tools/build_automation_driver.py --save Elanvr_OFB_Auto_20261010_A.sims3
& work/ofb_port/tools/run_automation_lab.ps1
```

El script exige la candidata 0.11.2 ya instalada y el juego cerrado. La copia de referencia es `Prueba de Mods.sims3`. Cada repetición debe usar un nombre nuevo; no sobrescribe una copia existente. La carpeta `D:\TS3_Modding_Diagnostics\automation_lab` contiene el manifiesto del controlador, el informe y `run.json`. Los registros del juego distinguen `OFB_Automation` (controlador), `OpenForBusinessRuntimeTest` (pago real) y trazas de limpieza.

La carga automática está respaldada por el modelo nativo de esta instalación y por el precedente del autor de [Automatic Savegame Loading](https://modthesims.info/d/625743/automatic-savegame-loading.html). No se incorpora el binario de ese mod.

La herramienta de control de Windows falló antes de inicializar su sesión (`failed to write kernel assets`, ruta no encontrada), incluso tras reiniciarla. Por eso este controlador usa las APIs del propio juego. La comprobación visual de contactos de manos, billete y caja todavía depende de vídeo o de recuperar el control de Windows; un pago correcto no certifica automáticamente su calidad visual.

## Resultado real del 10 de octubre de 2026

Se ejecutaron dos sesiones del motor, con copias A y B. Sus recibos están en `run_A.json` y `run_B.json`. La primera duró diez minutos y la segunda siete. Ambas terminaron por su plazo externo sin producir un informe `OFB_Automation`; la segunda tampoco produjo el checkpoint de arranque añadido al controlador. No existe evidencia de carga de la copia ni de ejecución del escenario de pago. La etapa exacta del arranque sigue sin identificar porque el control de Windows no pudo inicializarse.

**Carga autónoma: BLOCKED. Pago real: INCONCLUSIVE. Cierre nativo: INCONCLUSIVE.** No es válido interpretar la terminación forzada como confirmación del fallo del mod. Ninguna de las dos sesiones guardó; se verificaron los cinco hashes de la partida original al terminar y se retiró el paquete temporal. La candidata normal 0.11.2 permanece instalada con su copia de seguridad de 0.11.1. Sus cambios de limpieza son experimentales y no constituyen una corrección del bloqueo demostrada en el juego.

Los 4517 casos/assertions de las pruebas de lógica y la auditoría nativa pasan; no sustituyen estos escenarios del motor. El siguiente trabajo necesario es conseguir un arranque observable del controlador o recuperar el control de Windows, y sólo entonces usar las trazas nuevas para aislar el cierre y el pago. La automatización todavía no está operativa de extremo a extremo.

## Sesión observable posterior

Después del reinicio de la aplicación se recuperó el control de Windows. En la sesión del usuario, las trazas ordinarias de la 0.11.2 muestran un pago completado de Cycl0n3 (ID 197), un intento previo suyo sin controlador SACS y tres intentos fallidos de Gobias (ID 161). El código nativo devuelve `null` en `StateMachineClient.Acquire` para `kLoadFailure` (-7); no demuestra que el controlador estuviera ocupado. En otro intento la fase Money regresó con los eventos 301 y 201, pero sin 202 ni 302. No se generó un informe `OpenForBusinessRuntimeTest` del comando comunicado por el usuario, así que esas trazas no equivalen a aprobar sus tres casos.

Se creó mediante Guardar como la copia `Elanvr_OFB_Auto_20261010.sims3`. La sesión del usuario (PID 61992) y una sesión creada para cargar esta copia (PID 69004) salieron normalmente mediante el menú del juego; ambas alcanzaron `World cleanup: complete`. Eso acredita esos dos cierres, no un cierre mientras se anima un pago. La sesión de la copia no guardó cambios adicionales. El complemento separado fue reconocido en la lista de mods, pero no produjo sus checkpoints ni ejecutó el escenario; fue retirado.

`tools/build_embedded_automation_lab.py` construye un paquete temporal con una llamada explícita al controlador después de iniciar Bootstrap. Se compila en D:, sin editar las fuentes de juego ni sustituir los assets: sus 433 recursos ajenos a la DLL son idénticos a la candidata normal. Sólo la copia identificada puede ejecutar el escenario y solicitar el cierre sin guardar. Incluye trazas adicionales de eventos SACS y del resultado real de anclar el dinero. Al acabar la ejecución debe restaurarse el paquete normal y verificarse su SHA256; el laboratorio no es una versión de juego ni una corrección del pago.

### Defectos del diagnóstico encontrados en el motor

El laboratorio integrado inicial produjo `TypeInitializationException` al llamar `DateTime.UtcNow.ToString("o")`: la implementación de TS3 terminó en `DateTime._ToString` con `DateTimeFormatInfo` nulo. La traza real es `17-35-42__6E5387DB.xml`. Se sustituyó esa operación por ticks numéricos. La sesión PID 71288 salió normalmente mediante el menú a las 17:42, alcanzando el final de la limpieza.

La revisión de `Sims3.Gameplay.Utilities.CustomXmlWriter.FlushBufferToFile` mostró que `Simulator.AppendToScriptErrorFile` necesita un buffer terminado en `\0`. Bootstrap y el controlador temporal enviaban arrays sin ese terminador. Se corrigió la fuente y el laboratorio v2; sus once trazas de limpieza de las 17:57:31 se pudieron leer completas y sin los bytes extra presentes en registros anteriores. Esto verifica la escritura de esos registros; no demuestra que el defecto fuera la causa del fallo de pago ni del cierre comunicado.

El PID 74136 se cerró durante la carga de la copia, antes de un checkpoint del escenario. No se observó una petición de salida del controlador ni una compra. La limpieza del mod terminó, pero la causa de esa salida sigue sin determinar; este intento no acredita el pago ni la salida automática del laboratorio.

Otro arranque (PID 73396) también terminó sin que se conservara un informe en la carpeta de usuario. Al revisar la carpeta después de salir se constató que los registros anteriores habían desaparecido y sólo quedaban once trazas finales. Por tanto, la ausencia de un informe después del cierre no basta para afirmar que el controlador nunca se ejecutó. La revisión v3 retrasa 60 segundos la salida y `tools/archive_live_ofb_logs.py` copia los registros mientras existen, cada medio segundo, a una carpeta acotada en D:. No modifica el juego ni las partidas. Esos archivos son la evidencia a usar para los siguientes resultados.

### Resultados conservados y fin del laboratorio

La revisión v3 (PID 63560) produjo `BLOCKED`: no encontró un negocio registrado. Solicitó una salida nativa sin guardar a las 18:21:01, terminó la limpieza y el proceso salió. Se acredita esa salida solicitada, sin una compra en curso.

La v4 (PID 70168) encontró la caja física en la copia pero el registro llegó con cero negocios y cero artículos. Preparó un negocio usando las funciones reales del mod. El dueño no llegó a atender la caja; el escenario no verificaba el resultado de insertar su trabajo ni recuperaba un trabajo que hubiera fallado. Los visitantes autónomos tomaron los tres artículos disponibles antes de poder iniciar los casos controlados. Resultado conservado: `INCONCLUSIVE; 15-minute real-time deadline; purchases=0`, a las 18:45:26. Solicitó la salida sin guardar y el proceso salió después de la limpieza. No acredita la corrección del pago.

El usuario pidió terminar el control de Windows y hacer personalmente las pruebas en TS3. Se retiró el paquete de laboratorio, se restauró la base normal 0.11.2 y se verificó que los cinco archivos de la copia conservan los hashes previos. La siguiente candidata normal es 0.11.3; no incluye el controlador del laboratorio ni cierre automático. Añade una espera acotada para los eventos reales posteriores al retorno de Money, diagnóstico de consola y recopilación manual de informes. Sus pruebas fuera del motor no se presentan como validación dentro de TS3.
