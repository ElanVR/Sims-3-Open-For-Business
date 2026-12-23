# Solares públicos, sombras planas y precio — candidata 0.30.16

El usuario confirmó que la cesión de paso 0.30.15 funciona. Sus controladores se conservan idénticos. Esta versión atiende los cuatro puntos nuevos; no modifica las partidas guardadas.

## Mercancía pública

`PublicRetail.Refresh` descubre objetos sobre los expositores, frigoríficos, estantes, mostradores y plataformas de coches del mod en solares comunitarios sin propietario pleno. Recorre expositores anidados hasta 16 niveles; excluye los propios muebles y aplica las restricciones existentes de mercancía y uso. No convierte contenedores nativos arbitrarios ni solares residenciales o propiedades de una unidad doméstica.

Se reutilizan `Market.Mark`, las cestas, el cobro y las restricciones normales de uso de mercancía. `BusinessData.PublicRetail` permite reconocer un negocio público sin necesitar un perchero; su caja recibe un empleado por el ciclo comunitario existente. El nombre es el del solar, o la traducción existente de negocio comunitario mixto cuando combina servicios.

Los artículos conservan un clon privado con apariencia y datos de objeto para reponer. Los preparados pueden incluir sus props de comida sin ser rechazados como contenedores de mercancía. El contrato nativo `PreparedFood.ImportContent` recupera `CookingProcess` y crea la alarma de deterioro; la plantilla fuera del mundo pausa esa alarma. Se conserva la sincronización con los frigoríficos. No se duplica un objeto marcado por el motor como `IDoNotDuplicateOnClone`.

## Reposición

El bucle que confirma los artículos pagados registra `StockData.PublicRestockAt = Now + 60`. La unidad es **un minuto simulado**: la espera es una hora simulada desde el pago, no desde coger el artículo. El campo se guarda con el stock.

La reposición puede adelantarse al cargar la partida, recibir `World.OnAddLotPostLoadCallback` o regresar al solar activo mediante `LotManager.ActiveLotChanged`, que adapta la recarga al mundo abierto. Los callbacks solo anotan el solar: la modificación de objetos sucede en el mantenimiento del simulador. Se conservan y liberan las suscripciones propias.

`Market.RestockPublic` reutiliza la colocación original y vuelve a comprobar propiedad, mundo y reservas. No cobra al hogar de servicio ni concede insignias por trabajo que nadie realizó. Las cestas impagadas y devoluciones pendientes bloquean la reposición. Una ranura ocupada, un mueble destruido o un clon fallido conservan el estado de agotado y su señal; los fallos reintentan cada diez minutos simulados. No se reconstruyen objetos borrados en Construir/Comprar.

## Sombra cuadrada

Las 25 activaciones de `Objects.EnableDropShadow(..., true)` introducidas en 0.30.10 activaban la sombra plana también para props y cambios de modelo. Se sustituyen por `false`. El contrato de activación de aquella versión queda supersedido por esta corrección; se conservan sus intervalos solares y los tipos de buffers reparados en 0.30.11.

El juego vuelve a activar la sombra plana en `GameObject.OnHandToolPlacementBase`. Por ello `Bootstrap.Bind`, al ejecutarse tras la colocación diferida, vuelve a desactivarla mediante `ClearFlatShadow` exclusivamente para objetos del namespace privado `Sims3.Gameplay.Objects.ElanvrBusiness`. La colocación también encola esa limpieza mediante `BusinessBuildTools.Defer`, que funciona en Construir/Comprar sin esperar al modo Vivir; se comprueba con el controlador real de Bootstrap y un objeto nativo de control. El IL real contiene 26 desactivaciones físicas, ninguna activación y las dos desactivaciones anteriores de UI.

**MODL, MLOD, geometría visible y geometría solar permanecen byte por byte iguales.** Las comprobaciones de recursos e IL no prueban el render sostenido dentro del juego.

## Ajustar precio

Un importe antiguo con `AdmissionPriceMode=0` se clasifica en la franja más cercana y conserva su cantidad. Solamente un modo personalizado guardado expresamente (`8`) inicia personalizado; no se pierde esa elección del jugador.

El editor omitía márgenes explícitos y usaba el estilo añadido de TS2, que `UiFontGuard` no medía al ser un `TextEdit`. Ahora usa el estilo nativo `0x062eae00`, tanto en el layout como en el controlador, tiene 25 píxeles de alto y márgenes interiores de 3/1/3/1. Se habilitan las operaciones habituales de edición sin cambiar el cursor mientras se escribe. Se conservan las máscaras originales de las franjas, el arte, la geometría del resto del panel, los límites numéricos y la validación al confirmar/cancelar.

No hay frases visibles nuevas. Los **23 STBL** quedan idénticos, y continúan las traducciones originales y la ruta numérica segura de localización 0.30.3.

## Verificación y límites

- Compilación completa contra las referencias reales de TS3 y gate de **59 suites**.
- **37 casos** ejecutan `PublicRetail`, los métodos reales de marcado, plantillas, colocación/reposición, propiedad y el bucle de artículos pagados. El motor de clonación, el mundo y las rutas son límites simulados. La prueba XML demuestra la conservación del campo, no el serializador nativo de TS3.
- **52 casos** del controlador comunitario, incluida una caja pública sin perchero.
- **119 casos** del panel con el layout y máscaras reales; **50284 comprobaciones** numéricas entre los 23 idiomas.
- Doce negativos: cuatro errores de reposición/propiedad, siete de precio y el rechazo de las activaciones de sombras de la DLL anterior.
- Solo cambian **S3SA y el LAYO del precio**. Los otros **4714 recursos** son idénticos, incluidas todas las mallas solares y las 23 tablas de idioma.

Pendiente de prueba en TS3: compra en expositor público, reposición a la hora y al volver/cargar, desaparición de la sombra cuadrada con sombras solares conservadas y lectura/escritura del importe en el panel. El usuario prefiere probar estos flujos personalmente.
