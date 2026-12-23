# UI: purchase_interest

- `scripts/`: controladores y construcción dinámica de ventanas.
- `layouts/`: XML de autoría cuando existe.
- `generated_layouts/`: layouts compilados presentes en el paquete, cuando corresponde.
- `textures/`: imágenes exportadas de este componente.

Las ventanas que se construyen desde C# mantienen su layout en el controlador; no se crea un XML ficticio. Los recursos comunes están en [UI compartida](../shared/README.md); las extracciones históricas permanecen en `resources/original/ts2_ui`.

## Fuentes

- [scripts/CustomerIndicators.cs](scripts/CustomerIndicators.cs)
- [diagnostics/PurchaseInterestDiagnostics.cs](diagnostics/PurchaseInterestDiagnostics.cs)
- [scripts/PurchaseInterestMeter.cs](scripts/PurchaseInterestMeter.cs)
- [Layout del HUD de negocio](../business_hud/layouts/source/Elanvr.OpenForBusiness.Tracker.xml): `Tracker` pertenece al HUD, no al indicador de interés sobre los clientes.

## Controladores

- [CustomerIndicators.cs](scripts/CustomerIndicators.cs)
- [PurchaseInterestMeter.cs](scripts/PurchaseInterestMeter.cs)
