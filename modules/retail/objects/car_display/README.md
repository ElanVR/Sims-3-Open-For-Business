# CarDisplay

Tipo de negocio: `retail`.

- `scripts/`: código específico y referencias a servicios compartidos.
- `models/`: mallas, rig y datos de colocación.
- `textures/`: texturas difusas, variantes y mapas especulares disponibles.
- `materials/`: recetas del compositor y propiedades originales.
- `source/`: geometría exportada y su procedencia, cuando existe.
- `object.json`: recursos exactos que corresponden al paquete verificado.

Los archivos de assets son enlaces al mismo archivo de los snapshots de exportación, no copias independientes. Los snapshots generados son evidencia de versiones anteriores: no deben editarse como si fueran fuentes nuevas. Las dependencias compartidas están en los scripts enlazados y en el índice general de recursos.

Los bloques de material MATD permanecen dentro de los archivos MODL/MLOD. `materials/source` documenta sus propiedades y `materials/compositors` contiene las recetas disponibles, sin cambiar su formato nativo.

## Revisión activa

[Corrección de orientación 0.21.5](revisions/0.21.5/README.md).

## Revisión activa

[Corrección de materiales 0.21.6](revisions/0.21.6/README.md).

## Revisión activa

[Corrección de materiales 0.21.7](revisions/0.21.7/README.md).

[Enlaces de swatches 0.25.1](revisions/0.25.1/README.md).

[Enlaces de swatches 0.25.2](revisions/0.25.2/README.md).

[Animaciones 0.25.3](revisions/0.25.3/README.md).

[Enlaces de giro 0.25.4](revisions/0.25.4/README.md).
