# Transporte de prendas durante la caminata — 0.26.11 candidata

## Correccion acotada

El usuario confirma que 0.26.10 arreglo el resto de las transiciones, pero observa el brazo abajo en ambos trayectos con prendas. Esta entrega conserva su controlador de idle preparado y toda la coreografia/mascara 0.26.9. Solo cambia el relevo de standing cuando el Sim sostiene ClothingParcel con su propio controlador de transporte.

StandingPosture.Idle devuelve un BridgeOrigin con UseInterrupt=true. En el codigo nativo de StateMachineClient.RequestState, eso agrega kInterrupt a la solicitud del sucesor. GetRequestFlags ya limita la solicitud de salida a su propio controlador mediante kRequestInterruptThisMachineOnly: son dos solicitudes distintas. La candidata conserva el controlador de origen, el estado standing y todos los flags de salida, y retira la promocion de interrupcion del sucesor para las prendas. Se aplica tanto despues de terminar la escena como al preparar la siguiente. Con otros objetos, sin mascara, despues de soltar prendas o fuera de standing, mantiene el contrato nativo.

No reinicia la mascara en cada paso o al llegar. La instancia permanece desde GetClothes hasta el interior, y desde el interior hasta el evento 101 de PutBack. Tampoco modifica rutas, clips, rig, materiales, swatches ni el visor 3D.

## Evidencia y limite

- Se congelo 0.26.10 antes de editar, con sus 158 fuentes y paquete.
- El escenario nuevo con el relevo 0.26.10 reproduce la solicitud de interrupcion en el primer trayecto; con la candidata pasan 1082 comprobaciones del flujo gestionado.
- Cubre ambas direcciones, ambas edades, ambos probadores, acciones autonomas y de la familia, entrada/salida, liberacion de prendas y los relevos ajenos.
- El runner extrae la promocion de flags del RequestState original. Esto comprueba las solicitudes gestionadas, no ejecuta el solver C++ ni demuestra la postura dibujada.
- Se requiere el gate completo de 59 suites y el escenario comparado de toldos antes de empaquetar. El empaquetador comprueba que solo cambia S3SA; los otros 3941 recursos deben ser identicos.

La validacion visual de caminar con el brazo arriba queda pendiente de la prueba del usuario. No se ha ejecutado ni controlado TS3 para esta comprobacion.
