# Diagnóstico de robots — 0.35.13

Todo se activa con `ofbdebug on` y usa su mismo archivo persistente XML en la carpeta raíz de usuario de TS3. `ofbdebug off` detiene las escrituras y limpia la caché transitoria. No hay comandos ni paquetes adicionales. Los eventos conservan fecha/hora local, UTC, minutos simulados y generación que proporciona OFBDebug.

## Qué se observa

- SNAPSHOT al activar y en checkpoints: bases preexistentes aunque no hayan recibido comandos, registro en el planificador, estado del cuerpo y Servo. No instancia robots ni inicializa listas persistentes.
- COMMAND/SWITCH: solicitud del Sim, aceptación/rechazo, estado final y motivo de disponibilidad.
- SCHEDULER y RUN: identificador de ejecución, generación, fase alcanzada, objetivo reservado y liberación; apagado, inventario, venta, contenedor, uso por Sim, modo Construir/Comprar, tarea vigente o espera.
- BODY y PHASE: creación/recuperación, adquisición de grafo, estado anterior/pedido, espera, cambio de marco, slot, orientación, lease pendiente/cancelada y resultado.
- ROUTE: posición/orientación y planta de base/cuerpo/objetivo; resultado original del planificador; posición y dirección de la ranura de regreso; caminos/portales rechazados; resultado del seguidor y KillType; vigilancia y cancelación por plazo/contexto.
- TASK_SCAN: candidatos, descartes por reserva/ignorado/no válido o innecesario, selección y prioridad de incendio. No se hace una segunda selección ni otra tirada aleatoria para diagnosticar.
- RoboÑam: pagador/fondos, hambre/comida, reserva del lote y etapa exacta de entrega abortada o comprometida.
- Robocentinela: presencia de amenaza, objetivo, delito/avería y etapa de intervención.
- Reparación: inicio, fases, avance y final/cancelación; se conservan las trazas existentes de desgaste y averías.
- Servo: solicitudes de cola, fin de fases, energía, apagado, avería, recarga, activación pendiente, tareas y acción actual.

Los eventos incluyen IDs, receta, contenedor, lote, planta, habitación, posición, orientación, flags de mundo/inventario/herramienta, User, RobotBusy, cuerpo/base, componente de rutas, reparación y protección. El prefijo nuevo es `ROBOT_DIAG`, con `SERVO_DIAG` y `ROBOT_FOOD_DEMAND` complementarios. Los errores del observador se registran sin modificar al robot.

Los estados idénticos se deduplican por objeto/generación/evento con recordatorio a los diez minutos simulados; cambios inmediatos y caché acotada a 2048 claves. Las fases, rutas y transacciones conservan sus eventos individuales. Apagar debug no ejecuta consultas de snapshot ni construye el contexto del objeto. Los hooks se compilan con GAME, igual que el resto de adaptadores del motor; se audita su presencia en la DLL real.

## Hallazgo de la traza anterior

OFBDebug_Export_17AB4F34.xml (última modificación 2026-11-22 03:01, anterior a esta entrega) contiene 655 ROBOT_PHASE, 326 ROBOT_HOME_BLOCKED, 19 ROBOT_PUDDLE_ROUTE_FAILED y 9 ROBOT_SWITCH. No detalla el resultado del planificador ni el estado de disponibilidad por el que falló cada intento. Estas cifras prueban los fallos de regreso/ruta, pero no permiten atribuirlos a una causa específica en la versión actual. No se declara reparado el movimiento real a partir de pruebas simuladas.

## Validación y siguiente prueba

El gate03513 ejecuta el observador real con GAME y fronteras nativas/de exportación simuladas: apagado, errores de getters, IDs y contexto, cultura francesa, deduplicación, reloj, generaciones, caché acotada, snapshot de base preexistente y Servo sin mutación persistente. Cuatro variantes negativas deben fallar. Un lector IL verifica los hooks de la DLL compilada. Siete gates de robots ejecutan controladores originales con rutas/SACS simulados y controles negativos, en staging aislado. Se ejecuta además la regresión general de 59 suites antes de empaquetar.

Prueba nativa pendiente: activar debug, colocar los cuatro robots en el suelo, proporcionar tareas apropiadas y probar encendido/apagado. Para RoboÑam debe haber hambre y fondos; para Robocentinela una amenaza. Conservar la traza incluso si no salen de la base. La actualización añade observación; no cambia probabilidades, reglas de demanda, modelos, animaciones ni teletransporta robots para disimular un fallo.

Entrega: 0.35.13 instalada con TS3 cerrado; 6989 recursos, solo DLL sustituida y 6988 recursos idénticos. Pasaron 59 suites, siete gates de robots/785 comprobaciones/63 variantes negativas, 31 comprobaciones del observador/4 variantes negativas y 40 del IL compilado. SHA256: `9e94e69390032bd7736284b1900374a0e72e7ddf175e7066eddbf49a570029bf`. Respaldo: entrega 0.35.12; ninguna partida modificada. Validación nativa pendiente.
