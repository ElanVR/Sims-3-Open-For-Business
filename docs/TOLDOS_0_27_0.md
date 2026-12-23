# Herramienta de toldos — candidata 0.27.0

## Investigación y errores encontrados

Se contrastaron los archivos originales de TS2 y los métodos de Construir de las DLL instaladas de TS3. Los informes con rutas, hashes y métodos están en `D:/TS3_Modding_Build/OFB/awning_0_27_0/research/`.

- En TS3, `BuildController` selecciona el catálogo y después activa la herramienta mediante `BuildBuyModel.SelectBuildProduct` y `UserToolUtils`. Paredes, techos y cimientos tienen tipos nativos distintos; usar `DeckFoundation` para un toldo construiría cimientos. No existe un registro gestionado expuesto para añadir otro tipo de arquitectura.
- Los toldos reutilizan el catálogo inferior de cimientos, con una herramienta de escena propia. La captura, confirmación, cancelación y restauración de eventos se apoyan en el contrato real de `SceneMgrWindow` y del registro de UI. Su marcador usa el arte original de cimientos y un contorno proyectado; no es el constructor nativo de cimientos.
- Los generadores anteriores pasaron identificadores absolutos a un helper que ya sumaba su base. Los **130 controles del marcador** y el **texto de estado del catálogo** quedaron con `ControlID` superiores a `uint32` y distintos de los que consultaba C#. Los dobles de prueba inventaban los identificadores esperados, ocultando el defecto de los layouts reales.
- Los botones generales Deshacer/Rehacer (`738/739`) invocan directamente `BuildController.OnUndoClick/OnRedoClick`, que envían `UserToolGeneric(100/101)`. No atraviesan el teclado de la escena. Mientras están activos los toldos, ahora usan su historial; al cerrar se restauran los delegados nativos, su orden y el estado anterior de ambos botones.

El nuevo generador escribe dos layouts en una etapa independiente y corrige únicamente sus identificadores. Conserva el resto de propiedades, el arte, los modelos y las texturas. El marcador comprueba y conserva sus controles al abrir; un layout incompatible produce un diagnóstico concreto y libera su ventana.

## Comportamiento

1. En **Construir**, pulsa el icono de toldos junto a tejados y selecciona uno de los trece estilos del catálogo inferior.
2. Mueve el cursor sobre el solar para ver el poste, el contorno y la vista previa. Un clic coloca una casilla; arrastrar entre vértices define un rectángulo, como en cimientos.
3. Suelta el botón para confirmar. La vista previa no cobra; se cobra solo la diferencia de casillas añadidas. Otro rectángulo del mismo estilo amplía la superficie.
4. **Ctrl + arrastrar** o el modo borrar elimina las casillas seleccionadas y devuelve su precio.
5. **Escape/clic derecho** cancela el arrastre; sin arrastre cierra la herramienta. Soltar sobre el catálogo cancela la selección.
6. Deshacer/Rehacer del catálogo, los botones generales y **Ctrl+Z/Ctrl+Y** actúan sobre el historial de toldos mientras la herramienta está abierta. Al elegir otra herramienta vuelve la función nativa.

Los textos originales de TS2 (`EP3/TSData/Res/Text/Build.package`, STR#145, entrada27) y `Catalog/Scripts/awnings.txt` documentan rectángulos sobre terreno llano o cimientos, ampliación, borrado con Ctrl y toldos independientes o contra paredes. Se conservan los precios originales por casilla: 20, 35, 40 y 50 simoleones. Altura y orientación se derivan de la superficie y de las piezas vecinas. No se añadieron controles arbitrarios de altura o giro.

Persisten las restricciones del constructor existente: sin diagonales, máximo 1024 casillas por planta, separación entre estilos distintos, historial propio de 32 cambios y borrado de superficies mediante la herramienta. Los módulos antiguos individuales siguen cargando; los productos de toldos continúan ocultos de Comprar y de la colección. El historial de toldos no se mezcla con el historial interno de arquitectura de TS3.

## Verificación y alcance

Las nuevas pruebas leen los XML reales de botón, catálogo y marcador, sin inventar ni corregir sus identificadores. La comparación conserva tres evidencias separadas:

- Los layouts de la 0.26.13 reproducen dos rechazos por desbordamiento de identificadores en un lector estricto. Esto prueba el contrato inválido; no pretende reproducir internamente el cargador C++ de TS3.
- El escenario de liberación de captura coloca 0/6 casillas con el controlador 0.22.1 y 6/6 con el actual, usando el mismo límite simulado.
- El controlador y constructor actuales superan 515 comprobaciones de escena, controles reales, captura, confirmación, borrado, historial general/privado, manejadores ajenos y restauración al cerrar.

El gate también exige las pruebas aisladas del constructor, las 230 comprobaciones del armario y las 59 suites de regresión. Solo cambian cuatro fuentes de producción: versión, coordinador de toldos, marcador y captura/historial. La ropa, su transporte, el preview 3D, el restaurante, la venta y los demás sistemas conservan sus fuentes.

El paquete debe cambiar exclusivamente S3SA y los dos layouts privados, conservando los otros 3939 recursos y el recurso global `Build`. Las pruebas gestionadas y la lectura de recursos no demuestran el render ni la entrada con el motor real. La comprobación dentro de TS3 se registra por separado si puede ejecutarse.

## Reproducción y diagnóstico

Las herramientas versionadas son `prepare_awning_0270.py`, `build_awning_layouts_0270.py`, `gate_awning_0270.py`, `package_awning_0270.py` e `install_awning_0270.ps1`. Los snapshots anteriores permanecen intactos.

Las trazas incluyen `AWNING_INPUT_ARMED`, `AWNING_CATALOG_OPEN`, `AWNING_CURSOR_READY`, `AWNING_INPUT_DOWN/UP`, `AWNING_STROKE` y `AWNING_BUILD`. La primera posición válida del cursor se registra una vez por apertura para distinguir recepción de entrada, proyección y construcción.
