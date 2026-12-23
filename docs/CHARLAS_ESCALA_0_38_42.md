# Abren Negocios TS3 — 0.38.42: las charlas normales suben el interés de compra

Adaptación aprobada (14/12/2026): «Escalar ×1,2».

Base: el paquete exacto 0.38.41 (SHA256 `a18d44c4…af42`). Solo cambia la DLL; el resto de recursos (premio del
primer simoleón, textos, objetos) queda idéntico byte a byte. Un único `.package`; ninguna DLL en Overrides.

## Qué cambia

- En la 0.38.41 el mod medía el cambio de amistad de cada socialización con un cliente y le aplicaba la tabla original
  de TS2 (`STRtoBuyBar`): un cambio menor que 2 no da puntos, de 2 a 4 da +2, de 4 a 6 da +4…
- En TS3, un «Charlar» nativo sube la amistad +1,67 por charla, así que nunca llegaba al primer escalón y la barra de
  compra no se movía (banco `20261214_031844`: 50 → 50 en cuatro charlas).
- Ahora el cambio de amistad de TS3 se multiplica por 1,2 antes de aplicar la tabla de TS2: un «Charlar» cuenta como
  2 y suma +2 al interés de compra, como una charla amistosa en TS2. Las socializaciones más fuertes suben más y las
  negativas restan, con la misma tabla.
- Todo lo demás de la 0.38.41 sigue igual (premio del primer simoleón, estado de la mercancía, bolsas abandonadas).

## Validación

- Compilación, estructura (306 fuentes), catálogo de textos (0 literales fuera del catálogo) y batería de regresión
  (59 suites): correctas.
- Banco de pruebas en el juego (`ofb_gaps`, ejecución `20261214_061806`): PASS, paquete de producción restaurado y
  partida base sin cambios. Premio, mercancía y bolsas, igual que en la 0.38.41. Charlas: el segundo «Charlar» nativo
  subió la amistad +2,09 y la barra de compra 50 → 52, con la fórmula del mod comprobada. El caso de +1,67 da
  1,67 × 1,2 = 2,0 (redondeado a tres decimales) → +2.

## Pendiente de validación nativa por el usuario

- Colgar el premio desde el inventario en una pared con el modo Comprar.
- Una venta real con un objeto sucio o averiado y una charla con un cliente en una partida real.
