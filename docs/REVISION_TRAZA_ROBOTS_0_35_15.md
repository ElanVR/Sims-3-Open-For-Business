# Revisión de la traza E0E395B3 — 0.35.15

La sesión nueva confirma el fallo visual comunicado por el usuario. No se empaqueta ni instala otra candidata como resultado de esta revisión.

- 328 ROUTE_NATIVE_START: cero started=True, 328 started=False. En todos task==bodyTask. El hilo propio y la adquisición de escenas se ejecutan; ese cambio no resolvió el rechazo nativo.
- 141 inicios pertenecen al Robolimpiador (receta15); 187 al Centinela (receta16).
- 88 planes hacia objetivos y 240 planes de regreso dan Succeeded. El seguidor falla después, al llamar Route.Start, con Terminate/RouteFail. Ejemplo: entradas14798/14800/14801 del Robolimpiador.
- Diez planes exploratorios del Robolimpiador dan FailedBecauseNoPathToDestination. Son fallos de destino adicionales, distintos del rechazo de los328 planes válidos.
- El Robolimpiador detecta un periódico; tras no poder llegar, lo descarta y los escaneos posteriores tienen ignored=1, eligible=0. El Centinela inicia87 intentos de intervención.
- No se observa excepción gestionada del robot en el archivo revisado. No se ha establecido la causa interna del rechazo de Route.Start, implementado dentro del motor nativo.
- Solo aparecen recetas15 y16: esta sesión no prueba Hidro-robot ni RoboÑam.

Las pruebas gestionadas anteriores comprobaron despacho, reservas y propiedad de escenas con fronteras nativas simuladas. No detectaron ni podían certificar la aceptación real de Route.Start. No volver a presentar el movimiento como corregido a partir de esas pruebas. La siguiente investigación debe centrarse en los requisitos de locomoción del cuerpo y del seguidor nativo; no repetir cambios de clasificación o hilo ni compensar con teletransporte.

Evidencia filtrada y contadores en D:/TS3_Modding_Build/OFB/robot_motion_0_35_15/native_failure/. Se conserva instalado el paquete0.35.15; TS3 estaba abierto durante la revisión. La partida no se modifica.
