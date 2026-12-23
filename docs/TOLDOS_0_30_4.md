# Toldos 0.30.4 — integración con Construir

## Ciclo nativo investigado

Fuentes primarias locales: `research/business_buildbuy/BuildModeState.cs`,
`BuildController.cs`, `BuildBuyModel.cs`, `UserToolUtils.cs` y los ensamblados
instalados de TS3. La cuadrícula se contrasta con `BuildExpandableCatalogGrid`
extraído de `Game/Bin/UI/UI.package`, no con dimensiones supuestas.

1. `BuildModeState.Startup` valida el solar, entra en la sesión nativa y carga
   `BuildController`. Su salida retira el controlador y devuelve la entrada de
   escena al juego; Comprar puede conservar la sesión de edición del solar.
2. Las categorías de `BuildController` separan estado de objeto, herramienta,
   catálogo actual y cuadrícula expandible. Cambiar de categoría oculta el
   catálogo anterior, colapsa su expansión y sustituye ese contexto.
3. El catálogo de cimientos no construye por sí mismo. La selección nativa pasa
   un producto y una herramienta predefinida a `IBuildModel`/`UserToolUtils`;
   el motor C++ implementa su marcador, arrastre y confirmación.
4. No existe una herramienta C++ de toldos registrable con un enum nuevo desde
   esta DLL. Toldos conserva su constructor y la cesión de entrada aceptada en
   0.27.0. Cancela la herramienta nativa anterior y ejecuta las modificaciones
   en tareas del simulador, fuera de los callbacks de ratón. No invoca
   `DeckFoundation`, paredes ni techos para generar objetos de toldo.
5. `ExpandableCatalogGrid` abre normalmente dos filas y limita la expansión a
   seis. Su evento `ExpandChanged` actualiza el desplazamiento del preview
   nativo. `ResizeCatalogGrid` usa el ancho ACTUAL del panel en el cálculo;
   realimentar su salida continuamente no equivale a un layout estable.
6. Los cambios de paredes se notifican por `World.OnWallsChangedCallback`.
   La notificación solo invalida historial y solicita trabajo; la sustitución
   se difiere, agrupando avisos y esperando a liberar la captura de ratón.

## Cambios

- Cesión reversible de `mCurrentCatalogWindow` y `mCurrExpandableCatalogGrid`.
  Las dos referencias a cuadrículas de productos quedan temporalmente vacías:
  los estilos de toldos no son productos nativos de Comprar. Al salir se
  restaura el contexto anterior solo mientras siga siendo propio, sin pisar
  una nueva categoría elegida por el jugador.
- Ocultación y restauración de catálogos hermanos, filtros y preview anterior.
  El botón Atrás nativo permanece disponible. Cambiar categoría, planta,
  herramienta, modo o abrir un modal libera los recursos correspondientes.
- Redimensionado solo al abrir y cambiar el espacio disponible. Cada cálculo
  parte del tamaño original; se conserva la expansión únicamente si siguen
  haciendo falta más de dos filas. Se sincroniza la altura del preview.
- Icono de 41×36, frente a 26×24. Encaja entre los límites originales de techo,
  sótano y árboles. Usa los cuatro estados originales TS2 sin fabricar bitmap;
  el botón de dibujo del catálogo muestra también el toldo.
- Reconstrucción sin cargo al añadir/borrar paredes y al abrir la herramienta.
  Compara modelo y orientación efectivos. Una segunda reconciliación no
  sustituye piezas correctas. Mantiene sustitución por etapas y rollback.
- En cruces completos, `QT` se elige para dos diagonales adyacentes rellenas
  y `QCross` se gira según sus tres cuadrantes anchos. La malla SlantBlue original
  demuestra máscaras nativas 6 y 14, respectivamente. Se conservan las mallas,
  materiales, swatches y corrección de coordenadas de las versiones aceptadas.

No se declara equivalencia visual completa con TS2 para todas las uniones
cóncavas arbitrarias. La herramienta original no pudo observarse en esta sesión
porque `computer-use` falló al cargar sus componentes. Las selecciones restantes
se conservan y necesitan comparación visual; no se giraron piezas por conjetura.

## Idiomas y entrega

Los 23 STBL y `OFBLocalization.cs` 0.30.3 permanecen idénticos. No hay textos
visibles nuevos. La regla del usuario de localizar todo cambio futuro, con
prioridad a la traducción original TS2, queda registrada en `AGENTS.md`.
Se restauraron las 42 entradas de idioma de TS3 y expansiones a `es-ES`.

La candidata sustituye únicamente S3SA y los dos LAYO privados de botón y
catálogo. Conserva los otros 4163 recursos. No modifica partidas ni el layout
global `Build` del juego.

## Verificación

`tools/verify_awning_revision_0304.py` ejecuta el controlador, la entrada,
constructor y topología reales con fronteras nativas explícitas:

- 531 verificaciones de entrada, propiedad del catálogo y ciclo de interfaz.
- 4675 verificaciones del constructor, incluidas cuatro orientaciones de pared,
  gratuidad, idempotencia y recuperación tras fallo al incorporar una pieza.
- 3980 verificaciones de orientación con `Quaternion` del ensamblado real.
- Tres controles negativos compilados: contexto anterior, ocupación sin detectar
  paredes y selección anterior de cruces. Los tres fallan donde se esperaba.
- Replay de los tres métodos de dimensionado del `BuildController` instalado,
  y valores de celda/padding contrastados con su XML real.
- Compilación real y las 59 suites generales antes de cerrar la entrega.

Estos resultados no ejecutan el cargador, render ni despacho C++ de TS3.
La prueba visual la realiza el usuario: abrir/cerrar repetidamente, expandir,
redimensionar la ventana, alternar con cimientos/techos/Comprar/Vivir, añadir y
quitar paredes, y unir rectángulos en las cuatro orientaciones.

Etapa: `D:/TS3_Modding_Build/OFB/awning_revision_0_30_4`.
