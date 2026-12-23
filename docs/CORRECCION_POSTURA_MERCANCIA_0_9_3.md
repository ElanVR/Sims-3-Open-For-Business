# Bolsa y mercancía — revisión 0.9.3

## Cambios

- La bolsa usa `ICustomCarryable` y el grafo nativo del juego base `CarryTrash`, con el actor `trashpile`. Sustituye la pose genérica de sostener un objeto por la pose nativa de bolsa colgante. Las mallas, texturas y precios de las bolsas originales se conservan.
- Al terminar una compra o recoger una bolsa abandonada se solicita `Exit`, no `ExitNoPut`. Se libera el grafo y la lista de uso; la bolsa se desparenta y la postura propia se retira también cuando queda debajo de una postura social nativa. No se reinicia al Sim.
- La venta no exige `ItemComp`: decoración en repisas y superficies, mesas vacías, puertas, ventanas, computadoras, teléfonos, papeleras y alarmas del catálogo pueden registrarse. Los muebles que no caben en el inventario personal se transfieren al inventario familiar nativo del comprador. La transferencia sigue validándose antes del cobro.
- Los objetos únicos no se duplican; un catálogo que no admite clonación pasa a venta de una sola unidad. Se conservan el padre y el slot de la decoración para reponerla en su sitio.
- Las puertas y ventanas ejecutan el aviso espacial nativo al retirarse, y su reposición vuelve a avisar que alcanzaron una colocación válida.

## Límites que se conservan

No se vende infraestructura del mundo ni los objetos propios de gestión del negocio. Un mueble que sostiene otros productos no se vende con ellos: primero libera la superficie. Tampoco se retiran objetos en uso o contenedores con contenido. No se cobra si el inventario de destino rechaza el objeto.

## Comprobaciones

Compilación contra las bibliotecas instaladas de TS3. Pruebas externas de postura, retirada de bolsa, error de animación, selección/registro de mercancía, clonación de objetos únicos, entrega al inventario familiar y transacciones. Estas comprobaciones simulan las llamadas nativas; no ejecutan las animaciones ni la colocación de pared en TS3.

## Prueba manual

1. Reinicia TS3 y observa un cliente con bolsa durante el recorrido, la cola y el pago. Comprueba el brazo abajo, el agarre del asa y la mano relajada al acabar.
2. Marca decoración sobre una repisa o una mesa. Prueba una mesa vacía, una puerta y una ventana.
3. Comprueba selección, cartel Agotado, pago y reposición; revisa la colocación y los huecos de pared de puertas/ventanas. Evita vender la única puerta de acceso del negocio.
4. Para revisar el destino, cambia al hogar del comprador: los muebles y elementos arquitectónicos deben estar en su inventario familiar.

No se modificaron partidas ni las instalaciones de TS2/TS3. No se necesita volver a colocar los letreros para esta revisión. La alineación visual exacta de la mano y el asa requiere tu prueba en el juego.
