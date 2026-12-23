# Servo invisible · candidata 0.35.3

La captura del usuario invalida la validación visual pendiente de Servo en la
0.35.2. Su experiencia con el atuendo nativo de SimBot sirve como referencia
de una apariencia que sí se mostraba en su instalación.

Se identificaron dos problemas:

- Los recursos CAS privados se serializaron con contenedor RCOL versión 0.
  Los donantes nativos de TS3 usan versión 3; además, sus GEOM tienen una raíz
  interna anónima, mientras que el exportador la publicó con una clave propia.
  Se corrigen los 12 GEOM de cuerpo/cabeza de ambos sexos y sus cuatro VPXY.
  Todos los bytes del contenido de los chunks permanecen idénticos. No se
  cambian geometría, UV, pesos, texturas, materiales ni animaciones.
- ErrorTrap registró `Attempting to yield in a non-yielding context!` durante
  la salida de `WorkbenchServoCommand.Run`. La limpieza llamaba a una espera
  de animación desde `finally`, antes de revelar el modelo. El relevo normal
  se ejecuta ahora dentro del recorrido normal; `finally` revela primero y
  libera el controlador sin esperar animaciones. También se revela al Sim
  antes de solicitar el retrato inicial y durante la recuperación del encendido.

Los Servo existentes con revisión de apariencia anterior a 2 reconstruyen
una sola vez sus atuendos originales, con claves de caché nuevas, y solicitan
renovar los retratos. Se conservan el personaje y sus datos; la lista Special
con los atuendos de retirada se conserva por identidad. Un fallo de cambio
restaura el mapa y la edad anteriores. Un fallo de miniatura conserva el
atuendo recuperado. Los Servo nuevos nacen con la revisión 2.

Las pruebas específicas incluyen 96 comprobaciones del contenedor y rechazan
los 16 recursos anteriores; también decodifican el contenido de los recursos
corregidos y lo comparan con el anterior. El controlador real pasó 37 casos
de encendido/visibilidad con fallos nativos simulados; la implementación
0.35.2 falla ese escenario. La recuperación real pasó 16 comprobaciones y la
fábrica 104. Estas pruebas no ejecutan el render nativo de TS3.

La candidata reemplaza la DLL y los 16 recursos CAS propios. Los otros 6.970
recursos de la 0.35.2 permanecen idénticos. Se conserva un único paquete en
Packages. El juego debe estar cerrado al sustituirlo. Las pruebas visuales
en partida siguen pendientes; no se presenta el render como confirmado.

Evidencias, fuentes nativas de contraste y recursos corregidos:
`D:/TS3_Modding_Build/OFB/servo_visibility_0_35_3/`.
