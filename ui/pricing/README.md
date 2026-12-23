# Precios

Recursos agrupados por referencias reales de los layouts del paquete 0.21.4 y las claves que construyen los controladores.

- `layouts/source/`: XML de autoría, conservado sin cambios, cuando existe.
- `layouts/packaged/`: XML exacto usado por el paquete; puede proceder de una corrección posterior al XML de autoría.
- `textures/`: imágenes exactas del paquete para esta interfaz.
- `source/atlases/`: tiras originales de TS2 utilizadas para generar esas imágenes, cuando están disponibles.

Los archivos son enlaces duros al mismo contenido. Los exports históricos siguen en `resources/`; no hay copias independientes de las imágenes.

## Uso

- [Precios](README.md).

## Recursos de esta carpeta

| Tipo | Archivos |
|---|---:|
| authored_layout | 1 |
| original_atlas | 9 |
| packaged_layout | 1 |
| packaged_texture | 30 |

[assets.json](assets.json) enumera los archivos de esta carpeta. El inventario [ui_assets.json](../../.project/ui_assets.json) registra cada TGI, hash, consumidor y evidencia de uso.

Controles y fuentes comunes entre componentes: [UI compartida](../shared/README.md).

## Electrón-Ticket 0.30.14

El [panel de objeto](ticket/README.md) es independiente del panel porcentual anterior y usa los recursos originales ABBA3900.
