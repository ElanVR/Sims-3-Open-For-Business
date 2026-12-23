# Visor 3D de ropa: modelo, texturas e iluminación de CAS — 0.26.3

## Diagnóstico

La captura del usuario confirma que 0.26.2 ya dibuja un modelo 3D fuera de CAS, pero con poco detalle, cara oscura y una apariencia que no coincide con la miniatura seleccionada. La creación anterior usaba `GameSim` y el intercambio de atuendos del mundo. No configuraba la construcción del modelo y las texturas ni adjuntaba el constructor al objeto como hace CAS.

Se contrastaron las implementaciones originales de `CASLogic.MakePreviewSim`, `SetDefaultBuilderValues`, `SimBuilder` y la función nativa `CASUtils_SimBuilderAttachToSceneObjectImpl` del ejecutable instalado. Esta última asigna al componente de iluminación del objeto el rig `cas` (`3A97A3BC`), además de vincular el modelo al constructor. El administrador de luces de una escena habilita esos rigs por defecto. La evidencia se registra en `pipeline_tests.json`; no es una prueba de la imagen final.

## Cambio

El controlador compartido de Comprar ropa, Cambiar estilo de vestir y Escoger uniforme utiliza ahora:

- Un `SimBuilder` propio del menú, con el atuendo seleccionado y sus presets, piel, pelo y mezclas faciales/corporales copiados mediante `OutfitUtils.SetOutfit`.
- `BuildModel(0)`, el nivel de detalle máximo empleado por CAS.
- Texturas sin compresión adicional y un tamaño local de 1024–2048, acotado a partir de `CASRenderTargetSize`. No se cambian las opciones gráficas del usuario.
- Espera nativa a la composición de texturas antes de mostrar el modelo terminado.
- El prototipo `CASSim` con `modelPtr`, rig y slots originales, y `AttachToSceneObject` para aplicar la vinculación e iluminación de preview.

Se conserva la guardia del namespace `Sims3.Gameplay.Objects.ElanvrBusiness` que evita la recursión de 0.26.0. El modelo y el constructor se reutilizan al cambiar prendas de la misma edad/género. El constructor se limpia conservando el objeto adjunto; cambiar de rig sustituye ambos. Al cerrar durante una construcción nativa, la liberación espera a que regrese esa llamada; primero se destruye el proxy y su animación y después el constructor que posee las texturas.

No se abre CAS, no se modifica el Sim real ni sus atuendos, y no se cambian la iluminación global, los shaders de otros objetos ni los archivos gráficos. Los layouts y todos los demás recursos del paquete conservan sus bytes; únicamente cambia la DLL/S3SA.

## Comprobación

La etapa `D:/TS3_Modding_Build/OFB/sim_preview_0_26_3` contiene las pruebas de ciclo de vida, los menús de ropa/uniformes, el contrato nativo de iluminación, el replay del namespace, el escenario comparado de toldos y las 59 suites generales. Los dobles verifican propiedad, actualización y limpieza de recursos, pero no ejecutan los shaders.

La candidata requiere comprobar en TS3 el color/detalle, cambio de prenda, giro y cierre/reapertura de los tres menús. El estado y las observaciones reales se documentan por separado; no se considera verificado el render a partir de las pruebas simuladas.
