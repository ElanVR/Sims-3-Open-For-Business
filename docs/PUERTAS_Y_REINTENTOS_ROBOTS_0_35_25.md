# Puertas y reintentos — 0.35.25

La traza OFBDebug_Export_6F920D5B.xml registra fallos NoPath para platos y charcos interiores. Después de retirar paredes o mover residuos al exterior, registra rutas y limpiezas completadas. El usuario confirma esa diferencia. Ambos descartes de trabajo eran permanentes hasta apagar o retirar la base.

## Cambios

- La ruta normal conserva CreateSubPaths=false, perfil adulto/humano, prioridad habitual, Steering y todos los recursos de vuelo existentes. Solo los robots 14/15 prueban planificación por subrutas cuando falla el plan normal: tareas, charcos y regreso a la base.
- El controlador recorre los segmentos que emite el plan nativo. Acepta SimPath y únicamente PortalPath/PortalTraversalPath asociados a una Door real desbloqueada en el mismo solar/piso. Rechaza otros portales (incluidas escaleras/ascensores), puertas desaparecidas, bloqueadas o ajenas. No usa las acciones de portal que exigen un Sim.
- La puerta se abre por la hoja del lado de aproximación más cercano al inicio del portal. Una reserva privada impide que dos robots adquieran esa puerta simultáneamente. El ignore de huella pertenece solo a la ruta y a esa puerta ya validada, como el GetPathThroughLane nativo; no se cambian huellas globales, paredes ni evasión de Sims. PopPath se hace una sola vez después de cada tramo completado. Liberar apertura, reserva y ignore tras paso, fallo, cancelación, cambio de mundo/modo.
- Cada destino fallido espera cinco minutos simulados antes de volver a evaluarse. Un objeto movido, cambiado de contenedor o de habitación/piso vuelve a ser elegible antes; los charcos reevaluan su habitación actual. Un conjunto local impide repetir un fallo indefinidamente en la misma salida aunque avance el reloj. Las reservas de trabajo y la protección de mercancía/comida en uso se conservan.
- Nuevas trazas ROUTE_DOOR_PLAN/POINT_PLAN/HOME_PLAN, tipo e índice de tramo, y RETRY_WAIT/READY. No hay textos nuevos de interfaz; se conserva la localización existente.

## Referencias de motor local

Decompilados de las DLL de TS3 disponibles: RoutingComponent.GetRouteActionForSubPath no virtual usa PortalRouteThroughAction/PortalTraversalAction que reciben Sim; BasicFollowRouteAction devuelve el resultado sin PopPath; PortalComponent.GetPathThroughLane planifica sin subrutas e ignora solamente la huella del objeto portal; Door.Open/Close lleva contadores por hoja. Copias en D:/TS3_Modding_Build/OFB/robot_doors_0_35_25 y research de workbenches_0_35_0. No se crean Sims auxiliares ni rutas fantasma.

## Validación y límites

Se ejecutan los controladores reales contra límites nativos simulados y el código anterior exacto de 0.35.24 para reproducir ambos fallos. Pruebas de puertas, cancelación, piso/solar, bloqueo, destrucción, hoja doble, liberación de huella; reintentos tras espera y cambios de destino; regresiones de trabajo/averías/reparación, vuelo, comida, descarga y persecución, más 59 suites tras congelar fuentes. Los informes de staging recogen resultados y hashes. Esto no ejecuta el planificador/Steering real ni certifica el cruce visual de puertas en TS3.

## Prueba en TS3

Probar primero sin guardar, con ofbdebug on. Base fuera de la casa y platos/charcos dentro: dejar una puerta normal desbloqueada y la escalera fuera del recorrido. Comprobar entrada, limpieza y regreso a la base. Bloquear temporalmente otro destino, liberarlo y esperar cinco minutos simulados; debe volver a intentarse sin apagar el robot. Mover un plato fallido al exterior permite reevaluación inmediata en el próximo ciclo. Comprobar que una puerta bloqueada no se atraviese. Si hay regresión, restaurar el paquete completo 0.35.24 conservado en D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.24/ con el juego cerrado.
