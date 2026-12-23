# Abren Negocios — candidata 0.21.0

## Nuevos muebles originales

En **Superficies → Expositores**:

- Just Shelves y sus dos esquinas (metal y cristal).
- Roedisplay de Grant Industries y sus dos esquinas (madera).
- Pedestal Squat, Quick Display, cubo apilable Stock-n-Stack y bandeja Magisplay.
- Vitrina Decra-Chill, cajones GazeEase y VeggiStuf.
- Congeladores Food Shrine, Food Temple y Pole-Air.

En **Superficies → Encimeras**: Old Boys Club y CounterRevolution. Forman esquinas con otros mostradores de su familia y admiten la caja del mod.

Se usaron las piezas identificadas en los archivos originales de Abren Negocios. No se encontró allí un expositor independiente llamado «Slim Line»; se incluyeron las familias originales indicadas arriba, según lo solicitado.

## Mercancías y alimentos

Coloca objetos en las ranuras del expositor. Los tamaños pequeño, mediano y grande son alternativas: no se permite llenar posiciones que se solapan. El mobiliario permanece en el negocio cuando se vende su contenido.

El cubo se puede colocar sobre otro cubo. Magisplay puede colocarse sobre una superficie y recibir mercancías. Las ranuras de los cajones siguen el fondo inclinado del modelo original.

En un negocio de tu familia, **Poner contenido a la venta** marca las mercancías colocadas. **Abastecer ingredientes…** permite añadir un ingrediente nativo y descuenta su coste al propietario, registrándolo como gasto. Los platos preparados se colocan y se ponen a la venta con el sistema de mercancías existente; no se crean copias gratis de comida cocinada.

Decra-Chill y los congeladores pausan el tiempo de frescura restante de la comida. Al retirarla, se reanuda ese tiempo. Mover comida entre vitrinas no la rejuvenece; la comida ya estropeada continúa estropeada. Los registros se conservan al guardar/cargar y se liberan con la retirada del mod.

Las primeras recogidas de alimentos usan las animaciones originales de adulto/niño y, en los congeladores verticales, su puerta animada en la misma fase. Un cliente que ya lleva una bolsa conserva su postura de compra al añadir más mercancías.

## Colección automática

Al entrar en Comprar/Construir aparece **Open For Business** en Colecciones. Incluye los **124 objetos visibles** del mod completo, incluidos los objetos comerciales anteriores. Las cuatro secciones auxiliares de los mostradores y los demás props ocultos no se añaden.

Si ya existe una colección con ese nombre, se añaden las entradas que faltan conservando las aportaciones del jugador. La retirada del mod quita sus propias entradas; solo borra la colección vacía si esta fue creada por el mod en esta partida.

## Verificación y prueba en TS3

Se verifican la compilación con las bibliotecas reales, la geometría y los pesos originales, texturas con todos los mipmaps, ranuras serializadas, secciones de encimera, sincronización de clips, conservación de frescura y colección. Las pruebas locales simulan las fronteras del motor; **no equivalen a ejecutar TS3**.

Comprobar en una copia de la partida: colocar mercancía pequeña y grande; apilar dos cubos; poner una caja en cada mostrador y cobrar; vender comida de Decra-Chill; sacar un plato y dejar pasar tiempo; guardar/cargar una vitrina; recoger un ingrediente de cada tipo de congelador; comprobar la colección en un solar privado y comunitario.

Diagnóstico habitual: **Ctrl+Mayús+C → `ofbcloth dump`**. El registro incluye `OFB_COLLECTION` con las entradas esperadas, encontradas y añadidas. No se ejecuta el juego ni se modifican partidas o cachés al instalar el paquete.

No se declara una equivalencia completa 1:1 de todo el supermercado de TS2: la comida usa ingredientes y platos nativos de TS3 y el flujo de venta existente. Los contactos de mano, las rutas, el renderizado y la conexión automática de esquinas requieren comprobación dentro del juego.

## Corrección de la plataforma para coches

El coche recibe un anclaje de aparcamiento elevado, hijo del disco que gira. La altura se toma de la superficie real del disco (0,739564 m), en lugar del origen de los coches de TS2 (0,711 m). La ranura usa las propiedades del aparcamiento nativo de TS3.

La herramienta permite que el coche ocupe la plataforma y que continúe siendo válido durante su propia vista previa de colocación. Sigue rechazando otros objetos y un segundo coche. Al cargar se vuelve a vincular el coche ya colocado a la ranura corregida; se registra `CAR_DISPLAY_ANCHOR` con las alturas del slot y del coche.

No se cambian el modelo, las texturas ni el clip de giro de la plataforma. Se verificó la altura del anclaje en las 983 muestras de su revolución original. La colocación con la herramienta y la recuperación de un coche de una partida existente requieren la prueba en TS3 después de reiniciar.
