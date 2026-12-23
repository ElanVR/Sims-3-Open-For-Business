# Recuperacion del agarre de prendas — 0.26.12 candidata

## Comparacion con la 0.26.6

El usuario confirma que la 0.26.11 mantiene el brazo abajo durante ambos recorridos. Sus comprobaciones de flags no demostraron la postura dibujada; ese ajuste por si solo no corrige la caminata.

Se extrajo la DLL del paquete real 0.26.6 y se decompilo ClothingFittingJourney. Entonces, StartCarry se llamaba despues de finalizar y liberar la escena del perchero (incluido el banquito de ninos) y despues de liberar la escena del probador en el regreso. Desde 0.26.9 se prepara antes, para cubrir GetIn y GetOut. Una referencia CarryStateMachine que sigue asignada no demuestra que su Play corporal siga activo despues del relevo y de liberar la escena.

Los CLIP del brazo, el JAZZ de transporte y la mascara conservan los mismos bytes que en 0.26.6. Los clips del prop solo agregan su evento 49002: sus curvas de transporte se contrastan por separado. No se reexporta ni se cambia ninguna animacion en esta entrega.

## Correccion

Se conserva la preparacion temprana y el ciclo de mascara exigido por el usuario. Despues de liberar por completo la escena anterior, justo en los dos puntos donde 0.26.6 iniciaba Carry, se solicita de nuevo la pose con el mismo driver. No hay Reset/Dispose del transporte, nueva prenda, cambio de padre ni ocultacion en esa reanudacion.

La solicitud usa kNoRedundancyProtection y kRequestEnsureAnimation: el estado logico Carry no basta para omitirla. Como el transporte nativo de 0.26.6, adopta el origen de standing ya completado; rechaza un origen que aun pertenezca a una escena corporal. Se vuelve a aislar el driver al terminar la solicitud, incluso si falla. La espera del evento de preparacion es acotada y la cancelacion limpia todo.

Se conserva byte por byte ClothingAnimationHandoff de la 0.26.11, incluido PrepareStanding de la 0.26.10. Asi se preservan las transiciones que el usuario ya confirma correctas. Tambien se conservan orientacion, cortinas/revelacion, devolucion en el evento 101, swatches y visor 3D. Solo cambian ClothingFittingJourney y la version.

## Verificacion y limites

- Se congelo 0.26.11 antes de editar, con 158 fuentes y su paquete instalado.
- La comparacion usa los recursos del paquete 0.26.6 y las clases extraidas de su S3SA, no una fuente historica supuesta.
- El escenario de perdida del Play del brazo durante el cierre de una escena es una inyeccion de fallo gestionada, no una reproduccion del solver C++. La 0.26.11 no lo recupera; la candidata lo recupera en ambas direcciones, edades, probadores y modos de seleccion.
- 1156 comprobaciones del flujo gestionado; cancelacion, evento ausente, propiedad de driver y liberacion de prendas incluidos.
- Gate de 59 suites, escenario de toldos 0.22.1/actual y comparacion byte por byte de los 3941 recursos ajenos a S3SA antes de instalar.

La prueba visual de la caminata nueva en TS3 queda pendiente del usuario. Las pruebas locales no se presentan como una confirmacion del brazo renderizado.
