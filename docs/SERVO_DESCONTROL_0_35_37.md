# Servo al correr: candidata 0.35.37

La sesión del 27 de noviembre muestra gestos bruscos y un Servo detenido mientras sigue activa la interacción de descontrol. Se revisaron los 6.329 cuadros del video `C:/Users/adaf2/Videos/2026-11-27 00-14-57.mkv`, distribuidos sin saltos en 32 planchas, además de ampliaciones. La segunda mitad muestra un Servo retenido junto a los muebles mientras otro todavía corre; al final ambos permanecen en poses fijas. El resto de los Sims y la interfaz siguen avanzando.

## Traza y límite de la evidencia

`OFBDebug_Export_4399768A.xml` contiene 11.250 entradas, 17 inicios de ruta y 16 finales. Para `0xf4b500f59417c890`, el inicio de las 00:16:05.334 no tiene final en esa exportación; desde las 00:16:27 aparece repetidamente en `(1168.8920,45.8995,1023.5000)` hasta las 00:18:08. Sigue descontrolado y pendiente, sin estar averiado, apagado ni recargando. La versión anterior registraba el final después de cerrar el overlay: no permite distinguir con certeza una espera de ruta de una espera del gesto. Se añade `AMOK_ROUTE_RETURN` entre ambas para resolverlo en la siguiente sesión.

Los ScriptError contemporáneos de Ethan Bunch y Jamie Jolina-Steel corresponden a `GoHere`/`FacialNone`; hay casos anteriores equivalentes. No prueban que Servo los cause y esta corrección no modifica esas rutas ajenas.

## Cambios

1. `Finish` dejaba una petición bloqueante de salida sobre un controlador con animaciones en bucle. La implementación nativa de SACS renueva su espera con eventos `AnimationDone`: el argumento de quince minutos no es un plazo exterior fijo. Ahora se solicita Exit sin esperar AnimationDone, se observa su entrada, se conceden seis ticks de mezcla y se impone un máximo exterior de 75 ticks. Si falta la señal, se registra el timeout y se retira solo el controlador propio; no se fuerza Idle ni se cura o termina el descontrol. Generación, propietario, cancelación, modo y contexto siguen invalidando la espera.
2. El estado combinado anterior iniciaba dos Play en bucle sobre el mismo actor. El nuevo estado tiene un solo Play y un clip que conserva las pistas originales de brazos y usa las de Spin únicamente para cuello/cabeza. Los estados de un solo gesto también mantienen un único reloj. Exit queda vacío, sin Stop que pueda alcanzar otras capas del actor.
3. Los clips de 16 cuadros no cerraban sobre la primera pose: el salto angular máximo era de 43,46 grados en Flail y 62,90 en Spin. Se conservan íntegros los dieciséis cuadros empaquetados y se añade la primera pose como cuadro 17 para interpolar el retorno. Esto añade un intervalo de 1/30 s al ciclo convertido, de 0,5 a aproximadamente 0,533 s. Es una corrección de interpolación para TS3; no se afirma que ese sea el período exacto de reproducción del motor TS2. La forma original de los gestos no se redibuja.

Se conservan las dos tiradas independientes del 50 % antes de la ruta del original TS2 `7F79182B:1018`, las reglas de descontrol y la ruta de EA. Las máscaras previas de brazos y cabeza se reutilizan y no incluyen raíz, pelvis o piernas. No se cambian los cinco grafos completos aceptados de reparación/talleres, sus clips, los modelos, Servo CAS, los robots de servicio ni las interacciones comerciales. Dispose sigue sin ceder ejecución y no solicita animaciones.

## Verificación y entrega

La verificación dirigida ejecuta el código GAME de producción: 158 comprobaciones de agua/descontrol/reparación/ruta, salida diferida, timeout sin señal y cinco interrupciones durante la espera. La fuente exacta de 0.35.36 falla por la salida bloqueante; tres controles negativos adicionales detectan plazo excesivo, mezcla omitida y pérdida de contexto. También se comprueban 91 casos de postura, 5.413 de necesidades, 229 de escenas y ciclos, 178 comprobaciones de integración en la DLL y los controles históricos. Dos lectores independientes validan clips y grafo; se conservan 1.120 muestras originales y el primer/último cuadro del nuevo ciclo coincide. Los nueve gates de robots y las 59 suites generales deben pasar sobre las fuentes congeladas antes de entregar.

Paquete completo basado en 0.35.36: 283 fuentes; DLL sustituida y cuatro recursos privados añadidos (tres CLIP, un JAZZ), 7.059 recursos totales. Los otros 7.054 recursos previos deben ser idénticos. Se sustituye únicamente `Mods/Packages/Elanvr_OpenForBusiness_TS3.package`, con TS3 cerrado. No se editan partidas. Respaldo completo: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.36/Elanvr_OpenForBusiness_TS3.package`.

Estas comprobaciones no ejecutan el mezclador ni las rutas del motor C++. La candidata necesita validación visual en TS3: observar ambos Servos durante varios trayectos y confirmar la continuidad de los brazos y que siguen avanzando después de llegar. Con `ofbdebug on`, cada `AMOK_ROUTE_BEGIN` debe poder contrastarse con `RETURN`, `OVERLAY_EXIT_READY` o `TIMEOUT`, y `END`. Un BEGIN sin RETURN señalaría la ruta nativa, no la espera de salida corregida aquí.
