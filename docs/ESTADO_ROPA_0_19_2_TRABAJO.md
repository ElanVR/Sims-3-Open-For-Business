# Estado final de la candidata 0.19.2

Solicitud: contacto de mirar ropa al lado contrario del perchero, salida del probador con el mismo atuendo, bolsa dejada al pasar a otro perchero y elección de percheros ocupados.

## Instalación

- Compilada **0.19.2.0** contra referencias nativas.
- Release: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.2`.
- Copiada a `D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package` con TS3/TS3W cerrados.
- SHA256 instalado confirmado: `cc512ed0ca7bbcc50465478e6d1cd35ee3126f7cc108a0a315e22f7e80f2b426`.
- **43 suites locales PASS**; no se ejecutó ni controló el juego. No se editaron partidas, cachés ni se ejecutó desinstalación.

## Causas y correcciones

1. Las animaciones originales de objeto sacan la prenda al sur, mientras `RouteRack` elegía norte 0/2. Nuevo `ClothingRackUse.Route` usa adulto 1 / niño 3, mirando al centro. Auditoría de los cuatro rigs reales del paquete y de las fuentes TS2: mano/prenda con slot norte daban ~1,04 m entre orígenes; sur conserva ~0,08–0,09 m entre esos puntos distintos. No es una medida de contacto dentro de TS3. El acceso sur necesita espacio libre; no se añadieron variantes de animación para el acceso norte.
2. `ClothingRules.ChangesOutfitWhileTrying` reproduce fielmente el skip autónomo de TS2 `7FE10572:2041` / `7F48AF7A:2018`. Se conserva esa regla como evidencia original, pero la ejecución TS3 ahora ofrece la prueba visual distinta solicitada: nuevo `ClothingTrialSelection.Automatic`, selección compatible distinta de malla/color, temporal Special, sin CAS, compra, licencia ni stock. `ClothingTrial` aplica/restaura y limpia su entrada original existente. No afirmar que el BHAV original elige ese conjunto autónomo; esta presentación es una adaptación explícita solicitada.
3. `ShoppingBagPosture` no admitía ClothingBrowse/Buy/TryOn y TS3 programaba dejar la bolsa antes del Run. Ahora las admite, también en cola antes de CurrentInteraction. El flujo existente retira la representación de la bolsa cuando necesita la mano y conserva los ítems en la cesta. `DeferCarryRecovery` ignora escenas activas de ropa para impedir que una recuperación anterior inserte una bolsa en el probador. El final exitoso de probar restaura la bolsa fuera del finally, tras limpiar prendas/carry propios.
4. Nuevo `ClothingRackUse` comparte la lista nativa de usuarios. Se reserva antes de ruta/selector; StandardEntry/Exit(false) no duplican la entrada; Dispose no cede y libera únicamente la entrada propia. Mirar/comprar/recoger/reponer/devolver usan esa reserva. Fitting elige otro libre si el preferido está ocupado. Se libera tras recoger prendas; al volver usa original u otro libre. Todos ocupados: termina devolución lógica y limpieza temporal, sin esperar indefinidamente ni tocar la reserva de otro Sim.

## Archivos principales

- Nuevos: `src/ClothingRackUse.cs`, `src/ClothingTrialSelection.cs`.
- Editados: `ClothingInteractions`, `ClothingFittingJourney`, `ClothingTryOn`, `ShoppingBagPosture`, `CustomerBasket` (solo guardia de recuperación diferida), versiones de `Bootstrap/ClothingDiagnostics/ModRemoval`.
- No cambios en caja, transacción, restaurante, conversión de animaciones, UI ni assets existentes.

## Pruebas

- Gate: `tools/verify_clothing_0_19_2.py` agrega tres suites a las 40 de la 0.19.1.
- Booth managed flow: 285 comprobaciones, ahora incluye dos actores, reserva antes de ruta, retorno con original ocupado, con todos ocupados y preview autónomo en espejo.
- `ClothingTrialSelectionTests`: 14 comprobaciones del código real de selección/colección con CAS como frontera simulada; mil alternativas leen un preset y construyen un preview, licencia/fondos/atuendo guardado intactos, recolor, separados y ausencia de alternativa compatible.
- `ClothingCarryRecoveryTests`: 10 comprobaciones de postura y recuperación diferida de producción, con native carry como frontera; cesta conservada, transición de ropa admitida, no reinserción durante ropa y no recuperación de cesta pagada/vacía/otro mundo.
- `verify_clothing_rack_contacts.py`: 23 comprobaciones, rigs del paquete base y fuente original de contacto.
- Se mantuvieron todas las regresiones anteriores de caja, restaurante, probadores, colección, UI y retirada.
- Empaquetado `tools/build_clothing_0_19_2.py`: 1724 recursos, solo script sustituido, **1723 recursos previos idénticos**, cero recursos nuevos.

Documentación de prueba y limitaciones: `docs/ROPA_PERCHEROS_PRUEBAS_BOLSA_0_19_2.md`, copiada a `LEEME.md` en el release. Diagnóstico: `ofbcloth dump` y colector de `clothing_0_19_2`. Pendiente validación del usuario dentro de TS3; no decir que el motor nativo fue probado automáticamente.
