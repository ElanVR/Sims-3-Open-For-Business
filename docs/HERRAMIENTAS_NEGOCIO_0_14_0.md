# Abren Negocios 0.14.0 candidata — cámara, marcado y mayorista

## Comportamiento

El panel del negocio usa el solar donde cae el objetivo de la cámara (CameraController.GetLODInterestPosition → LotManager.GetLotAtPoint). No requiere mover al Sim. En mapa/calle/sin negocio propio, se oculta. En Construir/Comprar usa el solar de edición bloqueado por el propio motor, aunque el Sim esté lejos. El hogar del Sim seleccionado sigue siendo quien autoriza y paga; no se da acceso a negocios ajenos.

El botón Poner objetos a la venta entra en Comprar de ese solar mediante GameStates.TransitionToBuyMode; se mantienen los controles nativos para cambiar entre Comprar y Construir. El juego pausa la simulación. El marcado individual y de contenidos de una superficie mantiene amarillo a la venta, oscuro fuera de la venta y translúcido agotado. Volver a pulsar el botón de marcado o Esc lo desactiva y regresa a Vivir. Las acciones de marcado usan una tarea permitida durante edición, sin esperar indefinidamente al LiveTask anterior.

El candado original Modo mayorista ya está activo. Entra en Comprar y permite colocar productos con el sistema nativo. Los vendibles se identifican en amarillo; instalaciones no vendibles permanecen grises y a precio normal. La selección de producto/preset aplica el descuento antes de que el motor cree su vista previa. Precio/asequibilidad se recalculan también al cambiar de un producto vendible a uno no vendible. Se conserva la tarifa normal/ventajas nativas para los objetos no mayoristas; el precio mayorista de mercancía usa la tabla OFB (10,12,15,19,24,30% por nivel).

Los objetos realmente colocados se marcan automáticamente al nivel de precio elegido. No hay devoluciones artificiales de fondos: comprar, cancelar y deshacer usan el mecanismo nativo. El libro del negocio registra al salir sólo las compras que sobrevivieron; cancela la anotación de una vista previa destruida/deshecha. El marcado final recoge posición, orientación, superficie y slot tras las ediciones. La selección de nuevos productos y los precios cambian a través de adaptadores de IBuyModel/IBuildModel, retirados al desactivar; los demás métodos/eventos se delegan al modelo original. Se restablecen escalas, tintes y tooltips originales.

Desactivar sólo el candado devuelve el catálogo a sus precios normales y mantiene Comprar, como el interruptor de mayorista. Para acabar la edición se usa Vivir en el control nativo. Desactivar el marcado sí vuelve a Vivir.

## Referencias y comprobaciones

El [Readme original de Maxis/EA](https://oldgamesdownload.com/manual/the-sims-2-open-for-business-windows-readme-english/) describe la compra desde los catálogos Construir/Comprar con precios reducidos y artículos para vender, accesible al propietario de un negocio residencial o comunitario. La referencia primaria local Business - Calculate Wholesale Discount (Lua AB0BB6EAFF0CB8E6) usa el multiplicador del negocio y la tabla global 0x159; los layouts de herramientas contienen el candado ABBA0034 y los estados amarillo/oscuro/translúcido ya portados. El código C++ del catálogo TS2 no se ha decompilado ni ejecutado.

Se descompilaron selectivamente las clases originales TS3 Camera, LotManager, GameStates, Buy/BuildModeState, BuildBuyModel, Buy/BuildController, los contratos de sus interfaces y UserToolUtils. El modo nativo mantiene cobros/colocación/undo; el mod añade la oferta mayorista por producto y las etiquetas.

Compilación real y 53 suites locales PASS. 61 casos de varios solares/cámara, 43 del controlador nativo/adaptadores de mayorista y 72 comprobaciones de metadatos, incluidos campos y constructores reales. Las simulaciones prueban entradas/salidas, tareas pausadas, coste/tipos/presets, cambios de catálogo, cancelar/deshacer, controles/tintes/tooltips y restauración. El C++ de TS3, las llamadas de precio y sus eventos se doblan en esas pruebas: no es una ejecución real del juego.

Sólo cambia script respecto de 0.13.1. Los 539 recursos gráficos/UI/animación previos siguen idénticos, al igual que las clases protegidas de pago/bolsa/reposición aprobadas.

## Prueba en juego

Reiniciar; no recolocar muebles ni registrar de nuevo los negocios.

1. Dejar al Sim en casa y enfocar la cámara en otro negocio propio: el panel debe mostrar ese negocio.
2. Activar el marcado: abre Comprar para ese solar. Marcar/unmarcar decoraciones, una superficie con productos, puertas/ventanas; pulsar de nuevo el botón o Esc: regresa a Vivir.
3. Activar el candado: comprar una decoración vendible, comprobar precio reducido y que queda a la venta. Comprar también equipo no vendible y comprobar que no recibe descuento ni etiqueta.
4. Cancelar una vista previa y hacer deshacer/rehacer de una compra, luego volver a Vivir. Comprobar fondos y libro sin duplicados. Probar alternar Comprar/Construir, así como presets y objetos de encimera/pared.
5. Desactivar el candado, comprar un objeto normal y verificar precio/tintes originales. Guardar/cargar tras salir de edición y comprobar tienda/restaurante anteriores.

Las trazas nuevas WHOLESALE_SELECT y WHOLESALE_PLACED registran solar, clave, cotización nativa y marcado. Usar Recoger_diagnostico.cmd de esta release para ZIP D:\TS3_Modding_Diagnostics\business_0_14_0.

## Límites pendientes para certificar 1:1

Esta candidata no se ha ejecutado en TS3. Orden real de callbacks, redondeo/cobro/undo C++ y renderizado deben contrastarse en juego. Se conservan los controles del catálogo TS3; no se copia todo el fondo/cromo inferior del catálogo TS2. La clasificación de tipos se limita a ocho muestras por actualización para evitar un volcado/creación masiva; una categoría nueva puede colorearse progresivamente. El bloqueo genérico de uso/depreciación de toda mercancía del sistema existente sigue siendo una diferencia pendiente del port general; esta candidata no lo certifica. El port global TS2 1:1 permanece abierto.
