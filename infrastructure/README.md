# Infraestructura

- `references/ts3/`: bibliotecas originales contra las que compila el código.
- El directorio `build/` de la raíz conserva su enlace existente a D:.
- La verificación y las vistas externas de assets están en `D:/TS3_Modding_Build/OFB/project_organization_0_21_4`.
- Los exportadores permanecen físicamente en `tools/`: calculan la raíz a partir de su propia ubicación.

Los enlaces de compatibilidad se registran en `.project/structure.json`; no son copias independientes de los scripts.
