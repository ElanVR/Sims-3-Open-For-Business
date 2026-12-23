# Puertas y alternativas de aproximación — 0.35.26

Implementación solicitada después de revisar los robots de un amigo. Se toman las ideas de alternativas de objetivos y puertas comunes; se conserva nuestro movimiento nativo, la identidad de cada unidad y los recursos de vuelo confirmados. No se incorpora su DLL ni el bucle de movimiento manual.

## Alcance

Solo cambian WorkbenchRobotRouting y Bootstrap (versión). DoorRouting acepta los cuatro tipos 14/15/16/17. Los planes que ya funcionan siguen usando el modo normal sin subrutas. Si falla, se activa el plan por puertas ya implementado en 25, incluyendo regreso a la base, ahora también para Centinela y RoboÑam. DoorPass conserva validación de bloqueo, solar/piso, hoja doble, reserva y limpieza.

PlanNear conserva el objetivo inicial y su habitación. Tras fallar ambos planes, prueba dos dominios radiales nativos: de 75 % del alcance hasta el alcance solicitado, prefiriendo la zona cercana al origen; después de 0.1 m hasta ese mismo alcance, sin esa preferencia. No ensancha el alcance, ignora huellas de productos ni permite limpiar desde otra habitación. El motor elige el punto accesible, conserva obstáculos y evasión. Máximo cuatro planes y una ejecución de ruta por llamada. Un fallo de ejecución vuelve al controlador existente; no reinicia indefinidamente una ruta cancelada.

PlanLive comprueba antes/después de cada plan generación, Vivir, retirada del mod, cuerpo/base actuales, solar/piso, encendido (o Returning) y existencia/solar/piso del objetivo. ToDock conserva un plan exacto a RoutingSlot_0; una proximidad a la base no sustituye el acoplamiento.

No se cambian escenas, prioridades, rigs, curvas, efectos, seguimiento del Centinela, entrega/cobro ni los reintentos temporales de 25. No hay nuevos textos de interfaz; las trazas técnicas ROUTE_APPROACH_PLAN detallan intento, centro, habitación y límites radiales; la notificación de versión mantiene su localización.

## Verificación

RobotApproach03526Tests ejecuta el controlador real con límites de planificador/Steering simulados. Los casos de puertas se aplican a cuatro robots; se comprueban alternativas acotadas, conservación del modo normal, límite de intentos, posición exacta de la base, bloqueo de puertas, portal no soportado, desaparición/cambio de piso del objetivo, apagado, mundo y modo. La fuente exacta 25 reproduce por separado la falta de puertas para voladores y la falta de alternativas. Controles negativos rechazan retirar las alternativas, aumentar alcance, perder habitación o contexto, además de las protecciones anteriores. Compilación real con referencias de TS3, regresiones de los cuatro robots y 59 suites después de congelar fuentes. Los informes del staging contienen hashes y resultados; no prueban el planificador ni render nativos.

## Prueba nativa pendiente

Con ofbdebug on, primero sin guardar: colocar bases fuera y objetivos dentro de una casa con puerta desbloqueada. Probar Centinela con una amenaza válida interior y RoboÑam entregando en una mesa interior; comprobar entrada, trabajo, altura y regreso. En limpieza/riego comprobar que un lado obstruido permite buscar otro acceso del mismo objetivo, conservando su habitación y alcance. Una puerta bloqueada no debe atravesarse. Apagar durante una ruta y cambiar a Comprar no debe dejar puertas retenidas ni iniciar nuevas aproximaciones. Regreso debe completar el acoplamiento original. En caso de regresión restaurar con TS3 cerrado el paquete completo 0.35.25 en D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.25/.
