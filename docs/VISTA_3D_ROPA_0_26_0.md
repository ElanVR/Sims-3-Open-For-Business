# Entrega retirada

La prueba en partida de la 0.26.0 produjo un bloqueo y cierre. La 0.26.1 retira este visor de producción y restaura los retratos previos. Este documento conserva la descripción histórica; véase `RECUPERACION_PREVIEWS_0_26_1.md` para el estado vigente.


---

# Vistas 3D de ropa y uniformes — 0.26.0 candidata

## Aplicación

El retrato grande de **Comprar ropa**, **Cambiar estilo de vestir / sugerir atuendo** y **Escoger uniforme** usa ahora `BabyMakerSceneWindow`, el visor 3D nativo que utiliza la genética de CAS. Las cuadrículas de prendas y la biblioteca de uniformes conservan sus miniaturas. El diálogo compacto de probarse ropa conserva su distribución.

Cada diálogo posee una escena y un objeto de render temporal, separado del Sim real. El objeto usa el atuendo compuesto y conserva sus morphs. Se puede girar arrastrando y acercar con la rueda. En uniformes, los botones existentes controlan detalle, cuerpo entero y vista lateral.

El catálogo de compra también puede visualizar otra edad o sexo sin crear un residente ni alterar al destinatario. Para esos filtros se adapta un SimBuilder temporal, con rig y prendas compatibles. La selección del carrito actualiza el modelo con la prenda correspondiente. La compra sigue entregando sus líneas al flujo existente de pago; el visor no cobra ni añade ropa al armario.

## Carga y propiedad de recursos

- La creación y la composición del catálogo se ejecutan desde una tarea del simulador, fuera del manejador del ratón.
- Una solicitud nueva sustituye a la anterior pendiente. Sus callbacks no modifican directamente la interfaz; se aborta una carga obsoleta antes de continuar con la nueva.
- La espera de texturas tiene un límite de 20 segundos y cede ejecución. La interfaz muestra un estado de carga o un aviso si falla la escena, conservando el uso de selección y confirmación.
- El atuendo anterior permanece vivo mientras el modelo o un cambio pendiente lo usa. Se libera después del cambio o de retirar el modelo.
- Cerrar, cancelar o cambiar de mundo aborta la carga, libera la captura del ratón, retira y destruye el proxy, libera su máquina de estados y los atuendos temporales. El atuendo aceptado de Cambiar estilo continúa perteneciendo al flujo que lo va a aplicar.
- La creación replica el contrato nativo de `CASLogic.CreateGeneticsPreviewSim`: GameSim con un script de render y `AddToObjectManager=false`. El nombre del script es el nombre completo del tipo; `ScriptCore.ScriptProxy` lo resuelve con `Assembly.CreateInstance`, no con un nombre cualificado de assembly.

## Organización

- Controlador y proxy: `ui/shared/sim_preview/scripts/ClothingSimPreview.cs`.
- Integración: los controladores existentes de ropa y uniformes.
- Cada layout nuevo queda en `revisions/0.26.0` dentro de su propia carpeta de UI. Los recursos anteriores se conservan.
- Etapa de compilación y evidencias: `D:/TS3_Modding_Build/OFB/sim_preview_0_26_0`.

Cambian tres LAYO y la DLL; los otros **3.938 recursos** permanecen idénticos a la 0.25.4. Se conservan los swatches, el giro de la plataforma, las bombillas, el comercio, restaurantes y los recursos de los demás menús. No se sobrescriben exports históricos ni partidas.

## Verificación y límites

La DLL compila contra las referencias locales originales. Las pruebas específicas ejecutan el controlador real con límites del motor simulados: carga, cambio de selección durante una carga, cierre pendiente, propiedad de atuendos, cámara, error de inicialización y limpieza al salir. Otras pruebas comprueban la conexión con estilo, compra y los botones de uniformes. El verificador estructural compara todos los controles de los layouts: solo sustituye el retrato e incorpora el estado de carga.

El gate conserva la regresión completa de 59 suites y ejecuta de nuevo la prueba de uniformes/necesidades y el escenario comparado de entrada de toldos en una carpeta aislada.

**No se ejecutó el render de TS3.** La disponibilidad de las APIs, la compilación y las pruebas simuladas no confirman que el motor inicialice esta escena fuera del estado global de CAS. La candidata requiere comprobar en partida que se muestre el modelo, que cambie de prendas, se gire y se cierre correctamente en las tres ventanas. El diagnóstico registra los fallos como `Clothing 3D preview`.
