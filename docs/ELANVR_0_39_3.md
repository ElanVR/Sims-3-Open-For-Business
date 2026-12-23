# Abren Negocios TS3 — 0.39.3

Paquete único completo: `Elanvr_OpenForBusiness_TS3.package`. Sustituye al 0.39.2 con el mismo nombre de archivo y sin DLL aparte en Overrides. Instálalo solo con el juego cerrado.

## Novedad: mostradores de verduras con dos modos

Afecta a los dos mostradores de frutas y verduras de TS2: el de pared («GazeEase», `foodDisplayProduce`) y la isla central («VeggiStuf», `foodDisplayProduceCenter`).

### Modo 1: colocar a mano

- Cada mostrador tiene ahora **21 espacios** para colocar objetos (7 columnas × 3 filas sobre la cama inclinada), en vez de 6.
- Los 6 espacios originales conservan su nombre y su posición: lo que ya estaba colocado en partidas guardadas no se mueve.
- Los 15 espacios nuevos quedan entre los originales y siguen la inclinación real del mueble (alturas medidas sobre la malla original de TS2). Cada uno tiene su anclaje en el esqueleto, como los originales.
- Lo colocado a mano se pone a la venta con «Poner contenido a la venta», como antes.
- Si hay algo colocado a mano, el mostrador **no ofrece** «Abastecer ingredientes...».

### Modo 2: «Abastecer ingredientes...»

- Solo aparece si el mostrador está **vacío**.
- La lista muestra únicamente frutas y verduras.
- Al elegir una, el mostrador se llena por completo: hasta 21 unidades, cobradas al precio de mayorista por unidad (un solo apunte en el libro de cuentas).
- Las unidades no se ven sueltas. El mostrador muestra el **modelo lleno de TS2**, con el aspecto que corresponde al ingrediente:
  - naranjas: naranja, limón, melocotón, mango, piña, plátano…;
  - manzanas verdes: el resto de frutas;
  - zanahorias: zanahoria, patata, cebolla, ajo, calabaza, melón…;
  - brócoli: el resto de verduras.
- Mientras quede alguna unidad, los espacios para colocar a mano están **cerrados**.
- **Compra:** cada unidad sigue siendo un artículo normal del negocio (precio, cesta, caja, cuentas). Los clientes NPC compran igual que antes. Los Sims del jugador compran con «Comprar» sobre el propio mostrador.
- **Reposición:** «Reponer» sobre el mostrador repone todas las unidades vendidas en una sola acción. Los empleados de reposición lo hacen solos, como con cualquier artículo.
- **Vacío otra vez:** al venderse la última unidad, el mostrador vuelve al modelo vacío. Se ofrece de nuevo «Abastecer ingredientes...» y se reabren los espacios para colocar a mano.

### Cómo está hecho

- **Modelo lleno:** los montones de producto del modelo lleno original de TS2 (su grupo `produce`, con el material original de cada aspecto) son un objeto aparte que se coloca justo encima del mueble mientras tiene unidades a la venta, y se retira al vaciarse. Hay 8 de estos objetos: 2 muebles × 4 aspectos.
  - El mueble conserva **exactamente su modelo de 0.39.2**, con sus acabados de color.
  - Los montones se generan con la misma herramienta y la misma alineación con la que se hizo el mueble.
  - Al hacer clic sobre los montones se abre el menú del mueble («Comprar», «Reponer»…).
  - No se guardan con la partida: al cargarla, el mueble los vuelve a colocar.
  - Primero probé a añadir los montones como estados de geometría dentro del propio mueble. En el banco no se dibujaban de cerca, y de lejos hacían desaparecer el mueble entero, así que lo descarté.
- **Texturas:** las cuatro texturas originales de TS2, con sus mipmaps grandes tomadas del paquete original de TS2.
- **Generación:**
  - `tools/build_produce_bins_0393.py` genera el esqueleto y las 21 ranuras de cada mueble a partir del propio paquete 0.39.2. Comprueba que los 6 espacios originales se mantienen idénticos y que la madera del modelo lleno de TS2 coincide con la del mueble.
  - `tools/build_produce_piles_0393.py` genera los 8 objetos de montones.

### Errores corregidos durante las pruebas

- **Los montones no aparecían.** La herramienta que escribe el catálogo de los objetos estaba compilada desde antes del cambio de nombre y les ponía el espacio de nombres antiguo, así que el juego no encontraba su clase y creaba un objeto de error en su lugar. Ahora `build_produce_piles_0393.py` recompila siempre sus herramientas y comprueba que ningún recurso contiene el nombre antiguo. Los montones se crean por la clave de su objeto, como el propio mueble.
- **«Reponer» en modo 2 no reponía nada.** TS3 trata los ingredientes como productos fabricados, así que la reposición general buscaba ese mismo ingrediente en el inventario del dueño. Ahora el mueble lo vuelve a comprar al por mayor, igual que al abastecerlo (`ShopFixtures.RestockBulk`): una unidad por cada hueco vendido, cobrada al precio de mayorista y anotada en el libro de cuentas como «Reposición». Además, el cartel de agotado oculto ya no deja su hueco ocupado (`Market.Place`).
- **«Reponer» en modo 1 tampoco funcionaba con ingredientes** (ya pasaba en 0.39.2): la reposición de productos fabricados solo sabía usar comida cocinada u objetos de receta. Ahora un ingrediente colocado a mano también se vuelve a comprar al por mayor, al precio del ingrediente, y vuelve a su hueco (`ShopFixtures.RestockIngredient`). Los demás productos fabricados no cambian.
- **«Reponer» no elige unidades que aún están en la cesta de un cliente**: esas no se pueden reponer hasta que el cliente pague o las devuelva.

## Corrección: letreros luminosos

Afecta a los tres letreros de TS2: el de frutas (cornucopia), el de videojuegos (mando) y el de ropa (camisa).

- **Encendidos de noche no brillaban.** Todo el letrero usaba un material normal, que la noche de TS3 oscurece; en TS2 la parte iluminada emite luz. Ahora la parte iluminada usa el sombreado nativo de neón de Late Night (`FullBright`, sin halo de resplandor: con halo, las texturas claras se veían blancas de día). El soporte y el marco siguen con su material normal:
  - frutas: la cornucopia;
  - videojuegos: el mando y su luz;
  - ropa: la camisa.
- **El letrero de frutas apagado mostraba una silueta gris.** En TS2, al apagarlo, la cornucopia pasa a un material transparente; TS3 la pintaba opaca y gris. Simplemente ocultarla dejaba solo el soporte (comprobado en el banco). Ahora el letrero apagado usa el mismo modelo y las mismas texturas que el encendido, con el material normal: de día se ve la cornucopia y de noche queda oscura, sin brillo.
- **Modelos de lejos:** en los letreros encendidos, los dos niveles de detalle lejanos juntaban ambas partes en una sola malla, así que no podían iluminarse por separado. Ahora son copias exactas del modelo cercano corregido (unos 1000 vértices por letrero).
- **Generación:** `tools/build_neon_signs_0393.py` parte del paquete 0.39.2 y comprueba que solo cambian los materiales y la malla previstos.

## Validación

Banco de pruebas en el juego (18/12/2026, paquete de laboratorio sobre 0.39.2), con revisión de fotogramas:

- **Montones (`produce_look`):** los 8 objetos se crean; colocados sobre el GazeEase (naranjas) y el VeggiStuf (zanahorias), se ven alineados de cerca (4,5 m), a media distancia (8 m) y de lejos (14 m). Al hacer clic en un montón aparece el menú del mueble (10 interacciones).
- **Contenedores (`produce`):**
  - «Abastecer ingredientes...» compra 21 unidades (ajo) y el mueble pasa al modelo lleno; los huecos manuales se desactivan.
  - Los clientes cogen unidades de ambos modos y pagan en caja (3 a granel y 3 colocadas a mano en la última ejecución).
  - «Reponer» en modo 2 repuso las 3 unidades vendidas (45 §); en modo 1, la lechuga vendida (3 §).
  - Al vaciarse, el montón desaparece, vuelve «Abastecer ingredientes...» y se puede colocar a mano otra vez.
- **Letreros (`signs`):** de día y de noche (22:00), encendidos y apagados, los tres letreros cambian de estado. Encendidos brillan de noche; apagados quedan oscuros; el de frutas apagado muestra la cornucopia sin silueta gris (vista a unos 12 m).
- **Regresiones:** las 59 suites (ver abajo).

Pendiente de validación nativa por el usuario: usar los contenedores en una partida propia (guardar y cargar con el mueble abastecido) y ver los letreros en su solar.

