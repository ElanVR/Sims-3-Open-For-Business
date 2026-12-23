# Recursos compartidos de clothing

Recursos agrupados por referencias reales de los layouts del paquete 0.21.4 y las claves que construyen los controladores.

- `layouts/source/`: XML de autoría, conservado sin cambios, cuando existe.
- `layouts/packaged/`: XML exacto usado por el paquete; puede proceder de una corrección posterior al XML de autoría.
- `textures/`: imágenes exactas del paquete para esta interfaz.
- `source/atlases/`: tiras originales de TS2 utilizadas para generar esas imágenes, cuando están disponibles.

Los archivos son enlaces duros al mismo contenido. Los exports históricos siguen en `resources/`; no hay copias independientes de las imágenes.

## Uso

- [Comprar ropa](../buy/README.md).
- [Cambiar estilo de vestir](../change_style/README.md).
- [Probarse ropa](../try_on/README.md).

## Recursos de esta carpeta

| Tipo | Archivos |
|---|---:|
| packaged_texture | 40 |

[assets.json](assets.json) enumera los archivos de esta carpeta. El inventario [ui_assets.json](../../../.project/ui_assets.json) registra cada TGI, hash, consumidor y evidencia de uso.

Controles y fuentes comunes entre componentes: [UI compartida](../../shared/README.md).
