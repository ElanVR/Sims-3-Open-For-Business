# Restaurante: la unidad activa visita como cliente — 0.36.0

Esta entrega separa la visita dirigida del servicio usado por los clientes NPC cuando la unidad activa administra el negocio. Se activa al **pedir una mesa nueva** con un grupo dirigido cuyo líder pertenece a otra unidad doméstica que la propietaria del negocio; también cubre restaurantes públicos sin propietario. Las comidas ya guardadas continúan con su versión anterior para conservar pedidos, platos y cuentas.

## Recorrido

1. Pedir mesa en el podio o al recepcionista asignado. El grupo llega a recepción sin elegir un plato ni pasar por la consideración de compra.
2. El recepcionista saluda al representante del grupo con el apretón de manos original, en una interacción sincronizada con dos participantes. Después conserva la escolta y las reservas de sillas existentes.
3. Los comensales se sientan, consultan la carta con las escenas sentadas existentes y esperan al camarero.
4. El camarero se acerca antes de que el jugador elija comida. Al pulsarlo, estando sentado, se puede elegir el plato propio, uno para todo el grupo, un plato o agua para cada acompañante, o solo agua para el Sim activo.
5. Cuando todos tienen una elección, el camarero toma el pedido. «Terminar de pedir» permite terminar tras especificar solo algunos: el resto recibe la elección automática del restaurante. No se envía nada a cocina por abrir o cancelar la carta.
6. Cocina, servicio, consumo, rondas posteriores, cuenta y limpieza continúan con los controladores existentes. Se conserva la deuda de las rondas anteriores. Una cancelación o fallo de animación no se trata como un pedido completado.

Se valida la identidad de la visita, el camarero asignado, su interacción nativa actual, el solar, la postura sentada y el estado del pedido. Reasignar o sacar al camarero libera su espera; una recarga borra la reserva transitoria del camarero y conserva las elecciones. El saludo solo se reconoce al completar la escena. Las acciones nuevas no se acumulan en los menús: las alternativas por acompañante se expanden al abrirlos.

## Contraste con los originales

Evidencia selectiva en `D:/TS3_Modding_Build/OFB/restaurant_visitors_0_36_0/`, extraída de la instalación local de TS2 Legacy, EP9, que conserva las rutinas de Abren Negocios:

- `7FDFFE55:2067`, «Interaction - Be Seated - Browse»: la rama del Sim seleccionable evita la consideración comercial previa. El mod imponía `MenuReviewed` y `FoodGuid` a todos antes de reservar mesa.
- `7F57A034:100B`, «NPC - Podium Guy - Seat Party»: atención y escolta del grupo.
- Social `7F264EB3`, «Social - Dining - Show To Table»: `1007` reproduce el saludo con `soc-shakeHands-shaker` y `soc-shakeHands-shakee`; la tabla de animaciones también contiene el gesto `NPCRestaurantHost-Seat` que ya usaba la escolta del mod.
- `7FE2EAAA:1017`, «NPC - Server - Order»: el servidor atiende la mesa y consulta el estado de sus pedidos.
- Texto original de ayuda de restaurante, índice 64: sentarse primero y pulsar al servidor cuando llega para pedir por comensal.
- Tabla original de cadenas de acciones, índices 185 y 189: «Pedir para…» y «Terminar de pedir». Se conservan sus traducciones originales para 22 variantes de idioma del mod; griego tiene traducción propia porque TS2 no tiene esa tabla.

Se reutilizan `ElanvrOFB0340HandshakeAdult/Child`, ya presentes en la entrega anterior, con la preparación y devolución de los dos actores del sistema social aceptado. No se regeneran CLIP, JAZZ, mallas, CAS ni fuentes de interfaz. El formateador numérico de localización permanece idéntico; solo crece su árbol de claves y se añaden dos entradas en cada una de las 23 tablas principales. Las otras tablas de texto del paquete se conservan.

## Verificación y límites

Compilación contra las bibliotecas reales de TS3 y comprobación de enlaces del proyecto. Las pruebas dirigidas ejecutan los métodos productivos de tomar pedidos, seleccionar desde la interfaz y validar al camarero, con fronteras nativas simuladas. La regresión conserva los casos de recepción comercial anterior, cuenta, cocina, servicio y recarga y añade los de visita sin selección previa. También se ejercitan los dos participantes y los grafos de saludo con el simulador de escenas existente.

El manifiesto del paquete registra el resultado final de las 59 suites y la comparación posterior de recursos. Estas comprobaciones **no ejecutan el render, las rutas ni el mezclador de animaciones de TS3**. Hace falta comprobar la visita nueva en el juego; no se afirma equivalencia visual completa ni se altera la limitación previa de audio/faciales originales y recetas equivalentes de TS3.

Prueba en juego: activar `ofbdebug on`, visitar un restaurante que no pertenezca a la familia activa y pedir una mesa nueva. Comprobar saludo, escolta y asiento sin ventana de plato en recepción; esperar al camarero y pulsarlo para pedir. Repetir con un acompañante y cancelar una selección. Las trazas añaden `visitorFlow`, `welcomed`, `takingOrder`, `orderSubmitted`, `VISITOR_WELCOMED`, `VISITOR_WAITER_READY` y `VISITOR_ORDER_SUBMITTED`. Respaldo: entrega completa 0.35.38.
