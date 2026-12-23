# Abren Negocios TS3 — 0.38.41: cuatro huecos de Abren Negocios (TS2)

Petición (14/12/2026): «Implementa lo siguiente: Recompensa del primer simoleón … Estado de la mercancía …
Conversaciones normales … Bolsas abandonadas …».

Base: el paquete exacto 0.38.40 (SHA256 `1087ea96…`). Se sustituyen la DLL y las 23 tablas de texto principales
(+4 filas cada una) y se añaden 10 recursos nuevos (el premio). El resto de recursos de la 0.38.40 queda idéntico byte a
byte. Un único `.package`; no se escribe ninguna DLL en Overrides.

## 1. Premio «Primer simoleón» (billete enmarcado)

- TS2: el BHAV global `7FD46CD0:04FE` «Business - Award First Simolean Reward» crea el objeto «Award - First Simoleon»
  (OBJD `7F1CB141`, modelo `signFirstSimolean`) en la primera venta, guarda en él el nombre del negocio y el del dueño y
  lo mete en el inventario del dueño con el aviso `STR# 0x12D[50]`.
- TS3: el modelo **original** de TS2 (malla, materiales y textura, 230 triángulos, atlas 512×256 DXT5) convertido en un
  objeto de pared privado (`ElanvrOFBFirstSimoleonAward`) con el flujo ya probado de los rótulos comerciales. No sale en
  el modo Comprar: igual que en TS2, solo se gana.
- En la primera venta de un negocio propio va al inventario del dueño, con el aviso original de TS2. Si el dueño no está
  instanciado en ese momento, se entrega en cuanto lo esté (se reintenta en cada ciclo del negocio).
- Partidas existentes: los negocios que ya habían vendido antes de la 0.38.41 reciben también su premio, una vez.
- Interacción «Ver»: el Sim lo contempla y aparece el texto original («Éste es el primer simoleón ganado en … por …»).
- Textos: los cuatro, leídos del TS2 instalado en los 22 idiomas que TS2 tiene; el griego, redactado.

## 2. Estado de la mercancía («Crapness Score»)

- TS2: la Lua `CustomerInterestLevel` lee el dato 86 del objeto en venta, que escribe el BHAV `0142` «Crapness - update
  for dirty level»: `averiado ? p1 : 0` y, si la suciedad supera el umbral, `+ p0`.
- Valores por familia (los mismos que llaman los objetos de TS2): ducha/bañera 30 averiada + 20 sucia; lavabo 30 + 10;
  inodoro 15 + 35; cocina (fogón), peceras y comida: +15 sucia (comida estropeada en TS3); el resto 0, como en TS2.
- TS3: se calcula en vivo del objeto expuesto cada vez que el cliente evalúa el artículo (avería nativa
  `RepairableComponent.Broken`; suciedad nativa `CleanableComponent.NeedsToBeCleaned`; comida `ISpoilable.IsSpoiled`).
  Las tablas originales de TS2 ya portadas (`CurrentCrapScore`) convierten la puntuación en penalización de interés.

## 3. Conversaciones normales

- TS2: tras cada ajuste de relación, `7FD46CD0:023F` «Soc&Rel: Adjust - Special Cases» comprueba si el otro Sim es un
  cliente comprando y, si lo es, suma a su barra de compra el resultado de la Lua `STRtoBuyBar` sobre el cambio de
  relación (tabla `{-10,-5,-2,0,2,4,6,8,10}` → `{-50,-40,-20,-10,0,2,4,6,8,10,10}`).
- TS3: cada socialización nativa actualiza la amistad antes de emitir `kSocialInteraction`. El mod mide el cambio de
  amistad de esa charla (con una foto de las relaciones del cliente tomada al empezar la visita) y aplica la misma tabla
  a la barra de compra que exista (0..99). Vale para cualquier charla, no solo las de venta.

## 4. Bolsas abandonadas

- TS2: el objeto «Shops - Bag Pile Shopping Bag» (`7F4F3C58`) espera 32000 ticks; si está tirada, espera a que nadie
  la use y se elimina. 32000 ticks = 1066,67 minutos de juego (≈ 17 h 47 min).
- TS3: una bolsa abandonada caduca a ese tiempo de haber sido abandonada, nunca mientras alguien la lleva o la usa. Su
  mercancía vuelve al inventario del negocio, igual que cuando la recoge el dueño o un empleado (el mod nunca pierde
  mercancía). Las bolsas abandonadas antes de la 0.38.41 empiezan a contar al cargar la partida.

## Validación

- Compilación, estructura (306 fuentes), catálogo de textos (0 literales fuera del catálogo) y batería de regresión
  (59 suites): correctas.
- Banco de pruebas en el juego (`ofb_gaps`, ejecución `20261214_031844`): PASS, 11 comprobaciones, paquete de producción
  restaurado y partida base sin cambios. Fotogramas revisados uno a uno:
  - Premio: llega al inventario del dueño con nombre, negocio y dueño; una segunda entrega no lo duplica. Colgado junto
    al cuadro nativo «Hogar, dulce hogar» se ve de frente (billete, chinchetas y placa, sin espejo) y a la misma altura
    de pared. «Ver» se ejecuta y muestra el texto original.
  - Mercancía: un inodoro nativo limpio da 0; averiado y sucio da 50 (15 + 35), y el interés inicial del cliente baja
    de 46 a 0.
  - Bolsas: la caducada se liquida (mercancía devuelta) y desaparece en el tick siguiente; la reciente sigue; la de una
    partida anterior empieza a contar.
  - Charlas: un «Charlar» nativo sube la amistad +1,67 por charla. Con la tabla de TS2 (un cambio menor que 2 no da
    puntos) eso deja la barra de compra igual (50 → 50). Solo cuentan las socializaciones que suben la amistad 2 o más.
- Correcciones del banco: el modelo de TS2 mira a +Y y el paso de pared de los rótulos lo giraba 180°; se compensa.
  Las bolsas se registran al iniciarse, porque la consulta nativa por tipo no las listaba.

## Pendiente de validación nativa por el usuario

- Colocar el premio desde el inventario en una pared con el modo Comprar (el banco lo cuelga por código).
- Ver una venta real con un objeto de fontanería sucio o averiado y una charla larga con un cliente en una partida real.
