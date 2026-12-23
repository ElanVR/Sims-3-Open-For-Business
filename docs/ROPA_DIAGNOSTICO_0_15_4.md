# Ropa y probadores — candidata 0.15.4

## Resultado de la prueba 0.15.3

El ZIP `clothing_0_15_3/20261014_082309_443.zip` conserva las nuevas secuencias
de los intentos fallidos. No incluye un volcado de crash.

- En dos intentos de pareja, el primer Sim completa **FirstIn**. El segundo
  consigue planificar la ruta al frente, pero su ejecución devuelve falso.
  El fallo sucede antes de la entrada del segundo Sim, no en la decisión
  romántica ni durante el movimiento de las cortinas.
- El niño que mira ropa completa subir y las fases del perchero, pero al
  bajar recibe una excepción nativa: pidió **StepOff** y acabó en **Exit**.
- Cambiarse devuelve «sin categoría». Confirmaste que seleccionaste una.
  El tipo y valor reales del resultado anterior no se habían registrado;
  no se atribuye una causa única demostrada a ese descarte.

## Cambios

1. La pareja tiene una petición de ruta con confirmación. Cada Sim realiza
   sus propias rutas desde su acción. El primero espera al segundo; ya no
   ejecuta `DoRoute` del segundo desde la acción del primero.
2. La escena nativa se termina y libera antes de moverse entre fases. Al
   llegar se abre una nueva escena para la fase siguiente, conservando los
   CLIPs y props originales. Esto evita hacer caminar a un actor que sigue
   enlazado a la escena compartida. Se conservan entrada, rechazo, cortinas,
   salida y efectos finales; una ruta fallida libera la reserva.
3. Los dos gráficos de pareja admiten iniciar directamente **FirstOut** y
   **SecondOut** tras esas rutas. El gráfico del banquito admite iniciar
   **StepOff**: el controlador de bajar se crea después de usar el perchero
   y antes solo admitía subir como primera fase. No se reproduce subir otra
   vez para poder bajar.
4. El selector usa identificadores de texto estables para las categorías.
   Ya no depende de la identidad de un enum empaquetado como `object`.
   Registra tipo y valor de lo que devuelve el selector; cancelar continúa
   cancelando y no se elige una categoría predeterminada silenciosamente.

## Pruebas y límites

65 suites locales. El flujo de probadores tiene 153 comprobaciones. Ahora
ejecuta el ayudante real del banquito y lee las transiciones del JAZZ
serializado. Restaurar el gráfico anterior reproduce el rechazo de bajar;
se comprueba además la limpieza después del error. Las pruebas de pareja
rechazan rutas mientras un controlador de pareja siga activo y exigen que
la ruta del receptor se ejecute desde su propia acción; cubren también su
fallo y la liberación de la reserva. Auditoría de ciclo nativo: 21
comprobaciones. Selector de categoría: 18.

**Los límites del simulador y del selector se simulan. No se ha ejecutado
esta candidata dentro de TS3 y no se declara que todas las acciones ya
funcionen.** Hace falta tu prueba para confirmar las rutas físicas, las
escenas y el resultado del selector en la VM del juego.

El paquete mantiene 1.330 recursos: solo cambian el script y tres JAZZ.
Los otros 1.326 recursos son idénticos a 0.15.3. Los meshes, rigs, texturas,
CLIPs y el gráfico de transportar prendas permanecen idénticos. El núcleo
de pago, la bolsa de compra y el restaurante conservan sus hashes. Siguen
vigentes los límites del port de ropa de 0.15.0.

## Prueba y diagnóstico

Reinicia TS3 después de instalar. Conserva los objetos ya colocados.

1. Prueba la pareja en el probador: el primero entra; el segundo se acerca
   y entra; al finalizar ambos salen y el probador queda libre.
2. Prueba cambiarse eligiendo una categoría y después un atuendo guardado.
3. Comprueba «Probarse ropa» y, si hay un niño en la tienda, que termine de
   mirar el perchero y baje del banquito.

Si algo se cancela, abre la consola con **Ctrl + Mayús + C**, ejecuta
`ofbcloth dump`, cierra la consola y deja avanzar unos segundos. Ejecuta
`Recoger_diagnostico.cmd` de esta release y envía el ZIP que genera en
`D:\TS3_Modding_Diagnostics\clothing_0_15_4`.

`ofbcloth status` solo informa del número de percheros y probadores.
