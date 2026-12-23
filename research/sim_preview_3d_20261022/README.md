# Vista previa 3D de ropa — investigación del 22 de octubre de 2026

## Resultado

Hay una vía nativa concreta para construir el visor: `Sims3.SimIFace.CAS.BabyMakerSceneWindow`, declarado en **UI.dll**. No es una ampliación de thumbnails. Mantiene una escena a la que se añade un objeto renderizable y expone controles de cámara. El juego lo usa para los tres visores de genética de CAS.

Las APIs de creación del objeto temporal, escena, sustitución de atuendo y liberación compilan contra las referencias locales de TS3. Eso demuestra disponibilidad de las APIs, no que la escena funcione fuera de CAS. **Falta una prueba en modo vivir**, dentro de un diálogo modal del mod, antes de prometer una integración funcional.

No se modificaron fuentes de producción, layouts empaquetados, DLL del mod, paquete instalado ni partidas. La prueba `PreviewApiProbe.cs` es solo de compilación y no se ejecutó.

## Situación del mod

| Interfaz | Implementación actual | Cambio propuesto |
| --- | --- | --- |
| Comprar ropa | `ClothingCollectionDialog.Draw`, control `0x50`: `ThumbnailKey(SimOutfit)` → `UIImage` → `ImageDrawable` | Sustituir solamente el retrato grande por una escena 3D; conservar las miniaturas de las prendas y la cesta. |
| Cambiar estilo / sugerir atuendo | Mismo controlador y control `0x50`; el outfit compuesto existe antes de aceptar | Compartir el visor y mostrar ese `SimOutfit` en el objeto temporal. |
| Uniformes | `BusinessUniformDialog.Draw`, control `0x50`; las cámaras de detalle/cuerpo/lateral son thumbnails diferentes | Compartir el visor; convertir los botones existentes en encuadre/rotación de cámara. |
| Probarse ropa | El layout actual replica la cuadrícula original y no tiene el panel grande de un Sim | No añadir un panel ni rediseñarlo como parte automática de esta sustitución. |

Las funciones `ClothingCollection.Compose` y `EmployeeUniforms.Compose` ya proporcionan el atuendo que puede cargar el visor. No es necesario guardar ese atuendo como uno permanente del Sim ni vestir a su instancia real para previsualizarlo.

## Evidencia nativa

- `native/BabyMakerSceneWindow.cs`: `InitScene`, `SceneLoaded`, `AddObject`, `RemoveObject`, `FrameAll`, `FrameBound`, `FrameHead`, `SetCameraOrientation`.
- `native/CASGenetics.layout` y `native/GeneticsPreviewControl.layout.xml`: el control base es `SceneMgrWindow`, clase `0x03961F13`, con `CustomControlFlags=1` y **`CustomControlID=0x03961F14`**. No basta con cambiar el nombre del control o usar cualquier `SceneMgrWindow`: este último también controla la escena principal del mundo.
- `native/CASGenetics.cs`: inicializa la escena desde una tarea del simulador, añade el objeto y retira/destruye el anterior. La implementación original encuadra la cabeza; el visor de ropa debe usar cuerpo entero (`FrameAll` o límites corporales).
- `native/CASGeneticsTask.cs`: arrastrar el ratón modifica yaw y actualiza la cámara. También proporciona el orden de retirada y destrucción del objeto temporal.
- `native/CASLogic.cs`, método `CreateGeneticsPreviewSim`: crea `GameSim` con override de script a `CASGeneticsPreviewSim`, clave de atuendo, rig por edad/sexo/especie, procesamiento de pose y animación en tiempo real; configura `SimInitParameters.AddToObjectManager=false`.
- `native/CASUtils.cs`: `SetOutfitInGameObjectDelayed` y su callback, `CompleteDelayedModelSwap`, `AbortDelayedModelSwap`. El objeto renderizable puede recibir el outfit sin modificar el atuendo del Sim real.
- `api_probe.json`: compilación correcta con .NET 3.5 y referencias locales. No se llamó al motor gráfico.

## Diseño de integración

Un controlador compartido del visor debe pertenecer al diálogo, con un único modelo temporal y una cámara. El layout inserta el control nativo conservando el marco y la posición actuales del retrato.

1. Cargar el diálogo y crear la escena desde una tarea del simulador que permita ceder ejecución.
2. Crear un proxy de render temporal con el atuendo compuesto, edad, rig y apariencia del destinatario. Usar un proxy controlado por el mod para poder liberar su máquina de estados; no crear un residente ni un Sim autónomo del barrio.
3. Añadir el proxy a la escena y encuadrar el cuerpo. Habilitar giro por arrastre y, donde existan, botones de cuerpo/detalle/lateral.
4. Al seleccionar ropa, componer el siguiente atuendo y solicitar el cambio asíncrono únicamente en el proxy. Un identificador de selección evita aplicar callbacks antiguos si el usuario pulsa varias prendas rápidamente. Conservar el outfit anterior hasta finalizar la sustitución.
5. Eliminar únicamente los recursos del visor al cerrar, cancelar, cambiar de mundo o fallar una carga: cancelar solicitudes, abortar cambios pendientes, liberar captura del ratón, retirar el objeto de la escena, liberar animación, destruir el proxy y liberar los atuendos temporales. No escribir en el armario ni en la cesta desde el visor.

En la compra para otra edad/sexo puede no existir un miembro compatible en la familia: actualmente se muestra una miniatura de la prenda en ese caso. Para ofrecer 3D también ahí se necesita un maniquí temporal de la categoría filtrada, separado del destinatario real. El visor debe conservar el tratamiento de morphs, piel, pelo y apariencias especiales del destinatario; la forma del cuerpo y estados sobrenaturales requieren verificación propia.

## Prueba mínima pendiente

Antes de integrar todos los menús, abrir un visor aislado en modo vivir con un modelo temporal, cambiar dos prendas, girarlo y cerrarlo con Aceptar y Cancelar. Verificar que:

- `InitScene` y la renderización funcionan sin entrar al estado global de CAS.
- El modelo y las texturas se actualizan con el simulador pausado por el modal.
- La cámara encuadra adultos, adolescentes y niños sin recortes.
- No cambia la ropa real, el dinero, el inventario ni la pertenencia a la familia.
- El cierre durante una carga no deja callbacks ni objetos persistentes.

Solo después de esa prueba conviene sustituir las vistas grandes de compra, estilo y uniformes. Las miniaturas del catálogo siguen siendo útiles y deben permanecer como tales.

## Referencias externas consultadas

- [Código fuente de CASPuckEx de NRaas](https://github.com/Chain-Reaction/NRaas/blob/master/NRaasMasterController/MasterControllerSpace/CAS/CASPuckEx.cs): ejemplo de la coordinación global de CAS, cambios de preview y guardado. No demuestra que un visor incrustado funcione fuera de CAS; por eso la propuesta evita secuestrar ese controlador global.
- [Custom UI, hilo de la autora Lyralei](https://modthesims.info/showthread.php?t=653521): contempla `BabyMakerSceneWindow` en una ventana de selección de ropa, pero el código del visor está comentado. Es un precedente de investigación, no una prueba funcional del visor 3D.
