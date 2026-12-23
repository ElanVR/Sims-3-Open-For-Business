# Restaurante: menús del cliente sobre los empleados — 0.36.6

Actualización sobre la 0.36.5 exacta. Hace que lo que ve un **cliente**, al visitar un restaurante que no le pertenece, coincida con TS2 cuando pulsa sobre el recepcionista, el camarero, el cocinero, otros Sims o el podio. No cambia los menús del dueño ni sus herramientas.

## Referencia original (TS2 EP9)

Menús dinámicos del recepcionista (`7F57A034:1003`) y del camarero (`7FE2EAAA:1002`), más los Test del podio (`7FDFFE55:201E/205B/203E`). Textos de la tabla global `STR# 0x12E` (185–224).

| Momento | Recepcionista | Camarero |
| --- | --- | --- |
| Sin mesa todavía | Pedir mesa · Pedir sitio en la barra | Pedir mesa · Pedir sitio en la barra |
| Ventana de pedido (estado 2) | — | Pedir para mí, para otro o para todos · agua · cambiar el pedido · Elección del chef · Terminar de pedir |
| Esperando o comiendo (estados 3/4) | nada | nada |
| Final, cancelado o pedido caducado (5/99) | Pagar factura §X (o «Renunciar a asiento» con cuenta 0) · Utilizar cupón · Irse sin pagar | lo mismo + Pedir (otra ronda) |

El cocinero, los demás comensales y los Sims del solar no ofrecen nada de restaurante. El podio deja pagar, usar un cupón o irse sin pagar en cualquier momento.

## Cambios

- **Pagar / Renunciar a asiento, Utilizar cupón e Irse sin pagar**, para un cliente: en el podio en cualquier momento; en el recepcionista y el camarero solo en los estados 5/99. Ya no aparecen en el cocinero, en otros Sims ni en las mesas.
- **Etiqueta de la cuenta** como en TS2: «Pagar factura {importe} §», o «Renunciar a asiento» cuando la cuenta es 0. Los textos de los 22 idiomas de TS2 se leen del paquete original; el griego es propio.
- **Camarero**: ofrece también «Pedir mesa», «Pedir sitio en la barra» y «Utilizar cupón», como en TS2.
- **«Pedir mesa para el grupo»** ya no se ofrece al cliente: «Pedir mesa» sienta a todo su grupo nativo, igual que el único Be Seated de TS2. Se conserva para el dueño.
- Sin cambios: la ventana de pedido, «Pedir» otra ronda, «Dar propina» (212F/2130) y los sociales de mesa entre comensales.

Fuera de alcance: las sociales de ventajas de negocio (Red, Evaluar, Animar, Discurso, Influenciar, Transmitir) dependen de las ventajas del Sim y no son del restaurante.

## Pruebas

- `tools/verify_restaurant_customer_menus_0366.py`: ejecuta las funciones de producción con la tabla anterior. Se combinan 7 objetivos (podio, recepcionista, camarero, cocinero, comensal, otro Sim y mesa) con los estados 0–99, en 63 comprobaciones. También verifica que el código está conectado y que los textos están localizados. Cinco mutantes rechazados.
- Regresión completa: 59 suites.

## Entrega

Paquete completo único sobre la 0.36.5 exacta: DLL y 23 STBL principales (dos mensajes añadidos); el resto, idéntico byte a byte. Respaldo: 0.36.5. Instalar con TS3 cerrado.

**Pendiente en el juego:** comprobar los menús radiales en cada fase (sin mesa, pidiendo, esperando o comiendo, y al final).
