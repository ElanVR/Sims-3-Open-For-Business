# Entrada y marcador de toldos — candidata 0.22.2

## Investigación del flujo nativo

El catálogo y la herramienta que coloca arquitectura son partes diferentes. En `BuildController`, seleccionar un cimiento termina en `BuildBuyModel.SelectBuildProduct` → `UserToolUtils.UserToolGeneric`, con el ID `DeckFoundation`. Esa llamada activa el constructor nativo, su cursor, marcador y reglas de terreno. Cambiar únicamente las miniaturas del catálogo no activa un constructor de toldos.

`SceneMgrWindow` entrega el ratón al juego o a las herramientas según sus indicadores internos. Su `UpdateEventForwarding` puede devolver la entrada al juego cuando termina una operación de mano. Además, `SceneMgrWindow_MouseMessage` libera la captura **antes** de entregar `UserToolMouseUp`. La 0.22.1 solo se suscribía a esos eventos y cancelaba el arrastre al recibir pérdida de foco; también carecía de marcador previo al clic.

El registro de UI conserva listas de delegados y ejecuta todos sus miembros; marcar `Handled` no evita por sí solo que otro miembro ejecute el manejador de mano. Por eso se sustituye temporalmente el delegado nativo de escena en su misma posición, en lugar de añadir otro consumidor al final de la lista.

Fuentes primarias locales descompiladas de las DLL instaladas:

- `research/business_buildbuy/BuildController.cs` y `BuildBuyModel.cs`.
- `D:/TS3_Modding_Build/OFB/awning_foundation_0_22_1/api/Sims3.UI.SceneMgrWindow.decompiled.cs`.
- `D:/TS3_Modding_Build/OFB/awning_input_0_22_2/api/`: `WindowBase`, `UIManager`, `UIEventHandlerGlueBase`, `UIEventHandlerGlue<T>` y los triggers originales `userTools`.
- `UICursors` y textura original `00B2D882:00000000:5DB66B92C81E9E13`, icono del poste de cimientos. La conversión a PNG conserva exactamente sus píxeles RGBA.

También se consultó la descripción del autor de [Pretty Build Tools](https://modthesims.info/d/691982/pretty-build-tools.html), que distingue los assets de cursor de construcción y contorno de colocación. No se incluyen archivos de ese mod.

## Implementación

- **`AwningSceneInput`** toma temporalmente las entradas de ratón, foco y teclado de la escena. Encuentra y reemplaza exclusivamente los seis delegados nativos esperados, sin cambiar el orden ni retirar manejadores ajenos. Si el contrato no coincide, cierra la herramienta y registra el error.
- Los clics de construcción llegan al constructor de toldos aunque cambien los indicadores internos de reenvío. Al soltar, confirma primero y libera la captura después; esa liberación deliberada no cancela el trabajo confirmado.
- Soltar sobre el catálogo y perder realmente la captura cancela la selección. La vida del arrastre depende de la captura, no de suponer que todos los eventos de movimiento incluyen el bit LMB.
- El cursor pasa a colocación y se desmarca la mano mientras el modo está activo. La entrada de cámara se deriva al manejador original. Al salir se restauran los delegados y el cursor.
- **`AwningMarker`** muestra el icono original de cimientos sobre un poste y un contorno del área proyectados desde coordenadas del solar. Es un indicador de UI proyectado, no el objeto nativo de cimientos. Sus 130 controles ignoran el ratón.
- Hay vista previa al mover el cursor antes del primer clic. Un clic coloca una casilla; arrastrar define el rectángulo. La vista previa no cobra.
- Las vistas previas pendientes se liberan también cuando el puntero cambia de casilla antes de ejecutarlas; esa cancelación no bloquea la cola de hover. Seleccionar la mano, martillo, diseño o cuentagotas cierra el modo y restaura el panel nativo.
- **Ctrl+Z/Ctrl+Y** operan sobre el historial de toldos mientras la herramienta está activa. Ctrl+arrastrar y el botón de borrar conservan su función; Escape/clic derecho cancelan el arrastre o cierran el modo.

Se conservan el catálogo de 0.22.1, los modelos, materiales, texturas, precios, guardado y constructor transaccional de 0.22.0. No se ejecuta `DeckFoundation` con un producto de toldos, lo que crearía arquitectura de cimientos.

## Verificación y límites

Una prueba con notificación de pérdida de foco durante la liberación de captura coloca **0 de 6 casillas con el controlador 0.22.1** y **6 de 6 con el nuevo**, usando la misma frontera simulada. Las otras pruebas ejercitan el controlador y constructor de producción: hover sin cobro, clic simple, arrastre, cambios de reenvío, captura, cancelación sobre UI, atajos, historial y restauración exacta de los manejadores.

Esta reproducción demuestra el fallo y la corrección en ese escenario de eventos. **No demuestra cuál de todos los eventos ocurrió en la sesión del usuario ni sustituye una prueba con el motor de TS3.** Los registros anteriores solo confirmaban la apertura del catálogo.

Se ejecutan también las pruebas del constructor y las regresiones completas del mod. El juego no se controla durante esas pruebas. Quedan por comprobar manualmente el marcador, el raycast, la cámara y la colocación con el motor real.

## Prueba y diagnóstico

1. Reinicia TS3 después de instalar. Abre Construir → toldos y selecciona un estilo.
2. Mueve el cursor sobre suelo libre: comprueba el marcador y la vista previa.
3. Haz un clic para una casilla, después un arrastre de 3 × 2; comprueba que se coloca y se cobra solo al confirmar.
4. Prueba Ctrl+arrastrar, Ctrl+Z/Ctrl+Y y Escape. Después selecciona la mano o cimientos y comprueba que vuelven a funcionar normalmente.

Las trazas nuevas identifican `AWNING_INPUT_ARMED`, `AWNING_INPUT_DOWN` (raycast, píxeles, tipo y posición), `AWNING_INPUT_UP`, `AWNING_STROKE` y `AWNING_BUILD`. Si falla, adjunta el diagnóstico habitual: permite separar un clic no recibido, un raycast rechazado y una creación que no llega a ejecutarse.

Etapa: `D:/TS3_Modding_Build/OFB/awning_input_0_22_2`. Generación: `tools/build_awning_marker_0222.py`; verificación: `tools/verify_awning_input_0222.py`; empaquetado: `tools/package_awning_input_0222.py`. Cada uno utiliza la etapa nueva y conserva las entregas anteriores.
