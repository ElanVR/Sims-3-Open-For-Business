# Abren Negocios TS3 — candidata 0.19.3

Corrección de la transferencia de la selección del panel al atuendo temporal del probador.

## Lo que permite concluir el ZIP recibido

Se revisó `clothing_0_19_2/20261019_101245_620.zip`. Confirma la 0.19.2, pero sus once trazas XML recientes corresponden al pago en caja. No incluye la selección ni las claves de los atuendos usados en el probador, por lo que no permite confirmar retrospectivamente el punto exacto de ese fallo. El informe de crash incluido es anterior a esa sesión y no se toma como evidencia del cambio de ropa reportado.

## Cambios

- **Diseño nativo e identidad de colección separados.** Antes se convertía el preset a su representación canónica y se usaba ese mismo texto para aplicarlo a CAS. Ahora se conserva el payload nativo original cuando difiere; la representación canónica sigue identificando la licencia de la colección. No se guarda una copia adicional si ambos textos son iguales.
- **Se elimina el reemplazo silencioso de una elección.** El wrapper nativo `OutfitUtils.ApplyPresetStringToPart` no comunica un rechazo de `CASUtils.ApplyPresetToPart`. El control posterior del port podía entonces retirar la prenda elegida y añadir una que el Sim ya poseía. Ahora se verifica el resultado de la aplicación nativa, las prendas elegidas se conservan como elección explícita y se comprueba que sus claves están en el conjunto generado. Un diseño rechazado produce un fallo diagnosticado en vez de presentar la ropa anterior como una prueba exitosa.
- **Compatibilidad con prendas adquiridas antes de esta versión.** Si falta el payload nativo y CAS rechaza el diseño guardado, se busca de forma acotada un preset del mismo recurso que conserve exactamente la identidad de la licencia. No se sustituye por otro diseño arbitrario ni se vuelve a importar el mundo.
- **Aplicación y restauración por clave exacta.** El probador entrega el objeto `SimOutfit` generado al overload nativo que lo aplica directamente, y compara la clave visible devuelta por `Sim.CurrentOutfit`. La categoría por sí sola ya no se trata como comprobación de éxito.
- **Comprobación tras salir.** Si al terminar la animación de salida aparece otro atuendo, se vuelve a aplicar el temporal elegido antes de continuar al espejo.
- **Restauración del original real.** Se captura la clave del atuendo visible al comenzar la prueba, además de categoría/índice. El ledger del probador guarda esa clave para recuperar una partida guardada durante la prueba. Los ledgers anteriores y las claves ya no disponibles conservan el respaldo por categoría/índice.

El control de prendas no adquiridas que pudieran venir del atuendo base sigue vigente. Se conserva el inventario de licencias y la entrega tras el pago. La prueba no compra ropa ni consume existencias. El conjunto temporal sigue ocupando únicamente su propia entrada Special y se limpia al finalizar o cancelar.

## Diagnóstico nuevo

La aceptación de la interfaz registra categoría, claves de las prendas, diseño y clave del conjunto generado. La aplicación y restauración registran `expected`, `actual` y `exact`. Se retienen por separado las últimas doce instantáneas de atuendo para que la actividad de caja no las desplace del historial general.

Después de una prueba:

1. Abre la consola con **Ctrl + Mayús + C**.
2. Escribe `ofbcloth dump` y pulsa Enter.
3. Cierra la consola y deja correr el juego unos segundos, hasta la notificación del diagnóstico.
4. Ejecuta `Recoger_diagnostico.cmd` de esta distribución y adjunta el ZIP.

El bloque `CLOTHING_OUTFITS` permite contrastar lo elegido, lo generado y lo aplicado sin guardar XML completo de los diseños ni registrar continuamente todo el catálogo.

## Verificación

Compilación contra las bibliotecas reales de TS3 y suites locales con sustitutos explícitos del motor. El nuevo ensayo compila el código de producción del diálogo, colección y `ClothingTrial` en un mismo ejecutable: formal → elección de diario distinta → aplicación del conjunto seleccionado → restauración formal. También prueba un color distinto en la misma malla, partes superior/inferior, conservación del payload nativo, recuperación de un diseño anterior, cancelación, rechazo de preset, discrepancia de clave visible y ledgers nuevos/anteriores.

Estas pruebas comprueban las claves y las prendas; las pruebas anteriores del probador comprobaban principalmente categoría y estado de limpieza y no bastaban para detectar este fallo. El ensayo local no ejecuta el renderer ni la simulación de TS3. La causa concreta de la prueba del ZIP sigue sin estar observada en una traza de atuendos; las nuevas comprobaciones cubren las rutas defectuosas encontradas y permiten verificar la siguiente ejecución.

El empaquetado parte de la 0.19.2 inmutable y sustituye únicamente el script. Todos los recursos de objetos, animaciones, rigs y UI deben conservarse idénticos en la lectura independiente del paquete. No se modifican partidas ni cachés.

## Prueba dentro del juego

Reinicia TS3 y confirma la notificación **0.19.3**. En una copia de la partida:

1. Viste al Sim con ropa formal; elige diario y un conjunto visualmente distinto en «Probarse ropa».
2. Al salir hacia el espejo debe llevar ese conjunto elegido; al terminar debe recuperar el formal original.
3. Repite estando ya en diario, seleccionando otro conjunto o color. Verifica que cambia el diseño, no solo la categoría.
4. Prueba partes superior/inferior y después una cancelación. Comprueba ropa anterior, manos, stock y liberación del probador.
5. Ejecuta `ofbcloth dump` después de probar, incluso si vuelve a verse la ropa anterior, y recoge el ZIP.

La candidata está verificada localmente; su resultado visual dentro de TS3 requiere la prueba del usuario.
