# Abren Negocios TS3 0.36.12: del recoger la bandeja al llevarla, sin bajar la mano

Base: el paquete exacto 0.36.11 (SHA ff5a2bf0…). Solo cambia la DLL (0.36.12.0). Los demás recursos son idénticos byte a byte, incluido el OBJK de la bandeja de 0.36.11. Es un único `.package` completo y no hay DLL en Overrides.

## Qué se veía
Vídeo del 2 de diciembre, de 235,6 a 237,6 s:
- El camarero termina de recoger la bandeja y la campana.
- Durante unos 1,7 s la mano baja a la cadera con la bandeja, e incluso gira con el cuerpo.
- Después sube a la pose de llevar y empieza a caminar.

En TS2 la bandeja pasa directamente a la pose de llevar.

## Causa
1. La escena de recoger terminaba con el puente nativo a `standing_idle`, la pose de reposo, con el brazo abajo.
2. Después se cerraba la escena y se destruía la bandeja auxiliar.
3. Solo entonces `RestaurantTrayCarry.Hold` entraba en el grafo de llevar, que subía la bandeja otra vez.

El clip original de recoger ya termina en la pose de llevar. Medido con los clips instalados, la mano queda a 2,2 cm y 2,3° de la pose de llevar. La bajada no venía del clip, sino del orden de los pasos.

## Cambio
- En el último cuadro de recoger, antes de salir de la escena, `RestaurantScene` cambia la bandeja auxiliar por la real: oculta la auxiliar y la quita de la mano.
- Después entra la pose de llevar nativa con `RestaurantTrayCarry.Enter`.
- El puente a la pose de reposo se ejecuta igual, pero el brazo ya lo sujeta la pose de llevar, así que la mano no baja.
- `RestaurantTrayCarry.Hold` ya no vuelve a entrar en el grafo de llevar si ya está activo: solo añade la postura.
- La bandeja auxiliar se quita de la mano antes de destruirla. Así su `Dispose` nunca puede soltar el grafo de llevar del camarero.
- Si la entrada a la pose de llevar falla, la escena falla como antes y quien la llamó libera la bandeja: `Release` en el `finally` de servir y de la caída.

## Validación
- Batería de 59 suites. Se añadieron pruebas a `RestaurantAnimationBridgeTests`:
  - la pose de llevar entra después de Start y antes de Exit;
  - la bandeja auxiliar sale de la mano antes de que entre la real;
  - la bandeja real sigue en la mano cuando se limpian los auxiliares;
  - si la pose de llevar falla, no queda ninguna bandeja en la mano.
- Render con mallas de TS3 de los clips instalados: `previews/recoger_llevar_03612.png`. Arriba, el vídeo; abajo, el render.

## Pendiente en el juego
1. Al recoger, el camarero pasa de la escena a caminar con la bandeja en alto, sin bajar la mano.
2. Ver la bandeja y la campana planas durante el recoger. Esto ya se arregló en 0.36.11.
3. Servir sigue funcionando: la pose de llevar se suelta justo antes de Start de servir.
4. En la caída de la bandeja, el camarero recoge y lleva la bandeja igual.
