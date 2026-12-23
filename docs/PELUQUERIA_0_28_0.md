# Peluquería — 0.28.0 candidata

## Uso

1. Coloca **Centro de maquillaje «Patito feo»** (§1200) desde la colección **Open For Business**. Incluye las cuatro combinaciones originales de cuero y metal.
2. En una vivienda o un local propio, registra/abre el negocio y asigna empleados a **Estilista**. El dueño también puede atender. En un solar comunitario sin dueño, se crea el negocio y un estilista por silla cuando hay visitantes.
3. El cliente usa **Pedir cambio de imagen**. El estilista puede **Ofrecer cambio de imagen**, hacerlo gratis, asignar una silla y fijar su tarifa. El menú de gestión también permite seleccionar la silla cuya tarifa se quiere cambiar.
4. Los servicios se cobran en la silla al completarse, sin caja registradora. La tarifa inicial original es §58; las tarifas son independientes por silla.

## Reglas reconstruidas del original

Se analizaron los BHAV/BCON y recursos del objeto `chairSalon`, grupo `7FD73C8F`, tanto en EP3 como en EP9 instalados. El catálogo original identifica el objeto por GUID `D088BE9B`.

| Cosmetología | Ciclos completos de trabajo | Umbral original de fallo | Puntos de práctica |
|---|---:|---:|---:|
| Sin insignia | 5 | 35 | 30 |
| Bronce | 4 | 25 | 10 |
| Plata | 3 | 10 | 5 |
| Oro | 2 | 5 | 0 |

La comparación original es `sorteo <= umbral`, con sorteo de 0 a 99. Un buen resultado suma 50 puntos de fidelidad; uno malo resta 80. Un resultado malo completado también se cobra. La cancelación o un fallo de ruta no se cobran. Las ofertas gratis conservan la reacción y la fidelidad, sin transferencia de dinero. La espera sin estilista tiene el límite original de 2700 ticks (90 minutos de simulación) y una penalización de 50 puntos al abandonarse.

Los clientes autónomos con fidelidad suficiente pueden dar una propina de §10–49 al hogar del estilista; usa un recibo independiente y no aumenta los ingresos contables del servicio. Se conservan las exclusiones originales para ofertas gratis y clientes controlables.

## Apariencia e interfaz

Un resultado bueno abre **Cambiar apariencia**, la interfaz nativa de espejo de TS3, si el cliente es controlable o el estilista es el Sim seleccionado. Permite pelo, barba y maquillaje. Se preservan la ropa, la piel, los rasgos faciales, los cuatro morphs, la edad y la profesión. La cancelación restaura el estado anterior. La edición ocurre sobre una descripción temporal; no se crean modelos 3D experimentales dentro de los menús del mod.

Para clientes y estilistas autónomos, TS3 elige un peinado compatible. El resultado malo añade una apariencia de maquillaje compatible. Esta selección usa el catálogo instalado de TS3; no incorpora peinados de TS2 ni reproduce literalmente sus máscaras de mal maquillaje.

## Objetos, animaciones y materiales

La silla, las tijeras, la polvera y el espejo de mano proceden de los recursos originales. Los accesorios permanecen ocultos fuera del servicio y están excluidos del catálogo y de la colección. Hay dos grafos sincronizados, para clientes adultos y niños. Las trayectorias del asiento se hornean por cuadro en el mismo marco que el modelo; no requieren cambiar el parent visible del cliente entre fases.

Los sonidos, efectos de partículas y morphs faciales de TS2 no están portados en esta entrega. Sus eventos sin resolver se excluyen de los CLIP; no se ejecutan nombres de efectos o sonidos inexistentes en TS3.

## Integración y recuperación

Cada servicio reserva una silla, un cliente y un estilista. No se inicia con compras sin pagar, una mesa en servicio o un recibo ya completado. Una silla ocupada no se vende ni se mueve. Al cancelar, cerrar o cambiar de mundo se liberan las reservas y los accesorios. Las pausas laborales esperan a que termine el servicio. Los recibos impiden cobros y propinas duplicados.

La colección global existente recibe solamente la silla, conservando su identificador y los colores elegidos por el usuario. Los objetos y recursos anteriores se copian íntegros del paquete 0.27.1; solo se sustituye la DLL y se añaden los recursos privados del salón.

## Evidencia y límites

La etapa es `D:/TS3_Modding_Build/OFB/salon_0_28_0`. Contiene contratos originales con TGI/SHA, replay EP3/EP9, pruebas gestionadas de servicio, apariencia, colección y animaciones, lectura de geometría/skin/rig/slots y replay de presets con metadatos nativos.

Las comprobaciones locales no ejecutan el render, CAS, las rutas ni la sincronización nativa de TS3. La candidata requiere comprobación dentro del juego: pedir y ofrecer un servicio, cancelar el editor, atender clientes autónomos y usar dos sillas simultáneamente. `candidate/manifest.json` registra los resultados exactos del gate y `in_game_tested=false`.
