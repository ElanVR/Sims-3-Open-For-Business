# ClothingDressRackPremiumEmpty

Tipo de negocio: `clothing`.

- `scripts/`: código específico y referencias a servicios compartidos.
- `models/`: mallas, rig y datos de colocación.
- `textures/`: texturas difusas, variantes y mapas especulares disponibles.
- `materials/`: recetas del compositor y propiedades originales.
- `source/`: geometría exportada y su procedencia, cuando existe.
- `object.json`: recursos exactos que corresponden al paquete verificado.

Los archivos de assets son enlaces al mismo archivo de los snapshots de exportación, no copias independientes. Los snapshots generados son evidencia de versiones anteriores: no deben editarse como si fueran fuentes nuevas. Las dependencias compartidas están en los scripts enlazados y en el índice general de recursos.

Los bloques de material MATD permanecen dentro de los archivos MODL/MLOD. `materials/source` documenta sus propiedades y `materials/compositors` contiene las recetas disponibles, sin cambiar su formato nativo.

[Frente nativo 0.26.7](revisions/0.26.7/README.md).
