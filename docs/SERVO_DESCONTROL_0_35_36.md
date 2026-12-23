# Servo: superposiciones durante la carrera — 0.35.36 candidata

Se revisaron los 1189 cuadros a 30 fps de `C:/Users/adaf2/Videos/2026-11-26 10-30-40.mkv`, sin muestreo temporal. Las doce láminas cronológicas con el encuadre completo están en `D:/TS3_Modding_Build/OFB/servo_running_0_35_36/video/all_00.jpg` a `all_11.jpg`; `frames.json` conserva el recuento. Los gestos se intercalan con carreras, con saltos visibles a postura neutra: alrededor de 4.1–5.8 s aparece la extensión lateral de brazos; 9–13.9 s muestra carrera y parada; 14.8–16.7 s muestra movimiento de brazos y retorno brusco; 26.5–29.4 s y 33.8–37.8 s repiten el patrón. Las pausas de la grabación y los cuadros donde mobiliario/paredes ocultan a Servo no permiten atribuir cada cuadro a un estado interno sin instrumentación.

## Causa contrastada

El paquete35 tiene dos clips de16cuadros/500ms, convertidos de `a-servo-malfunction-armsFlail-overlay` y `a-servo-malfunction-headSpin-overlay`. Ambos exportaban57huesos: incluso el giro de cabeza escribía valores constantes para raíz, pelvis, piernas y brazos. El grafo los ejecutaba como fases de cuerpo completo con pose retenida. `WorkbenchServoFault` esperaba la ruta y luego creaba otra escena, cuyo Start/Finish solicitaban Idle. No eran superposiciones durante la locomoción.

El código local original EP3 `Run Amok - Run Around`, TGI `42484156:7F79182B:0000000000001018`, utiliza Overlay Animation antes de Route to Slot/Relative Routing y Stop Animation después. Dos tiradas independientes de50% permiten brazos, cabeza, ambos o ninguno. El extracto comprobado está en `original_run_around.json`; `audit.json` registra pistas y recursos de la base35. No se infiere este funcionamiento únicamente del nombre de los archivos.

## Cambio

`WorkbenchServoRunOverlay` acompaña la ruta nativa, sin Idle ni espera de una escena corporal antes/después. Usa un grafo privado con capas recortadas:34huesos originales en brazos/tronco y2en cuello/cabeza; nunca raíz, pelvis o piernas. Si actúan ambos, la máscara de brazos excluye cuello/cabeza para que las capas no compitan. Se conservan todos los valores empaquetados de las pistas retenidas, sus16cuadros, duración y eventos originales; no se reconstruye ni recorta el gesto. Los clips nuevos tienen IDs privados y los anteriores quedan intactos.

El grafo repite los gestos mientras dura la ruta y mezcla entrada/salida en0.15s. Hereda NormalPlus15000 como capa, sin HoldPose/HoldAllPoses. Al llegar solicita salida; cancelación, cambio de mundo/modo, destrucción o cambio de interacción disponen únicamente el controlador propio, sin ceder desde Dispose. La lógica de avería, reparación, agua, descargas y poses anteriores se conserva. Se añaden trazas `AMOK_ROUTE_BEGIN/END` bajo el diagnóstico existente.

## Verificación y límites

Las pruebas ejecutan los controladores productivos con fronteras nativas simuladas: combinaciones de capas, inicio no bloqueante antes de ruta, ausencia de Idle, salida, cancelación, propietario/generación y limpieza. El control con la fuente exacta35 reproduce la escena corporal incorrecta. Lectores independientes contrastan las pistas conservadas, pesos de máscaras, ausencia de pelvis/piernas, capas no solapadas y el grafo serializado. Se vuelven a ejecutar reparación/cancelación, agua/descarga, apagado y necesidades, los nueve gates de robots y las59suites completas antes del empaquetado.

Esto no ejecuta el mezclador C++ de TS3. La continuidad visual de las capas sobre la carrera sigue pendiente de prueba en el juego. No afirmar que el video de entrada fue grabado con35 ni que la candidata ya fue validada visualmente.

## Entrega y reversión

Base íntegra0.35.35, SHA256 `f85b98e4dbd7bab79d9b60ac45789c9d8fc7f44f0c4d6edfd65163177b0802d5`. Solo cambian Bootstrap/WorkbenchServoFault y se añade WorkbenchServoRunOverlay,283fuentes canónicas. Una DLL reemplazada y seis recursos privados añadidos:7055recursos,7048anteriores idénticos. Ningún recurso visual de reparación, apagado, traje, talleres o robots se reemplaza. Instalar el paquete completo únicamente con TS3 cerrado, conservando saves y la base35 para reversión.
