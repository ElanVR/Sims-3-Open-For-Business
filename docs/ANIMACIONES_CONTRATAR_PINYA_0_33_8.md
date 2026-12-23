# Animaciones de contratar y «¡Somos una piña!» — 0.33.8

Se sustituyen los cuatro clips corporales OfferJob (aceptación/rechazo, propietario/candidato) y las cinco fases corporales de Rally con megáfono. No se cambian las condiciones, resultados, pagos, beneficios, menús ni traducciones. La DLL solo cambia su número de versión. Los grafos JAZZ, modelos, clips del objeto y tiempos de eventos conservan sus bytes anteriores.

## Evidencia y causa

Los vídeos del 9 de noviembre, 10:50:02 y 10:50:53, se decodificaron a 30 Hz (815 y 1227 fotogramas). Las hojas de acciones, recortes y comparaciones de fotogramas contiguos se conservan en `D:/TS3_Modding_Build/OFB/social_motion_0_33_8/video`. La sesión `OFBDebug_Export_278A3B20.xml` confirma una oferta rechazada a Miraj Alvi y las fases Start, Loop2, Loop5, Loop1 y End del megáfono de Pablo Martínez. Loop5 es el alias ya existente que permite repetir la segunda variante.

La conversión anterior omitía las cadenas de las piernas cuando `root_trans.ContactIk=0`. Esa señal no desactiva las cadenas independientes de los pies: estas animaciones ni siquiera contienen rotaciones de muslos o pantorrillas. Conservar sus posiciones FK dejaba las piernas rígidas siguiendo la inclinación de la pelvis.

También se confundían las tangentes ANIM con números IEEE binary16. El formato usa signo, significando explícito de diez bits y exponente; no tiene el bit implícito de binary16 y expresa la pendiente por milisegundo. Además, la tangente de salida de una curva continua corresponde a la clave actual. La aproximación anterior podía llevar el control del pie derecho a −0,353 m al aterrizar en Loop2 (4100 ms); la lectura corregida da +0,225 m sin recortar la curva.

La nueva conversión conserva el plano de flexión, distribuye el giro del brazo entre bíceps y muñeca y mezcla las rotaciones locales con `WeightIk`. Una cadena con peso cero conserva la animación FK; los contactos seleccionan su objetivo y no sustituyen ese peso. Los pies usan su calibración de orientación de reposo. Al repartir el giro entre muñeca y mano se conserva la continuidad temporal: dos cuaterniones de signo opuesto representan la misma orientación y no deben provocar una vuelta de la muñeca. Los objetivos propios, del otro Sim y del megáfono se resuelven en sus respectivos espacios.

## Referencias de formato

Se contrastaron el [lector y muestreador de opensims2-public](https://github.com/opensims2/opensims2-public/blob/main/src/formats/anim.cpp), sus [pruebas de formato](https://github.com/opensims2/opensims2-public/blob/main/tests/test_anim.cpp) y el [lector de OpenTS2](https://github.com/LazyDuchess/OpenTS2/blob/master/Assets/Scripts/OpenTS2/Files/Formats/DBPF/Scenegraph/Block/AnimResourceConstBlock.cs). La interpretación de tangentes fijas de OpenTS2 no se adopta: contradice tanto los patrones originales como la lectura específica del formato del primer proyecto. Los archivos consultados y sus datos de investigación se conservan en la etapa 0.33.8.

El lector histórico sigue siendo la opción predeterminada para reproducir exportaciones anteriores. Un parámetro explícito permite usar el nuevo tipo de curva solamente en estos nueve clips; no se regeneran las demás animaciones aceptadas.

## Comprobación y límites

La verificación específica lee de nuevo las curvas comprimidas TS3 con un lector independiente, recorre los 1183 fotogramas exportados y compara sus pies con los controles originales. Comprueba longitudes de extremidades, roles, duración, reloj, eventos y continuidad de las muñecas. La tolerancia de apoyo tras comprimir el CLIP es 5 mm; la desviación máxima medida es 3,127 mm, frente a 93 cm del paquete rechazado. Antes de comprimir, el ajuste de pies es inferior a una millonésima de metro. Los nueve clips de 0.33.7 son controles negativos: deben fallar la comparación de apoyos que pasan los nuevos. También se comprueban los 65536 patrones de tangente, las curvas continuas y el reloj de claves horneadas.

El paquete conserva 5128 recursos: únicamente cambian S3SA y nueve CLIP; 5118 recursos, incluidas las 23 STBL, permanecen idénticos. La instalación conserva una copia del paquete anterior y no modifica partidas guardadas.

Estas pruebas y los dibujos de esqueletos no ejecutan el render, morphs ni mezcla de animaciones del motor TS3. La comprobación visual final corresponde a una prueba dentro del juego: contratar con aceptación y rechazo, y ejecutar «¡Somos una piña!» completa. Los informes distinguen expresamente esa prueba pendiente de las comprobaciones locales.
