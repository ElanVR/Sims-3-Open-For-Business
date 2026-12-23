# Cancelación animada de reparación — 0.35.34

## Problema y original

Cancelar dejaba Live=false, devolvía Run y destruía la escena desde finally. No se pedía salida animada. Standing quedaba visible hasta que el task de Servo adquiría otra vez su pose.

El catálogo original contiene start/loop/stop del reparador y del receptor; no contiene un clip ServoRepair cancel separado. Esta entrega usa el stop original del reparador contra el loop averiado del receptor, conservando duración y movimiento original. Se recalcula su contacto con ese receptor inmóvil a0,7m. La nueva rama Cancel no reproduce el stop de incorporación del Servo que corresponde al éxito.

## Flujo

El código nativo InteractionQueue.CancelInteraction(ulong) usa UserCanceled0x20. El agregado Canceled0xA20 incluye también cancelaciones por script/postura. Solo se permite continuar la salida por UserCanceled, manteniendo el motivo de cancelación y validando dueño, mundo, solar, participantes y modo. Las otras causas no se silencian.

RepairWork retorna false; desde el cuerpo de Run se detiene aprendizaje y se pide CancelRepair. El reparador hace su salida y el receptor mantiene Loop averiado. La escena pide al task de Servo restaurar su propio controlador antes de retirarse. Si no hay una espera vigente, se encola una mediante el préstamo del mismo propietario. Esa adquisición omite Idle y usa un carrier privado NormalPlus.

Un marcador síncrono one-shot59990 confirma la pose de retorno; se esperan además cuatro ticks de mezcla. La escena de reparación sigue cubriendo a Servo hasta ese reconocimiento. Solo después sale del grafo y se limpia. Así se evita descubrir Standing entre ambos controladores. Los eventos de la pose se drenan durante la espera. Las salidas y la espera del reconocimiento tienen plazo máximo, sin bucle indefinido por recursos ausentes.

No se cura ni enciende a Servo al cancelar. CompleteRepair rechaza la rama de cancelación. El éxito conserva el flujo33 sin Boot adicional, y las prioridades corregidas32 se conservan. ResetException se propaga; un fallo normal de la salida se registra y hace limpieza. Dispose/finally no piden animaciones ni duermen.

## Recursos y diagnóstico

Se sustituye el grafo privado ServoRepair agregando Cancel. Todos sus estados/Play anteriores conservan la semántica; sus transiciones añaden la opción Cancel. Se añaden tres recursos privados: stopX adaptado, copia de la pose averiada con nombre de igual longitud y marcador (muestras exactamente idénticas), y carrier de retorno con los estados originales de energía y prioridad corporal heredada. Ningún CLIP anterior se modifica. No hay texto visible nuevo para localizar.

OFBDEBUG registra SERVO_REPAIR_CANCEL_BEGIN, MOTION_END, POSE_READY, END y ABORTED con la etapa. Los originales, hashes, lectura independiente de JAZZ y manifiesto están en staging y en la entrega.

## Pruebas y límites

Controladores reales con fronteras nativas simuladas comprueban: cancelar con flag preservado, salida antes de limpieza, reconocimiento antes de retirar escena, préstamo ajeno rechazado, retorno en task propio sin Idle, cola de espera ausente, no curación/Boot y rechazo de script/postura/ruta/mundo. Continúan pruebas de reparación, energía, inicialización, medidor, servicio y limpieza; nueve gates de robots y59 suites se ejecutan tras congelar fuentes. Los informes efectivos acompañan al paquete.

Se revisaron muestras con las mallas reales de Servo y torso/manos de TS3: el reparador se levanta mientras Servo permanece averiado. Ese render y los replays no ejecutan el arbitraje de poses C++. Falta prueba visual en TS3: cancelar al inicio y a mitad de ciclo, reintentar, completar, probar técnico, cancelar con otra acción en cola, guardar/cargar y cambiar de modo.

## Instalación y reversión

Cuatro fuentes productivas cambian;282 total. Paquete7049 recursos:2 sustituciones (DLL/grafo) y3 incorporaciones privadas,7044 recursos previos idénticos. Sustituir el paquete completo de Packages solo con TS3 cerrado; sin DLL separada en Overrides. Respaldo completo33 y caché anterior conservados, sin editar saves. Revertir con juego cerrado sustituyendo por el paquete33.
