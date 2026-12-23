# Vista previa 3D compartida

[ClothingSimPreview.cs](scripts/ClothingSimPreview.cs) controla los modelos 3D de compra de ropa, cambio de estilo y uniformes. El proxy nativo está bajo `Sims3.Gameplay.Objects.ElanvrBusiness`; el controlador pertenece a `Elanvr.OpenForBusiness`.

La 0.26.2 corrige el prefijo que desencadenó la recursión nativa en 0.26.0. Es una candidata de integración pendiente de validación visual en partida. [Causa, implementación y pruebas](../../../docs/PREVIEWS_3D_0_26_2.md).

Los layouts, marcos e imágenes pertenecen a las carpetas de cada UI. El código 0.26.0 se conserva en `research/sim_preview_3d_20261022/withdrawn_0_26_0/` como evidencia histórica.
