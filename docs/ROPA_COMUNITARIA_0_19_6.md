# Ropa 0.19.6 — compras del hogar activo en tiendas comunitarias

## Cambios

- La compra genérica de objetos rechaza los percheros y el resto de instalaciones de ropa, incluso si hay una interacción antigua en cola o un registro mal clasificado. Las prendas usan exclusivamente su paquete de ropa; el perchero permanece en el solar.
- Se repara la clasificación de un perchero existente como objeto genérico al actualizar una tienda comunitaria sin propietario. Se conserva la distinción entre establecimientos sin propietario y negocios de una familia.
- En tiendas comunitarias sin propietario, un cliente que considera un perchero ya no reserva todo su catálogo para sí. La reserva física durante el uso del perchero sigue siendo exclusiva. Los negocios con existencias finitas conservan su reserva anterior.
- Al confirmar una compra dirigida de ropa en un solar comunitario, el comprador del hogar activo entra en la cola de pago existente. Se aplica también al comprar para otro Sim y al visitar un negocio comunitario de otra familia. El perchero se libera antes de iniciar la cola.
- El negocio privado conserva su flujo de compra existente. Los propietarios continúan sin comprar su propia mercancía. El cajero y las decisiones autónomas de los NPC mantienen su implementación.
- Las compras públicas comprueban el precio real de la categoría y la cantidad elegidas. Una compra de pijama de §75 no se rechaza por el precio genérico del perchero.
- Se añaden trazas de inicio, acceso, admisión/reserva, categoría/destinatario y paso a caja para localizar una cancelación antes del selector.

## Evidencia y verificación

El ZIP `clothing_0_19_5/20261019_125836_155.zip` registra un pago completo de Tamara Donner y una selección de estilo de ropa. No contiene el intento cancelado del comprador activo; no permite atribuir esa cancelación a una condición exacta del juego.

La auditoría del código encontró tres defectos comprobables: la ruta genérica no protegía el mueble; la compra del jugador acababa con la bolsa sin llamar al inicio de la cola; y la reserva de stock de un NPC podía bloquear un catálogo público físicamente libre. Las pruebas nuevas ejecutan los métodos productivos de compra, admisión, reserva, recogida de prendas y entrada en cola con los límites nativos simulados.

Se cubren compra para sí y para otro, tienda pública sin propietario, visita a negocio comunitario de otra familia, tienda privada, reserva de un NPC, ocupación física, cancelación del selector, presupuesto total, categoría barata, cierre y cambio de mundo durante el selector. Las regresiones de compra de objetos comprueban además que un perchero no entra en el inventario de venta genérica. El pago, las animaciones y la entrega de ropa conservan sus suites existentes.

El paquete solo sustituye el script. Conserva los paneles y sus estados corregidos en 0.19.5, todas las imágenes, modelos, rigs, CLIP y JAZZ. No se ejecuta TS3 durante las pruebas locales.

## Prueba en el juego

1. En una tienda comunitaria, comprar una prenda para el propio Sim mientras otro cliente mira otro perchero o considera el mismo catálogo.
2. Comprobar que se abre el selector, toma la bolsa y pasa a la cola de caja.
3. Repetir con «Comprar ropa para…». Comprobar que paga el comprador y la ropa se entrega al destinatario elegido.
4. Comprobar que los NPC siguen comprando prendas y que los percheros permanecen en su lugar.
5. Contrastar una compra en el negocio privado habitual.

Si falla, ejecutar `ofbcloth dump` tras el intento, cerrar la consola, dejar correr la simulación y usar `Recoger_diagnostico.cmd`. La representación y el flujo completo en el motor requieren la validación del usuario.
