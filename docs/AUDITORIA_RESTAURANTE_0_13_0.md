# Auditoría del flujo de restaurante TS2 frente al mod 0.13.0

Fecha: 12/10/2026. Revisión de fuentes locales primarias, sin ejecutar TS2/TS3 ni cambiar el paquete instalado. El usuario informa que el flujo base funciona mucho mejor. La integración nueva de consideración/fidelidad 0.13.0 todavía no tiene validación dentro del juego.

## Fuentes y alcance

- TS2 instalado: research/restaurant/EP9_restaurant_decoded.txt, EP3_restaurant_decoded.txt, tablas de comidas, BCON y Lua ya extraídos. Lectura de ramas concretas, no sólo comparación con los documentos de versiones anteriores.
- TS3 actual: RestaurantFlow, RestaurantReception, RestaurantCustomers, RestaurantNative, RestaurantAccounting, RestaurantMenu/Dialog, RestaurantHostDuty/ChefDuty, BusinessSession y CustomerDuty.
- EP9 incluye ramas de otras expansiones. No se consideran automáticamente funciones obligatorias de OFB las comprobaciones de hoteles o tiempo congelado de expansiones posteriores. Las comidas TS3 equivalentes son una decisión autorizada, no una carencia que exija portear todos los platos TS2.
- No se afirma una auditoría exhaustiva del ejecutable cerrado del motor TS2, de todos sus assets o de cada rama dependiente de expansiones. La lista reúne ausencias/diferencias comprobadas y tareas de validación; quedan ramas auxiliares por auditar.

## Flujo original relevante

Consideración de la oferta en negocio propio → petición y cola del podio → interacción social de recepción y reserva → acompañamiento/asiento → bucle de comedor (carta, agua, conversación y acciones pendientes) → pedido del grupo → cocina/pase de bandeja → servicio a mesa/barra → comida y reacciones → cuenta/cupón/propina/salida → limpieza y liberación. Las rutas dirigidas y automáticas tienen ramas distintas. La elección final anticipada al podio es una adaptación solicitada por el usuario; no sustituye la carta sentada ni reproduce todas las ramas del original.

## Ausencias o diferencias confirmadas

| Área | Qué falta o difiere | Referencia primaria / código actual |
|---|---|---|
| Recepción social | Portear la bienvenida y la interacción entre recepcionista y cliente, entregar/mostrar carta y gestos originales; actualmente se comprueban llegada, lectura y rutas sin esa escena social | Host 7F57A034:100B/100E/1014; RestaurantReception.Escort/Browse |
| Cola de recepción | Reproducir los límites de espera, rechazo/reintento, bloqueo temporal por podio y efectos de fidelidad al esperar mesa. El mod mantiene grupos esperando y reintenta tareas, pero no toda esa cola original | Podio 2004/2006..2008/209C/20A1; RestaurantReception.Tick |
| Formación de grupos | Crear grupos automáticos con candidatos y pruebas de relación/cita/salida del original; hoy JoinAutomatic sólo toma GetPack y limita tamaño | Podio205D/2094; RestaurantFlow.JoinAutomatic |
| Varios podios/restaurantes en un solar | Asociar host, camarero, cocina, carta y grupos a su podio; ahora Podium elige el primer objeto y el negocio/menú es único por solar | Podio202D..202F/2061/2063; RestaurantFlow.Podium y Registry.At |
| Restaurante público sin dueño | Incorporar la ruta TS2 no-owned con personal NPC y sus tarifas/reglas; el coordinador actual exige negocio registrado y propiedad válida | Ramas TEST-LotOwned; RestaurantFlow.IsLive/Join |
| Carta sentada | Portear el objeto, animación y eventos al estar sentado, abrir/cerrar/guardar y su integración con orden/conversación. Sólo existe consulta física de pie en podio | Podio2037..2039 y bucles206D/2072 |
| Agua | Crear vaso original, pedir/servir/mostrar/beber/ocultar y limpiar; agua como alternativa al plato y estado durante espera/comida | Podio2026/202C/2055..2058/207B |
| Tomar pedidos | Integrar la conversación y respuesta del comensal con el camarero. Ya hay animación original y libreta/lápiz del camarero, pero el pedido de todos se confirma al terminar su escena aislada | Server1017; RestaurantNative.TakeOrder y Flow.Completed |
| Cocina original | Portear espera/trabajo del chef, utensilios, efectos y pistas animadas de la cocina; hoy se usa Stove/Pot/CookingProcess de TS3 sobre la malla comercial original | Chef7F2B8FB4:1007/1015; RestaurantNative.Cook |
| Preparación y pase de mesa | Bandeja y campana originales con datos de pedidos del grupo, habilidad del chef y reserva de su entrega. Hoy se cocina y pasa una porción nativa por tarea | Server101A, Podio2020/2099; RestaurantModel/Native.Cook/Pass |
| Servicio sincronizado | Portear recogida, transporte, destapar y colocar platos para mesa/grupo y variante barra, con tiempos/posiciones originales. Hoy CarrySystem sirve cada plato individual y QueueEat empieza por comensal | Podio2020/2054; Native.Serve y Flow.Completed(Serve) |
| Caída de bandeja | Ya existe probabilidad y consecuencia parcial. Faltan bandeja/restos, animación y reacción sincronizadas, víctima exacta, efectos sobre recuerdos/relaciones/salida | Server101F; Podio203D/2040/204A/2068; Native.Serve/Flow.DropGroup |
| Comida y conversación | Portear los bucles originales, alternancia entre carta/agua/plato/conversación y coordinación de acciones en cola. Hoy espera con LoopIdle y usa comer nativo TS3 | Podio206A..2072/2027/2032..2033; RestaurantDiningWait/Eat |
| Necesidades del comensal | Aplicar y restaurar reglas de deterioro y mínimos originales durante Dining. Hoy conserva necesidades nativas TS3 y protección general de autonomía | Podio203A/203B; CustomerDuty y DiningWait |
| Fidelidad por fase | Completar recepción rápida/lenta y dos recompensas separadas: pedido rápido y comida rápida. El mod sólo recompensa rapidez desde ReviewMeal; WaitStarted se establece al pasar a WaitingOrder y no se renueva al confirmar el pedido, mientras TS2 renueva el timestamp al pasar de esperar orden a esperar comida. Mantener el contador compartido de penalizaciones es correcto; eso no implica compartir el reloj | Podio2004 y207C, BCON2002; Flow.Loyalty/ReviewMeal/Completed |
| Propina | Ya existen importe, umbral y transferencia. Falta interacción social original cliente-camarero, objetos/eventos y animación. Comfort usa estado de ánimo TS3 | Podio2098; RestaurantAccounting.Tip |
| Cupones | Inventario/validez/consumo del cupón del grupo, interacción y cuenta cubierta por cupón | Podio205A/205B, global0452; no Command.UseCoupon ni equivalente |
| Cuenta y consecuencias | Cobro básico, descuentos e invoice ya existen. Falta reproducir diálogos y efectos sociales/cita del global0452. La ruta al podio del pago dirigido es una adaptación del mod; 201D original llama directamente a0452. Revisar paridad de ramas manual/AUTO, gratuidad y fondos insuficientes | Podio201D, global0452/0484; Native.Bill, Accounting, Invoices |
| Salir sin pagar | Ya hay estado, ventana y multa. Falta fuga/ruta/captura social real y efectos sobre empleados, relaciones, furia, recuerdos, deseos y cita/salida; hoy TickDash usa distancia y tiempo | Podio203E/203F/2048,7FC2FFB7, global0452; Flow.Dash/TickDash |
| Limpieza original | Camarero ya recoge/lava platos nativos. Faltan vasos/bandejas y rutinas completas por mesa/barra y estados de curso; ahora Clean resuelve el plato individual y su retirada de mesa | Podio2024/2025/2058/2060; Native.Clean |
| Rutina del camarero libre | Reproducir prioridades y secuencias originales de idle, limpiar/volver a cocina/lavarse manos, y sociales permitidas al acabar trabajo. Host/chef tienen puesto nativo protegido; camarero carece de controlador original equivalente | Server1011/1016/1021; BusinessSession.TickWorkers |
| Aprendizaje trabajando | Aumentos correspondientes de habilidad corporal del camarero al servir y de ventas del host al atender; hoy se consulta Athletic para caídas y se gana ventas por BusinessSocial, pero no se reproduce esa ganancia de los trabajos de recepción/servicio | Server101D/101A, Host1006; Native y HostDuty |
| Elección e interfaz del cliente | Diálogo propio del cliente fiel al original y su vinculación con fases/elección grupal. Hoy Elegir plato reutiliza el planificador de carta, y se congela la elección antes de sentarse por petición del usuario | Menu7F6D549B:1002; RestaurantMenuDialog.Choose |
| Preferencia de comida | Original usa token propio FavoriteFood con selección/corrección; el mod usa FavoriteFood de SimDescription TS3. Completar equivalencia si se exige misma memoria de preferencias | Podio2043/2044/204E; RestaurantMenu.ChooseAutomatic |
| Reacciones y efectos sociales | Deseos de comer fuera/plato favorito/irse sin pagar, recuerdos de caída y puntuación de cita/salida; hoy no hay puente para esos resultados TS2 hacia sistemas TS3 | Podio2047..204A, global0452 |
| Animación y sonido | Canales originales de cara, voz/sonidos, expresiones y coreografía conjunta en recepción/servicio/propina; consulta infantil de pie adaptada del adulto. Pistas del objeto cocina aún no originales | Manifiestos/auditorías de motion y contratos runtime |

## Implementado, con prueba real pendiente

0.13.0: consideración NPC con fórmula original dining=true, porcentaje/valor100, barra nativa, aceptación/rechazo, ayuda/técnicas, descuento individual y actividades del crítico. No volver a listarlo como ausente; la fidelidad persistida, rango, visitas y propinas también existen. Falta verificar el aspecto/ritmo/sociales en TS3, además de completar los puntos de temporalidad arriba.

El flujo base tiene rutas reales, sillas y slots de plato exactos, recepcionista/chef en puesto, pedido, preparación/pase conservando plato, servicio por camarero, comida nativa, cuenta y retirada de plato por camarero. El usuario informa mejoría; eso no certifica todas las combinaciones.

Pruebas necesarias: guardar/cargar durante lectura, pedido, pase, comida y cuenta; varias mesas/grupos/empleados externos; barras y dos mesas; cierre/reapertura, objeto borrado/movido, urgencias, cliente que abandona, platos pendientes y último comensal. Controlar reinicio de autonomía y ausencia de doble cargo. Simulaciones locales no sustituyen estas pruebas.

## Pendiente de investigación de ramas auxiliares

Confirmar el alcance de nuevos pedidos/cursos después de comer antes de prometer un sistema de varios tiempos, el formato exacto del diálogo nativo de comensal y bindings C++ no disponibles, y las ramas específicas de hoteles/otras expansiones si entran al alcance. No inferir funcionalidad sólo del nombre de una rutina.

En EP9, Host100C SellDining? devuelve FALSE en su primer nodo. Su existencia no prueba que el host deba vender autónomamente en esa versión; no implementar la rama dormida sólo por su nombre. Sí está presente la escena social de mostrar carta y su sincronización, que aún falta.

## Orden sugerido

1. Completar relojes/recompensas de fidelidad y cola de recepción.
2. Bandeja/campana, preparación/pase y servicio coordinado.
3. Carta sentada, agua y respuesta del cliente al pedido.
4. Rutinas/ganancias de empleados, necesidades y limpieza ampliada.
5. Propinas, cupones, cuenta/huida y efectos sociales.
6. Interfaces/coreografía/cara/sonido restantes y validación real de casos límite.
