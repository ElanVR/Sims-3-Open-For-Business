# Render de ropa con GameSim e iluminación local de CAS — 0.26.5 candidata

## Regresión confirmada

El usuario confirmó el dibujo del modelo en la 0.26.2, aunque oscuro y de poca calidad. El cambio a `CASSim(modelPtr)` de la 0.26.3 dejó vacío el visor; completar su proxy y esqueleto en la 0.26.4 tampoco restauró la imagen. Se retira esa ruta experimental de producción. Sus fuentes, paquetes y pruebas anteriores permanecen conservados en staging.

Las pruebas con dobles verificaban creación y limpieza, pero no la compatibilidad gráfica. No se debe presentar un objeto creado, unos límites válidos o el mensaje `scene-ready` como prueba de píxeles dibujados.

## Evidencia nativa

`CASLogic.CreateGeneticsPreviewSim` usa `GameSim`, `simOutfitKey`, `SimInitParameters.AddToObjectManager=false` y el intercambio diferido de atuendo. Es la misma ruta de la 0.26.2 que el usuario vio funcionar dentro de `BabyMakerSceneWindow`.

Los prototipos no son equivalentes: `GameSim` contiene los componentes nativos `Sim` y `Steering`, ausentes en `CASSim`. No se ha demostrado la causa gráfica exacta de la invisibilidad del segundo fuera de CAS; no se vuelve a usar como sustituto por su parecido con el preview del editor.

La auditoría del ejecutable también encontró que:

- El visor ya solicita LOD alto: su planificador recibe `100.0`, el mismo valor de la rama `ForceHighLODObjects`.
- La resolución del objetivo se calcula desde el área actual del control. No hay evidencia de un objetivo fijo de 128 px.
- `World.ObjectSetCustomLightRig(id,"cas")` usa el mismo componente y setter nativo que la vinculación del constructor de CAS. El hash del rig es `3A97A3BC`.
- El booleano de `CacheOutfit` es `bSimSave`, no `cacheLODs`. No demuestra ni fuerza texturas de 2048 px.

La evidencia, direcciones, bytes y SHA del ejecutable están en `quality_native_evidence.json`, dentro de `D:/TS3_Modding_Build/OFB/sim_preview_0_26_5`.

## Corrección

Se recupera el controlador `GameSim` confirmado por el usuario y se asigna el rig local `cas` después de completar cada intercambio de ropa. Se conservan los cuatro morphs, los presets y la animación propia del objeto temporal. No se modifica la iluminación global ni se abre CAS. Los tres menús siguen compartiendo este controlador.

Las fases y excepciones del visor se incorporan al historial de ropa, que se repite en el diagnóstico final al cerrar la partida. Esto evita que el pequeño anillo nativo de archivos `ScriptError` elimine las fases útiles al escribir los numerosos mensajes de cierre.

Solo cambian el controlador y la versión de la DLL. Los 3941 recursos restantes, incluidos layouts, shaders/materiales de objetos, swatches y animaciones comerciales, conservan sus bytes.

## Validación y límites

Las pruebas locales cubren el intercambio nativo diferido, cancelaciones y limpieza, retención de los atuendos y aplicación local de iluminación. Se ejecutan también las pruebas de los menús, el replay del namespace, el escenario comparado de toldos y las 59 suites generales.

El usuario prefiere probar los tres menús personalmente. La nueva versión necesita esa comprobación visual. La recuperación del contrato que dibujaba está sustentada por su prueba de la 0.26.2; la iluminación nueva y la resolución efectiva final no se dan por verificadas a partir de los dobles.
