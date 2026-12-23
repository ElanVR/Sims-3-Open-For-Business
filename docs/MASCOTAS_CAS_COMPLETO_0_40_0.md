# 0.40.0 — Comprar una mascota con todo el CAS de mascotas (diseño de trabajo)

Petición (20/12/2026): «adapta la ui que ya tenemos para que sea capaz de hacer todo lo que se puede hacer en el
CAS de mascotas y quita las funcionalidades que no tengan equivalente directo en ts3».

## Se quita (sin equivalente en TS3)
- Signo del zodiaco (el CAS de mascotas no lo tiene).
- Los 5 ejes de personalidad de TS2 → rasgos nativos (hasta `CASLogic.MaxTraits` = 3 en mascotas).
- Los 16 colores fijos de la paleta → colores de pelaje nativos (ColorInfo PeltShift) + selector de color.
- Los 5 tipos de pelaje de TS2 (glifos propios) → «Forma del pelo» nativa (mezclas 0x93D84841).
- La sección «Colas» y las etiquetas «Sección N» → secciones y nombres nativos de deslizadores.
- El mosaico «Crear un perro/gato» (el CAS no lo tiene; lo cubre el dado de mascota aleatoria).

## Se mantiene (esqueleto TS2 de la ventana, aprobado)
Marco modal nativo, panel izquierdo con nombre/vista 3D/anillo de cámara, pestañas verticales a la izquierda de la
página, precio y compra. Especie (perro grande/pequeño/gato): equivale a elegir la especie al «Añadir mascota».

## Modelo (nuevo, `ui/pets/PetDesigner.cs`)
Como `CASLogic`: un `SimBuilder` vivo sobre la mascota base retenida (PetOwnership.Create de la raza).
Cada cambio modifica el builder y `CacheOutfit` → la vista 3D muestra ese atuendo (sin crear otra SimDescription).
Deshacer/rehacer: pila de atuendos guardados. Aceptar: `GeneticsPet.MakePet(atuendo final)` como BuildCandidate.
Funciones nativas reutilizadas (todas trabajan sobre un SimBuilder, sin CAS):
- `CASLogic.ExecuteSetCoat(builder, coat, colorationOnly)` (pelajes), `CASLogic.ExtractPeltColors` (HSV de capas).
- Cambio de tono = copia de `CASLogic.ApplyShiftPelt` (Color1..4 de cada capa).
- Rotación / traslación / escala / opacidad de capa = variables Complate «Rotation», «Translation», «ScaleX/Y», «Opacity».
- `builder.SaveUserOutfit(0x60000000000000)`, `builder.ShareOutfit`, `SimOutfit.FreeUserOutfit` (pelajes guardados).
- `ColorInfo.SaveMakeupPreset(PeltShift)`, `ColorInfo.DeletePreset`, `ColorInfo.ShareColorInfo` (colores guardados).
- `OutfitUtils.GetPresetBlendsForRegion(PetHead/PetBody/PetEyes/PetEars/PetSnout, species)` (formas predefinidas).
- `CASLogic.RandomizePet(builder, desc, random)`, `TraitsPickerDialog.Show(..., bInCAS:false, ...)`.
- Voz: `Audio.CreateSound("vo_cas_playera_da|sa|ra")` + propiedades 1218197346 (edad) y 2006605812 (tono).

## Páginas (controles copiados de las capas nativas CAP*, sin marcos del CAS)
1. Raza: ItemGrid de razas (CAPBreeds), perro pequeño/grande.
2. Pelo: Pelaje (pelajes, colores, selector, guardar/compartir/borrar, filtro) y Forma del pelo (mezclas);
   Avanzado: capas (nueva/copiar/borrar/mover), marcas, regiones, color por capa, opacidad, rotación, posición y tamaño,
   mezclas con total, densidad, tamaño y número de rizos, pelajes.
3. Forma: Todo, Cuerpo, Cabeza, Ojos (+ colores), Hocico (+ color de nariz), Orejas; Avanzado: deslizadores por región.
4. Accesorios: collares + Crear un estilo (DesignColorDialog).
5. Personalidad: rasgos, rasgos aleatorios, voz (vista previa + tono), biografía.
Generales: nombre y apellido + nombre aleatorio, dados (todo / forma / pelaje), deshacer / rehacer.
