# Animación de objetos y reintentos de pago — 0.10.3

## Evidencia de la prueba

El usuario confirmó que los dos Sims se animan mejor y que la reposición termina, pero la caja y los accesorios permanecen rígidos. `Video-2.avi`, de 13.77 segundos, muestra la reposición: el artículo aparece al final y el portapapeles permanece mal orientado durante el movimiento de las manos. El pago y su segundo intento se describieron en el mensaje; ese caso aún no tiene vídeo actual adjunto.

Los registros disponibles de 0.10.2 contienen rutas de cola fallidas por un objeto bloqueador y la creación de carteles Agotado. No contienen un fallo de eventos de dinero que permita atribuir con certeza la interrupción del pago a una fase concreta. Esta revisión añade esa información a los retornos que antes eran silenciosos.

## Causas corregidas

### Componentes ausentes en objetos

Los OBJK de la caja y accesorios se clonaron de objetos estáticos. Contenían Transform, LotObject, Physics, Model, Script y Location, pero carecían de **Animation** (`0xEE17C6AD`) y **Sacs** (`0x3AE9A8E7`). Los objetos animados nativos comparados incluyen ambos componentes después de Model. Tener CLIP, rig y pesos correctos en el paquete no bastaba para que ese objeto pudiera evaluar sus pistas.

Se añaden ambos componentes, una sola vez y en el orden nativo, a la caja y los tres accesorios. El editor limita esta actualización a las clases del registro y accesorios comerciales. Los componentes de los letreros y bolsas anteriores no se reconstruyen.

### Marcas de los huesos

El creador de nuevos huesos dejaba `flags=0` y contraparte `-1`. Los huesos de los objetos nativos comparados —caja de arena, lavavajillas, frigorífico y lápiz— usan `0x23` y su propio índice como contraparte en partes que no se espejan.

Se aplica esa política nativa a los huesos convertidos de caja, cajón, billete, bolígrafo y páginas del portapapeles. Las transformaciones de enlace, pesos, paletas y pistas originales se conservan. La comprobación final lee directamente los RIG y OBJK del paquete, en vez de confiar en una vista previa de geometría.

### Anclajes de accesorios

Las pistas de `OFB_attachment` ya contenían el agarre TS2 y la compensación de la ranura de mano de TS3. Al no poder animarse el objeto, esa pista tampoco podía aplicar el giro y desplazamiento; el accesorio seguía solamente la ranura de mano con su transformación estática.

Se comprobó la composición de los CLIP serializados con los BOND de las ranuras de mano, frente a la composición directa de agarres y CRES originales. Se revisaron 22 CLIP de objeto, 110 fotogramas y 2 290 condiciones. El mayor desvío es aproximadamente **0.49 mm** y **0.041°**. No se añadió un giro arbitrario al modelo ni se cambió la conversión corporal.

Esta comparación verifica el espacio de coordenadas y el anclaje calculado. Sigue pendiente confirmar la deformación, variaciones CAS y mezcla de animaciones dentro de TS3. Tanto esta lectura como la conversión usan el decodificador ANIM provisional, por lo que no certifican su interpolación temporal frente al motor original de TS2.

### Salida y reintentos

Un pago que terminaba o fallaba durante el procesamiento liberaba el controlador con Reset/Dispose sin solicitar previamente los estados Exit que contienen los Stop de los participantes. Ahora el flujo solicita la salida de los dos Sims antes de desechar el controlador. La reposición también ejecuta su salida al terminar.

La salida que puede ceder el hilo se ejecuta fuera de bloques `finally`; la limpieza de excepciones conserva Reset/Dispose sin esperar al simulador. Al concluir cada mitad del pago se libera únicamente la sincronización cuyo destino pertenece a esa pareja y se rompe el enlace bidireccional. La cesta impagada y la mercancía siguen reservadas para un intento nuevo.

Los fallos de procesamiento registran índice del artículo, razones de salida de ambos Sims y eventos recibidos. El cobro sigue requiriendo todos los eventos originales; ningún tiempo fijo ni señal falsa sustituye la finalización.

## Qué se conserva y qué se verificó

- Los 32 CLIP corporales mejorados de 0.10.2 son idénticos byte a byte.
- Los seis recursos de transporte de bolsa aprobados en 0.9.6 son idénticos byte a byte.
- Las cuatro texturas de caja y accesorios son idénticas a las entregadas en 0.10.2.
- Compilación de 0.10.3 con las bibliotecas locales de TS3.
- 29 suites de código, incluida la limpieza de un pago fallido y reintento con la misma visita.
- Lectura de componentes, huesos, pistas, estados y eventos en los recursos finales y en el DBPF empaquetado.

Los informes JSON incluidos recogen los hashes y recuentos finales. Las pruebas de código usan sustitutos de las llamadas nativas; no ejecutan TS3. Todavía debe confirmarse dentro del juego que el pago ahora termina y que el cajón y accesorios se animan y anclan correctamente.

## Prueba

1. Reinicia TS3 con 0.10.3.
2. **Vende y vuelve a colocar la caja del mod.** Los componentes se crean al instanciar el objeto; actualizar el paquete no añade por sí solo los componentes a una caja ya guardada.
3. Prueba una compra y observa apertura/cierre del cajón, giro del billete, cobro y retirada de la postura de bolsa. Si un intento falla, comprueba también el siguiente.
4. Repón un producto y observa el portapapeles y bolígrafo. Estos accesorios se crean de nuevo para cada sesión, sin reemplazo manual.
5. Si el pago vuelve a fallar, el nuevo registro permite localizar la fase exacta. Conserva el ScriptError y, cuando esté disponible, el vídeo del intento.

## Referencias

La evidencia principal son OBJK, RIG, CLIP y código nativos extraídos de las instalaciones locales. Se contrastó la estructura CLIP con el [documentador del formato](https://modthesims.info/wiki.php?title=Sims_3:0x6B20C4F3) y el [serializador s3py](https://github.com/garthand/s3py/blob/main/s3py/animation/__init__.py). Los valores de componentes y huesos de esta revisión se verificaron en recursos nativos, no se dedujeron de las imágenes.
