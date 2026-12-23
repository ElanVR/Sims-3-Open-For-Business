# Brazos de Servo descontrolado: 0.35.38 candidata

Se compararon sin muestreo temporal los 102 cuadros del video original TS2 y los 1.205 de la prueba del 27nov a las 08:07:52: 1.307 cuadros en total. La referencia muestra las manos por encima de la cabeza; la prueba TS3 las mantiene junto al torso/cadera, incluso cuando los hombros reciben el gesto. La corrección de ciclos y salida de 0.35.37 no resolvió esa mezcla.

## Causa encontrada y corrección

Las curvas originales de `armsFlail` sí contienen la elevación. Al reconstruir las curvas serializadas de 0.35.37 sobre `auRig`, las manos alcanzan aproximadamente 2,08 m; la reconstrucción coincide con el movimiento fuente TS2. Cambiar arbitrariamente esas rotaciones volvería incorrecto un gesto que ya está bien convertido.

Faltaba controlar la cinemática inversa de las manos. El rig nativo tiene dos cadenas de brazos con `L_Info1..10` y `R_Info1..10`, además de sus `slotInfo`. En el clip nativo `a_idle_neutral_shiftWeight_x`, extraído del FullBuild0 instalado, ambos Info1 tienen la posición Z en 1: el objetivo de la mano está activo. Los clips porteados y sus máscaras solo cubrían las 34 rotaciones del gesto. Por ello dejaban disponibles los controles nativos de los objetivos, que pueden volver a colocar las manos abajo después de calcular los brazos.

Los nuevos clips privados Flail y Both añaden posiciones cero, con claves en los dos extremos del ciclo, para los veinte Info de manos y sus dos slotInfo. La máscara nueva cubre esas 22 pistas además de los 34 huesos existentes. No incluye `rootWorld`, controles de pies, pelvis o piernas. Spin solo conserva su clip y su máscara anteriores, sin bloquear los brazos cuando únicamente gira la cabeza. Cada curva esquelética anterior queda idéntica en bytes; el cambio no inventa ni exagera el movimiento fuente.

Se conservan el único reloj de Both, los ciclos de 17 cuadros y el cierre no bloqueante acotado de 0.35.37. El grafo nuevo solo cambia sus identificadores privados y las referencias de Flail/Both y su máscara. No se cambian la apariencia CAS, BOND, rig, modelos, reparación, mesas ni robots de servicio.

La función de Z como influencia del objetivo también está documentada por la autora que implementa sus propios controles IK en [Using IK targets in-game](https://modthesims.info/showthread.php?t=668470). La evidencia principal de esta corrección es el rig y el clip nativos extraídos y el conflicto reproducido con sus valores reales.

## Verificación y límites

La prueba reconstruye las poses desde el CLIP empaquetado, superpone las pistas nativas y reproduce analíticamente el objetivo de mano heredado. La versión exacta 0.35.37 falla porque no aporta esos controles. Se comprueban todas las máscaras y sus 22 omisiones posibles, los dos extremos del ciclo, las 68 curvas esqueléticas anteriores idénticas, ausencia de pistas de pies/raíz y que Spin siga usando sus recursos anteriores. Dos lectores independientes validan los contenedores y el grafo. Este replay del límite IK no ejecuta el mezclador C++ de TS3 ni demuestra por sí solo el resultado visual.

Las regresiones dirigidas incluyen 158 comprobaciones GAME de agua/descontrol/reparación/ruta y cierre, 91 de postura, 5.413 de necesidades, 229 de escenas/ciclos y 179 de integración en la DLL, además de sus controles negativos. Los nueve gates de robots y las 59 suites generales deben pasar sobre las fuentes finales congeladas antes de empaquetar.

Con `ofbdebug on`, los registros de Servo añaden hasta dieciséis clips nativos activos con su prioridad. El observador consulta `AnimationUtil.GetActiveClips` y libera siempre su handle; no pide estados, detiene animaciones ni altera al Sim. No se encontró una exportación nueva de la sesión de las 08:07; la última disponible al empezar era la de las 00:18. No se presenta aquella traza como prueba del comportamiento de 0.35.37.

## Paquete y prueba pendiente

Paquete completo basado en 0.35.37: 283 fuentes, DLL sustituida y cuatro recursos privados añadidos (dos CLIP, una máscara y un JAZZ), 7.063 recursos. Deben quedar idénticos los otros 7.058 recursos previos. Fuentes cambiadas: Bootstrap, WorkbenchServoRunOverlay (nombre del grafo) y WorkbenchRobotDiagnostics (observación de clips).

Instalar únicamente con TS3 cerrado, reemplazando el paquete completo en Packages. Respaldo: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.37/Elanvr_OpenForBusiness_TS3.package`. No editar partidas ni instalar otra DLL en Overrides.

Validación nativa pendiente: observar un Servo durante varios ciclos de Flail, quieto y corriendo, y contrastar la altura de las manos con la referencia. Verificar después el regreso al movimiento normal, el giro de cabeza aislado y la reparación aceptada. Las piernas deben seguir usando la ruta nativa. Con debug activo, comprobar el clip privado 03538 y las capas nativas en el registro.
