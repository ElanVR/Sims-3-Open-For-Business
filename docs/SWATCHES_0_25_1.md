# Swatches: enlace nativo del compositor — 0.25.1

## Causa encontrada

Los presets contenían DDS distintos y los nombres de sus destinos eran únicos,
pero DiffuseMap y SpecularMap de las mallas apuntaban directamente al DDS inicial.
Cambiar de preset no sustituía esa referencia fija. Las verificaciones anteriores
comprobaban los colores y los nombres, sin exigir el enlace TXTC que usa el render.

Se contrastaron los objetos nativos `tableEndDanishModern` y
`counterBaseContemporary`: sus mapas recoloreables apuntan a recursos TXTC
`033A1435`. Sus instancias coinciden exactamente con FNV64 de
`daeFileName + complate + '_' + texturePart + '_' + destination`.
El destino especular se llama `SpecMap`, aunque el campo MATD es `SpecularMap`.
Sus vidrios invariantes conservan materiales separados.

## Corrección

- 34 objetos y variantes modulares, con 158 presets existentes.
- 68 recursos MODL/MLOD: solamente se sustituyen 220 referencias de textura.
- 34 catálogos OBJD: solamente se añade `daeFileName` a sus presets.
- 110 compositores TXTC por pieza y destino. Se exportan con el serializador
  **real** de `Sims3Metadata.dll` instalado, ejecutado fuera del juego.
- Los mostradores base, superior y esquina comparten el prefijo de familia y
  conservan sus atlas correspondientes.
- Las pantallas FullBright conservan su shader y no reciben un mapa especular
  que ese material no tenía.

Los 1.630 bloques de los modelos se comparan byte a byte tras restaurar únicamente
las referencias modificadas. Se conservan geometría, UV, pesos, MTST, shaders,
alpha, vidrio, iluminación, animaciones, rigs, slots y huellas.
Las texturas originales no se vuelven a generar. Los 91 productos internos de
toldos permanecen estáticos y ocultos.

## Verificación

`tools/verify_swatch_binding_0251.py` compara los enlaces efectivos serializados,
lee los TXTC nativos y nuevos, resuelve 1.128 mapas de presets y comprueba que las
variantes anunciadas tienen imágenes distintas. La 0.25.0 falla el control nuevo
en sus 220 enlaces DDS fijos; las referencias nativas y la candidata cumplen el
contrato TXTC.

El escenario de entrada de toldos compara el fallo histórico con la implementación
actual, seguido de las 59 suites de regresión. La DLL de juego permanece idéntica
a la 0.25.0: esta entrega cambia exclusivamente assets.

El paquete conserva 3.700 recursos anteriores sin cambios, reemplaza 102 y añade
110; no elimina recursos. La instalación respalda el paquete anterior y las
cachés regenerables de compositores y miniaturas de objetos para evitar vistas
previas antiguas. No modifica partidas guardadas.

**Pendiente:** comprobación visual dentro de TS3, tanto al seleccionar un swatch
en Comprar como al aplicarlo sobre un objeto colocado. Las pruebas offline no
ejecutan el render del juego ni garantizan por sí solas el resultado visual.
