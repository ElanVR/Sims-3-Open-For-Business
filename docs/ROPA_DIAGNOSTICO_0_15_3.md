# Ropa y probadores — candidata 0.15.3

## Qué demuestra tu diagnóstico

El ZIP `clothing_0_15_2/20261014_062617_847.zip` conserva dos intentos de
«Probarse ropa» que llegan a recoger las prendas y fallan al activar su
transporte. También conserva cancelaciones de cambiarse y de ñiqui ñiqui.
Confirmaste que ñiqui ñiqui solo se canceló en esta prueba. El ZIP no contiene
un volcado de crash nuevo.

Los detalles de esas últimas dos cancelaciones ya habían sido desplazados
por las trazas de otros clientes. Su causa exacta **no queda demostrada**.
En cambio, las animaciones de mirar los percheros sí completan sus fases
nativas en las trazas conservadas.

## Correcciones concretas

1. **Enlace del transporte de prendas.** El objeto pide el actor `trashbag`,
   pero el gráfico clonado todavía declaraba `trashpile`. La implementación
   nativa de TS3 enlaza precisamente el nombre que pide el objeto. Cambié
   esa única definición del gráfico privado para que coincidan. Una prueba
   con las funciones nativas originales y los nombres leídos del gráfico
   reproduce el fallo al volver a introducir el nombre anterior.
2. **Limpieza del transporte parcial.** Si el motor obtiene un controlador y
   después falla al enlazar las prendas, ahora se conserva ese controlador
   para liberarlo al cancelar. Antes podía quedar fuera de la limpieza.
3. **Manos libres al mirar prendas.** Mirar el perchero ya no coloca un paquete
   oculto en la mano. Esa colocación debe ocurrir al recogerlo; hacerla antes
   impedía que el siguiente paso de compra pasara la comprobación de manos.
4. **Diagnóstico de cada intento.** Los últimos fallos conservan su propia
   secuencia de selección, ruta, enlace, animación y excepción. Las trazas de
   otros clientes no la desplazan. El selector registra categoría, número de
   atuendos y tipo de resultado; la pareja conserva la etapa fallida antes de
   sustituirla por «finish linked».

## Alcance de la verificación

Compilación contra las DLL reales de TS3 y 64 suites locales. El flujo de
probadores tiene 136 comprobaciones; el ciclo nativo, 18; la conservación de
episodios, 5. Esas pruebas usan límites simulados del motor: **no sustituyen
una ejecución en TS3 ni certifican que todas las acciones del probador ya
funcionen**. No se presenta como una corrección demostrada de ñiqui ñiqui o
del selector de cambiarse.

El paquete conserva 1.330 recursos. Solo cambian el script y cuatro bytes del
gráfico de transporte de prendas. Los otros 1.328 recursos son idénticos a
0.15.2; modelos, rigs, texturas, CLIPs y gráficos de pareja permanecen iguales.
El núcleo de pago, bolsa de compra y las fuentes de restaurante conservan
sus hashes. Los límites del port de ropa de 0.15.0 siguen vigentes.

## Prueba en TS3

Tras instalar, reinicia el juego. Conserva los percheros y probadores ya
colocados; no cambiaron sus slots ni modelos.

1. Prueba «Probarse ropa», acepta la selección y comprueba si lleva las prendas
   al probador y termina.
2. Prueba cambiarse eligiendo explícitamente categoría y un atuendo guardado.
3. Prueba la pareja. Si alguna acción se cancela, recoge el diagnóstico.

Con **Ctrl + Mayús + C**, escribe `ofbcloth dump` y pulsa Enter. Cierra la
consola y deja correr unos segundos. Ejecuta [Recoger_diagnostico.cmd](D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.15.3/Recoger_diagnostico.cmd)
de esta release y envía el ZIP. Se guardará en
`D:\TS3_Modding_Diagnostics\clothing_0_15_3`.

`ofbcloth status` muestra el recuento de percheros y probadores del solar.
Estos comandos solo observan el estado; no crean Sims ni ejecutan escenas.
