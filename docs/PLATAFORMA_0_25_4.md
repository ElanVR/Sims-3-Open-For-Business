# Giro de la plataforma — 0.25.4

## Error observado y corrección

El vídeo del usuario del 22 de octubre muestra que la plataforma retiene su orientación y salta un cuarto de vuelta. La 0.25.3 tenía cinco claves separadas por 491 fotogramas. La prueba anterior medía la velocidad entre esas claves suponiendo interpolación esférica: no comprobaba el movimiento que se observa en TS3. Esa validación era insuficiente y no se reutiliza para justificar este cambio.

El clip nuevo contiene 1.965 muestras consecutivas, a 30 fps, durante una vuelta de 65,5 segundos. Recupera el muestreo denso del export anterior y comprende una vuelta entera. Conserva el sentido de giro y los huesos estáticos de la 0.25.3. El período original combinado de TS2 era 65,499 segundos; se redondea un milisegundo para mantener la frecuencia nativa exacta.

El último fotograma precede a la posición inicial; el siguiente pertenece a la nueva vuelta. No se duplica la pose inicial al final. Las muestras incluyen todos los fotogramas de movimiento, siguiendo la exportación por fotograma y el intervalo final excluido del exportador de s3py local. El autor de [CLIP Tool documenta el relleno de los intervalos interpolados al exportar](https://sims3cliptool.wordpress.com/); la prueba nueva no supone que el motor interpole las cinco claves anteriores.

## Verificación

`verify_car_rotation_0254.py` usa el lector binario independiente `clip_verify.py` y contrasta sus cuaterniones con s3py. Comprueba todos los índices consecutivos, el avance angular, tres vueltas concatenadas, la unión entre vueltas y la conservación de los otros huesos, actor y tabla IK. El clip anterior de cinco claves debe ser rechazado por el requisito de cobertura temporal.

Resultados: 2.012 comprobaciones; salto máximo por muestra 0,214 grados; error angular máximo inferior a 0,028 grados respecto al giro ideal. Existe la pequeña cuantización propia del formato nativo. No son medidas del motor gráfico: falta confirmar la fluidez dentro de TS3.

## Alcance y conservación

Solo cambia el CLIP de giro. Los otros 3.941 recursos del paquete permanecen idénticos a la 0.25.3, incluida la DLL 0.25.3.0, el JAZZ, las bombillas, los materiales, los swatches y las correcciones de compra/uso de mercancía. Las 59 suites de la DLL se reutilizan únicamente tras comprobar que todos sus inputs y hashes siguen idénticos. El escenario comparado de entrada de toldos se ejecuta en una carpeta aislada antes de empaquetar.

Etapa: `D:/TS3_Modding_Build/OFB/car_rotation_0_25_4`. Las vistas del objeto CarDisplay heredan revisiones anteriores. No se sobrescriben exports históricos. La instalación requiere TS3 cerrado, respalda la 0.25.3 y no modifica partidas.
