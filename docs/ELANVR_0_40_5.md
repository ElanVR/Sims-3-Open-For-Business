# Abren Negocios TS3 — 0.40.5

Esta versión atiende tres peticiones de los jugadores. Es un único `.package` completo que sustituye a 0.40.4, sin DLL aparte en Overrides. Instálala con el juego cerrado.

## Lo que cambia

### Restaurante: «Esperando a ser atendido»
Cuando tu Sim llega al podio y espera al recepcionista, en su cola aparece la interacción **«Esperando a ser atendido»**.
- Termina sola en cuanto el recepcionista empieza a atender a tu grupo.
- **Si la cancelas, tu Sim sale de la fila y la petición de mesa se anula por completo.** También se anula si cancelas el paseo hasta el podio («Presentarse en la recepción»).
- Para volver a comer, pide mesa otra vez en el podio.

### Restaurante: el mesero recoge el plato con el cliente sentado
Como en Los Sims 2, el mesero puede llevarse el plato aunque el cliente siga en la silla.

Antes fallaba porque la limpieza de platos de TS3 llega al plato a través de la silla. Con el cliente sentado, el mesero se quejaba de que no tenía sitio. Además, la limpieza nativa recogía después todos los platos vacíos de la sala, también los de otras mesas ocupadas.

Ahora, si hay alguien sentado a la mesa:
- el mesero se coloca junto al plato y lo levanta sin pasar por la silla;
- lo lleva directamente al lavavajillas o al fregadero.

Si la mesa ya está vacía, la limpieza sigue siendo la nativa de siempre.

### Negocios mixtos: interacciones en gris en lugar de ocultas
Mientras tu Sim usa un servicio del negocio, los demás servicios ya no desaparecen. Se ven **en gris**, y al pasar el ratón explican por qué:
- «Termina tu visita al restaurante para poder hacer esto.»
- «Termina tu servicio de estilismo para poder hacer esto.»
- «Paga primero tu compra en la caja para poder hacer esto.»

Afecta a:
- comprar productos;
- mirar y comprar ropa, y la ropa sugerida;
- examinar y comprar mascotas;
- pedir un servicio de estilismo;
- pedir mesa en el restaurante.

Lo que se bloqueaba sigue bloqueado; solo cambia cómo se muestra. Lo que no tiene que ver con otro servicio, como un negocio cerrado o un producto agotado, sigue oculto como antes.

Los cuatro textos nuevos están traducidos a los 23 idiomas del mod.

## Validación
- **Pruebas automáticas:** 59 de 59 suites pasan. El catálogo de textos y la estructura del proyecto son correctos.
- **Banco de restaurante:**
  - Al llegar al podio aparece «Esperando a ser atendido» en la cola del Sim. Al cancelarla, la petición se anula por completo. Después el Sim vuelve a pedir mesa, come y paga con normalidad.
  - El mesero recogió platos con los clientes todavía sentados, sin quejarse de falta de sitio, y los llevó al fregadero y al lavavajillas.
  - De paso se vio en vídeo al mesero limpiando un vaso en reposo, la animación que quedó pendiente en 0.40.4.
- **Fallo del banco que ya existía el 17/12 y no causa esta versión:** los clientes de prueba con nombre no llegan a entrar.
- **Sin comprobar en el juego:** cómo se ven las interacciones en gris de los negocios mixtos. El banco no tiene un escenario mixto con el ratón.
