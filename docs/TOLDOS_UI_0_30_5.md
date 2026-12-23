# Toldos 0.30.5: capas, selección y cierre

La captura del usuario invalida la interfaz 0.30.4: un panel vacío cubre el
catálogo de puertas y los botones de construir/borrar no reflejan un modo único.
Las pruebas anteriores no modelaban el orden de dibujo, el tipo/grupo de los
botones ni fallos durante la limpieza. No demostraban el render nativo.

## Correcciones

- Los cuatro fondos decorativos quedan fuera de una capa transparente de
  contenido `0xD0FB9030`. Esa capa contiene la cuadrícula, texto y cuatro botones;
  se eleva explícitamente. Los fondos ignoran el ratón y no pueden adelantarse
  al pulsarlos. El expansor nativo queda delante de su cuadrícula.
- Construir y borrar usan `ButtonTypes.Radio` en el mismo grupo privado
  `0xD0FB9040`. Se limpian también los estados presionado y resaltado anteriores.
  El estilo elegido se conserva al alternar entre ambos modos.
- Se sustituye temporalmente el callback nativo de Atrás y de cada categoría
  de Construir en su posición de despacho. El panel se retira antes de ejecutar
  la acción original exactamente una vez. Se conserva el orden de callbacks
  ajenos. La retirada no depende del siguiente `Main.Tick`.
- Comprar y Vivir reciben el mismo relevo. Sus controles pertenecen al puck de
  `BuildController`, con base **2415915008** más 2563/2564; los IDs globales sin
  esa base son otros controles. Se verificó `PuckController.Init` original.
- El cierre oculta y separa primero la raíz de toldos. Después libera entrada,
  marcador, contexto, cuadrícula y texturas en etapas independientes. Un fallo
  no impide las etapas restantes ni deja una ventana inactiva encima del juego.
- El `Layout` permanece retenido durante el uso y recibe `Shutdown`/`Dispose`.
  Se mantiene `Window.Dispose` como retirada adicional si aún conserva handle.
  Las cesiones de entrada también restauran sus elementos independientemente.
- `ofbdebug on` registra `AWNING_NAVIGATION`, `AWNING_CATALOG_CLOSE` y la etapa
  precisa si falla una liberación. No se añade ningún comando de consola.

Se conservan orientación, topología y reconstrucción tras paredes 0.30.4,
marcador, modelos, materiales, swatches, icono grande y los 23 STBL. No hay
textos visibles nuevos; la localización numérica 0.30.3 queda idéntica.

## Evidencia primaria y límites

- `research/business_buildbuy/BuildController.cs`: selección de categorías,
  callback de Atrás y `mPuckController.Init(this, 2415915008u, ...)`.
- `Sims3.UI.Hud.PuckController` instalado: suma de base a IDs y callbacks.
- `research/ts2_ui/TS3_Button.cs`: tipos Standard/Toggle/Radio, grupo y estados.
- `research/ts2_ui/TS3_WindowBase.cs`: orden de dibujo, retirada del padre,
  destrucción del handle y estados de ventana.
- `Layout.cs`/`UIManager.cs` extraídos en la etapa: ciclo de vida de layouts.

`tools/verify_awning_ui_0305.py` ejecuta C# de producción y XML literal:

- 605 verificaciones de capas, radios, 15 ciclos de navegación sin tick,
  cambio Comprar/Vivir y dos fallos nativos de limpieza inyectados.
- 531 verificaciones previas de entrada, colocación y captura, conservadas.
- Escenario de liberación que coloca seis casillas al soltar el ratón.
- Cinco controles negativos compilados con UI/input y layouts exactos 0.30.4.
  Fallan en capas, grupo de radios, navegación, modos y limpieza.
- Compilación contra ensamblados reales y las 59 suites generales antes de
  instalar. Lectura posterior del paquete: solo S3SA y el LAYO del catálogo
  cambian; otros **4164 recursos** idénticos a 0.30.4.

Las fronteras ejercitan callbacks y operaciones de orden/lifetime; no ejecutan
el render C++ ni prueban por sí solas lo que se dibuja en TS3. La comprobación
visual pendiente debe incluir construir → borrar → construir, Atrás → puertas,
varias reaperturas y salida a Comprar/Vivir. El usuario prefiere probar el juego.

Etapa: `D:/TS3_Modding_Build/OFB/awning_ui_0_30_5`. Se conserva una copia exacta
del paquete y fuentes 0.30.4. La instalación comprueba que TS3 esté cerrado,
conserva el paquete anterior y no modifica partidas.
