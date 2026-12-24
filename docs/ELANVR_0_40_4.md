# Abren Negocios TS3 — 0.40.4

Esta versión corrige tres problemas que reportaron los jugadores. Es un único `.package` completo que sustituye a 0.40.3, sin DLL aparte en Overrides. Instálala con el juego cerrado.

## Lo que cambia

### Tiendas: los clientes ya pasan a caja
- Con **3 productos** en la cesta, el cliente va a caja.
- Si lleva **entre 150 y 180 minutos del juego** comprando, también va a caja aunque esté entretenido con otra cosa. El límite exacto cambia de un cliente a otro para que los grupos no lleguen todos a la vez.
- Si se le acaba el tiempo sin haber elegido nada, se va. En un negocio mixto pasa al siguiente servicio en lugar de irse.
- El tiempo vuelve a empezar después de pagar, si el cliente sigue comprando.
- La regla solo actúa mientras el cliente está comprando. No afecta a quienes están en el salón, en el restaurante o en una visita con entrada.

En el banco de pruebas, el primer producto tardó entre 85 y 105 minutos en elegirse. Los clientes normales terminaron solos con 1 o 2 productos hacia los 140–155 minutos, sin que interviniera el límite. Ninguno pasó más de 3 horas comprando.

**Corregido además: la fila de la caja.** Cuando el cajero atendía enseguida a un cliente, el siguiente de la fila se colocaba en el puesto de pago y le bloqueaba el paso. El cliente bloqueado acababa yéndose sin pagar. Era un fallo anterior: se registró en bancos del 3, 13 y 15 de diciembre. Ahora quien espera cuenta también al cliente que está pagando en esa caja.

### Restaurante: el host ya no se queda parado
Al leer la carta, el 15 % de los clientes NPC pide ayuda a un vendedor. Los restaurantes casi nunca tienen vendedor y el dueño suele estar ocupado, así que el cliente esperaba **45 minutos del juego** en la recepción. Mientras tanto el host seguía reservado para él, y todos los grupos de detrás, incluido el del jugador, esperaban.

Ahora:
- **Sin vendedor ni dueño en el solar:** la petición se anula al momento y el cliente sigue leyendo la carta.
- **Solo está el dueño:** tiene 10 minutos para atender.
- **Hay un empleado de ventas:** se mantiene la regla de siempre.

### Restaurante: el mesero platica con la mesa
Como en Los Sims 2 (rutinas 1017/1018 del mesero), el mesero conversa con los clientes mientras esperan para pedir. Usa las piezas nativas de la charla de TS3:
- globo con un tema de conversación y gesto de hablar;
- en los turnos de escuchar, el globo del cliente y su reacción;
- una pequeña subida de relación.

Siempre hay al menos una ronda al llegar a la mesa, y se alterna hablar y escuchar mientras el grupo elige (hasta 10 ciclos). Solo anima el mesero: el cliente sentado nunca se interrumpe.

### Restaurante: el mesero en reposo limpia vasos y mesas
Se han portado las animaciones originales de Los Sims 2 `a-idle-server-cleanGlass` y `a-idle-server-cleanTable`. Cuando no tiene nada que hacer, el mesero limpia un vaso en su puesto o una mesa libre cercana, como mucho una vez cada 20 minutos del juego. Lavarse las manos sigue igual.

## Validación
- **Pruebas automáticas:** 59 de 59 suites pasan. El catálogo de textos y la estructura del proyecto son correctos.
- **Banco de tienda:** se hicieron 3 partidas para ajustar la regla de caja.
- **Banco de restaurante:**
  - Charla en las 5 mesas, con globo y animación.
  - 9 animaciones de limpiar, sin errores. En vídeo se ve al mesero limpiar la mesa; limpiar el vaso no se llegó a ver en cámara.
- **Fallos del banco que ya existían el 17/12 y no causa esta versión:** los clientes de prueba con nombre no llegan a entrar, y la cocina del escenario con empleados contratados queda tapada.
