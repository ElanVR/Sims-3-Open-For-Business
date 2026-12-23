# Reparación de Servo: transición directa y un solo encendido — 0.35.33

## Confirmación y alcance

El usuario confirma el 26 de noviembre que0.35.32 eliminó los cortes durante los ciclos. Esta entrega conserva íntegros todos sus recursos y la prioridad NormalPlus. Los problemas restantes son el idle visible al entrar en reparación y una animación adicional de encendido al terminar.

La exportación más reciente disponible8C063E5F es anterior a32: documenta reparación manual terminada, no la validación de las transiciones nuevas. La confirmación visual de32 procede del usuario. No se presenta esa exportación como prueba de33.

## Entrada

Antes, TakeExternalPose liberaba inmediatamente el controlador de la pose averiada. Después se preparaba al reparador, se pedía Idle a Servo y se creaba la escena: los pasos que ceden ejecución dejaban visible Standing.

ServoRepair reserva ahora el préstamo con retain=true. El controlador averiado sigue vivo durante la preparación y adquisición de la escena, sin solicitar Idle al receptor. La escena NormalPlus reproduce Start y espera ambos cuerpos; al terminar esa entrada, retira únicamente el controlador retenido del mismo préstamo. Las demás escenas conservan el préstamo anterior.

Si falla antes de sustituir la pose, el controlador original continúa. Si se interrumpe después, la espera del propio Servo recupera la pose averiada al devolverse el préstamo, manteniendo la corrección31. Release/GiveBack/Dispose no solicitan animaciones ni ceden.

## Final

El Stop original de reparación ya incorpora a Servo. Después de Stop y de la salida completa de escena, CompleteRepair valida finalización, contexto y propietario del préstamo. Marca el comando activo de Servo para que termine sin solicitar PowerOn. Solo entonces se comprometen Broken=false y PoweredDown=false.

Se elimina QueueBoot del finally de Repair. No se altera la inicialización de un Servo nuevo ni los encendidos manuales/remotos, apagado y recarga normales. Se conservan los200 puntos, aprendizaje, costes, riesgos, contacto a0,7m, recuperación de necesidades y medidor.

Una cancelación o cambio de contexto antes del compromiso final conserva la avería y no agenda encendido. La limpieza continúa sin yield.

## Pruebas y límites

Controladores reales con fronteras nativas simuladas comprueban: retener durante preparación, retirar tras Start, rechazar préstamo ajeno y compromiso prematuro, conservar/recuperar pose ante cancelación antes/después de sustituirla, terminar la espera sin PowerOn y no encolar Boot. El código exacto32 reproduce el salto de entrada y el Boot redundante bajo esas comprobaciones. Se mantienen las pruebas de agua, necesidades, reparación con nivel inicial cero, técnicos, progreso y limpieza. Se ejecutan además nueve gates de robots y59 suites tras congelar fuentes; los resultados efectivos y hashes acompañan al paquete.

Los tests no ejecutan mezcla de poses del motor. Comprobar en TS3 la entrada desde pose averiada, varios ciclos, cancelación/reintento, final sin segundo encendido, y que un encendido normal conserve su animación. Probar también recarga y guardar/cargar durante espera/reparación.

## Entrega y reversión

Cuatro fuentes productivas cambian, manteniendo282. Solo se sustituye la DLL del paquete completo; los7045 recursos restantes, incluidos todos los CLIP, JAZZ, modelos y traducciones, permanecen byte por byte iguales a32 (7046 total). No hay texto visible nuevo que localizar.

Instalar sustituyendo el paquete completo de Packages con TS3 cerrado, sin DLL separada en Overrides. Se conserva0.35.32 como respaldo y la caché de scripts previa. El instalador no modifica saves. Para revertir, cerrar TS3 y sustituir por el paquete completo32.
