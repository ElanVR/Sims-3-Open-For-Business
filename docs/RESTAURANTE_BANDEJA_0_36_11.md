# Abren Negocios TS3 0.36.11: la bandeja del restaurante vuelve a animarse

Base: el paquete exacto 0.36.10 (SHA a880d594…). Solo cambia un recurso, el OBJK de la bandeja (`RestaurantTray`). La DLL y los demás recursos son idénticos byte a byte. Es un único `.package` completo y no hay DLL en Overrides.

## Qué se veía
Vídeo del 2 de diciembre, de 220 a 223 s. Al tapar el plato, el chef sujetaba la campana de lado, como un escudo delante del cuerpo.

## Causa
- El OBJK de la bandeja se clonó de `NativeSign` (un cartel), que no tiene los componentes **Animation** (0xEE17C6AD) ni **Sacs** (0x3AE9A8E7).
- Sin ellos, SACS nunca reproduce los CLIPs del objeto.
- Por eso la bandeja se quedaba con la orientación del slot de la mano, de canto, y la campana, que va emparentada a `slot_tray_0` de la bandeja, giraba con ella.
- El paquete de conocimiento que pasó tu amigo avisa justo de esto: "un objeto sin Animation/Sacs no anima".
- No hacía falta IK nativo. Los CLIPs de la bandeja ya llevan la mano en horizontal (con 3–10° de inclinación al llevarla).

## Cambio
- `tools/objk_components.py` añade los dos hashes de componente, en el mismo orden que el OBJK nativo de la campana (`RestaurantDome`).
- También ajusta el offset de la lista TGI. Los datos de los componentes y la lista TGI no cambian.
- El OBJK pasa de 147 a 155 bytes, con la misma lista de componentes que la campana.
- `tools/build_restaurant_completion_assets.py` aplica el mismo arreglo en futuras regeneraciones.
- El OBJK canónico del módulo y su hardlink en `resources/generated` no se han tocado. El recurso nuevo está en `local_ts3_restaurant_tray_0371/`.
- Empaquetador: `tools/package_restaurant_tray_03611.py`. Instalador: `tools/install_restaurant_tray_03611.py`.

## A quién afecta
Afecta a todas las escenas que usan la bandeja:
- el chef al emplatar (cocinar v1, v2 y v3);
- el camarero al llevarla y al servir;
- recoger la bandeja;
- la caída de la bandeja.

Antes la bandeja salía de canto en la mano. Ahora sigue su CLIP: horizontal, con la campana encima.

Vista previa en `previews/campana_bandeja_0371.png`. Es un render con mallas de TS3 de los CLIPs empaquetados, no una captura del juego.

## Pendiente en el juego
1. Al emplatar, el chef lleva la bandeja plana con la campana encima, en lugar del escudo.
2. El camarero lleva, sirve y recoge la bandeja plana.
3. En la caída, la bandeja cae y no se queda rígida en la mano.
4. La bandeja y la campana del mostrador se ven igual que antes.

## Notas
- El OBJK del fogón tampoco tiene Animation y Sacs, así que sus CLIPs (botellas y efectos) no se reproducen. No se cambia aquí: los CLIPs del fogón mueven mucho las botellas y hay que revisarlos primero.
- Sigue abierta la unidad de tiempo de los ANIM de TS2: ver `docs/CONOCIMIENTO_ANIMACION_COMPARATIVA.md`.
- La causa de la T-pose del cliente sentado sigue sin confirmar con un log (`ofbdebug on`).
- La DLL no cambia: la batería de 59 suites vale la de 0.36.10.
