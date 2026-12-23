# Insignias comerciales

- `TalentBadges.cs`: práctica, puntos por acciones y conexión con actividades de TS3.
- `BadgeServiceRules.cs`: selección de gestos y presupuesto de caja, ciclos de reposición general y lotes de ropa según el original.
- `BusinessModel.TalentData`: puntos persistentes y niveles; permanece en el modelo compartido del negocio.
- `CustomerSalesRules`: aceptación, efectos y selector automático de técnicas; permanece junto a la lógica de clientes.
- La interfaz de insignias y los indicadores viven en `ui/badges/`.

[Comparación original, integración y límites de la 0.24.0](../../../docs/INSIGNIAS_EFECTOS_0_24_0.md).

Los grafos y clips nuevos se registran en `resources/generated/overlays/badge_effects_0_24_0/manifest.json`. Los clips anteriores se conservan; las variantes nuevas reutilizan sus recursos y añaden únicamente las poses finales necesarias para sincronizar el pago.
