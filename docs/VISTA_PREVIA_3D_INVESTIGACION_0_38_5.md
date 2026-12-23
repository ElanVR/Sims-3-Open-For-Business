# Vista previa 3D: cómo hacerla más rápida y más fiel (investigación sobre la 0.38.5)

Fecha: 8/12/2026. Solo investigación: no se cambió código, paquete, instalación ni partidas.

## 1. Dónde se usa

Las cuatro ventanas con modelo 3D comparten un único controlador, `src/ClothingSimPreview.cs`. Usa la escena nativa `BabyMakerSceneWindow` con un `GameSim` temporal; es la ruta confirmada en la 0.26.5.

| Ventana | Archivo | Qué manda al visor |
| --- | --- | --- |
| Comprar / estilo de ropa | `ClothingCollectionDialog.cs` | `ShowCatalog` (maniquí de la edad/sexo filtrados) o `Show` con el atuendo compuesto |
| Uniformes | `BusinessUniformDialog.cs` | `Show(empleado, EmployeeUniforms.Compose(...))` |
| Peluquería / apariencia | `SalonAppearanceDialog.cs` | `Show(cliente, atuendo)` con cámara de cabeza |
| Comprar mascota | `PetSelectionDialog.cs` | `Show(candidato, atuendo)`: cada cambio crea un candidato nuevo |

Los toldos (`AwningToolUI`) usan la vista previa nativa del catálogo de Construir. No pasan por este visor y quedan fuera.

## 2. Mediciones (29 runs del banco, 7/12/2026)

Los tiempos salen de las marcas `CLOTHING_3D` del registro OFBDebug.

| Fase | Mediana | p90 | Máx. |
| --- | --- | --- | --- |
| `InitScene` → escena cargada | 0,00 s | 0,00 s | 0,13 s |
| Crear el `GameSim` (llamada) | 0,00 s | 0,01 s | 0,03 s |
| Cambio de atuendo diferido → listo (todas) | 1,03 s | 3,66 s | 13,5 s |
| Ídem, mascota con el mismo modelo | 0,10–0,4 s | 1,5 s | — |
| Ídem, mascota tras cambiar especie/edad/sexo (modelo nuevo) | 2,6–3,7 s | — | 5,3 s |
| Mascota: recomponer + `CacheOutfit` | 0,36 s | 0,45 s | — |
| Mascota: candidato creado → inicio del cambio | 0,44 s | 0,80 s | — |
| Mascota: acción → visor listo (incluye ~1–1,5 s del clic del banco) | 2,9 s | 5,4 s | 7,4 s |

**Lecturas:**

- La escena no cuesta nada. El tiempo se va en dos sitios:
  - Composición en C#: crear un `SimDescription` entero por cada cambio.
  - Carga del modelo: el rig y las mallas cuando cambian especie, edad o sexo.
- Rasgos y signo del zodiaco reconstruyen la mascota entera, aunque no cambian su aspecto. En el run 23 los 9 clics de personalidad hicieron 9 reconstrucciones de ~1 s cada una. Durante ese tiempo la ventana muestra «Cargando vista 3D...» y bloquea los controles (`Creating`).
- Cada cambio de mascota llama dos veces a `GeneticsPet.MakePet`: una en `Create` y otra tras recomponer. MakePet compone todas las categorías de la mascota, no solo la que se ve. Además, el candidato entra en el hogar NPC y no se descarta hasta cerrar la ventana. En una sesión larga se acumulan decenas de `SimDescription` y atuendos en caché.
- El deslizador de opacidad reconstruye en cada cambio de valor. Si se arrastra, encadena reconstrucciones.

## 3. Comparación con el código nativo de TS3

Extraído con ILSpy de las DLL locales:

- **`CASLogic.CreateGeneticsPreviewSim`** (visor de genética de CAS):
  - Usa los mismos `GameSim`, `simOutfitKey`, `AddToObjectManager=false` y cambio diferido que nosotros.
  - Aplica los **overrides visuales de ocultos** sobre el modelo: `ObjectSetGhostState` (fantasma) y `ObjectSetVisualOverride` (Vampire, Genie, Werewolf). **Nuestro visor no lo hace**, así que un cliente o empleado vampiro, genio, hombre lobo o fantasma se ve como humano normal.
  - Arranca la animación idle **antes** del cambio de atuendo. Nosotros la arrancamos después.
- **`CASGenetics`**: crea el modelo nuevo completo y solo entonces cambia uno por otro en la escena (`RemoveObject`/`AddObject`). Nunca deja la escena vacía.
- **`BabyMakerSceneWindow`** expone también `FrameBound(min,max)` y el *pitch* de `SetCameraOrientation`. Nosotros solo usamos `FrameAll`/`FrameHead` y el *yaw*.
- **`SimBuilder.TextureSize`**: CAS usa `CASRenderTargetSize` (2048) y el visor de genética 256. Según la auditoría 0.26.5, el `GameSim` del visor ya pide LOD alto y su resolución sale del tamaño del control. **No hay evidencia** de que subir `TextureSize` del constructor mejore la imagen del `GameSim`, así que no se propone.

## 4. Propuestas priorizadas

**Velocidad: mascotas** (la ventana más lenta)

| # | Cambio | Ganancia esperada | Riesgo |
| --- | --- | --- | --- |
| V1 | Rasgos y zodiaco se aplican al candidato actual (`ApplyPersonality`) sin reconstruir | ~1 s → instantáneo por clic; sin «Cargando» | Bajo |
| V2 | Reutilizar el candidato actual como base de la recomposición en lugar de `Create` en cada edición | Quita uno de los dos `MakePet` (~0,3–0,9 s) | Bajo-medio |
| V3 | Vista previa ligera: mostrar el atuendo del `SimBuilder` directamente y crear el `SimDescription` real solo al quedar quieto (~0,6 s) o al Aceptar | Edición de color/marcas/morph ≈ 0,4 s + cambio | Medio (ruta de Aceptar y miniaturas del cuerpo) |
| V4 | Deslizadores (opacidad, morphs): reconstruir al soltar o tras 250 ms sin movimiento | Evita colas de reconstrucciones | Bajo |
| V5 | Descartar candidatos superados durante la sesión, conservando el actual y el que dio origen al modelo | Memoria estable y hogar NPC sin crecer | Medio |

**Velocidad: visor compartido** (las cuatro ventanas)

| # | Cambio | Ganancia esperada | Riesgo |
| --- | --- | --- | --- |
| V6 | Reutilizar el modelo cuando el **rig** es el mismo, no solo cuando coinciden especie, edad y sexo exactos. Se compara la `rigKey` nativa en tiempo real, así que es autoverificable | Cambiar sexo de mascota: ~3 s → ~0,5–1 s si el rig coincide | Bajo-medio |
| V7 | Pequeña reserva de 2 modelos: el anterior queda fuera de escena, sin destruir. Volver a la edad o especie previa es solo un cambio de atuendo | Ida y vuelta adulto/anciano o gato/perro sin 3 s | Medio (memoria) |
| V8 | Ropa: componer fuera del manejador del clic (diferido, gana el último) y guardar los últimos ~6 atuendos compuestos por firma | Volver a una prenda ya vista es inmediato; la ventana no se congela al pulsar | Bajo-medio |
| V9 | Pedir por adelantado las miniaturas de la página siguiente de razas y marcas | Menos huecos que se pintan tarde | Bajo |

**Fidelidad**

| # | Cambio | Efecto | Riesgo |
| --- | --- | --- | --- |
| F1 | Aplicar los overrides de ocultos como el visor nativo (fantasma, vampiro, genio, hombre lobo) | Clientes y empleados sobrenaturales se ven como en el juego | Bajo (mismas llamadas nativas) |
| F2 | Arrancar la animación idle antes del cambio de atuendo, como el nativo | Evita un posible fotograma en pose de enlace al revelar | Bajo |
| F3 | Encuadre de mascota más ajustado (`FrameBound`), vista inicial de tres cuartos y una ligera inclinación (*pitch*) | En las fotos la mascota ocupa ~1/3 del recuadro y se ve de frente. El pelaje lateral apenas se aprecia | **Cambio visual: requiere tu visto bueno** |

**Medición**

| # | Cambio | Efecto | Riesgo |
| --- | --- | --- | --- |
| M1 | Añadir duración en ms a cada fase (`compose`, `swap`, `model-create`) en `ClothingDiagnostics` | Medir sin depender del vídeo ni del retraso del clic del banco | Nulo |

## 5. Recomendación

1. **Primer paquete, de bajo riesgo y sin cambio visual:** V1, V2, V4, V6, F1, F2 y M1.
   - En mascotas, un color o marca debería bajar de ~1,5 s a ~1 s y la personalidad a instantánea.
   - Cambiar el sexo de una mascota puede pasar de ~3 s a ~1 s, si el rig coincide.
2. **Segundo paquete:** V3, V5, V7 y V8. Son más profundos y piden una prueba completa de compra.
3. **F3** solo si apruebas el nuevo encuadre.

Cualquier cambio necesita validación real en el juego (abrir, cambiar, girar, cerrar, comprar), por las reglas desde la 0.26.1. Los dobles y los registros no prueban el render.
