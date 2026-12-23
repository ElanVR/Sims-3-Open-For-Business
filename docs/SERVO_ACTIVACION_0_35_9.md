# Inicialización de Servo: análisis completo y candidata 0.35.9

El usuario pidió analizar todo el metraje cuadro por cuadro y reunir todos los cuadros en una imagen por vídeo. Se decodificaron sin muestreo 4626 cuadros del vídeo TS3 de 154.2 segundos y 1025 del vídeo TS2 de 34.167 segundos, ambos a 30 fps. La etapa `D:/TS3_Modding_Build/OFB/servo_activation_0_35_9/` contiene dos PNG con todos los cuadros completos reducidos, numerados y en orden. Las láminas miden 7680×10670 y 3840×7740. Se conservaron además hojas ampliadas de la región de interés y un CSV con tiempo, hash de imagen y cambio de píxeles para cada cuadro.

En el mod se observa un corte al Servo erguido aproximadamente en el cuadro 608 (20.267 s), antes de aparecer la pose plegada hacia 21.4 s. En la referencia el despliegue comienza desde plegado y mantiene la continuidad. El resto del primer vídeo incluye una espera prolongada tras el arranque; no es toda una animación de 154 segundos. Las láminas completas sirven de índice temporal y las ampliaciones permiten distinguir las poses; una vista reducida de miles de cuadros no basta para inspeccionar sus detalles.

Se contrastó el código original `7FFB8474:100E`, Initialize - Place Servo: aplica el overlay de la tabla adulta `a-servo-activate-pose` antes de Fade Object - IN. La implementación anterior revelaba al nuevo Sim en Create y en CheckBoot, y solo después la interacción Boot solicitaba Start.

## Corrección

- El GameSim se crea oculto desde `SimInitParameters.HiddenFlags=Model`, con posición y orientación de la carcasa en los parámetros nativos. Ocultar solo el valor devuelto por Instantiate llega tarde si la fábrica cede ejecución. Se mantiene AddToObjectManager=true: es un Sim residente real.
- La fábrica privada es exclusiva de la descripción humana adulta recién creada de Servo. Conserva la fábrica GameSim, atuendo/rig nativos, footprints dinámicos, objetos iniciales, registro de envejecimiento, preparación de ocultos, adaptación de futuro, evento de instanciación y salud del flujo original. No se usa como reemplazo general de SimDescription.Instantiate ni sobre Sims viajeros, adolescentes o descripciones preexistentes.
- Create mantiene la carcasa visible y deja al Sim oculto si Boot fue encolado. CheckBoot conserva ese estado mientras haya un arranque vigente.
- Boot adquiere su controlador oculto, solicita y completa Start, consume la carcasa y revela el Sim ya plegado. Después ejecuta PowerOn. Consume no retira la carcasa antes de la pose salvo en las rutas explícitas de recuperación/cancelación.
- La salida libera BootPending y restaura la visibilidad también si una fase o el relevo fallan. La recuperación de carga cancela el arranque incompleto antes de consumir la carcasa. Se conservan identidad, herencia y hogares.

No se cambia ningún CLIP, JAZZ, CASP, malla, textura, BOND o BONE. El traje confirmado y los recursos 0.35.8 permanecen idénticos. Solo cambia la DLL y su versión; no hay nuevas cadenas que traducir.

## Pruebas y límites

`tests/ServoActivation0359Tests.cs` compila el WorkbenchServoCommand real contra fronteras simuladas e impide revelar al Sim durante Start o iniciar PowerOn sin haber retirado antes la carcasa. Conserva las pruebas de fallos de fase/relevo/limpieza, arranque huérfano, retirada del mundo y recarga: 38 comprobaciones. La producción 0.35.8 es un control negativo y falla la nueva secuencia.

El verificador comprueba el contrato de creación oculta y el recuento completo de cuadros. El empaquetador exige la regresión de 59 suites sobre la DLL actual y relee el package completo: 6989 recursos, solo S3SA sustituido y 6988 recursos anteriores idénticos. Estas pruebas no ejecutan la fábrica, el renderizador o SACS de TS3; la continuidad visual definitiva sigue pendiente de prueba nativa. La instalación requiere TS3 cerrado y no modifica las partidas.
