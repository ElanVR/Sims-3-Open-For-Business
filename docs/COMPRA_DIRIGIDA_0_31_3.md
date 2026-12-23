# Compra dirigida — 0.31.3

La interacción de mercancía física se llama **Comprar**, utilizando la traducción existente en los 23 idiomas. Para un Sim seleccionable y una interacción dirigida, tras llegar al objeto se comprueban fondos, disponibilidad, pertenencia de la visita y generación del mundo; se reproduce la recogida y se reserva el original mediante `Market.TakeForBasket`. Se registra la decisión y se solicita la cola de caja mediante `BusinessSession.BeginCheckout` después de preparar la bolsa. No se ejecutan la barra de interés, el examen nativo ni el diálogo adicional de decisión.

La solicitud de cola queda protegida por `finally` después de crear la reserva, para que un fallo de preparación de la bolsa no deje una compra válida sin posibilidad de pago. Si cambia el mundo o desaparece la visita no se encola una acción antigua. El dinero y la entrega definitiva siguen dependiendo del cobro real y del recibo existente.

Los clientes NPC conservan su ruta completa de examen, interés, decisión y entrada autónoma a caja. El código anterior se compara íntegramente con la base 0.31.2 tras retirar la nueva rama dirigida y revertir únicamente la etiqueta del menú. El caso de un Sim seleccionable con interacción autónoma también conserva el recorrido anterior.

## Inventario

El artículo permanece reservado, fuera del mundo y sin dueño de inventario, hasta finalizar el cobro. La transacción existente entrega el original al inventario personal si lo admite; los objetos no portátiles o rechazados por ese contenedor utilizan el inventario familiar del comprador. No deben entregarse antes de pagar ni clonarse para disimular una entrega ausente.

La revisión local conserva las 125 comprobaciones de entrega, compensación y recibo de `RetailFlowTests`: incluyen originales personales, objetos familiares, varios artículos, capacidad insuficiente, inserciones que devuelven éxito sin conservar el original y reintentos sin cobro doble. La investigación del caso concreto del usuario queda pendiente de una traza de compra PAGADA e identificación del objeto. Las pruebas simuladas no demuestran por sí mismas que haya llegado a su inventario en TS3.

## Alcance y prueba

Solo se modifican `Interactions.cs` y la versión en `Bootstrap.cs`. El empaquetado conserva los otros 4734 recursos de 0.31.2, incluidas las 23 STBL y todos los modelos, animaciones, materiales y layouts. No se alteran `Market`, `Transaction`, los inventarios ni el comportamiento de los NPC.

Las pruebas dirigidas de la interacción aumentan a 20 casos y ejecutan el cuerpo real de `Browse.Run`, incluyendo compra directa sin interés, fondos insuficientes, fallo de reserva, sustitución de mundo y conservación de la consideración NPC. Junto a las 125 pruebas de transferencia, son 145 comprobaciones locales; rutas, animaciones e inventarios nativos se simulan en sus límites.

Etapa de entrega: `D:/TS3_Modding_Build/OFB/player_purchase_0_31_3/`. No sustituir el paquete mientras TS3 siga abierto. La candidata y las pruebas de código no equivalen a una comprobación visual en la partida.
