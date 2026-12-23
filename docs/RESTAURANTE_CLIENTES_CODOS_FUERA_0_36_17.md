# Restaurante 0.36.17 — codos de los clientes fuera del cuerpo (podio)

## Qué se corrige
Con 0.36.16 el usuario seguía viendo los codos mal al mirar la carta en el podio. Renderizado fuera del juego, con la malla nativa de TS3, se ve que los codos se meten dentro del cuerpo.

0.36.16 había convertido el antebrazo en una bisagra pura, como en TS3. Pero conservó la posición del codo del clip de TS2, y ese era el problema de fondo.

## Causa
Para revisarlo se hicieron dos herramientas nuevas:
- **Render del torso y los brazos** con la malla nativa de mujer, de hombre y de niño (`scratchpad/arm_render.py`). La piel del brazo sale en rojo y las articulaciones en azul.
- **Medida de penetración:** cuántos milímetros entran los vértices del brazo en la sección del torso, altura por altura.

Los clips nativos dan 0 mm en todos los cuadros:
- `a2o_book_readBook_standing_loopRead_x`, leer de pie sujetando algo.
- Vaso y reposo sentados.
- `trashPile_carry`.

Los clips del podio (inicio, bucle y fin; adulto y niño) daban mucho más:

| Clip | Mujer | Hombre | Niño |
|---|---|---|---|
| podio, inicio | 49–52 mm | 84–93 mm | 47–86 mm |
| podio, bucle | 18–31 mm | 13–62 mm | 3 mm |
| podio, fin | 45–56 mm | 80–92 mm | 49–83 mm |

El motivo es la dirección del codo. En los 20 clips nativos medidos (adulto y niño, de pie y sentados), el codo apunta hacia fuera, abajo y atrás: componente lateral de +0,2 a +0,8. En los 6 clips del podio apunta hacia dentro, de −0,25 a −0,99. El brazo va del hombro hacia el ombligo y vuelve hacia la mano, así que el codo se dobla hacia el vientre y queda dentro del torso. Ya en el cuadro de reposo (`begin`, cuadro 0) el codo estaba a 0,10 m del centro del cuerpo, frente a 0,22 m en el reposo nativo.

## Cambio (`tools/fix_customer_elbows_03617.py`)
Para cada cuadro y cada brazo doblado:
1. El codo gira alrededor del eje hombro–muñeca (el ángulo de swivel de una IK) hasta la dirección media nativa: fuera 0,42, abajo 0,43, atrás 0,78.
2. Si aún quedara penetración con las mallas nativas, se ajusta ese giro lo justo.

La mano mantiene su orientación en el mundo y la muñeca no se mueve (≤ 0,44 mm, ≤ 0,08°). La carta sigue en la mano y en el mismo sitio. El antebrazo no cambia: sigue siendo la bisagra pura de 0.36.16.

El giro depende solo de la pose, así que los clips encadenados (inicio → bucle → fin) siguen empalmando (≤ 2,3 mm). Cuando un clip cambiado limita con uno que no cambia, el giro baja a 0 en ese extremo; es el caso de la carta del niño en la barra, `pullout`/`putaway` frente a `loop`.

Después se reconstruyen los auxiliares de giro de muñeca y hombro (regla de 0.36.15).

Para medir:
- **De pie (podio):** mallas de mujer y de hombre.
- **Sentados:** solo la de mujer. La falda de la chaqueta de chef cubre el regazo, y por eso los clips nativos sentados dan 23–28 mm «dentro» con ella.

**Clips que cambian (8):** inicio, bucle y fin del podio, adulto y niño; `pullout_bar` y `putawayReversed_bar` de la carta del niño. Los otros 30 quedan idénticos.

## Resultado (medido fuera del juego)
| Clip | Antes (0.36.16) | Ahora (0.36.17) |
|---|---|---|
| podio adulto, mujer | 49–68 mm | 0 mm en los tres clips |
| podio adulto, hombre (chaqueta de chef) | 80–93 mm | 2–9 mm, solo en las transiciones de inicio y fin |
| podio niño | 47–93 mm | ≤ 4 mm |
| carta del niño en barra | 8–12 mm | 0 mm |

- **Dirección del codo:** ahora hacia fuera en todos los clips (+0,33 a +0,83), como en los nativos.
- **Giro de mano y brazo en el bucle del podio:** mano izquierda 58–65° y brazo −6…7°, frente a 59–60° y −3…3° del libro nativo (antes, 100–105° y −27°). Desaparece el giro forzado de la mano que 0.36.16 dejaba como límite.

![antes y después](../previews/clientes_codos_fuera_03617.png)

Columnas de la izquierda, 0.36.16; de la derecha, 0.36.17. Con la malla nativa de TS3, de frente y en oblicuo:
- Podio adulto, bucle (mujer).
- Podio adulto, inicio (hombre).
- Podio niño, bucle.

Antes, el brazo cruzaba en diagonal hacia el vientre con el codo dentro del torso. Ahora los codos quedan a los lados del cuerpo, por fuera, y las manos sujetan la carta en el mismo sitio.

## Paquete
- Base: 0.36.16 exacta (`742197f5…`).
- Cambian la DLL (solo la versión: 0.36.17.0) y 8 CLIP de cliente, con las mismas instancias. Eventos, actor y número de cuadros sin cambios.
- Los otros recursos quedan idénticos byte a byte.
- Un único `.package`, sin DLL en Overrides.
- Gate: `compile.py` + 59 suites PASS.
- SHA-256: `0cfa4a2134c81a228e3918810d8bb5db419690cf058f8359acc83afe63dd4394`.

## Banco de pruebas en el juego
![en el juego](../previews/clientes_codos_fuera_juego_03617.png)

Banco `podium,seated` con 0.36.17 instalada (ejecución `20261203_011200`): PASS. La producción se restauró sola y la partida base quedó sin cambios. Arriba, 0.36.16 (ejecución `20261202_170236`); abajo, 0.36.17. Mismas cámaras y mismo momento del bucle de lectura:
- **Izquierda, frente diagonal:** el codo derecho queda al costado del torso.
- **Centro, lado derecho del Sim:** el brazo baja por fuera del cuerpo hasta el codo.
- **Derecha, lado izquierdo del Sim:** antes el brazo desaparecía dentro del torso y el antebrazo parecía salir del pecho. Ahora el brazo baja desde el hombro por el costado hasta el codo, por fuera.

La carta sigue en la mano. El podio del niño y las escenas sentadas terminan bien. Los clips sentados no cambian respecto a 0.36.16.

## Límites
- El brazo izquierdo de `glasswareBlueGlass_drinkDN_breathe` (adulto, sentado) cuelga recto junto al asiento y roza la cadera del vestido (17 mm). Un brazo recto no se arregla girando el codo, así que no se tocó.
- Con complexiones muy anchas (Sims gordos o ropa muy voluminosa), el torso real puede ser más ancho que las mallas medidas.
- Falta un servicio completo con clientes NPC reales. Los clips de barra solo se verificaron fuera del juego.
