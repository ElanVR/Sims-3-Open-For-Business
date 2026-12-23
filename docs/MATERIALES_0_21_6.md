# Materiales y transparencias — candidata 0.21.6

## Problemas y cambios

- **Madera, metal y lonas con recortes:** la conversión de `stdMatAlphaTestEnabled` elegía `PhongAlpha`. Se usa `Phong` y el umbral original en unidades 0–255. El programa nativo de Phong examinado ejecuta `texkill` con el alfa de la textura difusa; el programa PhongAlpha examinado mezcla transparencias y no tiene ese enlace al umbral.
- **Cristales sin textura original:** el reparador de catálogo sustituía el material del atlas por `GlassForObjects` de una mesa auxiliar. Se conserva el atlas RGBA original usando el material PhongAlpha del podio de restaurante, con el tinte y alfa originales ya incluidos en la textura. No se aplican dos veces los coeficientes.
- **Cristales y colores del catálogo:** 12 recetas privadas actualizaban la textura difusa sin generar explícitamente `AlphaMap`. Ahora ambas salidas copian la misma textura RGBA del color elegido, sin mezclarla sobre un fondo opaco. Esto incluye Food Shrine, Food Temple y PoleAir. Los materiales texturados que ya eran correctos se conservan.

El podio de restaurante se utiliza como referencia de material y queda intacto. No se reexportan geometrías, no se invierten caras, no se fuerza opacidad general y no se duplican superficies.

## Alcance comprobado

Se revisaron 126 objetos/variantes y 252 recursos MODL/MLOD. Cambian 136 modelos (142 materiales) y 12 recetas de composición. Permanecen idénticos los bloques de geometría, UV, índices, normales, pesos, bind, límites y estados ajenos a MATD de esos modelos: 1878 bloques protegidos. También se comprueba que los nombres de material y las referencias externas existentes no cambien.

Las pruebas de alfa muestrean 17176 puntos de triángulos en 25 variantes, contrastando las texturas finales con TXMT/TXTR originales. Los cristales coinciden dentro del error de compresión. PoleAir mantiene seis muestras de borde de recorte con diferencias de interpolación mayores a 0.1, ya presentes en las texturas anteriores; su error medio es 0.0034 y sus DDS no se modifican.

Los conversores `CommercialMeshTool.cs` y `CatalogRepairTool.cs` reciben la corrección de selección de shader. Cinco exportaciones nuevas verifican el marco de orientación aprobado contra la 0.21.5; también se prueba la fase de reparación del catálogo con Decra-Chill. Las 59 suites de regresión, 56 comprobaciones de colección y 22 de retirada pasan.

## Evidencia y reproducción

La etapa nueva está en `resources/generated/overlays/materials_0_21_6`, enlazada a `D:/TS3_Modding_Build/OFB/materials_0_21_6`.

- `native_shader/evidence.json`: hash del archivo nativo `Shaders_Win32.precomp`, programas y parámetros examinados. Se lee la instalación sin ejecutar el juego ni modificar sus shaders.
- `native_shader/*.asm`: programas nativos desensamblados con D3DDisassemble.
- `manifest.json`: TGIs y hashes anteriores/nuevos.
- `native_verification.jsonl`: comparación de bloques y materiales.
- `alpha_samples.json`, `audit.json`, `factory_check/result.json`, `regressions.json`: resultados.
- `tools/build_materials_0_21_6.py`: construcción sobre la 0.21.5 bloqueada por hash.
- `tools/verify_material_factories_0216.py`: exportación aislada y comprobación del catálogo.
- `tools/package_materials_0_21_6.py`: empaquetado y comparación de los 3130 recursos; solo permite el overlay y el S3SA de versión.

Los reparadores y los snapshots 0.21.3 son históricos. No deben aplicarse después de esta fase: su clasificación antigua de recortes reintroduciría el fallo. `project.py reproduce` sigue reproduciendo exclusivamente la 0.21.4 congelada.

## Verificación pendiente en TS3

Estas pruebas no certifican el resultado visual del motor en una partida. Comprobar con objetos nuevos y existentes: VeggiStuf/GazeEase desde ambos lados, mercancía detrás del cristal de Food Shrine/Food Temple, Decra-Chill y Magisplay; cambiar colores y comparar Comprar con Vivir. La orientación aprobada, ranuras, interacción de pago y demás lógica conservan los recursos de la 0.21.5.
