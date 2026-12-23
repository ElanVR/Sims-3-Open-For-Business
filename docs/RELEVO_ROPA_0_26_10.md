# Relevo entre cuerpo y prendas — candidata 0.26.10

## Vídeo y alcance

El usuario confirmó que desea corregir los dos puntos observados en
`C:/Users/adaf2/Videos/2026-10-23 13-32-12.mkv`: brazos abiertos tras salir
(39–40 s) y cambio brusco de posición de las prendas (69–71 s).
La revisión y los registros de la 0.26.9 se conservaron en
`D:/TS3_Modding_Build/OFB/clothing_review_0_26_9_133212/`.
La figura del espejo es el reflejo nativo; no se modifica.

## Cambios

- El transporte de prendas es una capa enmascarada del brazo y del objeto.
  Ahora usa `UseActorBridgeOrigins=false` **antes** de enlazar sus actores.
  La implementación nativa de `StateMachineClient.RequestState` consume
  `Sim.BridgeOrigin` si esa opción queda activa: una capa parcial puede así
  tomar el relevo ofrecido al cuerpo completo. El cuerpo y la capa de agarre
  conservan sus propietarios y contratos separados.
- Antes de entrar en una escena o de ofrecer su salida al reposo se comprueba
  que el controlador nativo de pie exista. Si falta, se prepara mediante
  `Sim.StandingPosture.StartHighLODIdle`, que inicializa el grafo nativo `idle`.
  `StandingPosture.Idle` llama a `StopAllAnimation` y devuelve null cuando no
  existe su controlador. La corrección evita entregar la escena a ese caso.
  Después de preparar el controlador se vuelven a comprobar generación,
  cancelación y postura. El mod no reinicia ni destruye ese controlador.
- Se conserva íntegro el ciclo 0.26.9 solicitado: agarre durante la entrada,
  retirada dentro, preparación oculta antes de la salida de regreso y retirada
  desde el evento 101 de devolución. No se reinicia la máscara al caminar.

El código nativo demuestra estos dos casos sin cubrir. El vídeo por sí solo
no prueba cuál de ellos se ejecutó en cada cuadro: los registros anteriores
no guardaban el controlador de reposo ni el consumo del enlace corporal.
Esta candidata corrige ambos casos y requiere una nueva prueba visual.

## Pruebas

Las pruebas del flujo ejecutan las clases de producción con fronteras del
motor sustituidas. El doble de petición incluye ahora el consumo de origen
del controlador nativo; el anterior no lo representaba. Se reproduce el fallo
del reposo ausente con la 0.26.9. Una segunda ejecución aislada usa el
transporte anterior y reproduce la apropiación del enlace corporal. Las
fuentes corregidas completan el recorrido, incluidas ambas edades y ambos
probadores, dejando vivo el reposo nativo y liberando cada driver propio una
sola vez. También se comprueba el código primario de la petición nativa.

El gate ejecuta las 59 suites y la comparación aislada de entrada de toldos
0.22.1/actual requerida por el proyecto. El empaquetador compara todos los
recursos: solo cambia S3SA; los otros 3941 permanecen idénticos a la 0.26.9.
Se conservan los modelos, clips, máscaras, materiales, swatches, orientación,
layouts, preview 3D aceptado y flujo de planificar/cambiar atuendo.

Las comprobaciones locales no ejecutan el render de TS3. La validación de
fluidez y del agarre corresponde a la nueva prueba del usuario.
