# Robots y recogida en mesas — 0.35.14

## Evidencia

La sesión OFBDebug_Export_DEB523CC.xml de 0.35.13 contiene 451 ROUTE_FOLLOW_END con Terminate/RouteFail y 443 fallos de regreso. Los planes de regreso son Succeeded y el cuerpo está ya en la ranura. No hubo errores de script del mod. RoboÑam registró 144 consultas sin ningún Sim seleccionable con hambre; Robocentinela no detectó amenazas. Hidro-robot no encontró objetivos; no se fuerza trabajo donde no lo hay.

El perfil anterior construía Route con AGS=0 y RouteAnimationSpec("walk") también con edad/género/especie=0. Es el esquema del adaptador de vehículos, no una variante peatonal de Walk. LocomotionConfig original (JazzData 0333406C:00000000:E7BF9FF6C2C605C8) exige edad y género; Walk tiene la variante adult/male y no tiene una sin edad. La corrección selecciona Walk/Adult/Male/Human tanto en el planificador como en el seguidor. Esa clasificación pertenece exclusivamente a la ruta: el robot sigue siendo GameObject, conserva su escena original TS2 y no se crea un Sim ni se añade un estado oculto. No se reemplaza LocomotionConfig, el rig ni los clips. Se registra ahora el resultado de RouteStart y la variante seleccionada. Esta integración necesita comprobarse en el motor real; el oráculo y los dobles no certifican mezcla visual/traslación nativa.

RoutingComponent nativo no necesita un seguidor si un plan exitoso no produce acciones. El adaptador anterior siempre intentaba iniciar BasicFollowRouteAction. Ahora acepta un plan Succeeded con cero tramos antes de crear un seguidor; un plan fallido sigue siendo rechazado. Conserva colisiones, puertas cerradas, control de planta, cancelación y todas las restricciones de tareas.

## Recoger productos

Guardar/Vender exigían el mismo RoutingSlot_0 que fabricar o continuar, aunque solo necesitan acceso al producto terminado y ese puesto puede quedar obstruido. WorkbenchAccess usa RouteToObjectRadialRange(1,2) y orientación hacia la mesa para esas dos órdenes. Fabricar/continuar conservan su ruta exacta. No se atraviesan paredes ni se eliminan huellas; se comprueba InUse antes y después de la ruta, y el controlador vuelve a validar generación, empleado/propiedad y ExpectedOutput antes de transferir o vender. StoreOutput y el destino de inventario originales no cambian. CRAFT_ACCESS_BEGIN/END identifican orden y resultado.

## Remolino gira y da tumbos

El usuario confirmó que intentaba usarlo con adolescente/adulto. El remolino original permite solo niños/infantes, como los TEST/TTAB originales y WorkbenchToyRules.CanSpin. Se conserva la restricción. No se añade una acción adulta con animaciones infantiles. El gate de Twirl comprueba reglas y escenas en fronteras nativas simuladas.

## Validación

El gate03514 compila el router y el acceso reales con fronteras de planificador, seguidor y animación simuladas. Comprueba los cuatro robots, clasificación, colisiones, plan fallido, ruta vacía, puertas, planta, objetos parentados, recogida con puesto bloqueado, ocupación que cambia durante la ruta, y edad. Cinco mutaciones deben fallar. Lee además el LocomotionConfig original y audita los hooks de la DLL real mediante IL. Nueve gates complementarios ejecutan los controladores de robots, Twirl y producción/inventario; se ejecutan las 59 suites generales. No se declara realizada una prueba visual ni navegación nativa hasta probar esta candidata.

Todos los recursos no DLL y los 23 idiomas permanecen idénticos a 0.35.13. Un único .package reemplaza el instalado con TS3 cerrado.

Entrega: candidata 0.35.14 instalada con TS3 cerrado. Pasaron 53 comprobaciones de acceso/rutas/edad con cinco variantes negativas rechazadas, 45 comprobaciones del IL compilado, nueve gates (incluyen 785 checks de robots, 718 de producción/inventario y 196780 de reglas/control de Twirl) y las 59 suites. Lectura posterior: 6989 recursos; solo DLL sustituida, los otros 6988 idénticos. SHA256: `cf5a260a2ddc960a01996b9e39339f25a3a8d869b1bd3a4c884005d6f826a476`. Respaldo 0.35.13; no se modifican partidas. Validación nativa pendiente.
