# Efectos de partículas de TS2 en TS3 (0.40.13)

## Cómo funcionan
- **TS2**: `EP3/TSData/Res/Effects/effects.package` guarda todos los efectos en un recurso. Los lanzan eventos de tipo 8 dentro de las animaciones (efecto, hueso, empezar/parar) y la primitiva BHAV `0x70` de los objetos.
- **TS3**: el mismo sistema con otra versión del formato: recurso `0xEA5118B0`, grupo `0x0051185B`. Un mod puede llevar el suyo. Las imágenes son `0x00B2D882`. El código los crea con `VisualEffect.Create(nombre)` y los une a un punto con `ParentTo(objeto, Slot)`.
- El espacio de un efecto tiene Z hacia arriba (x derecha, y frente), aunque el punto de anclaje tenga Y hacia arriba. La fuerza (`force`) es siempre del mundo. Comprobado en el juego con una sonda de colores (`build_effects_0413.py --axes`).

## Piezas
- `tools/swarm_effects.py`: lee TS2 y lee/escribe TS3.
- `tools/build_effects_0413.py`: convierte los efectos y sus imágenes. `CUES` son los que lanza una animación; `STATES`, los que lanza un objeto.
- `tools/build_effect_clips_0413.py`: añade a 44 animaciones los eventos de empezar (id) y parar (id+1). Las curvas no cambian.
- `tools/build_effect_slots_0413.py`: declara en 16 objetos los puntos de efectos originales (`slot_*_fx`), que ya eran huesos del esqueleto convertido.
- `src/SceneEffects.cs`: escucha esos eventos y muestra, mantiene y para los efectos. Un efecto que falte se anota en el registro y no detiene la escena.

## Sin convertir
- Sonidos de los efectos (los de la escena ya van en la animación), un destello de pantalla y las partículas que son modelos 3D: el borrón del Twirl al girar y una pieza de la cometa maligna.
- `EP3_metal`, `EP3_plastic` y `EP3_flowers` «en progreso» existen en TS2, pero ningún objeto los llama. Solo se usan los de «pieza terminada».

## Diferencias entre motores que hubo que corregir
- `preroll`: en TS2 repite la vida de la partícula; en TS3 adelanta el efecto y las ráfagas cortas nacían ya apagadas. Va a 0.
- Luces quietas desplazadas solo en +x: TS2 las acerca a la cámara esa distancia. TS3 no lo hace, así que se centran en su lámpara (corazón y ojos del robot de juguete, la mitad hacia el frente).
- Bit 5 de los metaefectos: tiene otro significado en TS3; con él, el polen no se veía.
- Limonada: las manos adultas convertidas no sujetan la jarra con el mismo giro que en TS2 y el chorro salía a 20 cm. La limonada y el azúcar se anclan ahora a la jarra y al azucarero (`slot_lemonadestand_pitcher_fx` y `slot_lemonadestand_sugar_fx`, puntos nuevos).

## Comprobado en el juego (27/12/2026, con video)
Salón, ventas (adulto y niño), limonada, mesas de trabajo, juguetes, robots, Servo, Twirl y polen. En `effectscenes`, el centinela da `False` porque el planificador real de robots lo recoge mientras la prueba lo maneja; su sirena se ve bien.
