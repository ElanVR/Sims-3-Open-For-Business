# Conversión de objetos de ropa

Los recursos proceden de la instalación local de TS2. Las entradas de
`assets/assets.json` conservan paquete, TGI y SHA256. No se ejecuta código
SimAntics: sólo se leen meshes, CRES, materiales e imágenes.

`tools/build_clothing_objects.py` produce cuatro percheros, sus variantes
vacías, los dos probadores, el paquete de prendas y el banquito infantil. Los
percheros baratos y caros conservan precios de catálogo de 3000 y 5000; los
probadores colonial y moderno cuestan 690 y 370. Las clases/factories y claves
privadas están en el manifiesto y `src/ClothingModels.cs`.

Las sombras precalculadas de TS2 y los dibujos de sombra del objeto base TS3
no se exportan. Todos los joints y pesos visibles del original se conservan.
Las aproximaciones materiales de TS3 quedan limitadas al shader e iluminación.
La bombilla del probador moderno conserva su textura original de cuatro tiles;
la animación UV independiente de ese material aún no se replica. Esto no afecta
a la apertura, entrada ni movimiento de las cortinas.

## Morphs

Los blend targets de las cortinas y prendas se convierten a controles hijos
del joint de piel original. Cada control recibe la suma lineal de los deltas
originales, expresada en coordenadas locales TS3 del padre. No se aplica la
conversión de ejes dos veces. Los pesos originales siguen intactos. El
exportador de animaciones lee `morph_bones.json`; los dibujos se dividen en
paletas de un máximo de 60 joints, conservando todos los triángulos.

La auditoría compara dos combinaciones independientes de los deltas originales
con el resultado de la piel serializada. Los deltas de normales no se trasladan
como morphs separados: la iluminación sigue siendo una aproximación del shader
nativo, aunque el movimiento de vértices sí conserva el blend original.

## Geometría local y acceso

El paquete de prendas y banquito tienen GMDC sin inverse binds: sus vértices
están en el espacio de `clothe_rot` o `root_rot`. Se aplica el bind CRES antes de
crear la piel TS3. Por eso el banquito alcanza su altura original de 0.224757 m.

Las rutas se obtienen de los CRES originales. Los dos slots del probador
colonial ocupan el mismo punto; el moderno sólo define una ruta y su segundo
slot la comparte. La interacción debe serializar las entradas. La huella del
probador reserva la colocación completa pero sólo bloquea los dos lados y el
fondo para permitir el acceso por delante.

## Texturas y dependencia del encoder

Pillow 11 ignoraba `pixel_format` al guardar DDS. Un encoder Pillow 12.0.0
aislado en `build/clothing_python` genera DXT5 nativo con mipmaps completos.
Sólo se usa para estos objetos y no modifica el Python global ni otros assets.
El comando de preparación reproducible es:

```
python -m pip install --no-cache-dir --target build/clothing_python Pillow==12.0.0
python tools/build_clothing_objects.py
python tools/verify_clothing_objects.py
```

La textura del banquito es BGR24, formato 2 de `cImageData`. La interpretación
se contrastó con las fuentes primarias de OpenTS2:
[ImageDataBlock](https://raw.githubusercontent.com/LazyDuchess/OpenTS2/master/Assets/Scripts/OpenTS2/Files/Formats/DBPF/Scenegraph/Block/ImageDataBlock.cs)
y
[ScenegraphTextureAsset](https://raw.githubusercontent.com/LazyDuchess/OpenTS2/master/Assets/Scripts/OpenTS2/Content/DBPF/Scenegraph/ScenegraphTextureAsset.cs).

Las pruebas son de archivos, geometría y metadatos. No certifican renderizado,
colisiones dinámicas ni reproducción dentro de TS3; esos pasos requieren la
prueba del usuario en el juego.
