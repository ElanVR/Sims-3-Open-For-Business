# Materiales, presets y colocación — candidata 0.21.7

## Qué se corrigió

Las texturas de los presets sí contienen diferencias de color. El control de la 0.21.6 reproduce otros problemas en el enlace de renderizado: 148 superficies recoloreables sin una entrada nativa MTST y 36 identificadores de dibujo repetidos entre piezas. En varios objetos, superficies sólidas, vidrio y efectos aditivos compartían además el mismo nombre de material.

La referencia extraída de TS3, `research/catalog_repairs/EndTable.modl`, mantiene su vidrio estático mediante MATD y su superficie recoloreable mediante MTST con estado Default. La candidata aplica esa separación:

- Cada pieza tiene identificadores de dibujo y material propios, coherentes entre niveles de detalle.
- Cada pieza recoloreable tiene MTST/Default y su destino exacto en el compositor.
- Cristales y efectos luminosos quedan fuera de los destinos recoloreables. Se comprobaron sus TXMT/TXTR en todos los presets originales: son invariantes, de modo que mantenerlos estáticos conserva los colores originales.
- No se reexportan posiciones, normales, índices, UV, pesos ni skin. También se preservan rigs, slots, clips y lógica comercial.

El formato y el papel de los conjuntos de material se contrastaron con los recursos nativos y con la [documentación del formato MTST](https://db.modthesims.info/wiki.php?title=Sims_3:0x02019972) y el [tutorial de su autora sobre estados de material](https://modthesims.info/showthread.php?t=655208).

## Huellas de colocación

Varias huellas rebasaban el ancho de una casilla, desde 1.0000014 m en Just Shelves hasta 1.0149942 m en Decra-Chill. Se calculaban incluyendo el vuelo del modelo y errores de precisión. Las dos áreas de cada una de las 22 huellas se ajustan al borde de media casilla cuando están a menos de 2 cm de él y reciben una holgura de 5 mm hacia dentro.

Se conservan nombres, tipos, reglas de intersección y atributos de las áreas. Las piezas de dos casillas mantienen ese tamaño; no se permite atravesar muebles ni se elimina su colisión.

## Verificación

- Compilación con el SDK/referencias reales de TS3 y 59 suites de regresión; 56 comprobaciones de colección y 22 de retirada.
- 252 MODL/MLOD examinados, 296 entradas MTST y 324 dibujos.
- 3384 bloques protegidos; la comparación binaria de MLOD restaura temporalmente únicamente los nombres y enlaces de material y exige que el resto coincida con la entrega anterior.
- 125 recetas de compositor con destinos independientes.
- 418 presets recorridos desde el catálogo hasta los destinos del material y muestras RGB de los triángulos. Quick Display resuelve sus cuatro colores; también se comprueban variaciones de Electrón-Ticket, Food Shrine, Food Temple y Pole-Air.
- Separación de huellas contiguas comprobada en ambos ejes para los 22 expositores.
- DDS, catálogo e IDs de presets permanecen intactos. Las miniaturas antiguas se respaldan para que TS3 genere otras con los materiales nuevos.

Estas verificaciones no ejecutan el renderer de TS3. La sustitución visual de materiales, los píxeles y la colocación desde la herramienta nativa requieren la prueba en partida.

## Diagnóstico nativo

`ofbcloth dump`, desde Vivir y con el Sim activo en el solar probado, añade:

- `ASSET_NATIVE_DESIGN`: producto, cantidad de presets, dimensiones y XML del diseño que TS3 tiene aplicado.
- `ASSET_NATIVE_FOOTPRINT`: nombres y estado habilitado de las huellas.

Es una lectura pasiva limitada a 40 productos distintos y 6000 caracteres de diseño por producto. No aplica estilos ni abre diseñadores. No se cambian los flujos de compra, pago, cocina, servicio, reponer o ropa.

## Archivos y herramientas

Etapa: `resources/generated/overlays/catalog_render_0_21_7`, enlazada a `D:/TS3_Modding_Build/OFB/catalog_render_0_21_7`.

- `tools/RenderBindingTool0217.cs`: puente y lector de MATD/MTST, ajuste de huellas y comparación de bloques.
- `tools/build_catalog_render_0_21_7.py`: construcción desde la 0.21.6 fijada por hash.
- `tools/verify_catalog_render_0217.py`: recorrido de presets y control de la versión anterior.
- `tools/package_catalog_render_0_21_7.py`: comparación de los 3130 recursos y de las fuentes de la DLL.
- `audit.json`, `swatch_audit.json`, `native_models.jsonl`, `regressions.json`: evidencia.

Los lectores históricos que convierten directamente `MaterialIndex` a MATD no sirven para esta estructura nativa; hay que resolver antes el índice Default del MTST. La herramienta nueva `RenderBindingTool0217 info` hace esa resolución. Los snapshots anteriores se mantienen intactos.
