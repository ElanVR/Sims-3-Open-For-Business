# Abren Negocios TS3 0.38.18: ir al negocio desde otro solar

Paquete único que reemplaza al 0.38.17. Solo cambia la DLL.

## Novedad de la 0.38.18
Si tu Sim estaba de compras en una tienda y eliges una opción de otro negocio (por ejemplo, de tu propia tienda), al salir de la primera ya no se cancela el viaje.

## Qué cambia
Como en TS3 nativo, tu Sim ya puede usar los objetos de un negocio aunque esté en otro solar.
Al elegir la opción, primero viaja al negocio con el sistema normal del juego (coche, taxi o andando) y luego la hace allí.

- **Opciones de cliente**, en cualquier negocio abierto: mirar y comprar ropa, probársela, comprar limonada, pedir un masaje, pedir un cambio de imagen, comprar en la tienda de mascotas, sentarse en el restaurante y comprar entrada.
- **Opciones de dueño**, solo si el negocio es de tu unidad doméstica: poner a la venta o retirar artículos, cambiar precios, reponer, el cartel de abrir/cerrar y convocar empleados, asignar la caja, los expositores, fabricar, y gestionar la limonada, los masajes, la peluquería y la tienda de mascotas.
- Los menús que aparecen a distancia son los mismos que verías estando allí.
- Si al llegar la opción ya no se puede usar (por ejemplo, el negocio cerró o se agotó la ropa), no se hace y no se cobra nada.

## Lo que no cambia
- Los Sims que maneja el juego y las decisiones autónomas siguen igual: solo viajan las opciones que eliges tú.
- La gestión a distancia con el móvil o el ordenador sigue sin viajar.
- Las opciones que antes funcionaban a distancia sin moverse (precios desde la caja, asignar caja, expositores) ahora viajan primero.

## Diferencia con TS2
En TS2 solo podías usar lo que había en el solar que visitabas. Esto es el comportamiento nativo de TS3 y lo pediste tú.

## Validación
- Pasan las 59 baterías y las pruebas del probador.
- Banco en el juego (0.38.17): el viaje como cliente funciona (llega y mira la ropa) y el viaje del dueño funciona desde un solar vacío.
- Banco en el juego (0.38.18, 20261209_151904): PASS. Desde casa viaja a la tienda ajena y mira la ropa; desde esa tienda, «Retirar de la venta» lo lleva a casa y retira el artículo.
- **Pendiente:** que lo pruebes tú en tu partida.
