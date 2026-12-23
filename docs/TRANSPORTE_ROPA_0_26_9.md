# Transporte de prendas — candidata 0.26.9

Corrección solicitada por el usuario sobre la 0.26.8. Se modifica únicamente
el momento de activar y retirar la máscara nativa del brazo de transporte.

## Recorrido

1. Al completar la recogida se prepara el transporte, antes de cerrar la
   escena de recogida o bajar del banquito infantil. Se mantiene al caminar
   y durante toda la entrada al probador.
2. Una vez completada `GetIn`, el Sim queda oculto dentro. Entonces se retiran
   la máscara y la prenda temporal. El cambio de atuendo, la salida de prueba,
   el espejo y la segunda entrada se ejecutan sin esa máscara.
3. Después de restaurar la ropa original, todavía dentro y oculto, se crea la
   prenda de regreso y se prepara su máscara. El evento de pose 49002 confirma
   el agarre sin mostrar la prenda antes de tiempo.
4. El evento 49001 de salida revela juntos al Sim y la prenda preparada.
   La máscara permanece activa al salir, caminar y empezar la devolución.
5. El evento original 101 de `PutBack` oculta la prenda devuelta y retira la
   máscara en ese mismo evento. `Reset` de ese driver no cede ejecución en la
   API nativa; no se inicia una animación ni una espera dentro del callback.
   Los eventos repetidos no repiten la liberación ni reviven la prenda.

Una devolución sin su evento no declara éxito. La cancelación, la falta de
percheros libres y la recuperación siguen liberando las prendas y el driver
temporal sin consumir existencias.

## Alcance

Cambian `ClothingFittingJourney`, `ClothingAnimationSession` y la versión de
`Bootstrap`. Los 3941 recursos ajenos al script permanecen idénticos a la
0.26.8: no se modifican grafos, máscaras, clips, modelos, materiales, texturas,
swatches, rutas ni layouts. Se conservan la salida oculta por evento, los
marcos de orientación, el visor 3D aceptado y la distinción planificar/cambiar.

La instrucción de liberar la máscara **antes** de entrar, documentada para la
0.26.8, queda sustituida por este recorrido.

## Verificación

Las pruebas ejecutan el código de producción con las fronteras del motor
sustituidas. Comprueban los momentos de entrada, cambio, espejo, segunda
entrada, preparación oculta, revelado y devolución; ambos probadores, adultos
y niños, selección manual y autónoma, repetición de eventos y cancelación o
ausencia del evento de devolución. El gate ejecuta además las 59 suites y el
escenario aislado comparado de toldos 0.22.1/actual requerido por el proyecto.

Estas pruebas no renderizan TS3. El usuario comprobará la apariencia del agarre
y de las animaciones en el juego.
