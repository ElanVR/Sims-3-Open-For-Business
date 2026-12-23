# Planificar uniforme de trabajo

Ventana exclusiva del sistema de empleados, basada en `EP3 ABBA6500`.

- `scripts/BusinessUniformDialog.cs`: controles, filtros, selección, biblioteca y miniaturas.
- `layouts/source/Elanvr.OpenForBusiness.Uniform.NativeSelect.xml`: desde la 0.38.11, ventana con arte
  nativo de TS3, 712 × 536 (generador `tools/build_uniform_native_ui_03811.py`; ver
  `docs/UNIFORMES_INTERFAZ_NATIVA_0_38_11.md`).
- `layouts/source/Elanvr.OpenForBusiness.Uniform.xml` y `textures/`: la ventana convertida de TS2
  (765 × 615), retirada del paquete en la 0.38.11; se conservan como referencia.

La lógica persistente y la composición de atuendos están en
`modules/shared/employees/EmployeeUniforms.cs`.
Este componente no comparte ni reemplaza los diálogos de probar, comprar o cambiar ropa.
El generador es `tools/build_uniform_ui_0250.py`; su etapa versionada está en
`D:/TS3_Modding_Build/OFB/employees_0_25_0/`.
No se debe ejecutar el generador sobre una entrega congelada.

El modal pausa el simulador, carga presets solo al elegir y mantiene un máximo
de nueve conjuntos de biblioteca en la caché de miniaturas, además de la vista
actual. Al cerrar se liberan imágenes y atuendos temporales. Cancelar no cambia
al empleado ni confirma la biblioteca.

[Vista 3D 0.26.0](revisions/0.26.0/README.md).

[Vista previa restaurada 0.26.1](revisions/0.26.1/README.md).

[Vista 3D 0.26.2](revisions/0.26.2/README.md).
