# Servo apagado y recargando: candidata 0.35.10

El usuario confirma que persiste el regreso a idles después del apagado. El archivo `C:/Users/adaf2/Videos/2026-11-22 00-11-56.mkv` ya no existe en la ruta al revisarlo de nuevo. Las antiguas hojas video1.jpg del staging 0.35.8 son ahora archivos de un byte y tampoco permiten una nueva inspección. Se informó de esta limitación y no se afirma haber vuelto a visionar el archivo. El diagnóstico nuevo contrasta el código, el paquete realmente instalado y los BHAV/ANIM originales.

## Contrato original y causa identificada

La tabla adulta `7F79182B:0081` contiene `a-servo-powerOn` en 1, `a-servo-powerOff` en 2 y `a-servo-powerOff-pose` en 3. Interaction - Power Off anima 2 y aplica el overlay 3 con Temp1=-1. Recharge - Loop utiliza los mismos índices 2,3,1. La pose fija tiene duración original cero; el exportador creó dos muestras idénticas a 30 Hz.

La corrección HoldPose de 0.35.8 conservaba la última muestra, pero los nodos seguían siendo finitos. Eso no reproduce la propiedad de un overlay indefinido frente al controlador idle. En esta candidata LoopOff y LoopBroken llevan tanto el flag de estado LoopAsNeeded como los flags Play LoopAsNeeded/Interruptible. Se conserva HoldPose. El controlador solicita esos estados sin espera bloqueante y conserva la misma máquina hasta el encendido; no repite la petición en cada tick ni la vuelve a emitir al recuperar una espera ya sostenida.

El encendido corriente retoma PowerOn desde la pose de apagado, sin ejecutar Start, que queda reservado a BootPending de una inicialización nueva. La ruta del mando utiliza un comando receptor interno RemoteShutdown para poder animar PowerOff incluso cuando el interruptor ya marcó PoweredDown. Se conservan los filtros de acceso externo y todas las etiquetas existentes.

## Alcance

Solo cambian el grafo privado ElanvrOFB0350Servo y la DLL. Dentro del grafo únicamente cambian cuatro campos de flags: estado y Play de LoopOff y LoopBroken. No cambian transiciones, prioridades, actores, clips o tiempos. Todos los CLIP, materiales, CASP, GEOM y demás recursos de 0.35.9 permanecen idénticos. Se conserva la creación oculta de Servo y el intercambio desde la pose plegada. No hay cadenas visibles nuevas ni cambios en STBL.

## Verificación

El verificador compara el parche exacto contra el grafo instalado y rechaza expresamente los nodos finitos anteriores. Comprueba que ambos clips fijos tienen dos muestras idénticas en todas sus curvas. Contrasta la pose con el último cuadro de PowerOff y el primero de PowerOn; las diferencias máximas por componente son aproximadamente 0.00057 y 0.00884, dentro del umbral de 0.01.

La prueba compila el controlador real y ejecuta apagado, 180 ticks de espera sin perder el loop, recarga hasta completar energía, cancelación sin encender automáticamente, encendido desde el controlador retenido, receptor del mando y la regresión de inicialización/recuperación. La versión anterior falla el nuevo contrato de petición no bloqueante. El lector s3pi independiente vuelve a leer los chunks Jazz. Estas pruebas simulan SACS y el programador; no prueban render o mezclas nativas.

Se exige compilación y las 59 suites generales antes de empaquetar. Lectura posterior del paquete completo: 6989 recursos, dos reemplazos, 6987 recursos anteriores idénticos. La instalación requiere TS3 cerrado y no modifica partidas. La prueba visual pendiente es apagar, mantener varios minutos, encender y repetir el ciclo durante una recarga y con el mando.
