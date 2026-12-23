# Recortes perdidos en objetos recoloreables (mesa de floristería), 0.36.32

## Qué pasaba
Tras la 0.36.31 la mesa de floristería ya se ve mejor, pero sus recortes (*cutouts*) no se aplican. En TS2 esas zonas aparecen recortadas; en TS3 salen como superficie llena.

## Cómo es en TS2
El tablero de la mesa (`craftflowerarranging_table`) usa prueba de alfa: `stdMatAlphaTestEnabled=1`, umbral 127. Su textura tiene 24 312 téxeles con alfa 0, que TS2 descarta. Lo mismo pasa con las flores de los jarrones de rosas, tulipanes y silvestres, con el metal de la cometa malvada y con la rejilla metálica del congelador `PoleAir`.

## Causa
**Las piezas de un objeto recoloreable comparten una única textura compuesta**, el `DiffuseMap` TXTC con `uniqueTextureSpace=false`. TS3 genera esa textura y la guarda en `compositorCache.package`.

**El formato de esa textura depende de los materiales:**
- se guarda en DXT5 (con alfa) solo si **todos** los materiales que la usan trabajan con alfa;
- basta un `Phong` opaco (umbral 0) en el grupo para que se guarde en DXT1, sin alfa, y entonces se pierden los recortes de todas las piezas.

**Lo que hay en la caché del juego:**

| Objeto | Piezas | Formato guardado |
|---|---|---|
| Caja sorpresa (`CraftJackBox`) | 4 piezas recortadas | DXT5 |
| Mesa de floristería | opaca, recortada, opaca, opaca | DXT1, alfa 255 en todo |
| Otros 14 objetos del port | todas opacas | DXT1 |

- **El origen no influye:** todos los atlas de origen son DXT5, así que el formato no viene de ahí.
- **Por qué no hay otra vía:** los shaders de objeto (`Phong`/`PhongAlpha`) solo leen el alfa del `DiffuseMap`; ningún pase usa `AlphaMap`.

**Objetos con grupos mixtos (opaco + alfa):**
- mesa de floristería;
- cometa malvada;
- jarrones de rosas, tulipanes y flores silvestres;
- congelador del catálogo `PoleAir` (`DEA96E002CC394B0`).

Los jarrones de margaritas, mixto y bocas de dragón no estaban afectados: todas sus piezas usan alfa.

## Corrección
**La regla:** en un grupo mixto, los materiales opacos pasan a `AlphaMaskThreshold = 1`.
- Con eso, el shader solo descarta los téxeles de alfa 0.
- En las zonas del atlas que usan esas piezas no hay ningún téxel de alfa 0, en ninguna variante de color, así que no cambia nada de cómo se ven.
- Al quedar todo el grupo con alfa, la textura compuesta se genera en DXT5 y los recortes vuelven.

**Dónde se aplica:**
- **El paquete:** 12 recursos MODL/MLOD de los 6 modelos, con `tools/CompositeAlphaRepair03632.cs`. La herramienta comprueba que solo cambian esos umbrales; los bloques que no son material y la tabla de recursos quedan idénticos.
- **Futuras generaciones de las mesas:** `tools/WorkbenchRenderTool0350.cs` (modo `bind`) aplica la misma regla. Sobre los 12 recursos da un resultado idéntico byte a byte al de la reparación.

**Lo que no se toca:** geometría, UV, texturas, shaders, opacidades de cristal ni umbrales de las piezas recortadas.

**La caché:** el instalador aparta `compositorCache.package` (no lo borra) junto con `scriptCache`. Así TS3 regenera las texturas compuestas en vez de reutilizar las DXT1 viejas. La primera carga puede tardar un poco más.

## Comprobaciones
**`tools/verify_workbench_cutouts_03632.py`:**
- en cada objeto afectado, las piezas opacas no tienen ningún téxel de alfa 0 en ninguna variante;
- las piezas recortadas sí los tienen: son recortes reales de TS2;
- control con la caché: la caja sorpresa está en DXT5 y la mesa de floristería en DXT1;
- sobre la 0.36.31: 12 recursos con grupo mixto (control). Sobre la 0.36.32: ninguno.

**El empaquetador:** repara, vuelve a escanear el paquete final (también los selectores UV de la 0.36.31) y compara byte a byte todo lo demás.

**Gate:** compilación + 59 suites.

## Release 0.36.32 (instalada)
- Paquete: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.32/Elanvr_OpenForBusiness_TS3.package`, SHA `386413bef6f45cdf517b631098d5f53739c91bfdf0c1392c0e4224194a5b2e14`.
- Contenido: 8183 recursos.
  - Reemplazados: la DLL (versión) y 12 recursos de modelo, con 16 materiales opacos que pasan a umbral 1.
  - El resto (8170) es idéntico byte a byte a 0.36.31.
- No hay DLL en Overrides.
- Respaldo: 0.36.31. Instalada con TS3 cerrado. Partidas sin tocar.
- Cachés apartadas, no borradas: `scriptCache.package` y `compositorCache.package`, en `D:/TS3_Modding_Build/OFB/workbench_cutouts_0_36_32/cache_previous_03632/`.
- Fuentes del mod cambiadas: solo `Bootstrap` (versión). Los hardlinks están intactos.
- Herramientas: `tools/CompositeAlphaRepair03632.cs`, `tools/WorkbenchRenderTool0350.cs` (regla en `bind`), `tools/package_workbench_cutouts_03632.py` y `tools/install_workbench_cutouts_03632.py`.

## Validación en el juego: pendiente
**Qué hay que ver:**
- **Mesa de floristería:** el tablero debe mostrar los recortes como en TS2.
- **Flores de los jarrones de rosas, tulipanes y silvestres:** deben verse recortadas, sin rectángulos alrededor de pétalos y hojas.
- **Cometa malvada y congelador `PoleAir`:** también deben verse recortados.

**Si algo sigue sin recortar:** prueba a cambiar de color el objeto una vez; eso fuerza que se regenere su textura compuesta.
