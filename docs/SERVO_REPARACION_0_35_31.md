# Servo y ciclos de animación — candidata 0.35.31

## Traza y video

Se revisaron los 2573 cuadros (30 fps, 85,77 s) del video completo del 25 de noviembre mediante 26 hojas consecutivas, conservadas en staging. Se ven saltos a postura estándar en 512–588, 995–1015, 1340–1412, 1847 y desde 2254. Hay interrupciones de interacción además de discontinuidades de animación; el video por sí solo no prueba una causa única.

OFBDebug_Export_A410D43C registra cuatro inicios de reparación, dos interrupciones y dos reparaciones de técnicos terminadas. Las 34 iteraciones del reparador de la familia descuentan cero; las dos del técnico descuentan 200. No hay excepción OFB de reparación en esa exportación. El ScriptError GoHere/FacialNone anterior no establece un fallo de esta reparación.

## Correcciones

- Las fases esperan el evento terminal del CLIP corporal; la reparación espera ambos Sims. Las herramientas u otros clips cortos no pueden adelantar el ciclo. Los cinco grafos privados conservan la pose al terminar y desactivan la interrupción del Play; mantienen sus estados, clips, actores y transiciones.
- Se añadieron marcadores al final de 46 clips existentes, conservando literalmente las curvas serializadas de 43. Solo los tres clips del reparador ajustan el contacto de 1 a 0,7 m, con el mismo rumbo detrás de Servo. Los aliases de fase comparten marcador sin acumular handlers.
- La Destreza nativa aprende de forma continua (tasa propia 5, retirando solo esa tasa al terminar). La fórmula original de decremento ya puede salir del redondeo a cero con nivel inicial cero. Antes, 0,5 puntos por ciclo frente a 1500 del primer nivel dejaban el avance atascado durante horas. Se preservan los modificadores nativos, el riesgo de descarga y los 200 puntos de reparación.
- El medidor propio de reparación, sobre Servo, muestra la fracción reparada. La barra de Destreza del reparador sigue representando aprendizaje. Se oculta únicamente el medidor de esta interacción al cancelar o terminar.
- Al devolver la pose prestada por una reparación, la espera de Servo vuelve a adquirir su driver en el task del propio Servo y restaura LoopBroken/LoopOff. La limpieza y GiveBack no solicitan animaciones ni ceden ejecución.

## Comparación con modelos

Contacto_03530.png y Contacto_03531.png comparan las mallas reales de cabeza/cuerpo de Servo y torso/manos nativos de TS3. Contacto_animado_03531.gif recorre el Loop completo con 121 muestras a 15 fps. Es un render de diagnóstico de las mallas deformadas por los clips, sin huesos dibujados; no es una captura del motor ni un Sim humano completo. Los 580 cuadros de contacto se contrastan además con el IK original de TS2.

## Validación y alcance

Los informes de staging registran pruebas de los controladores reales con fronteras nativas simuladas, controles negativos, lectura independiente de Jazz/CLIP, nueve gates de robots y las 59 suites. El manifiesto de entrega identifica los resultados y hashes efectivos. Nada de esto sustituye la prueba visual en TS3: comprobar descontrol completo, varios ciclos en las tres mesas, reparación con Destreza baja y por técnico, cancelar/repetir reparación y conservar la pose apagada. Probar también guardar/cargar y cambiar de modo durante una interacción.

Solo cambian cinco fuentes productivas y 52 recursos existentes (DLL y 51 animaciones/grafos), manteniendo 7046 recursos y 282 fuentes. Los 6994 restantes se comparan byte por byte con 0.35.30. Robots móviles, CAS de Servo, modelos, rigs, economía y traducciones existentes se conservan. No hay texto visible nuevo que localizar.

## Instalación y reversión

Sustituir el paquete completo en Packages con TS3 cerrado. No instalar DLL separada en Overrides. La instalación verifica hashes, conserva scriptCache en staging y no modifica partidas. Para revertir, con TS3 cerrado sustituir por el paquete completo de Abren_Negocios_TS3_0.35.30; usar una partida de prueba si se quiere comparar comportamiento sin guardar.
