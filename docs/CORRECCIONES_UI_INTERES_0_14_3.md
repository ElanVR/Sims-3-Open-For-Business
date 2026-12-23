# Candidata 0.14.3 — panel, herramientas, valor y simoleón

## Correcciones solicitadas

1. **Panel en modo vivir.** La 0.14.1 había cambiado el padre del tracker a `UICategory.HUD`, una categoría antigua. La descompilación selectiva de `Sims3.UI.Hud.Puck` y `SimDisplay` demuestra que los controles del HUD actual se cargan en `UICategory.NewHUD`. El tracker utiliza ahora NewHUD en vivir y BuildBuy durante construir/comprar. Sigue tomando el solar que ve la cámara, con la propiedad/autorización del hogar y la supresión habitual de mapa/diálogos.
2. **Herramientas y modo de venta.** Al abrir «Herramientas de construcción del negocio» se inicia automáticamente «Poner objetos a la venta» y la sesión nativa de Comprar del solar observado. Apagar ese modo, Esc o salir de Comprar/Construir cierra su panel. El cambio explícito a mayorista conserva su panel como herramienta independiente. Cambiar a otro panel o contraer todo termina la sesión de herramientas y vuelve a Vivir.
3. **Contraer el tracker completo.** Se distingue el panel izquierdo abierto del estado de contracción global. La flecha oculta cuerpo, botones, extras y todos los paneles; únicamente permanecen el tubo de nivel y la propia flecha. Las zonas ocultas dejan pasar clics al mundo. Al expandir se restaura el tracker; los paneles de información conservan su selección. La herramienta de venta terminada se abre de nuevo pulsando su botón.
4. **Valor del negocio.** Comunitario: coste amueblado del solar + 10.000 × nivel. Residencial: 10.000 × nivel. Se utiliza aritmética de 64 bits; la fórmula conserva el signo de niveles negativos y se calcula desde el solar del negocio observado, no desde la casa del Sim.
5. **Simoleón del restaurante.** El RSLT nativo del medidor contiene cero slots de almacenamiento y un slot de efecto FXJoint_0. `GameObject.ParentToSlot` intenta ocuparlo y fuerza bind pose. Se sustituye por la API nativa `Slots.AttachToSlot(..., occupySlot:false, forceBindPose:false)`, después de crear el controlador y arrancar la rotación independiente. Se aceptan Success y SuccessAlreadyAttached y se registran los otros códigos. El indicador también permite considerar la carta a acompañantes cuya visita conserve Arriving; la decisión de recepción determina su visibilidad. Caja, espera de plato, comida y salida siguen sin mostrar interés.

## Verificación

Compilación real .NET 3.5/GAME. 56 suites locales PASS; comprobaciones de producción contra dobles del motor: 89 de negocio/contexto/panel, 45 de herramientas/mayorista, 60 de vida útil del indicador, 48 de clientes de restaurante. Auditorías de recursos: 954 de UI y 1.362 del simoleón, incluyendo el RSLT real de efectos. Los 952 recursos anteriores no script permanecen idénticos; no se añadieron recursos ni se regeneraron animaciones/modelos de caja, bolsa, reposición, cocina o recepción.

La reproducción gráfica, el anclaje y la visibilidad real deben confirmarse dentro de TS3. No se ha ejecutado ni controlado el juego. El periodo y shader del símbolo conservan las limitaciones documentadas en la 0.14.2 (revolución de dos segundos adaptada y SolidPhong).

## Diagnóstico

Reinicia TS3 después de instalar. En el restaurante deja que un NPC decida ante la carta; los Sims controlables eligen directamente su comida y no simulan una decisión autónoma. Si el símbolo no aparece, ejecuta `ofbdine dump`, cierra la consola y deja avanzar el juego para procesar la captura. Para tienda: `ofbtest dump`. Después usa `Recoger_diagnostico.cmd` de esta release.

Los informes y la última traza de cierre incluyen `PurchaseInterest`: shown (medidores creados), dining (durante decisión de restaurante), glyphCreated, anchored, foreignBlocked, failures, lastAnchor y lastFailure. Así se puede distinguir decisión no activa, barra nativa ajena, recurso/factory ausente y anclaje rechazado. No hay comandos nuevos ni creación automática de Sims de prueba.
