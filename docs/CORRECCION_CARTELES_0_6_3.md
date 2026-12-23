# Abren Negocios 0.6.3: carteles y cajeros contratados

## Lo observado

Las capturas muestran que la mercancía retirada permanece como plantilla translúcida al activar la herramienta de venta, pero no se ven los carteles. Los registros de la prueba con 0.6.2 confirman que se crean objetos de cartel y que están en el mundo, en la posición del producto. Esto sitúa el fallo de los carteles en el modelo cargado por TS3; no demuestra que todas las partidas tengan el mismo estado.

## Corrección de los modelos

- Los bloques nuevos VBSI usan la clave interna nativa `(0,0,0)`. La biblioteca devolvía `0xFFFFFFFF` como tipo genérico de estos bloques y el conversor lo había serializado como tipo del recurso.
- Se conserva el orden, el nombre y el shader de los grupos del modelo nativo: sombra y geometría visible. Las dos superficies visibles de TS2, que usan el mismo atlas, se fusionan en un solo grupo visible. Se conservan sus vértices, caras, normales y coordenadas de textura.
- Se preservan los identificadores privados originales de materiales, sin convertir distintos materiales en la misma clave interna.
- Se conserva la paleta y el SKIN original por nivel de detalle. No se cambia el identificador de catálogo de los cinco carteles, para que los ya guardados carguen el modelo nuevo.

La sombra plana nativa se conserva como parte del modelo donante y puede no coincidir exactamente con la silueta de TS2. Esta revisión no incorpora una nueva malla de sombra dinámica.

Referencia técnica sobre el orden de los grupos y la invisibilidad: [TS3 Meshing FAQ](https://modthesims.info/wiki.php?title=Tutorials:TS3_Meshing_FAQ). El formato y las claves también se comprobaron contra los modelos locales de TS3.

## Corrección del pago con empleados de otros hogares

El pago heredaba la sincronización de `ShoppingRegister.BuyWithRegister`. Las pruebas sociales ordinarias pueden considerar no disponible a un NPC que está cumpliendo un trabajo protegido. El Sim seleccionable tiene una excepción en esa lógica del juego, lo que concuerda con la diferencia comunicada.

Ahora el cobro sigue la ruta, interacción enlazada y animación nativas, omitiendo esa prueba social solamente después de validar la reserva del cobro, la generación de la sesión, el cliente, el cajero y la caja. El empleado conserva el bloqueo de distracciones. Un fallo de ruta o sincronización no cobra la compra y libera el intento para volver a intentarlo. La parte del cajero no liquida la venta por segunda vez.

## Comprobación y límites

La compilación usa las bibliotecas locales de TS3. Las pruebas externas comprueban el flujo de retirada, reposición y pago; los casos del cobro sincronizado usan dobles del simulador. La inspección binaria independiente compara geometría, índices, texturas, rig y estructura de los modelos. Estas comprobaciones no ejecutan TS3 ni confirman la apariencia dentro del juego.

## Prueba dentro del juego

1. Carga la tienda con la revisión 0.6.3. Sal de la herramienta de venta para comprobar la apariencia normal.
2. Deja que un cliente tome un artículo nuevo. Debe aparecer el cartel inmediatamente, antes del pago.
3. Haz clic en el cartel y usa **Reponer mercancía**. Comprueba que vuelve el artículo a su posición y que se retira el cartel. Comprueba también los carteles de la partida guardada.
4. Asigna a la caja un empleado de otro hogar y deja que un cliente pague. Debe ir al lado del comprador, ejecutar el intercambio y liquidar una sola vez.
5. Si un cartel sigue invisible o un pago se atasca, conserva los nuevos `ScriptError` y comunica qué producto/cajero estaba implicado.
