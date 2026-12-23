# Candidata 0.19.5 — instalada, pendiente de prueba en TS3

## Solicitud

El usuario informó de ausencia de selección persistente en filtros/opciones/prendas en probar, comprar y cambiar estilo. El botón Añadir al carrito no añadía prendas. No proporcionó un ZIP nuevo; se contrastó con código, layouts y bibliotecas nativas instaladas.

## Causas encontradas y cambios

1. Orden de imágenes incorrecto: el código de exportación usaba [normal, hover, seleccionado, disabled, seleccionado, hover, seleccionado, disabled]. `DrawableBase.ControlStates` nativo ordena Normal, Disabled, Highlighted, Active, CheckedNormal, CheckedDisabled, CheckedHighlighted, CheckedActive. Se corrige a recortes TS2 [1,0,3,2,2,0,2,2], conservando verde en selected/hover/pulsación. No cambian PNG ni texturas.
2. Los filtros y tiles eran ButtonType Standard. Ahora son Toggle con estado nativo habilitado explícito, selección controlada por el diálogo. Las órdenes (añadir/quitar/aceptar/cancelar) siguen siendo momentáneas. Decoración Window/Text ignora mouse.
3. `ClothingCollection.Ownable` solo aceptaba SpeciesMask==0. En la DLL nativa, Human=0x100 y SpeciesMask=0xCF00. Por eso rechazaba prendas Human explícitas. Se aceptan Human y legado sin especie; Compatible normaliza ambos como OutfitUtils.CASAGS_Subset. Animal sigue rechazado.
4. Las pruebas anteriores usaban incorrectamente Human=0 y otras banderas sintéticas. Se actualizó el enum a valores nativos y se añadió prueba con Human explícito.
5. ClothingCart.CannotAdd centraliza los motivos de bloqueo; tooltip de la flecha explica sin selección/duplicado/adquirido/stock/presupuesto. Nuevas trazas cart select/add con clave, flags, added, count, total, reason; sin payload de diseño. El cobro y la bolsa no se modificaron.

## Verificación

- Compilación contra local_refs: assembly 0.19.5.0.
- 47 suites locales PASS. Reporte/stamp: build/clothing_0_19_5_tests.json / build/clothing_0_19_5_stamp.json.
- Suite nueva UI selección/carrito: 114 comprobaciones, código productivo con UI/CAS nativos simulados, clicks por coordenadas/orden de capas, toggle/mouse-leave, filtros, paginación, catálogo/cesta, add/remove/total/cancel, Human explícito y legado, rechazo animal, presupuesto, límites de imágenes.
- Layouts: 2132 comprobaciones, 3 paneles, 80 drawables, 66 toggles, estados nativos, todas las imágenes originales ya presentes e inalteradas, geometría/IDs/textos conservados.
- Regresiones de ropa, espejo, animaciones, UI, pago, restaurante y retirada PASS.
- No se ejecutó TS3; tests no certifican renderización/flujo visual del motor.

## Paquete e instalación

- Release: D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.5
- SHA256: 7adf97f82591d26c219f646013dbf0b6ad790176613176caabd15956ba22e4f3
- 1724 recursos: cambia script + tres layouts. Los 1720 restantes idénticos a 0.19.4, incluidas imágenes, meshes, rig, CLIP y JAZZ. No recursos nuevos.
- Fuentes cambiadas: Bootstrap, ClothingCollection, ClothingCollectionDialog, ClothingCart, ClothingDiagnostics, ModRemoval. Sin fuentes nuevas.
- Instalada en D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package. Se comprobó ausencia de TS3/TS3W y hash previo 0.19.4 (1afbdd7bded2da2475484dfc3e8d22b1e60d23c0d1a19b853e6e88fd489ffe4f), se copió solo el paquete y se verificó el SHA. Registro: installation.json del release.
- No se controló Windows/juego ni se tocaron partidas/cachés. No se mataron procesos.

## Siguiente prueba del usuario

Abrir los tres paneles, cambiar filtros y seleccionar prendas; retirar mouse para verificar verde persistente. Comprar: añadir dos prendas diferentes, abrir cesta, quitar una, comprobar cantidad/total y confirmar hasta el pago habitual. Si falla: ofbcloth dump y Recoger_diagnostico.cmd del release, que usa clothing_0_19_5.

Doc de usuario: docs/ROPA_UI_CARRITO_0_19_5.md (LEEME del release). Gate/build: tools/verify_clothing_0_19_5.py / tools/build_clothing_0_19_5.py. Patch de layouts reproducible: tools/build_clothing_ui_0_19_5.py. Exportador 0.19.1 también corregido para evitar regenerar el orden erróneo.
