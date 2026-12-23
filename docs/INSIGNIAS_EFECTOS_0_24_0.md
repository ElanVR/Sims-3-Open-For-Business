# Efectos de insignias en el servicio · candidata 0.24.0

## Comparación con el original

La comparación utiliza las bibliotecas instaladas de TS2 Legacy Collection, tanto EP3 como EP9. La etapa `D:/TS3_Modding_Build/OFB/badge_effects_0_24_0/original/` conserva las rutinas, constantes, identificadores y hashes. Las decisiones se contrastan ejecutando sus operandos SimAntics en un intérprete de pruebas con límites nativos explícitos. No se ejecutó TS2 ni TS3 para esta comprobación.

### Caja

Las rutinas `7FDE81DC:2016/2017`, junto con `BCON 2004`, establecen:

| Insignia | Gestos al registrar la compra | Presupuesto del contador original |
| --- | --- | --- |
| Ninguna | Dos variantes torpes, elegidas al azar | 500 ticks |
| Bronce | Las dos torpes y las dos hábiles, elegidas al azar | 350 ticks |
| Plata | Dos variantes hábiles, elegidas al azar | 200 ticks |
| Oro | Dos variantes hábiles, elegidas al azar | 100 ticks |

Antes, el mod agrupaba ninguna/bronce y plata/oro, alternaba dos gestos y hacía un ciclo por artículo. Ahora utiliza el selector original y un presupuesto por transacción. El inicio cuenta dentro de ese presupuesto; se completa al menos un ciclo y se comprueba el contador al terminar cada ciclo, como en TS2. La transferencia sigue siendo una sola operación para toda la cesta.

La adaptación del contador utiliza las duraciones de las animaciones originales a 30 ticks por segundo. El motor de TS3 reproduce los clips convertidos y controla su sincronización; los tiempos observados bajo su planificador deben comprobarse en el juego.

El inicio de ambos Sims utiliza las secuencias Low originales. Desde bronce, el cajero y el cajón usan su secuencia High al recibir el dinero. En EP3 y EP9, la rutina del comprador compara el nivel con el literal 500 y sigue usando su secuencia Low para los niveles 0–3. Esta comparación se conserva. Las pistas más cortas mantienen su última pose hasta que termina el comprador, con los eventos de dinero originales intactos.

Cada variante tiene dos nombres de estado equivalentes que se alternan. Así, dos elecciones aleatorias consecutivas del mismo gesto solicitan estados distintos a SACS. Los ciclos son finitos; no dependen de un bucle de animación permanente ni de un temporizador independiente.

### Reposición

Para mercancía general, `7F905E60:1002`, `BCON 1000`, prescribe **4/3/2/1 ciclos** para ninguna/bronce/plata/oro. `100A` elige al azar uno de los tres gestos del portapapeles. Se sustituyen la elección fija por insignia y el temporizador aproximado de 12/9/6/3 por esos ciclos finitos. La cancelación conserva la mercancía pendiente y la sustitución exige completar los eventos del bolígrafo y portapapeles.

La ropa tiene una regla distinta: `7FE10572:2052` repone el incremento del perchero multiplicado por `nivel + 1` en cada lote. Se conserva esa cantidad y se calcula el número de ciclos necesarios para la cantidad que el negocio puede pagar. Los percheros normales actuales caben en un lote incluso sin insignia; no se les añade artificialmente la regla de cuatro ciclos de la mercancía general.

### Ventas automáticas y dirigidas

Los requisitos de las técnicas dirigidas ya coinciden con las comprobaciones del original: descuento desde bronce, venta insistente desde plata y deslumbrar desde oro. Las tablas de aceptación, interés y fidelidad existentes se contrastan de nuevo con los recursos originales y se conservan.

Se completa el selector de los vendedores automáticos, que antes siempre usaban venta básica. `7F4A60B2:1041`, `BCON 1004`, y la tabla de acciones del Sim establecen:

| Insignia | Básica | Insistente | Deslumbrar |
| --- | --- | --- | --- |
| Ninguna | 100% | 0% | 0% |
| Bronce | 100% | 0% | 0% |
| Plata | 75% | 25% | 0% |
| Oro | 50% | 30% | 20% |

Los clientes que solicitan ayuda siguen recibiendo ayuda. Tener una técnica disponible no garantiza su aceptación; se aplican los efectos positivos o negativos originales de la técnica utilizada.

### Fidelidad y paciencia

La afirmación anterior de que detener la paciencia durante el cobro era una carencia del port era incorrecta. `7FDE81DC:2007` sale del bucle de espera cuando el cajero inicia la atención. El mod conserva esa pausa.

El original aplica pérdidas de fidelidad por esperar turno: −10, −25 y −50 en sus fases, y −150 al abandonar. No contiene una bonificación automática por cobrar rápido o por la insignia del cajero. Un cajero mejor reduce la espera de los siguientes clientes y con ello puede evitar pérdidas. Las técnicas de venta sí tienen sus efectos propios de fidelidad, incluidos resultados negativos. Se conserva la estrella con los signos correspondientes cuando cambia la fidelidad.

## Integración y pruebas

- Reglas nuevas: `modules/shared/badges/BadgeServiceRules.cs`.
- Cobro: `Checkout.cs`, `CheckoutScene.cs` y actualización de nombres en su diagnóstico.
- Reposición: `TradeAnimationSession.cs`, `Interactions.cs` y `ClothingInteractions.cs`.
- Ventas: `CustomerSalesRules.Automatic` conectado al despacho de vendedores de `BusinessSession`.
- Las fuentes siguen enlazadas a `src/`; se compilan 151 archivos una sola vez.
- La candidata añade 15 recursos privados de animación: cinco grafos y diez clips de pose final/alias. Se conservan los 3.688 recursos anteriores distintos de la DLL, incluidos los grafos antiguos, modelos, materiales, UI, colecciones y objetos.

Las pruebas específicas comprueban todas las entradas aleatorias posibles de los selectores de caja y reposición, los cuatro niveles, el selector automático de ventas, los datos de fidelidad e interés y los relojes de los actores. Las pruebas del flujo usan las clases de producción para compras pequeñas y grandes, cancelación entre ciclos repetidos, sincronización, recuperación y una sola transferencia. El manifiesto de entrega registra además las 59 suites de regresión y la comparación de captura de toldos.

## Comprobación pendiente en TS3

Prueba las cuatro insignias de Caja con la misma tienda y cesta. Bronce debe mezclar estilos y plata/oro usar los hábiles; oro debe dedicar menos ciclos al registro. Prueba reposición genérica y de ropa, y cancela ambas a mitad de la acción. Comprueba que no se cobre una compra cancelada ni se reponga mercancía sin completar la interacción. Con vendedores de plata y oro, observa también las técnicas automáticas y sus reacciones de fidelidad.

La fidelidad visual, las mezclas de animación y el tiempo final bajo SACS requieren esa prueba. El port conserva sus adaptaciones de personalidad, relaciones y motivos a TS3. Los sonidos y gestos faciales originales pendientes, y los sistemas de fabricación y cosmetología basados en estaciones nativas de TS3, mantienen sus límites anteriores; esta entrega trata los efectos de Caja, Reposición y Ventas.
