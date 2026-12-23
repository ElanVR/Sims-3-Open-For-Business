# UI: catalog_collection

- `scripts/`: controladores y construcción dinámica de ventanas.
- `layouts/`: XML de autoría cuando existe.
- `generated_layouts/`: layouts compilados presentes en el paquete, cuando corresponde.
- `textures/`: imágenes exportadas de este componente.

Las ventanas que se construyen desde C# mantienen su layout en el controlador; no se crea un XML ficticio. Los recursos comunes están en [UI compartida](../shared/README.md); las extracciones históricas permanecen en `resources/original/ts2_ui`.

## Fuentes

- [scripts/BusinessCatalogCollection.cs](scripts/BusinessCatalogCollection.cs)

## Controladores

- [BusinessCatalogCollection.cs](scripts/BusinessCatalogCollection.cs)

## Identidad 0.32.0

[Icono de colección, filtro nativo y distintivos de procedencia](../../docs/CATALOGO_IDENTIDAD_0_32_0.md). La integración aporta `BusinessCatalogIdentity`, la lista exacta de productos y un adaptador de consultas de catálogo. `textures/source/` conserva el PNG del usuario y su recorte transparente. La entrega se valida e instala junto con el sistema de mascotas.
