# Textos sin traducir, 0.36.26

Continúa `PARIDAD_UI_0_36_25.md`. La revisión general del mod encontró dos textos que cualquier jugador veía mal. Esta versión corrige solo eso.

## 1. Aviso de carga
- **Problema:** al cargar la partida, el mod muestra «Versión X cargada. Usa ofbdebug on…». El literal de `Bootstrap.cs` estaba corrupto («diagnÃ³stico»), así que no coincidía con el texto del catálogo y el juego no encontraba su clave.
- **Efecto:** en los 23 idiomas aparecía el texto español con la errata, en cada carga.
- **Corrección:** el literal vuelve a ser el texto del catálogo. Las traducciones ya estaban en las tablas publicadas (comprobado en inglés, francés y español), así que solo cambia la DLL.

## 2. Sociales del reservado del restaurante
- **Problema:** «Acurrucarse», «Charla amorosa» y «Besuqueo ardiente» (`RestaurantDiningSocials.cs`) nunca entraron en el catálogo. Salían en español en todos los idiomas.
- **Corrección:** se añaden con los textos originales del menú del reservado de TS2 Nightlife, `EP2/TSData/Res/Objects/objects.package`, TTAs `0x7FECE1E3:0x80`:
  - [0] «Cuddle», en español «Acurrucarse»;
  - [1] «Love Talk», en español «Charla amorosa»;
  - [2] «Hot Smooch», en español «Besuqueo ardiente».
- Se añaden 3 claves a cada una de las 23 tablas. El griego está redactado a mano, porque TS2 no tiene griego.
- Herramienta: `tools/localize_text_fixes_03626.py`.

## Comprobación nueva: `tools/verify_text_catalog_03626.py`
- **Qué comprueba:** recorre todas las fuentes de producción. Cada `OFBLocalization.Text("…")` con un literal, incluidas las ramas de un operador ternario, debe existir en el catálogo.
- **Qué deja fuera:** la puntuación sin letras (« · », «§») y los textos calculados.
- **Resultado:**
  - 947 literales comprobados, 0 fuera del catálogo;
  - control negativo: con el estado de 0.36.25 detecta exactamente los dos fallos de arriba;
  - el empaquetador de 0.36.26 la ejecuta y se niega a empaquetar si falla.
- **Aviso que también da:** 5 literales conservan texto español corrupto, como «El negocio cerrÃ³». El catálogo los tiene registrados igual, así que el jugador ve la traducción correcta. No se tocan en esta versión: cambiar el literal cambiaría su clave.

## Release 0.36.26 (instalada)
- Paquete: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.26/Elanvr_OpenForBusiness_TS3.package`, SHA `8116a300aa79f7ea2fd72358ff7f4a122710bbf8942c4a123c5a97e020c3ee65`.
- Contenido: 8183 recursos.
  - Reemplazados: la DLL y las 23 tablas STBL principales.
  - El resto es idéntico byte a byte a 0.36.25.
- No hay DLL en Overrides.
- Respaldo: 0.36.25. Instalada con TS3 cerrado. Partidas sin tocar; el `scriptCache` se apartó y no se borró.
- Gate: compilación + 59 suites PASS.
- Fuentes cambiadas: `Bootstrap` y `OFBLocalization`. Los hardlinks están intactos.
- Scripts: `tools/package_text_fixes_03626.py` y `tools/install_text_fixes_03626.py`.

## Pendiente
- Echar un vistazo en el juego al aviso de carga y a los nombres de los sociales del reservado.
