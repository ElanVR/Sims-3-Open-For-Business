# Viaje de comida de RoboÑam — 0.35.27

El usuario solicitó tomar del mod de su amigo la elección de un restaurante abierto, ida/compra/regreso con fundidos y prioridad de superficies excluyendo las marcadas para vender. Corrigió el requisito de pago durante el trabajo: **cobrar solamente al colocar, no al obtener**. Se conserva §40, pizza/comida china, umbral de hambre, reservas por solar y decisiones originales anteriores. No se copia la espera de doce horas, el precio por comensal ni las recetas aleatorias del otro mod.

## Flujo

Una entrega normal requiere un Restaurant nativo de tipo RabbitHole abierto y presente en un solar válido; selecciona el más cercano a la base en distancia horizontal. Se conserva la ruta a la entrada del solar de origen. El mismo cuerpo, escena y rig se funde, espera 3 minutos simulados por 100 metros (máximo45 por sentido), aparece en un punto válido próximo al restaurante, recorre localmente la entrada, se funde y espera5minutos. Si sigue abierto y el contexto es válido, genera los alimentos y su prop original de transporte. Reaparece, sale localmente, se funde, espera regreso, vuelve al solar de origen y revela el mismo cuerpo. No cobra durante esas etapas. El flujo de avería gratuito no requiere restaurante.

La entrega ordena superficies libres por encimera, mesa de comedor y mesa baja; dentro de cada categoría por cercanía. Prueba hasta cuatro ranuras por categoría antes del suelo. Excluye muebles a la venta, en uso, en inventario o en mano; revalida después de la ruta. Mantiene los puntos de suelo probados mediante TestObjectPlacement. El cargo de §40 conserva su transacción posterior a Place: fallo o cancelación anterior destruye comida provisional y no cobra; fallo de notificación posterior a un débito confirmado conserva la comida.

## Propiedad y recuperación

WorkbenchMunchieTrip tiene una reserva transitoria por base, generación y cuerpo. WorkbenchRobotSpatial.Refresh conserva por defecto el solar/piso de la base. Solo una reserva vigente de viaje17 puede autorizar exactamente el solar/piso del restaurante seleccionado; otros robots y posiciones ajenas siguen rechazados. No hay seguimiento manual por fotograma ni otro cuerpo visible. Cada traslado oculto usa DoPre/Move/DoPost balanceados y repara cachés públicas.

FoodTripAway y posición/dirección de retorno se guardan en la base antes del fundido. Una cancelación normal recupera fuera de finally; un cambio de modo/mundo o una excepción deja marcador para Prepare/BodyTick/Initialize. La recuperación retira únicamente BusinessAnimationProp provisional de la ranura de comida de RoboÑam; no borra comida real ni otros objetos contenidos. No revelar durante recuperación pendiente, no mover una instancia antigua al cambiar generación, no usar controladores de un sucesor. No hay operaciones que esperan animaciones desde finally. Stop revoca permisos de viaje. No se modifican rig/clips/puertas/efectos de vuelo ni recursos de catálogo.

## Validación y límites

Trip+Spatial se ejecutan juntos contra límites de mundo, rutas y opacidad simulados: selección abierta/cercana, seis fundidos, espera, adquisición, regreso, transacción espacial balanceada, cierre del restaurante, cancelación, modo/mundo, recarga del marcador, base en mano y rechazo de permisos ajenos. Gate separado ejecuta Delivery/Worker reales para orden/exclusión de superficies y cobro posterior, usando un colaborador de viaje simulado. La inspección IL de la DLL real comprueba enlaces de viaje/recuperación y Place antes de ModifyFamilyFunds. Regresiones de robots, reparación, entrega, vuelo, descarga, seguimiento y59suites tras congelar fuentes. Los informes no prueban render, rutas físicas, guardado ni FindGoodLocation del motor TS3.

No hay nuevos textos de interfaz: se conserva la localización existente y solo cambia el número de versión. Las trazas técnicas FOOD_GATE restaurantOpen y ROBOT_FOOD_TRIP_BEGIN/END/OBTAINED/RETURNED/RECOVERED registran destino, etapa, esperas, cancelaciones y retorno; el evento de obtención indica charged=False.

## Prueba nativa

Primero sin guardar, con ofbdebug on: con al menos un restaurante nativo abierto en la ciudad, un Sim controlable hambriento y comida insuficiente, activar RoboÑam. Comprobar fundidos en ambos solares, altura, entrada/salida, transporte, prioridades de encimera/comedor/mesa baja y exclusión de muebles a la venta. Verificar un único descuento de §40 después de la colocación; un bloqueo o apagado anterior no debe cobrar. Probar cancelación en restaurante y cambio a Comprar: al retomar Vivir debe volver visible al solar de origen. La recarga a mitad de viaje requiere comprobación aparte antes de guardar sobre la partida principal. Si falla, restaurar el paquete completo0.35.26 con TS3 cerrado; respaldo en D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.26/.
