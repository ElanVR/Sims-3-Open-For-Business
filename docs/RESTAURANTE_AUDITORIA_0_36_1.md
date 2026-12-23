# Visitas al restaurante: auditoría de cobertura — 0.36.1

Esta entrega completa casos omitidos en 0.36.0 para la unidad activa que visita un restaurante ajeno, incluido uno público sin dueño. Las visitas nuevas conservan `VisitorFlow`; las comidas guardadas anteriores no se convierten y los clientes NPC y las comidas dirigidas del propietario mantienen su recorrido existente.

## Cobertura revisada

| Parte del recorrido | Comportamiento y resultado de la revisión |
| --- | --- |
| Solicitud | Pedir mesa en el podio o al recepcionista; incluir la cita/salida nativa presente. La selección explícita de acompañantes sigue disponible. No elegir comida en recepción. |
| Mesa o barra | Añadida solicitud explícita de asiento en barra. Las mesas y las islas con taburetes se seleccionan por separado para visitantes. Reservar capacidad real antes del saludo; si no alcanza, comunicarlo y liberar la visita sin apretón de manos ni asientos retenidos. |
| Recepción y escolta | Conservar el saludo original de dos actores, la escolta y la reserva por silla. Un saludo cancelado no se considera completado. La reserva sigue perteneciendo al mismo grupo y se libera con él. |
| Carta y preferencias | Leer la carta sentado antes del pedido, sin barra de interés comercial. Mostrar la preferencia alimentaria nativa si figura en la carta; el pensamiento no elige ni cobra el plato. |
| Camarero | El camarero debe llegar y estar tomando el pedido de esa mesa. Revalidar identidad, rol, solar, postura y propietario de la acción tras cerrar la ventana de selección. |
| Selección | Plato propio, para el grupo o para un acompañante; agua individual; cambiar la elección antes de enviarla; terminar de pedir completa las elecciones restantes. Cancelar el selector no envía nada a cocina. |
| Cocina y servicio | Mantener abastecimiento, cocción, calidad, bandeja, entrega, consumo, propinas y limpieza existentes. No cambiar sus probabilidades o animaciones en esta auditoría. |
| Rondas adicionales | Añadido «Pedir más»: limpiar los platos anteriores, conservar la deuda y volver a esperar al camarero antes de elegir. Reiniciar la lectura de carta y los indicadores de la nueva ronda. El flujo anterior elegía primero y llamaba después. |
| Agua sin comida | Una visita que solo pide agua conserva su mesa al terminar. Puede pedir otra ronda o finalizar la cuenta de importe cero explícitamente. No cerrar la mesa automáticamente como un cliente NPC. |
| Cuenta | Conservar deuda entre rondas y recibo único. Pagar desde la visita no encola una acción genérica que obligue a abandonar la postura sentada. Conservar invitaciones, pago normal e intento de irse sin pagar. |
| Cupón | Nueva recompensa física para una cita/salida nativa que haya incluido una comida real. Una sola tirada por episodio, entrega por correo, recogida nativa, canje desde el podio/recepcionista y un cupón para cubrir la mesa. Sin caducidad, cobro duplicado ni reembolso ficticio al dueño. |
| Fallos y recarga | Mantener recuperación del camarero, reservas, platos y cuentas. Recuperar entrega de correo incompleta sin duplicar el objeto; no inventar el resultado de una cita interrumpida. Limpiar referencias al retirar el mod y detectar cupones en otros mundos. |
| Menús e idiomas | Registro idempotente de las nuevas acciones. Ocho textos en los 23 idiomas; seis reutilizan las traducciones originales de TS2, con griego propio; dos rótulos son traducciones propias documentadas. Conservar todas las entradas anteriores y el formateador numérico seguro. |

## Originales contrastados

La evidencia procede de la instalación local de TS2 Legacy, `EP9/TSData/Res/Objects/objects.package`, que conserva estas rutinas de Abren Negocios. Los índices, textos y hashes extraídos están en `D:/TS3_Modding_Build/OFB/restaurant_audit_0_36_1/`; el recorrido anterior también está documentado en [0.36.0](RESTAURANTE_VISITANTES_0_36_0.md).

- `7FDFFE55:2067`: el seleccionable evita la consideración de compra previa a sentarse.
- Social `7F264EB3:1007` y sus textos: apretón de manos y rechazo por falta de mesas.
- `7FDFFE55:200D`, `204D/2053`: selección de mesa y solicitud explícita de barra.
- `7F1F9E13` y `7F38AAD5:1014/1015`: otra ronda devuelve el controlador al estado de esperar pedido; no selecciona la comida por adelantado.
- `7FDFFE55:205A/205B`: buscar un cupón en los inventarios del grupo y canjearlo. La rutina global `7FD46CD0:0452`, parámetro 2 igual a −1, pone el importe a cero; no paga un importe inventado al propietario.
- `7F9EE20D:2031` y BCON 1012 de citas/salidas: premio de cupón al finalizar una salida que incluyó restaurante. Los siete porcentajes originales son `0, 0, 0, 15, 20, 35, 50`.
- CTSS `7F6D880B:07D0`: nombre y descripción originales del vale, incluida su ausencia de fecha de caducidad.

## Adaptaciones y límites explícitos

El usuario autorizó usar las valoraciones nativas de las citas y salidas de TS3. Sus tres resultados se corresponden con **malo: 0 %, normal: 15 %, bueno: 50 %**. No se presenta esto como un medidor de siete grados idéntico al de TS2. Se escuchan los resultados de cita y salida excelente; la salida neutral, que no emite evento, se reconoce al finalizar el grupo y se distingue del estado negativo nativo, incluso cuando este renueva una instancia anterior.

El cupón usa el objeto de papel y el transporte de correo nativos de TS3, con una clase privada de objeto de papel del mod. No hereda la importación de Coupon, que rechaza cupones sin comercio o alarma de caducidad: conserva su inventario y tooltip nativos, y serializa los tres campos privados mediante la exportación/importación de GameObject. Evita el descuento de madriguera y la caducidad de tres días de los cupones normales. Se coloca en el correo invisible para que lo entregue el sistema postal; no aparece directamente en el inventario. La hora concreta depende de la entrega postal nativa, no de un temporizador postal idéntico al de TS2. Su aspecto es el papel de TS3, no una malla nueva de TS2. El canje consume un único objeto presente en el inventario de un comensal y condona la cuenta pendiente de la mesa; el tratamiento existente de propinas se conserva.

Las recetas, preferencias alimentarias y situación de grupo son las de TS3. No se regeneran los modelos, CLIP, JAZZ ni layouts aceptados. Las limitaciones anteriores de audio y expresiones faciales originales no se declaran resueltas por cambios de lógica.

## Verificación y entrega

Compilación contra las bibliotecas reales de TS3, comprobación de los 284 enlaces de fuentes y ejecución de las 59 suites de regresión. Las pruebas dirigidas ejecutan el coordinador y contabilidad (89 comprobaciones), rondas (43), toma y selección del pedido (40) y recompensa/correo/canje (37), además de ocho comprobaciones del intercambio de datos del papel al exportar/importar. Seis controles negativos compilados deben ser rechazados: selección previa al camarero, pedido antes de atender, resultado de ventana obsoleto, probabilidad incorrecta, premio duplicado y canje de correo sin recoger.

El empaquetado verifica después de escribir los 7063 recursos: reemplaza solo la DLL y las 23 STBL principales. Los otros 7039 recursos, incluidos todos los modelos, CLIP y JAZZ, permanecen idénticos a 0.36.0. Las otras 69 tablas STBL también quedan idénticas. Respaldo completo: 0.36.0.

Estas pruebas tienen fronteras nativas simuladas: **no prueban render, rutas, mezcla de animaciones, llegada del cartero ni persistencia del motor en una partida real**. La entrega queda como candidata hasta esa comprobación. No se afirma que toda la funcionalidad sea visualmente 1:1 por haber pasado las pruebas.

Para la comprobación nativa, visitar con `ofbdebug on`: mesa normal, barra, falta de asientos, cita/grupo, cancelación y cambio del plato, agua, segunda ronda, cuenta y cupón recogido del buzón. Las trazas incluyen `VISITOR_NO_SEATS`, `VISITOR_ORDER_MORE_REQUESTED`, `NEXT_COURSE`, `DINING_COUPON_ELIGIBLE`, `DINING_COUPON_ROLL`, `DINING_COUPON_MAILED` y `COUPON_REDEEMED`.
