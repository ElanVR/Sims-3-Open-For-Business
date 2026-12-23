# Vista previa 3D más rápida y fiel — 0.38.6

Base: el paquete exacto de la 0.38.5. Solo se cambia la DLL; el resto de recursos se conserva byte a byte. La investigación previa está en `VISTA_PREVIA_3D_INVESTIGACION_0_38_5.md`.

## Cambios

### Visor compartido

El visor es `ClothingSimPreview.cs`. Afecta a cuatro ventanas: comprar ropa, uniformes, peluquería y comprar mascota.

- **V6. Reutilizar el modelo.** El modelo 3D se conserva si coinciden el esqueleto nativo (`rigKey`), la especie y la edad. Ya no hace falta que también coincida el sexo exacto. Si el gato o perro macho y hembra comparten esqueleto, cambiar el sexo deja de recrear el modelo (~3 s antes). Si no lo comparten, el modelo se recrea como antes. El registro lo indica con `model-reuse` o con `model=new|reused|kept`.
- **F1. Aspecto sobrenatural.** El visor aplica el aspecto de la persona igual que los retratos del juego (`ThumbnailHelper`) y `Sim.OnStartup`:
  - fantasma: `ObjectSetGhostState` con su tipo de muerte;
  - vampiro, hombre lobo o genio, uno solo de los tres;
  - alienígena.

  Los maniquíes de catálogo de otra edad o sexo no reciben aspecto. Si el aspecto cambia, se crea un modelo nuevo, porque los overrides no se retiran.
- **F2. Animación de reposo antes de la ropa.** En humanos, la animación arranca antes del cambio de atuendo, como hace `CASLogic.CreateGeneticsPreviewSim`. Así no se ve un instante de pose rígida al aparecer. En mascotas se mantiene el orden anterior.
- **M1. Tiempos en el registro.** Cada fase queda registrada con su duración: `catalog-compose; ms=`, y en `scene-ready` los campos `swapMs`, `totalMs`, `model` y `look`.

### Mascotas

Afecta a `PetSelectionDialog.cs` y `PetOwnership.cs`.

- **V1. Rasgos y signo sin reconstruir.** Ya no reconstruyen la mascota (antes, ~1 s con la ventana bloqueada y «Cargando vista 3D...»). La elección se aplica a la mascota aceptada en `Choose`.
- **V2. Edición sin mascota de usar y tirar.** Editar color, marcas, capas, pelaje o morphs recompone a partir del candidato actual (misma especie, edad y sexo). Ya no se crea antes una mascota de raza que se descarta, lo que ahorra un `GeneticsPet.MakePet` por cambio. `SetOutfit` con máscara completa no consulta la descripción, así que el resultado es el mismo.
- **V4. Deslizadores.** Los de opacidad y morphs reconstruyen cuando el valor queda quieto 250 ms. Ya no reconstruyen con cada valor intermedio. Los botones −/+ siguen siendo inmediatos.

## Validación

- Compilado contra las DLL reales de TS3 (0.38.6.0).
- Gate de 59 suites, catálogo de textos, contratos de masajes/limonada y escaneos de mesas de trabajo.
- **No se ejecutó el banco en el juego**, por petición del usuario. Falta su comprobación:
  - abrir cada ventana con 3D, cambiar, girar y cerrar;
  - en mascotas: cambiar el sexo, editar colores y marcas, tocar rasgos y signo, aceptar y comprobar los rasgos de la mascota comprada.

## Volver atrás

La 0.38.5 queda en `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.5/`.
