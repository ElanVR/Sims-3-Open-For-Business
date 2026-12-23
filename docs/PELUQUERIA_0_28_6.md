# Peluquería: interacciones originales y colas de TS3 — 0.28.6

## Investigación

Se releen los TTAB, BHAV y BCON originales de Chair - Salon, grupo
`7FD73C8F`, en los paquetes locales EP3 y EP9 de Los Sims 2. El staging
`D:/TS3_Modding_Build/OFB/salon_interactions_0_28_6/research` conserva
los recursos decodificados, sus TGIs y SHA-256. El menú TTAB tiene nueve
entradas internas; algunas producen nombres dinámicos y no son nueve
botones visibles. La venta del servicio usa también Social - Show Object
`70776F86`, grupo `7F53EAC7`, y el controlador general de compradores.

| Original | Adaptación en TS3 |
| --- | --- |
| Buy Makeover / Buy Makeover from | Interacción normal encolada, con precio y elección de estilista |
| Ask for Free Makeover from | Petición gratuita fuera de negocio y de solares comunitarios |
| Be Employee 100C / Back to Work 100B | Ser estilista junto al sillón; cede el turno al servicio y vuelve después |
| Offer Free 1008 | Oferta gratuita directa con estilista voluntario; sin conversación de venta ni tirada |
| Sell / Show Chair 1028 | Conversación de venta, aceptación por insignia de ventas, relación y ánimo |
| Browse / Buy 1012 | NPC considera el precio con las ecuaciones de compra originales; decide al llegar a 99 |
| LookForMakeover 100F / Wait 1004 | Reserva del siguiente turno y espera limitada; no cobra al esperar |
| Set Price / Assign Stylist | Precio por sillón y empleado asignado, preservados al guardar |

La [guía oficial publicada](https://www.scribd.com/document/53211579/The-Sims-2-Open-for-Business-Prima-Official-eGuide)
describe las opciones y el pago en el sillón. Los recursos originales son la
referencia para los umbrales y las ramas de ejecución. No se añaden reglas
de suciedad ni cambios numéricos de higiene que no estén demostrados en
estos recursos. Tampoco se altera el cobro confirmado del mod basándose
en una rama Selectable aislada sin resolver su presupuesto y contexto.

## Correcciones de entrada

Antes, Pedir cambio de imagen era inmediato: si el empleado estaba ocupado
no se creaba ninguna acción de cola. Ahora la petición se encola primero y
resuelve al estilista al ejecutarse. Espera sin reservar el servicio ni dinero;
respeta cancelación, cierre, fondos, generación y el siguiente cliente de la
misma silla. No puede elegirse al propio cliente como su estilista ni tomar
un trabajador cuyo deber sigue activo en otro sillón.

Una visita pagada puede pedir otro servicio utilizando el rollover existente
de recibos, solo después de liberar las reservas y comprobar las deudas.
El recibo anterior permanece completado e inmutable. Las prendas, cestas,
comidas y pagos todavía pendientes impiden ese rollover.

Los enlaces repetidos del objeto eliminan todas sus definiciones anteriores,
conservan interacciones ajenas y añaden una sola copia del menú. Se retira
la opción de convertir todas las ofertas del sillón en gratuitas; los valores
guardados previamente se siguen leyendo para compatibilidad.

## Servicio y editor

Se mantiene la secuencia original Start1, Start2, Loop inicial, editor cuando
corresponde, restantes ciclos por insignia y resultado Good/Bad. Se conservan
las peticiones globales 0.28.5 y la recuperación de listas de uso al cargar.
El servicio usa 5/4/3/2 ciclos según cosmetología, los umbrales originales de
fallo y un premio de insignia al completar el trabajo. No requiere caja.

El nodo15 de Makee1007 vuelve al nodo17 tanto al aceptar como al cancelar
Change Appearance. Cancelar el editor ahora descarta el preview y continúa
el servicio con el aspecto anterior. Un error real del editor, guardado,
mudanza o mundo obsoleto sigue abortando el servicio. Un éxito entre NPCs
sin editor conserva su aspecto, como la rama original. Un mal resultado
sigue aplicando el aspecto fallido. El visor 3D aceptado no se modifica.

## Verificación y límites

Se compilan las fuentes contra las referencias reales de TS3. Hay pruebas
de petición/espera/rollover/cancelación, turnos de trabajo, ofertas y rechazo,
barra de compra, transacción y modal con el XML real. Los controles negativos
rechazan la entrada inmediata anterior, perder el rollover, aceptar siempre
las ventas, ignorar generaciones y añadir una conversación a las ofertas gratuitas.
El gate exige también las 59 suites generales.

Solo cambia la DLL: los otros 4160 recursos del paquete quedan idénticos.
Los clips, modelos, orientación, swatches y layouts aceptados no se generan
de nuevo. La integración adapta las colas, situaciones y autonomía de TS3;
la periodicidad de mantenimiento no es la VM de TS2. Las pruebas gestionadas
simulan las fronteras nativas: no certifican rutas, sincronización ni dibujo.
La validación de un servicio completo en TS3 sigue pendiente.
