# Incorporación y pose del modelo de CAS — 0.26.4 candidata

## Fallo observado

El usuario confirma que la 0.26.3 dejó vacío el visor. Los registros de las 06:05 del 23 de octubre de 2026 muestran que la escena y el objeto se crearon y que el controlador llegó a `model-visible`, sin excepción. Ese mensaje solo registraba la visibilidad del control: no comprobaba que el motor dibujara una imagen.

La implementación anterior había trasladado la construcción de alta calidad de CAS, pero conservaba un proxy `GameObject` de la ruta `GameSim`. La clase original `CASSim` implementa `IScriptLogic`, no `GameObject`. Además, `CASLogic.MakePreviewSim` registra el objeto en el administrador nativo y el ciclo de actualización espera `ResetAnimation`, aplica `ApplyBoneDeltas` y luego actualiza la presentación. Esos pasos faltaban. `GameObject.Init` también incorpora la lógica de colocación en solares que no necesita el preview.

## Corrección

- Proxy ligero `IScriptLogic`, independiente de `CASLogic.Instance` y de los Sims de la partida.
- Entrada de animación `Enter` y después la pose de pie, como en el flujo original de CAS.
- Registro nativo para las actualizaciones del modelo y retirada equilibrada al cerrar.
- Espera con límite a la preparación del esqueleto, aplicación de sus transformaciones y un turno de actualización antes de encuadrar.
- Los botones de cámara y el arrastre esperan a esa preparación.
- El registro ahora dice `scene-ready` y añade los límites del modelo tras la pose. No lo presenta como prueba del render.

Se conservan el constructor de detalle 0, las texturas locales de 1024–2048, los presets y los cuatro morphs del atuendo, la iluminación de preview, la guardia del namespace y la limpieza aplazada cuando el motor cede ejecución. El constructor se libera después de retirar el objeto y su animación.

## Alcance y comprobación

El controlador es compartido por Comprar ropa, Cambiar estilo y Escoger uniforme. Solo cambian su código y la versión de la DLL. Los 3941 recursos restantes, incluidos layouts, swatches, modelos y animaciones de los objetos comerciales, conservan sus bytes.

Las pruebas locales verifican registro/retirada, orden de pose y cámara, cancelación durante la carga, cambio de prendas/rig y limpieza. La etapa `D:/TS3_Modding_Build/OFB/sim_preview_0_26_4` conserva las fuentes 0.26.3, los registros reales y las pruebas nuevas. Los dobles y el replay nativo no ejecutan los shaders. La candidata necesita la prueba visual del usuario, que ha indicado que prefiere comprobar personalmente los tres menús.
