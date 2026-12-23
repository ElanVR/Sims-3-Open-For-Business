# Herramienta de toldos — candidata 0.22.0

## Uso

1. Entra en **Construir** en una partida cargada. El botón con el icono original de toldos aparece sobre el extremo derecho del botón de tejados, en el espacio señalado en la referencia.
2. Escoge uno de los trece estilos. Mantén pulsado el botón izquierdo y arrastra sobre el suelo o una planta con superficie para definir un rectángulo.
3. Suelta para confirmar. La vista previa no cobra; se cobra la diferencia de casillas añadidas. Arrastrar de nuevo con el mismo estilo amplía la superficie.
4. **Ctrl + arrastrar** borra las casillas seleccionadas y devuelve su precio. **Esc** o el botón derecho cancela el arrastre; pulsarlo de nuevo cierra la herramienta.
5. Usa **Deshacer/Rehacer de la paleta de toldos**. Su historial se separa del historial nativo y se invalida si TS3 cambia su historial de construcción.

La herramienta funciona sin registrar un negocio. Respeta el modo sin cobro de Editar ciudad. Trabaja en la cuadrícula local del solar, incluyendo solares girados; requiere una superficie nivelada y no admite paredes diagonales. Estilos diferentes requieren una casilla de separación. Cada planta admite hasta 1.024 casillas, y el historial conserva 32 cambios.

Las piezas nuevas se editan con esta herramienta. Se impide moverlas o vender sus componentes por separado con la mano/martillo: **el borrado de esta candidata se hace con Ctrl y la herramienta de toldos**. Esto evita separar los soportes de su superficie. Los módulos que ya estaban colocados con versiones anteriores conservan sus IDs, modelos, materiales, presets y colocación individual; no se convierten automáticamente en superficies.

## Investigación y adaptación

Fuentes primarias locales:

- `D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP3/TSData/Res/Catalog/Scripts/awnings.txt`: trece estilos publicados y doce tipos de pieza por estilo: `QCross`, `QExt`, `QT`, `QCap`, `HCross`, `HExt`, `HT`, `HCap`, `HCorner`, `Tile`, `Pole`, `HCapPole`.
- `EP3/TSData/Res/Text/Build.package`, STR# 300: nombres españoles y precios originales de 20, 35, 40 y 50 simoleones por casilla. Reemplaza el antiguo precio fijo de 50 por módulo.
- `EP3/TSData/Res/UI/ui.package`, UI `A99D8A11:49060003`: botón Awnings, imagen `856DDBAC:499DB772:500C5103`. Se convierten sus cuatro estados a PNG con transparencia.
- CRES/GMDC/TXMT/TXTR originales: se reutilizan las 91 piezas existentes y se añaden 65 piezas originales que faltaban. Para el caso aislado de una casilla se derivan 13 remates simétricos a partir del HCap correspondiente.
- TS3 `BuildController`, `SceneMgrWindow`, `UserToolUtils`, `LotManager`, `World`, `Matrix44` y `GameObject`: APIs instaladas y descompiladas para comprobar eventos, selección de suelo, coordenadas, contabilidad, propiedades del objeto y ciclo de vida.

La [guía oficial de Open for Business, capítulo 14](https://www.scribd.com/document/53211579/The-Sims-2-Open-for-Business-Prima-Official-eGuide) describe el arrastre rectangular, ampliación y borrado con Ctrl, toldos independientes o junto a paredes y la exclusión de diagonales.

El algoritmo nativo de construcción de TS2 está en el ejecutable y no aparece en sus scripts SimAntics. La teselación y elección de piezas de TS3 son una reimplementación inferida de los modelos y de las reglas documentadas. **No se afirma equivalencia 1:1 visual ni integración con el historial nativo de TS3.**

## Implementación y organización

- `modules/core/build_buy/AwningGrid.cs`: cuadrícula, crecimiento, borrado, separación, precios y selección de tipos de pieza.
- `modules/core/build_buy/AwningBuilder.cs`: vista previa incremental, creación por etapas, rollback, contabilidad, historial propio y recuperación de previews guardados.
- `modules/shared/objects/awnings/scripts/AwningCatalog.cs`: tabla generada de estilos, precios, productos internos y modelos.
- `modules/shared/object_adapters/CommercialObjects.cs`: campos persistentes de las superficies y protección de sus componentes.
- `ui/awning_tool/`: controlador, layouts y texturas exclusivos de esta herramienta. Se añade un botón privado como hermano del botón de tejados, sin sustituir el layout nativo de Construir.
- `resources/generated/overlays/awning_tool_0_22_0`: staging versionado en D:. Las revisiones de cada objeto y las vistas de UI enlazan estos mismos archivos.

Los materiales de los modelos nuevos son estáticos por estilo, con identificadores independientes para cada dibujo y material, fuera de los compositores del producto usado como plantilla. Conservan el criterio Phong/PhongAlpha de 0.21.6. Las texturas utilizan BC3/DXT5 con cadena completa de mipmaps. Los materiales y presets ya aceptados de los modelos existentes no se reexportan.

Los 91 OBJD existentes solo cambian el bit `ShowInCatalog`. Se retiran sus entradas y todos sus presets de la colección Open For Business, conservando otros objetos y las adiciones ajenas del usuario. El listado público queda con los otros 33 productos. Se conservan NGMP, OBJK, productos internos y recursos originales para cargar partidas anteriores y crear los toldos desde la herramienta.

Las mutaciones de objetos y dinero se difieren al simulador. Una generación/época invalida operaciones pendientes al cancelar, cambiar de solar, planta o herramienta. La vista previa solo reconstruye las casillas modificadas y sus vecinos; una confirmación crea primero el reemplazo y conserva los objetos anteriores hasta completar el cobro. Una creación o colocación fallida revierte sin cobrar. Los previews se reconocen y eliminan tras cargar, y se restaura la opacidad de los objetos definitivos.

## Verificación y límites

- Compilación con las bibliotecas reales de TS3 y comprobación de enlaces del proyecto.
- 3.414 aserciones de cuadrícula y constructor de producción con frontera nativa simulada: precios, solapamiento, ampliación, huecos, estilos, topologías, límites, cancelación, rechazo de fondos, creación/colocación fallida, rollback, historial, modo sin cobro, recuperación y solar girado.
- 61 aserciones de colección/frescura/colocación, incluidas migración idempotente de todos los presets de toldos, preservación de entradas ajenas y reintento tras fallar una escritura.
- 59 suites de regresión y 22 comprobaciones de retirada.
- Auditoría de assets: 1.709 comprobaciones, 65.964 vértices exportados, 168 dibujos independientes, 91 catálogos con cambio exclusivo del bit de visibilidad, dependencias de modelos y texturas resueltas, mipmaps y color.

**El juego no se ha ejecutado ni controlado durante estas pruebas.** Quedan pendientes de validación manual la posición/clic del botón en la configuración de pantalla del usuario, el raycast del arrastre en plantas/fundaciones y el acabado visual de uniones, esquinas, paredes y soportes en TS3. El martillo nativo y los atajos nativos de deshacer no sustituyen los controles de esta paleta.

Prueba sugerida: construir 3×3 independiente; ampliar un lado; borrar dos casillas con Ctrl; usar Deshacer/Rehacer de la paleta; dibujar otro junto a una pared; cambiar de estilo; volver a Vivir; guardar y cargar. Revisar que no se duplique la colección, no queden previews y el dinero corresponda a las casillas confirmadas. Si falla, adjuntar el diagnóstico habitual; las trazas contienen `AWNING_TOOL_OPEN`, `AWNING_BUILD` o el error `Awning.*`.

## Reproducción

Los exportadores solo se ejecutan sobre una nueva etapa de desarrollo, antes de congelar el paquete:

1. `tools/research_awning_tool_0220.py`
2. `tools/build_awning_assets_0_22_0.py`
3. `tools/finalize_awning_assets_0220.py`
4. `project.py sync`, `project.py compile`
5. `tests/run_awning_runtime_tests.py`, `tools/verify_awning_assets_0220.py`, regresiones y pruebas de colección/retirada.
6. `tools/package_awning_tool_0_22_0.py`

Los scripts de integración/refinamiento son migraciones de desarrollo de una sola aplicación; no forman parte del juego ni de los pasos de uso del usuario.
