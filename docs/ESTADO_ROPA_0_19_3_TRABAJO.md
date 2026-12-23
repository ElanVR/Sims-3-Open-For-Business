# Candidata 0.19.3 — instalada, pendiente de prueba en TS3

Solicitud activa: en 0.19.2 probar ropa elegida en el panel termina mostrando el atuendo de esa categoría que ya tenía el Sim. Ejemplo del usuario: empieza en formal, elige diario distinto y sale con su diario anterior.

## Estado de entrega

- **0.19.3.0 compilada**, contra `local_refs` reales.
- **44 suites locales PASS**. Nueva integración UI/colección/ensayo visible: 22 comprobaciones de claves y prendas. No se ejecutó TS3.
- Release listo: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.3`.
- Paquete candidato SHA256: `67e39b6cda49de0d69d0d06e741b77d9a6e4793b9943e5afe6bb92eeb830fa8b`.
- **Instalada** tras recibir «cerrado» y comprobar que no quedaban procesos TS3/TS3W. Se copió únicamente el paquete a `D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package` y su SHA256 coincide con el candidato: `67e39b6cda49de0d69d0d06e741b77d9a6e4793b9943e5afe6bb92eeb830fa8b`.
- Registro: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.3/installation.json`. Paquete anterior 0.19.2, SHA `cc512ed0ca7bbcc50465478e6d1cd35ee3126f7cc108a0a315e22f7e80f2b426`. No se modificaron partidas ni cachés; no se ejecutó ni controló TS3. Pendiente validación visual del usuario.

## Evidencia y límites

ZIP: `D:/TS3_Modding_Diagnostics/clothing_0_19_2/20261019_101245_620.zip`. Sus once trazas XML son de caja (CHECKOUT_SCENE/STAGE), versión 0.19.2; no hay claves/selección del probador. El crash de las 06:27 es anterior a esa sesión. **No afirmar que el ZIP confirma el punto exacto del fallo de ropa**.

La auditoría encontró una ruta de sustitución silenciosa: los presets se convertían a identidad canónica y se aplicaba ese texto a CAS; `OutfitUtils.ApplyPresetStringToPart` ignora un retorno false del API nativo. El control de prendas no adquiridas podía después quitar la elegida y volver a poner la anterior. Las pruebas previas comprobaban categoría y limpieza, pero no el conjunto/prendas visibles. La corrección cubre esa ruta y registra claves exactas para contrastar la próxima prueba real.

## Cambios de código

- `ClothingGarment.NativePreset`: preserva payload nativo cuando difiere de `Preset` canónico; se copia/persiste con la prenda. No duplica texto idéntico.
- `ClothingCollection`: aplica payload nativo con retorno bool comprobado y `SetPartPreset`; rechaza un diseño fallido. Conserva las prendas explícitamente elegidas al comprobar el atuendo base y valida sus claves en el outfit cacheado. Recuperación acotada por identidad para prendas anteriores que no conservaban payload nativo. Se mantienen restricciones de prendas no adquiridas procedentes del atuendo base.
- `ClothingCollectionDialog`: registra firmas de prendas elegidas y clave del outfit generado al aceptar.
- `ClothingTrial`: extraída sin cambiar nombre/namespace a nuevo `src/ClothingTrial.cs`. Captura el outfit visible original, aplica el objeto seleccionado usando el overload nativo `(category, SimOutfit, index)` y compara `Sim.CurrentOutfit.Key`. Restaura el original exacto. Ensayo temporal Special y limpieza por clave conservados.
- `FittingBooth.PreviewOriginalKey`: ledger persistente nuevo para restauración; recuperación soporta ledger antiguo y respaldo de categoría/índice si la clave original ya no está disponible.
- `ClothingFittingJourney`: verifica/reaplica la selección tras GetOut y antes del espejo.
- `ClothingDiagnostics`: doce instantáneas de atuendo independientes del ruido de caja, bloque CLOTHING_OUTFITS, expected/actual/exact. `exact=False` cuenta como fallo.
- Versiones de Bootstrap/diagnósticos/estado de retirada a 0.19.3.

No se cambió caja, transacciones, bolsa, reservas de perchero, restaurante, animaciones ni UI art. Fuente nueva: ClothingTrial.cs; código demás cambios limitado a los ocho archivos admitidos por el empaquetador.

## Verificación y siguiente prueba

- Gate: `tools/verify_clothing_0_19_3.py` (44 suites).
- Nueva prueba: `tests/run_clothing_selected_trial_tests.py` (22 comprobaciones; código real de UI+colección+trial con APIs nativas sustituidas). Formal → diario elegido, misma malla otro color, separados, payload frente a identidad, reparación legado, cancelación, rechazo, mismatch visible y recovery nuevo/antiguo.
- Booth flow 285 comprobaciones; selección automática 14; diagnóstico 8. Todas las regresiones anteriores pasan.
- Empaquetador `tools/build_clothing_0_19_3.py`: 1724 recursos, solo script sustituido; los **1723 restantes idénticos** a 0.19.2, cero nuevos recursos.
- Documentación: `docs/ROPA_SELECCION_PROBADOR_0_19_3.md`, copiada a LEEME del release.

Tras instalar, el usuario debe probar formal → otra ropa de diario elegida → espejo → restauración formal. Pedir `ofbcloth dump` después de esa prueba, cerrar consola y dejar correr, antes de usar el colector `Recoger_diagnostico.cmd` del release 0.19.3. No presentar el resultado visual nativo como comprobado.
