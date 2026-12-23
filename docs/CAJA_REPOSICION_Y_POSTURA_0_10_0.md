# Caja, reposición y postura — 0.10.0 experimental

## Alcance y comparación

Se revisaron los recursos ANIM, GMDC y CRES y las rutinas BHAV de la caja de la instalación local de TS2 Legacy Collection. Los archivos originales y sus identificadores se registran en `research/register_port` y `research/object_clone/ts2_register.json`. Los formatos de TS2 requieren conversión para el motor de TS3: no basta con copiar sus binarios.

| Parte | TS2 original | Mod 0.9.6 | Mod 0.10.0 |
| --- | --- | --- | --- |
| Caja visible | Malla y jerarquía propia; cajón animado | Modelo nativo de TS3 | Malla, textura, pesos y jerarquía originales convertidos; colocación y rutas de encimera adaptadas a TS3 |
| Cobro | Inicio, registro de artículos, entrega de dinero y cajón; variantes del cajero y del comprador infantil | Gestos genéricos de TS3 y tiempo de procesamiento | Secuencias originales convertidas, procesamiento por artículo, comprador y cajero sincronizados mediante un grafo privado |
| Dinero | Accesorios aparecen y se retiran mediante eventos de las animaciones | Sin accesorios originales | Billetes originales en la mano izquierda del comprador y derecha del cajero; eventos originales preservados |
| Reposición genérica | Portapapeles, bolígrafo, anotación y retirada de accesorios | Tiempo de trabajo sin la secuencia original | Mallas, jerarquía, páginas animadas y secuencias originales convertidas |
| Final de compra | Retirada de bolsa y finalización de animación | Podía quedar un controlador de transporte activo | Finalización del controlador de pago antes de retirar la bolsa; reinicio y liberación explícitos del controlador de transporte |
| Espera del cajero | Animación de espera original | Espera nativa de TS3 | Bucle original de respiración convertido |

La elección actual de variante de cobro usa una equivalencia provisional por nivel de insignia. La equivalencia exacta con el selector BHAV original todavía no está certificada. Se conserva el sistema de cesta, cola, reserva de caja, transferencia de mercancía y cobro del mod; esta revisión no sustituye toda la lógica empresarial por un intérprete BHAV.

## Por qué permanecía la pose de la bolsa

Destruir el objeto o borrar la referencia `CarryStateMachine` no necesariamente elimina la capa de animación que mantiene el brazo. La bolsa ahora conserva una referencia a su controlador y a su propietario. Al finalizar, solicita salida, reinicia y libera ese controlador, y retira únicamente la postura correspondiente a esa bolsa.

La limpieza también cubre referencias nativas perdidas, eliminación directa, errores durante la salida y retirada del objeto de la mano. Si otra interacción sustituyó el controlador, se preserva el nuevo. Se mantiene sin cambios la geometría, el agarre y los seis recursos de transporte que funcionaban visualmente en 0.9.6.

## Secuencias y accesorios originales

- Cobro: `Start`, `LoopEnterItems1/2` y transición a entrega de dinero/apertura del cajón. Hay variantes originales para comprador adulto e infantil y para las dos secuencias del cajero.
- Eventos del comprador: 201 muestra billetes; 202 los retira. Eventos del cajero: 301 muestra billetes; 302 los retira.
- Reposición genérica: `clipboard-setPrice` de inicio, tres bucles y salida. Según los eventos `snapObjectRoot` originales, 103 coloca el portapapeles en la izquierda y 101 el bolígrafo en la derecha; 102 y 104 los retiran.
- Los accesorios son objetos privados temporales, ocultos en el catálogo. No se cobran ni se consideran mercancía. Al cargar la partida se eliminan accesorios temporales que hayan quedado guardados durante una secuencia.

El cobro requiere completar las fases y sus eventos antes de transferir dinero o mercancía. Cancelación, cambio de mundo, fallo de animación o evento ausente conservan la compra pendiente y no autorizan un cobro. La reposición solo sustituye el cartel después de completar la secuencia.

## Verificación realizada

- Compilación con las bibliotecas locales de TS3 y pruebas de las rutas de propiedad, cancelación, finalización, eventos y recuperación mediante dobles del simulador.
- 76 CLIP y seis grafos privados: lectura independiente, referencias y nombres, duraciones, actores, eventos, cuaterniones y pistas animadas.
- Cuatro objetos convertidos: coordenadas, pesos, matrices de enlace inversas y movimiento del cajón. Se corrigió el orden de serialización de matrices y la cuantización de pesos antes de empaquetar.
- Comparación de los recursos de transporte con 0.9.6 para conservar el anclaje ya aprobado visualmente por el usuario.

Estas pruebas no ejecutan TS3. No certifican contacto visual, mezcla de animaciones, sincronización entre Sims ni persistencia bajo el motor real.

## Prueba manual en TS3

Usa una copia de la partida.

1. Vende la caja del mod colocada y compra de nuevo **Caja registradora — Abren Negocios**, §750, en **Electrónica → Varios**, sobre una encimera. Necesita el nuevo rig; la instancia anterior conserva datos de la versión previa.
2. Prueba una compra con comprador adulto y luego infantil, atendida por un empleado ajeno al hogar. Observa ambos Sims, billetes y cajón durante el cobro.
3. Al finalizar, verifica que desaparezca la bolsa y que el brazo vuelva a sus animaciones normales. Comprueba que el cliente no se reinicie ni desaparezca.
4. Repón un artículo agotado: portapapeles en la izquierda, bolígrafo en la derecha, anotación y retirada de ambos; el producto debe volver a su ubicación guardada.
5. Cancela una compra durante el procesamiento y durante la entrega de dinero. Verifica que no se cobre ni desaparezca la mercancía pendiente y que no queden accesorios en las manos.
6. Guarda y vuelve a cargar con una compra pendiente. Comprueba que la cesta se recupere sin duplicados y que los accesorios transitorios no bloqueen las manos.

## Pendientes para la equivalencia 1:1

Faltan los sonidos y las expresiones faciales originales, certificar la interpretación exacta de las tangentes temporales de ANIM, verificar contactos y sincronización dentro de TS3, completar el selector original de variantes por insignia y portar las reposiciones específicas que algunos objetos sobrescriben. No se presenta esta revisión como una conversión completa ya validada en el juego.

## Referencias de formato

La investigación de los recursos se apoyó en la documentación primaria del formato [ANIM](https://modthesims.info/wiki.php?title=ANIM), el [lector de ANIM de OpenTS2](https://github.com/LazyDuchess/OpenTS2/blob/master/Assets/Scripts/OpenTS2/Files/Formats/DBPF/Scenegraph/Block/AnimResourceConstBlock.cs) y la documentación de [operandos de SimAntics](https://modthesims.info/wiki.php?title=Operand). La interpolación temporal continúa marcada como provisional porque estas referencias no bastan para certificar su equivalencia exacta con el motor original.
