# Percheros y probadores: lógica instalada de TS2

## Fuente y alcance

Inspección de `EP3/TSData/Res/Objects/objects.package` (Open for Business) y de las anulaciones de `EP9` en la instalación Legacy del usuario. Se usa `tools/ts2_reader.py`; no se ejecuta bytecode del juego. El extractor selectivo `tools/research_clothing_logic.py` escribe sólo los grupos de objetos de ropa, el semiglobal de tienda y el semiglobal de probador. Todos los recursos tienen TGI, hash, offset de paquete, tamaño y offsets de cada nodo BHAV en `EP3_logic.json`/`EP9_logic.json`; el resumen está en `logic_evidence.json`.

No se ha interpretado código nativo C++ de los diálogos especiales de ropa. Por eso se distingue lo comprobado en BHAV de los detalles de selección que dependen de esos diálogos. Los metadatos TTAB se conservan sin inventar una decodificación de sus banderas; los nombres legibles proceden de TTAs, y las condiciones aquí descritas de sus BHAV TEST.

## Objetos y grupos

| Objeto principal | Grupo | GUID | Capacidad | Precio catálogo |
| --- | --- | --- | --- | --- |
| Rack Clothing Value | 7F78DB89 | EC48333E | 10 prendas | §2.500 |
| Rack Clothing Value Dresses | 7F66753A | 0CDB971A | 10 prendas | §2.500 |
| Rack Clothing Expensive | 7F8157FB | 4CA1C5CA | 15 prendas | §5.000 |
| Rack Clothing Expensive Dresses | 7FAB1298 | 0CAD684B | 15 prendas | §5.000 |
| Booth Clothing Colonial | 7FA739E2 | CCAD64D1 | Un ocupante inicial; dos para romance | §690 |
| Booth Clothing Designer | 7FA267EF | 6C47BBD4 | Igual lógica | §370 |
| Clothes accessory | 7F865E77 | CC6633B5 | Prop de ropa en manos | No se vende |
| Shopping clothing token | 7FD70E5F | 1085F757 | Prendas elegidas reales | No se coloca |
| Shopping clothing fake for townies | 7F45A2F4 | 70989E6C | Compra simulada NPC | No se coloca |

Los precios de catálogo de esta tabla deben contrastarse con `logic_evidence.json` para el OBJD principal 41A7; el precio de la prenda es distinto del objeto perchero. Semiglobal de percheros: **7FE10572**. Semiglobal de probadores: **7F48AF7A**.

## Stock y precio de los percheros

**El perchero permanece en el mundo, pero su inventario es finito.** No se debe retirar el perchero ni reemplazarlo por el cartel independiente al comprar una prenda. Los racks Value y Expensive tienen modelos `...Empty` y cambian el índice Graphic a 2 al agotarse. Al reponer vuelven a Graphic 1. El perchero agotado sigue siendo el objeto sobre el cual se hace clic para reponer.

La BCON local1001 es `[50,100,10,200,50]` para Value y `[50,100,15,200,50]` para Expensive. Init local1000 llama a semiglobal2050 con valor unitario §200, cantidad inicial/máxima10 o15 y reposición50 por ciclo. STR#0100 identifica los semiattributos:2 CurrentStockLevel,3 MaxStockLevel,4 RestockCountPerLoop y6 RestockPerLoopMultiplier. El precio inicial se forma con el markup normal de BCON global0158 índice3:15%, es decir §230 sobre valor§200. El descuento mayorista inicial de global0159 es10%; costo inicial de reposición por prenda **§180**.

Hay dos caminos de precios:

* **Comunitario sin negocio propio:** BHAV2001 calcula la tarifa de categoría. Diario§200, formal§400, pijama§75, bañador§150, deportivo§50, ropa interior§100. Outerwear§300 existe en EP9 y requiere Seasons. `category_price_evidence.json` documenta los nodos y BCON exactos; `rules_oracle.tsv` se obtiene de esas lecturas.
* **Negocio OFB propio:** BHAV2057 consulta ShoppingGetPrice/ShoppingGetValue del perchero. No llama a2001. Todas las categorías utilizan el precio unitario que configuró el propietario. Por tanto no se debe aplicar la tarifa comunitaria encima del precio OFB.

`2057:n20` resta la cantidad elegida en diálogo, y `n39..43` establece agotado/Graphic2. El NPC normal genera **una unidad**, con `2062:n2` llamando a2053 con Param3 literal1. `2053:n7` descuenta esa unidad inmediatamente, antes de llegar a caja. La ruta de probar ropa no disminuye stock.

Reposición: `2052` calcula `min(faltante,50*(badgeLevel+1))`, con mínimo1 cuando corresponde. `204A` prueba cobrar por unidades hasta el límite o hasta que falten fondos; se repone sólo la cantidad realmente financiada. Normalmente un solo ciclo rellena los racks10/15. Costo por unidad usa ShoppingGetValue y el multiplicador mayorista, no el precio de venta. En Lua `Business - Get Wholesale Discount Value` multiplica el valor por BusinessInfo.getWholesaleMultiplier. BCON0159 descuentos `[10,12,15,19,24,30]` generan costos `[180,176,170,162,152,140]` para valor§200.

El estado de stock vive en semiattributos del objeto; el precio/valor en su SalesTable. Se conservan junto al perchero. Los callbacks al comenzar/finalizar modo vivir (2078/2079) restauran visualización agotada desde stock. En modo edición2079 utiliza umbral50% para ciertas banderas de visualización; no modifica la cantidad real.

El stock se inicializa lleno al colocar el rack. Su Init2050 no establece explícitamente ForSale. Los TEST OFB204E/205E/2061 exigen la bandera de objeto ForSale, y207D/207E adapta la herramienta de venta al inventario del rack. La evidencia visible respalda marcar el perchero con la herramienta. El primitive GenericSimsCall de Init tiene implementación nativa no descompilada; no se atribuye a él una activación automática de negocio.

## Clientes NPC y compra real

**NPC autónomo corriente:**2057 selecciona ruta sin abrir el diálogo de ropa y llama2062, que crea token70989E6C. Ese token conserva precio/valor de la prenda y participa en el flujo de cesta/pago, pero `7F45A2F4:1000 CT HandleShoppingInventory` sólo devuelve Param1. No cambia ropa ni añade un atuendo CAS nuevo a un Townie. Aplicarle automáticamente un uniforme del catálogo después de pagar sería una diferencia con TS2.

**Comprador seleccionable:**2057 utiliza el diálogo especial0x2E de compra. Se determina cantidad/categoría y se crea contenido real de ropa, distinto del fake token. **Suggest Outfit** utiliza2069 y diálogo especial0x31 para seleccionar ropa del cliente indicado. El token real1085F757 tiene `CT HandleShoppingInventory` que invoca GenericSimsCall0x46; el NPC sugerido además puede cambiar su outfit cotidiano al procesar la compra. El propio BHAV no revela toda la representación C++ de cada selección, pero su separación del fake token es inequívoca.

La transferencia definitiva se debe hacer al procesar la compra pagada, conservando la selección en la cesta hasta entonces. Cancelar o abandonar no debe aplicar ropa real. El token está en el inventario de compras; persistencia y reanudación deben mantener identidad del destinatario, categoría y selección, sin compartir ni borrar sus outfits actuales.

El propietario/empleado puede SuggestOutfit sólo estando abierto, con stock>0 y siendo trabajador o familia propietaria (`2063`). El menú de categorías se genera por2064. Comprar ropa para el hogar y sugerir ropa para un NPC son rutas diferentes, y el dinero/selección no deben recaer en el vendedor por error.

## Probar ropa: flujo físico original

La acción pública se inicia en el perchero (`2010`), no mediante una compra desde el probador sin prendas. Guarda categoría anterior, realiza Browse, obtiene ropa con la animación clothesGet y el evento101 crea prop **CC6633B5**. El prop real usa `pileClothe` como modelo (STR#0085 del grupo7F865E77), no `templatePiloClothe`. Se anima con `o2a-clothingRack-carry-pose` y la superposición a2o/c2o-PiloClothe-carry.

Se busca probador libre mediante2020: primero el más cercano, luego otros de categoría52. Se reserva, se camina al slot de entrada y se reproducen simultáneamente actor/cortina de getIn. El actor ocupa el slot interior, se oculta mientras cambia y vuelve a salir con getOut. El perchero ofrece reacción frente a espejo cercano para adultos; los niños tienen ruta/animaciones c2o propias. Finalmente se entra de nuevo para devolver el outfit anterior, se vuelve al perchero y el evento PutClothesBack destruye el prop y limpia la superposición.

Hay rutas de fallo para ninguna cabina libre, ruta fallida, cancelación y prop perdido que restauran ropa y liberan uso. En `2041` del rack y `2018` del probador, **autónomo o Servo omite el cambio efectivo de ropa**: conserva la coreografía, sin diálogo ni reemplazo de outfit. La prueba manual cambia temporalmente y vuelve al original al final. TryOn requiere stock>0 y en EP9 rechaza Bigfoot. Categorías maternity sólo cuando aplica; niños no reciben ciertas categorías de adulto.

Animaciones/slots están en STR#0081/0082/0086/0192 y008F/0090 dentro de la evidencia. Los adultos y niños usan recursos distintos; no se debe escalar una pose adulta y presentar eso como la animación infantil original.

## Probador: funciones adicionales verificadas

TTAs1 del probador lista **TryOn, WooHoo, EndTryOn, TryForBaby, JoinWooHoo, JoinTryForBaby, ReactToWooHoo, PlanOutfit, ChangeOutfit**. End/Plan/Change tienen nombres internos con asterisco y/o TEST oculto; no todos son botones normales accesibles todo el tiempo. `PlayIn` es el nombre interno original de WooHoo, no un juego infantil.

* `2004 PlayIn` requiere probar un ocupante, reservar segundo participante, snap/ruta interior, ocultar ambos, cortina billow aleatoria1..3, terminar efecto, restaurar visibilidad, salir y soltar la reserva. El resultado0 es libre,1 aceptado,2 alternativo,3 rechazado,4 en progreso.
* `2005 TEST` y rack201B comprueban edad adulta (PersonAge>=global0110:3=19), excluyen relaciones familiares1..8, rechazan Bigfoot EP9 y usan ocupación/estado de cabina. `2007 Decision` aplica relación y social: con social>15 acepta LTR>65 oSTR>85, oOutgoing>800 ySTR>50; con social<=15 exigeLTR>70 oSTR>90. Los nodos2/3 de sorteo son inalcanzables desde la entrada; fallar al obtener STR/LTR devuelvefalse.
* `200B TryForBaby` ejecuta PlayIn y sólo luego llama al global0250 PregnancyTryToGetPregnant con parámetro50% (BCON local1002:7); el TEST200C añade PregnancyCanWeGetPregnant al TEST PlayIn.
* `2015/2013` empuja reacciones del público, `2016` registra recuerdos de WooHoo público, `2017` cambios de necesidades, y201B/2019 del probador administran emisores de celos. La ropa original se restablece incluso en las ramas de rechazo.
* `2020 PlanOutfit` y2023 ChangeOutfit usan el mismo catálogo/ropa ya disponible para la familia; no son compras. Sus TEST (201E/2022) verifican ropa de repuesto/categoría y ocultación; no basta con exponer CAS gratis como compra.

**No se encontró en los grupos de estos probadores una interacción propia de robar ropa, gastar bromas, jugar sólo siendo niño o expulsar por botón.** Tampoco sus TTAs la contienen. La animación kickedOut es una salida por rechazo de PlayIn. No se debe inventar esa función y etiquetarla como código original sin una fuente diferente; si el usuario solicita expresamente esas extensiones, hay que describirlas así.

## Adaptación TS3 ya preparada

`src/ClothingRules.cs` contiene reglas numéricas puras y distingue tarifas comunitarias de precio OFB. `tests/ClothingRulesTests.cs` compara la tabla contra fixture extraído y prueba cancelación, última unidad, agotado, reposición parcial por fondos y descuentos.

`src/ClothingOutfits.cs` usa CASDresserMode nativo con un SimDescription temporal cuyos outfits son caches propios. Incluye lease del semaphore nativo, mantiene al comprador/destinatario real intacto, devuelve sólo la selección fusionada de prendas y accesorios, conserva cuerpo/rostro/edad/especie/pelo y almacena destinatario/categoría para una entrega atómica posterior. Ropa interior TS2 usa Sleepwear en TS3 porque TS3 no tiene categoría independiente. Runtime CAS y las escenas físicas requieren prueba en TS3; compilar contra el motor no constituye esa prueba.
