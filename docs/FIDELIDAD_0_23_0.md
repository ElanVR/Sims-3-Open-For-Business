# Indicadores de fidelidad · candidata 0.23.0

## Qué cambia

Los clientes muestran brevemente la estrella original de TS2 con signos verdes al ganar fidelidad y signos rojos al perderla. Las cuatro imágenes (`+`, `++`, `−`, `−−`) proceden de los TXTR/LIFO de la copia local de TS2 y conservan sus píxeles RGBA, incluido el alfa.

La lógica original global `7FD46CD0:04CF`, nodos 34/35 y constantes `0157:3D/3E`, distingue cambios de al menos **10** puntos (un signo) y **50** puntos (dos). Las variaciones menores no muestran indicador. Se usa el cambio realmente aplicado tras limitar la fidelidad a −1000…1000; llegar al límite no produce ganancias visuales ficticias.

El observador común de `CustomerData.Change` cubre ropa, mercancías, restaurante, ventas sociales y Electrón-Ticket, incluidos los cambios con `ChangeAt`. No altera sus reglas de puntuación, dinero, rutas ni animaciones. Cualquier excepción del observador se aísla después de aplicar los puntos.

## Presentación y ciclo de vida

- Indicador de cuatro segundos con aparición, elevación leve y desvanecimiento, mediante el adaptador de HUD de TS3 que ya usa las insignias.
- Posición a la izquierda del indicador de insignias para evitar superponer las dos imágenes.
- Sin controles que intercepten clics; oculto en mapa, Comprar/Construir y diálogos modales.
- Una imagen activa por Sim; las notificaciones consecutivas pendientes del mismo signo se agrupan conservando la intensidad mayor. Los signos opuestos mantienen su orden.
- Colas acotadas y caducidad de ocho segundos: no se acumulan anuncios antiguos. Cierre del mundo y retirada del mod eliminan eventos, controles y colas sin suspender el simulador.

## Organización

- Lógica de intensidad: `modules/shared/customers/CustomerLoyaltyFeedback.cs`.
- Controlador y recursos propios: `ui/customer_loyalty/`.
- Exportación y evidencia original: `D:/TS3_Modding_Build/OFB/loyalty_headlines_0_23_0/`.
- Diagnóstico pasivo: `LOYALTY_HEADLINES` se incluye en la traza de cierre del mundo.

## Verificación y límites

Se comprueban las cuatro imágenes originales, umbrales, saturación, aislamiento de excepciones, signos opuestos, caducidad, transición entre mundos y retirada de controles mediante el código de producción con límites nativos simulados. Las suites de regresión verifican los flujos existentes. El manifiesto de entrega registra los resultados y la conservación byte a byte de los recursos anteriores.

**No se ha ejecutado TS3 para validar esta candidata.** La proyección, el tamaño final y la visibilidad requieren una prueba en el juego. Se portean las imágenes originales y su selección por puntos; el adaptador visual no reproduce el secuenciador de efectos ni el audio original de TS2. La herramienta de toldos conserva el estado de 0.22.2 y sigue pendiente de validación del usuario.

## Prueba en TS3

1. Visita una tienda o restaurante abierto y observa una experiencia que cambie al menos diez puntos de fidelidad.
2. Comprueba la estrella con signos verdes en una experiencia positiva y rojos ante una penalización, por ejemplo una espera larga.
3. Comprueba que la imagen desaparece, los clientes continúan su interacción y los indicadores de insignias siguen funcionando.
4. Guarda el diagnóstico habitual si falta el efecto o queda persistente; no es necesario introducir un truco para activarlo.
