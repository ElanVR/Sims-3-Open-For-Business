# Restaurante 0.12.8 candidata — limpieza del camarero y llegada a la silla

## Lo encontrado

El ZIP `restaurant_0_12_7/20261012_113311_008.zip` confirma una comida consumida y cobrada (§40, cliente 198). El resultado antiguo PAID_AND_CLEAN sólo significa mesa liberada: no demuestra quién lavó el plato. El usuario observó al propio cliente lavándolo. En el código nativo TS3, EatHeldFood.Run llama al método privado TryPushCleanup aun con Autonomous=false; la continuación entra en la cola del comensal y la protección previa respetaba acciones no autónomas.

También aparecen más de cuarenta rechazos de FollowHost del cliente 232: el host llegó, pero ese cliente nunca se sentó. La causa física exacta no está registrada en 0.12.7. El destino final previo era el punto del host y exigía estar en su habitación, aunque el asiento reservado esté a otro lado de la mesa.

## Cambios

- Antes de comer se conserva la lista de acciones ya encoladas. Al salir del hijo nativo, incluso por excepción, se retiran únicamente las continuaciones nuevas de limpiar/dejar ese plato, pertenecientes a la interacción de comida y todavía pendientes. Se conserva la acción en ejecución, las órdenes preexistentes y las acciones explícitas, otros platos y otros grupos. Se usa RemoveInteractionByRef sólo en pendientes, sin añadir una cancelación al cliente. No se altera el tuning global, rasgos, animaciones ni el plato original.
- La mesa pagada conserva su plato y reserva mientras no haya camarero. QueueClean y la ejecución Clean verifican su rol actual. El chef, un empleado de limpieza o el cliente no sustituyen al camarero. Éste recoge el plato mediante la acción nativa y la continuación nativa lo lleva al fregadero/lavavajillas; necesita un punto de lavado utilizable.
- El cliente sigue el destino real del host mientras camina. Cuando el host llega, el cliente se acerca a su propia silla reservada mediante ruta nativa. Se verifica solar, habitación de la silla y distancia física; un fallo real sigue siendo fallo. No hay teleport ni confirmación por temporizador.
- MEAL_CLEANUP_HANDOFF registra cuántas continuaciones automáticas se retiraron. FOLLOW_LEADER_REFUSED y FOLLOW_SEAT_APPROACH distinguen resultado de ruta, fallo del líder, solar, habitación, distancia y vigencia. Son observaciones del adaptador; el heartbeat no hace nuevos scans.

## Crash adjunto

El archivo nuevo de las 11:32:02 muestra una ACCESS_VIOLATION en d3d9.dll y llamadas de Sims3SettingsSetter.asi/ApexRadiance.asi. No prueba que el mod OFB lo causó ni permite concluir qué componente es responsable. El crash de las 08:14:34 también adjunto ya era conocido. No se modifica ninguno de esos componentes.

## Instalación y prueba

Reiniciar TS3 después de sustituir el paquete. Desde 0.12.7 no es necesario recolocar muebles: todos los 524 recursos no-script permanecen idénticos. No se cambian partidas ni la tienda/pago/bolsa aprobados.

Con un camarero asignado y fregadero o lavavajillas accesible, observar un cliente que termine de comer: el cliente no debe ponerse a lavar su plato; el camarero debe recogerlo y lavarlo. Comprobar también varios clientes guiados a sus sillas. No es obligatorio introducir códigos: diagnóstico pasivo automático. Si hay problema, esperar cuatro minutos Sim para heartbeat; `ofbdine dump` es opcional (cerrar consola y dejar correr el mantenimiento). Recoger con el script NUEVO de esta release: ZIP en `D:\TS3_Modding_Diagnostics\restaurant_0_12_8`.

49 suites locales PASS: postura/comida 29, pase/roles 33, flujo 58 y seguimiento 12, además de regresiones y auditorías existentes. Compilación contra las bibliotecas reales de TS3. Las pruebas usan dobles para rutas/cola/simulador; no se ha ejecutado esta candidata en el juego y requiere confirmar el comportamiento allí. El restaurante 1:1 sigue incompleto.
