# Toldos con catálogo de cimientos — candidata 0.22.1

La paleta flotante de 0.22.0 se sustituye por una adaptación del **catálogo inferior de cimientos de TS3**. Usa `ExpandableCatalogGrid`, `BuildExpandableCatalogGrid`, las celdas `BuildCatalogItem` y el fondo original. No se sustituye el recurso global `Build` ni se modifica el catálogo de cimientos existente.

## Uso

1. En una partida cargada, entra en **Construir** y pulsa el botón de toldos, junto a tejados.
2. Selecciona un estilo en el catálogo inferior. La selección queda marcada en la cuadrícula nativa, que se puede expandir.
3. Arrastra entre vértices de la cuadrícula, como al dibujar cimientos. La selección muestra sus dimensiones y el precio; suelta para confirmar. Por ejemplo, entre dos vértices separados tres casillas horizontalmente y dos verticalmente se construyen **3 × 2** casillas.
4. Para ampliar, dibuja otro rectángulo con el mismo estilo. Las casillas ya existentes no se cobran otra vez.
5. **Ctrl + arrastrar** o el botón de borrar del catálogo elimina las casillas seleccionadas. El botón rectangular vuelve al modo construir.
6. **Clic derecho/Escape** cancela un arrastre pendiente; pulsarlo sin arrastre cierra el catálogo. Cambiar de planta cancela la vista previa y conserva el catálogo abierto.
7. Las flechas de **deshacer/rehacer dentro del catálogo de toldos** conservan el historial de los toldos. Los atajos y las flechas generales de TS3 conservan su historial nativo separado.

## Correcciones

- `SceneMgrWindow.ForwardEventsToUserTools` entrega únicamente el botón izquierdo a `UserToolMouseDown/Up`. El código anterior esperaba allí el derecho; ahora se atiende en `MouseUp`.
- Cancelar, perder el foco o soltar el botón fuera de la escena no deja un arrastre activo.
- El extremo del rectángulo es un vértice, no otra casilla incluida: se elimina la fila/columna adicional del arrastre anterior.
- La proyección usa el plano de la planta visible y la cuadrícula local del solar; no toma la altura de la malla del toldo.
- Cada confirmación conserva una copia de sus coordenadas. Empezar otro arrastre o cerrar el catálogo antes de su ejecución en el simulador ya no descarta una colocación confirmada.
- El panel restaura la visibilidad anterior al cerrarse y cede ante otra categoría, un cambio de solar o la salida de Construir.

## Qué se reutiliza y qué requiere prueba

El constructor nativo `DeckFoundation` está asociado a cimientos, suelos y terreno. Este mod **no lo ejecuta con modelos de toldos**, porque eso crearía arquitectura de cimientos. Se reutilizan su presentación y sus controles de catálogo, con una colocación rectangular propia que crea exclusivamente `CommercialAwning`.

Se conservan los modelos, materiales, texturas, precios, persistencia y constructor de 0.22.0. Las superficies ya dibujadas se pueden seguir editando. Los 91 módulos individuales siguen ocultos de Comprar y de la colección. La caja, ropa, restaurante, resto de objetos y sus assets no se modifican.

Las pruebas locales compilan contra las bibliotecas reales de TS3. Además ejecutan el controlador de UI y el constructor de producción con una frontera simulada que reproduce la entrega de clics de `SceneMgrWindow`. No arrancan ni controlan el juego. **El aspecto, la proyección y los eventos con el motor real necesitan prueba manual; no se afirma todavía que esta candidata esté validada dentro de TS3.**

Persisten los límites documentados en [0.22.0](TOLDOS_0_22_0.md): sin diagonales, historial propio, borrado de superficies mediante esta herramienta, módulos antiguos independientes y un máximo de 1.024 casillas por planta.

## Diagnóstico y reproducción

Las trazas incluyen `AWNING_CATALOG_OPEN`, `AWNING_STROKE`, `AWNING_BUILD` y errores `Awning.*`. Si falla una prueba, adjunta el diagnóstico habitual e indica si falla al abrir el catálogo, escoger un estilo, arrastrar o soltar.

Fuentes primarias: `research/business_buildbuy/BuildController.cs` (`ShowMiddlePuck`, catálogo de cimientos, `PopulateCatalogGrid`, `ResizeCatalogGrid`); `SceneMgrWindow` y `ExpandableCatalogGrid` descompilados en el staging 0.22.1; recurso `Build` extraído del `UI.package` instalado.

Etapa nueva: `D:/TS3_Modding_Build/OFB/awning_foundation_0_22_1`. Generación: `tools/build_awning_catalog_0221.py`. Verificación: `tools/verify_awning_catalog_0221.py` y regresiones completas. El paquete reemplaza el script, elimina únicamente el layout privado `Awning.Palette` y añade `Awning.Catalog`; el resto de los recursos se conserva byte por byte.
