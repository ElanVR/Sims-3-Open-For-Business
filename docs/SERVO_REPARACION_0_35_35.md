# Cierre sincronizado de cancelación — 0.35.35

El usuario confirma que la salida34 se ve bien, pero solo al cancelar observa al reparador ya en idle y aún retenido mientras Servo mantiene la reparación. No se informó ese retraso al completar normalmente.

CancelRepair34 esperaba el final de los286 cuadros de salida y entonces pedía RequestBrokenPoseReturn al task de Servo. La latencia de ese retorno se sumaba después de la animación. Además solicitaba otro Idle del reparador antes de salir del grafo.

Ahora la petición se inicia antes de WaitMotionCancel. El task de Servo puede preparar y reconocer su pose durante la salida del reparador. Se conserva BrokenPoseReturned como barrera para no revelar Standing. Cuando la pose llega dentro de la salida, no hay espera adicional después. Si la petición temprana falla, se permite el mismo reintento/fallback acotado; nunca se elimina la protección de contexto ni se retira la escena antes del reconocimiento.

Se elimina únicamente el Idle redundante del reparador al cerrar CancelRepair. Start ya mantiene su Standing subyacente y la animación de salida termina incorporada. Las reparaciones exitosas, animaciones, tiempos de clips, grafos, reconocimiento y comando de Servo permanecen iguales.

La prueba de los controladores reales con frontera nativa simulada retrasa la pose5ticks y la salida10: la candidata termina en10, la fuente exacta34 serializa15 y solicita Idle posterior. Se verifica además que el clic de cancelación siga activo, no conceda reparación ni encendido y las interrupciones graves no fuercen animación. Se mantienen pruebas de agua/reparación/retorno, nueve gates de robots y59 suites generales; los informes efectivos acompañan la entrega. Esto no ejecuta el planificador ni el render C++: falta comprobar el final simultáneo en TS3.

Dos fuentes productivas (Bootstrap/Secondary),282 total. Solo se reemplaza DLL;7048 recursos anteriores idénticos de7049, sin texto visible nuevo que localizar. Sustituir el paquete completo de Packages con TS3 cerrado, sin DLL en Overrides. Respaldo completo34 y caché de scripts preservados, sin editar saves.
