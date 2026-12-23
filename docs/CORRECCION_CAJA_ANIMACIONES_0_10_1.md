# Corrección de caja, accesorios y sincronización — 0.10.1

**Informe histórico.** La prueba del usuario mostró que esta revisión no resolvía los ciclos ni el movimiento corporal. La solicitud individual de estados para accesorios y la sincronización de reposición descritas aquí se sustituyen en [0.10.2](CORRECCION_MOVIMIENTO_CICLOS_CAJA_0_10_2.md), después de comparar el protocolo con grafos nativos de TS3.

## Evidencia de la prueba

Se revisaron `Video.avi` y `Video-2.avi` mediante fotogramas extraídos sin modificar los vídeos. Muestran el portapapeles con un patrón oscuro, la parte posterior de la caja hacia el cajero, una sombra rectangular y un comprador esperando mientras el cajero gesticula. El registro de la versión anterior informa que faltan eventos del dinero y, por eso, conserva la cesta sin cobrar. También registra una solicitud de salida de la bolsa cuando SACS ya estaba cerrándose.

## Cambios

| Problema | Causa encontrada | Corrección |
| --- | --- | --- |
| Comprador y caja sin animación; cobro incompleto | Se vinculaban todos los actores al controlador, pero solo se solicitaba el estado de `x`. El controlador nativo mantiene estados por actor. | Entrada y solicitudes para comprador, cajero, caja y billetes; accesorios primero, luego ambos Sims, con la espera en la última solicitud. |
| Saltos o interrupciones de fase | Grafo unilateral compartido y transiciones que permitían volver a cualquier fase. | Estados explícitos sincronizados y transiciones dirigidas: inicio, procesamiento, dinero, salida; reposición: inicio, anotación, final, salida. |
| Caja invertida | Sus ejes diferían en 180° de los usados para las animaciones de los Sims. | Giro coherente de geometría, normales, rig, matrices de enlace y pistas del cajón. |
| Portapapeles corrupto | Se interpretaba un bloque DXT3 de 128 × 128 como DXT1 de 128 × 256. | Lectura de dimensiones, compresión y todos los niveles mip originales de TXTR/LIFO. |
| Textura de papel sobre piezas metálicas | El conversor fusionaba dos grupos con materiales distintos. | Grupos separados: papel/madera texturados y metal gris sin textura; coeficientes difusos/especulares originales. La reflexión cúbica de TS2 no se reproduce exactamente. |
| Sombra rectangular de la caja | Faltaba desactivar su sombra de apoyo durante el inicio del objeto. | Sombra de apoyo desactivada; los grupos de sombra del donante permanecen sin geometría renderizable. |
| Error al quitar la bolsa durante el cierre del mundo | Se solicitaba una salida que necesita el simulador cuando este ya había terminado. | En ese caso se omite la solicitud; siempre se reinicia y libera el controlador y la postura propios de la bolsa. |

El cobro sigue exigiendo los eventos originales 201, 202, 301 y 302 antes de transferir dinero o mercancía. La reposición exige 101, 102, 103 y 104 antes de sustituir el cartel. Un fallo conserva los artículos pendientes y registra los eventos recibidos. No se simula un éxito cuando faltan esas señales.

El agarre y los seis recursos de transporte de la bolsa aprobados visualmente en 0.9.6 se conservan sin cambios.

## Comprobaciones

La compilación usa las bibliotecas locales de TS3. Las pruebas del código ejercitan propiedad de controladores, solicitudes por actor, eventos, finalización, cancelación, manos ocupadas y cierre del mundo mediante dobles del simulador. La lectura independiente verifica las mallas y sus materiales, dimensiones y compresión de las texturas, pesos, matrices, pistas del cajón, estados y eventos de los 76 CLIP y seis grafos. Los informes JSON de la entrega contienen los recuentos y hashes finales.

`Vistas_previas/Caja_y_portapapeles.png` se genera con las mallas empaquetadas mediante un renderizador externo. Permite revisar los UV y la separación de materiales; **no es una captura del juego**.

Estas comprobaciones no ejecutan el motor de TS3. Aún falta confirmar dentro del juego la mezcla, sincronización, contactos con la caja y finalización real del cobro y la reposición. La interpolación temporal de ANIM sigue siendo una reconstrucción provisional; no se afirma que esta revisión certifique una conversión 1:1 completa.

## Prueba manual

1. Reinicia TS3 con esta versión y utiliza una copia de la partida.
2. Vende y vuelve a colocar **Caja registradora — Abren Negocios**, §750, sobre una encimera, para cargar la instancia con el rig y orientación actualizados.
3. Prueba una compra atendida por un empleado ajeno al hogar: observa comprador, cajero, billetes y apertura/cierre del cajón. Comprueba el cobro y que el comprador deje de sostener algo al retirarse la bolsa.
4. Repón un artículo: deben aparecer el portapapeles y bolígrafo, retirarse al finalizar y volver el artículo a su ubicación guardada.
5. Si sigue fallando, conserva el nuevo ScriptError y un vídeo del caso. El registro ahora incluye los eventos recibidos, lo que permite distinguir un fallo de animación de una interrupción de la interacción.

## Fuentes

La evidencia principal son los recursos originales locales, los vídeos y los registros. Para la lectura de texturas se contrastaron los formatos [TXTR](https://db.modthesims.info/wiki.php?title=RCOL_TXTR) y [LIFO](https://modthesims.info/wiki.php?title=LIFO). El protocolo de actores se comparó con `ShoppingRegister.BuyWithRegister` de TS3 y grafos nativos, apoyado por la documentación de [Jazz](https://modthesims.info/wiki.php?title=Sims_3:Jazz). Las limitaciones de la reconstrucción temporal se mantienen documentadas en el informe de 0.10.0.
