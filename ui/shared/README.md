# Recursos compartidos de shared

El controlador de [vista 3D de ropa y uniformes](sim_preview/README.md) se comparte entre sus tres interfaces. Los layouts de cada menú permanecen en sus respectivas carpetas.

Recursos agrupados por referencias reales de los layouts del paquete 0.21.4 y las claves que construyen los controladores.

- `layouts/source/`: XML de autoría, conservado sin cambios, cuando existe.
- `layouts/packaged/`: XML exacto usado por el paquete; puede proceder de una corrección posterior al XML de autoría.
- `textures/`: imágenes exactas del paquete para esta interfaz.
- `source/atlases/`: tiras originales de TS2 utilizadas para generar esas imágenes, cuando están disponibles.

Los archivos son enlaces duros al mismo contenido. Los exports históricos siguen en `resources/`; no hay copias independientes de las imágenes.

## Uso

- [Insignias en el panel de habilidades](../badges/skills_panel/README.md).
- [Panel de negocio y sus vistas](../business_hud/README.md).
- [Contratar empleados](../employees/hiring/README.md).
- [Ventajas del negocio](../perks/README.md).
- [Precios](../pricing/README.md).

## Recursos de esta carpeta

| Tipo | Archivos |
|---|---:|
| original_atlas | 35 |
| packaged_texture | 47 |

[assets.json](assets.json) enumera los archivos de esta carpeta. El inventario [ui_assets.json](../../.project/ui_assets.json) registra cada TGI, hash, consumidor y evidencia de uso.

## Controladores

- [Ts2Skin.cs](scripts/Ts2Skin.cs)
- [UiFontGuard.cs](scripts/UiFontGuard.cs)

## Qué permanece compartido

Solo imágenes con consumidores en varios componentes, sus atlases y [fuentes comunes](fonts/). Los recursos compartidos exclusivamente por los menús de ropa están en [clothing/shared](../clothing/shared/README.md).

La extracción completa, incluidos candidatos descartados, está en [resources/original/ts2_ui](../../resources/original/ts2_ui/); no representa recursos comunes en uso.
