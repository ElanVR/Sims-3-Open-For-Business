# Mesa de floristería: la puerta de cristal se veía opaca, 0.36.31

## Qué pasaba
- **Qué se ve:** la puerta de cristal del frigorífico de la mesa de floristería sale como un panel liso azul pálido/lavanda. No se ven los estantes ni los cubos de flores de dentro.
- **Lo que sí estaba bien:** los cristales laterales del armario de arriba, que dejan ver el póster de girasoles.

## Cómo es en TS2
El cristal de TS2 (`craftflowerarranging_glass`) no tiene textura:
- mezcla con alfa (`blend`) y opacidad `stdMatUntexturedDiffAlpha=0.22`;
- tinte `0.36,0.4,0.4`, especular `0.5` y reflejo de entorno.

Detrás de la puerta están los estantes del frigorífico y los cubos de flores. El port mete esos valores en una tesela de cristal del atlas: color (115,128,128) y alfa 56, que es 0,22. El material es `PhongAlpha`, con `DiffuseMap` y `AlphaMap` apuntando al atlas, como en los objetos nativos de TS3.

## Causa
**La textura se lee desplazada un 0,285 % a la derecha en todas las mesas de trabajo.**
- **Empaquetado:** `ClothingMeshTool` guarda los UV como enteros cortos con escala 1/32767 y lo anota en `UVScales`.
- **Desempaquetado:** el material que copia del objeto donante conserva su `DiffuseUVSelector`/`SpecularUVSelector`, que vale 1/32674. Los shaders de objeto de TS3 desempaquetan los UV con ese selector.
- **Regla nativa:** en todos los MATD nativos examinados, selector = `UVScales` (`research/material_audit_0213`, defecto 3). El catálogo ya se corrigió así en la 0.21.3/0.21.6, pero la familia de mesas de trabajo (0.35) se generó después con el conversor sin corregir.

**Por qué la puerta queda opaca:**
- la puerta está en u≈3198 px de un atlas de 4096;
- su tesela de cristal termina en 3204 y a continuación hay una tesela opaca azul pálido (207,220,229), la de la luz;
- con el desplazamiento, la puerta lee ≈3207, dentro de esa tesela opaca;
- los cristales laterales están en ≈3156 y siguen dentro de la zona transparente.

## Corrección
- **El paquete:** en los 126 recursos MODL/MLOD de los 63 modelos afectados, cada selector toma el valor de su `UVScales`. Los modelos son las 3 mesas, sus 21 productos (flores, juguetes, robots), los accesorios y la comida de las mesas.
  - Lo hace `tools/UvSelectorRepair03631.cs`. Recorre todos los MATD, también los que cuelgan de los MTST de las piezas recoloreables.
  - La misma herramienta comprueba que no cambia nada más: ni los bloques que no son material, ni la tabla de recursos, ni los demás campos de cada MATD.
- **La causa:** `tools/ClothingMeshTool.cs` ya escribe selector = `UVScales`.
  - El ejecutable de `build/object_tools` está recompilado.
  - Una conversión de prueba de la mesa de floristería sale bien.
- **Lo que no se toca:** geometría, UV, texturas, shaders y opacidades. Se corrige el desplazamiento y nada más; el material de cristal sigue siendo el mismo.
- **Efecto en el resto:** también desaparece el pequeño corrimiento en los bordes de las demás texturas de las mesas, sus productos y accesorios.

## Comprobaciones
- **`tools/verify_workbench_uv_selectors_03631.py`:**
  - con los UV reales de la puerta y el atlas real, el selector antiguo cae en un téxel opaco (206,223,231, alfa 255), que es el control; el corregido cae en el cristal, con alfa 56 (0,22);
  - los cristales laterales estaban en la zona transparente también antes, como se veía en el juego;
  - el conversor corregido;
  - sobre la 0.36.30: 126 recursos con desajuste (control). Sobre la 0.36.31: ninguno.
- **El empaquetador:** repara, vuelve a escanear el paquete final y compara byte a byte todo lo demás.
- **Gate:** compilación + 59 suites PASS.

## Release 0.36.31 (instalada)
- Paquete: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.31/Elanvr_OpenForBusiness_TS3.package`, SHA `4a6092f3efd433058b6ac74292c9bffb2f44c2a804c74440334ad210b40fde6f`.
- Contenido: 8183 recursos.
  - Reemplazados: la DLL (versión) y los 126 recursos de modelo, con 508 selectores en 254 materiales.
  - El resto (8056) es idéntico byte a byte a 0.36.30.
- No hay DLL en Overrides.
- Respaldo: 0.36.30. Instalada con TS3 cerrado. Partidas sin tocar; el `scriptCache` se apartó y no se borró.
- Fuentes del mod cambiadas: solo `Bootstrap` (versión). Los hardlinks están intactos.
- Herramientas: `tools/UvSelectorRepair03631.cs`, `tools/ClothingMeshTool.cs` (corregido y recompilado; el ejecutable anterior está en `build/object_tools/ClothingMeshTool.before_03631.exe`), `tools/package_workbench_uv_03631.py` y `tools/install_workbench_uv_03631.py`.

## Validación en el juego: pendiente
**Qué hay que ver:**
- la puerta del frigorífico debe dejar ver los estantes y los cubos de flores, con un tinte verdoso suave y reflejos;
- conviene revisar también, en las tres mesas y sus productos, que los bordes de las texturas no muestren franjas de otro color.

**Mesas ya colocadas:** usan el mismo modelo, así que deberían verse bien sin volver a colocarlas.
