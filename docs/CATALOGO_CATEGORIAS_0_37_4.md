# Categorías del catálogo, colección y filtro, 0.37.4

Se instala como un único `.package` que reemplaza al anterior (0.37.3). No se pone ninguna DLL en Overrides. **Instálalo únicamente con TS3 cerrado.**

## Qué pasaba
- **Categorías:** 38 de los 41 objetos del mod salían en Comprar › Dormitorio, casi todos en Decoración › Varios. El generador de objetos ponía esa categoría por defecto a todo.
- **Caja registradora:** estaba en Estudio, pero sin botón dentro de la pestaña, así que no se podía encontrar por habitación.
- **Colección, filtro e icono de expansión:** la mesa de masajes y el puesto de limonada (añadidos en la 0.37.0) no estaban en la lista de productos del mod. Por eso faltaban en la colección «Abren Negocios» y en la fila «Los Sims 3™ Abren Negocios» del filtro, y no recibían la insignia de la expansión en las celdas del catálogo, que sí llevan los otros 39.

## Cómo se han decidido las categorías
Cada objeto toma la categoría de su original de TS2, leída de los `objects.package` de TS2: habitación, función y subcategoría.

Se traduce a TS3 tal como TS3 clasifica sus propios objetos equivalentes. Se revisaron 2917 objetos nativos de los juegos base, Triunfadores, Vida Nocturna, Mascotas e Isla Paraíso.

| TS2 | TS3 |
|---|---|
| Cocina, Dormitorio, Baño, Salón, Exterior, Comedor, Estudio, Niños | La misma habitación |
| Sin habitación (en TS2 solo se veían en solares comunitarios) | Sin habitación: solo en «Comprar por función», como hace TS3 con sus propios objetos de tienda (estanterías de consignación, letreros de tienda) |
| «Varios» (TS3 no tiene esta habitación) | La habitación de TS3 donde está su equivalente nativo (adaptación aprobada) |

En «Comprar por habitación» un objeto solo se ve si tiene la subcategoría de uno de los botones de su pestaña. Cada objeto con habitación lleva una que esa pestaña sí muestra, comprobado en el juego:
- «Decoración (varios)» solo existe en Comedor y Estudio.
- En Dormitorio los expositores van a «Mesas auxiliares», donde TS3 pone sus mesitas.
- La Sala de estar no llega a mostrar su botón de mesas auxiliares (TS3 lo define, pero no aparece en la pestaña). Por eso las estanterías de tienda, que en TS2 eran «Salón + Varios», también van a Estudio › Estantes, junto a las librerías de TS3. Es la regla aprobada: la parte «Varios» va a la habitación del equivalente nativo, y los pedestales de Vida Nocturna también están en Estudio.
- En Baño la mesa de masajes va a «Adornos».
| Superficies › Mostradores | Superficies › Mostradores |
| Superficies › Negocios | Superficies › Expositores |
| Electrodomésticos › Cocina / Grandes | Electrodomésticos › Grandes (como cocinas, neveras y lavavajillas de TS3) |
| Aficiones › Varios (talleres) | Entretenimiento › Aficiones y habilidades (como los bancos de trabajo de TS3) |
| General › Niños (limonada) | Niños › Varios (como la mesa de venta de pasteles de TS3) |
| General › Mascotas | Mascotas › Gatos / Perros |
| General › Varios (percheros) | Almacenaje › Varios (como las estanterías de consignación de TS3) |
| General › Varios (probadores) | Almacenaje › Cómodas (donde TS3 cambia de ropa) |

## Dónde está cada objeto ahora
| Objeto | Por habitación (pestaña › botón) | Por función |
|---|---|---|
| Puesto de limonada | Habitación de los niños › Juguetes (también lleva Exterior, como la mesa de venta de pasteles de TS3) | Niños › Varios |
| Mesa de masajes | Baño › Adornos | Entretenimiento › Varios |
| Estación de maquillaje (peluquería) | Baño › Espejos | Comodidad › Varios |
| Expositores de mascotas (gato y perro) | Habitación de los niños › Artículos esenciales para mascotas | Mascotas › Gatos / Perros |
| Máquina Electrono-Ticket | Sala de estar › Videojuegos | Electrónica › Varios |
| Caja registradora | Estudio › Decoración (varios) | Electrónica › Varios |
| Taller floral, taller de robots, banco de juguetes | Estudio › Aficiones y habilidades | Entretenimiento › Aficiones y habilidades |
| Roedisplay y sus dos esquinas, Just Shelves y sus dos esquinas, Quick Display, cubo Stock-n-Stack, bandeja Magisplay | Estudio › Estantes (también llevan Sala de estar, como en TS2) | Superficies › Expositores |
| Pedestal Squat | Dormitorio › Mesas auxiliares (también lleva Sala de estar, como en TS2) | Superficies › Expositores |
| Vitrina Decra-Chill | Comedor › Decoración (varios) | Superficies › Expositores |
| Letreros de tienda (mercado, ropa, SynapseSnapper) | Exterior › Adornos para el césped | Decoración › Varios |
| Cartel Abierto/Cerrado | Comedor y Estudio › Decoración (varios). Lleva también Sala de estar y Dormitorio, como en TS2, pero esas pestañas no tienen botón de decoración varia | Decoración › Varios |
| Mostradores Old Boys Club y CounterRevolution | — | Superficies › Mostradores |
| VeggiStuf, GazeEase, congeladores Food Shrine, Food Temple y Pole-Air | — | Electrodomésticos › Grandes |
| Cocina del restaurante | — | Electrodomésticos › Grandes |
| Atril del anfitrión | — | Superficies › Varios |
| Plataforma giratoria del concesionario | — | Superficies › Varios |
| Percheros de ropa y de vestidos (normales y de lujo) | — | Almacenaje › Varios |
| Probadores colonial y moderno | — | Almacenaje › Cómodas |

Los 41 están en la colección «Abren Negocios» y en el filtro «Los Sims 3™ Abren Negocios».

## Qué se ha cambiado
- **Catálogo:** `tools/fix_catalog_categories_0374.py` cambia solo los cuatro campos de categoría de cada objeto.
  - s3pi reescribe los 41 objetos de la 0.37.3 idénticos byte a byte.
  - Después de cambiarlos, se comparan el resto de campos de cada objeto: no cambia nada más.
  - Cambian los 41 objetos (la caja registradora solo gana su botón en Estudio).
- **Colección:** `BusinessCatalogCollection.cs` añade la mesa de masajes y el puesto de limonada. También se quitan de la colección al retirar el mod.
- **Filtro e insignia:** `BusinessCatalogProducts.cs` añade los dos. Es la misma lista que decide qué celdas reciben la insignia, así que ahora la mesa de masajes y el puesto de limonada la llevan como el resto.

## Comprobado sin el juego
- **Pruebas:** compila y pasa las 59 suites de regresión.
- **Paquete:** solo cambian la DLL y los 41 objetos. El resto del paquete queda idéntico byte a byte.

## Probado en el juego (OFB Test Bench)
Escenario `catalog`, con el paquete 0.37.3 más la DLL y los objetos de esta versión (corrida final `20261206_011025`, PASS):
- **Categorías nativas:** los 41 objetos devuelven las banderas esperadas.
- **Colección:** 41 de 41 en «Abren Negocios».
- **Filtro:** 41 de 41 en la fila «Los Sims 3™ Abren Negocios».
- **Botones:** 41 de 41 por habitación y 41 de 41 por función.
- **Recorrido:** el banco abre en Comprar el botón de cada uno de los 41 y encuentra su celda en la cuadrícula: 41 de 41.
- **Insignia:** las 41 celdas llevan la insignia de la expansión, la mesa de masajes y el puesto de limonada incluidos: 41 de 41.
- **Vídeo:** se revisaron los cuadros del catálogo; se ve la insignia azul en las celdas del mod junto a las de las expansiones nativas.
- La partida base no cambió y el paquete de producción se restauró al terminar.

## Pendiente de validar por ti
- Abrir Comprar y comprobar a ojo la insignia de la mesa de masajes y del puesto de limonada.
