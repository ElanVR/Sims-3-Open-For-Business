# UI: business_management

- `scripts/`: controladores y construcción dinámica de ventanas.
- `layouts/`: XML de autoría cuando existe.
- `generated_layouts/`: layouts compilados presentes en el paquete, cuando corresponde.
- `textures/`: imágenes exportadas de este componente.

Las ventanas que se construyen desde C# mantienen su layout en el controlador; no se crea un XML ficticio. Los recursos comunes están en [UI compartida](../shared/README.md); las extracciones históricas permanecen en `resources/original/ts2_ui`.

## Fuentes

- [scripts/BusinessDialog.cs](scripts/BusinessDialog.cs)

## Controladores

- [BusinessDialog.cs](scripts/BusinessDialog.cs)
