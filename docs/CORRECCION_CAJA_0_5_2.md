# Corrección del catálogo — 0.5.2

## Causa encontrada

La caja se cargaba, pero su definición impedía mostrarla en ambos tipos de solar. El registro real de TS3 de la versión 0.5.1 confirmó que el catálogo nativo reconocía **Caja registradora — Abren Negocios**, con precio **§750** e identificador propio.

La causa estaba en los indicadores `Community` y `Residential`. Los habíamos combinado pensando que habilitaban ambos tipos de solar. Al interpretar el código original de `Sims3.UI.BuyController`, se comprobó que son restricciones: el juego excluye `Community` (`0x200`) en viviendas y `Residential` (`0x400`) en solares comunitarios. La combinación anterior `0x680` incluía ambas y excluía la caja en los dos casos.

## Cambio

La definición ahora usa únicamente `Study` (`0x80`), sin esas restricciones. Conserva Electrónicos → Varios, precio §750, modelo nativo y colocación sobre una encimera. Las otras cajas registradoras no se modifican.

Se corrigió también la verificación externa: antes exigía erróneamente ambos indicadores; ahora reproduce las dos condiciones de exclusión del juego. La definición de 0.5.1 debe fallar esa prueba y la de 0.5.2 debe pasarla. El diagnóstico al cargar informa además de los indicadores que realmente recibe el catálogo nativo.

## Prueba dentro del juego

1. Con 0.5.2 instalada y TS3 reiniciado, abre Comprar → Electrónicos → Varios.
2. Busca **Caja registradora — Abren Negocios**, por **§750**. Colócala sobre una encimera con acceso libre para cajero y cliente.
3. Comprueba tanto una vivienda como un solar comunitario.

La carga del producto en 0.5.1 está confirmada por un registro real. La aparición visual de 0.5.2 y su colocación deberán confirmarse durante esta nueva prueba; las comprobaciones externas no ejecutan el simulador.

## Evidencia local

- Registro de TS3: `ScriptError_DESKTOP-IS2B3T7__10-07-2026__19-22-19__7F6A9143.xml`, en la carpeta de usuario del juego, contiene `CashRegister catalog: native product found`.
- Código original interpretado: `work/ofb_port/research/object_clone/BuyController.cs`, inicialización del filtro de solar y comprobación en `OnCatalogGridSelect`.
- Corrección del objeto: `work/ofb_port/tools/ObjectCatalogTool.cs`.
- Verificación del paquete: `work/ofb_port/tests/verify_register.py`.

Las correcciones de publicación y textos de 0.5.1 se conservan, pero no resolvían esta restricción adicional.
