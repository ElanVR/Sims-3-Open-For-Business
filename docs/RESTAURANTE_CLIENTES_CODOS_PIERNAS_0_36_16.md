# Restaurante 0.36.16 — codos de los clientes y piernas al leer la carta sentados

## Qué se corrige
Con 0.36.15 el usuario seguía viendo dos fallos en los clientes:
- Codos rotos o pellizcados al mirar la carta de pie en el podio.
- Piernas que bajan atravesando el frente de la silla al leer la carta sentado.

Se midieron cuadro a cuadro los 38 CLIP corporales de cliente y se compararon con clips nativos de TS3 (FullBuild):
- `a/c_chairDining_idle_*`.
- `a2o/c2o_glassBar_drink_chairDining_x`.
- `a/c_barStool_idle_breathe_x`.
- Los brazos de `trashPile_carry`.

## 1. Codos (los 38 CLIP)
**Causa.** En TS3 el antebrazo (`b__X_Forearm__`) solo se dobla como una bisagra: su rotación local es la de referencia × un giro sobre su eje X local. En los clips nativos la desviación fuera de esa bisagra es de 0°. Los CLIP convertidos de TS2 giraban el antebrazo fuera de la bisagra:
- Podio: 43–66°.
- Vaso: hasta 83°.
- Vaso del niño en la barra: hasta 112°.

La piel del codo está pesada para una bisagra, así que se pliega y se pellizca (la captura del usuario en el podio).

**Cambio.** `tools/fix_customer_limbs_03616.py` vuelve a resolver cada cuadro de cada brazo como bisagra pura:
1. El brazo rota sobre su propio eje para orientar el plano del codo.
2. El antebrazo = referencia × Rx(φ).
3. La mano se reexpresa para conservar su orientación en el mundo.

Se conservan la posición de la muñeca y del codo (≤ 0,5 mm) y la orientación de la mano (≤ 0,1°), así que la carta y el vaso siguen en la misma mano y en el mismo sitio. Después se vuelven a aplicar los auxiliares de giro de 0.36.15 (muñeca +0,5, hombro −0,5).

Resultado: desviación fuera de la bisagra de 0° en los 38 clips, como en los nativos. El codo se dobla 35–104° en el podio, dentro del rango nativo.

## 2. Piernas al leer la carta sentado (mesa)
**Causa.** Los tres clips de carta en mesa (`restaurantMenu_pullout_x`, `loop_x` y `putawayReversed_x`, adulto y niño) tenían los muslos inclinados −39/−46° hacia abajo y la rodilla a 0,29 m del suelo, con las piernas por delante del asiento. La silla de comedor nativa tiene el muslo a −7° (casi horizontal), la rodilla doblada a 90° y a 0,53 m.

**Cambio.** Las piernas (muslo, pantorrilla, pie y dedos) se copian del clip del vaso sentado del mismo Sim (`glasswareBlueGlass_drinkDN_start_x`), que ya estaba bien sentado. Así la carta y el vaso tienen la misma pose de piernas y no hay salto entre ellos.

| Clip | Antes | Ahora | Nativo (silla de comedor) |
|---|---|---|---|
| carta, mesa, adulto | muslo −39°, rodilla a 0,29 m | muslo −10°, rodilla 74° a 0,51 m | muslo −7°, rodilla 90° a 0,53 m |
| carta, mesa, niño | muslo −46° | muslo −7°, rodilla 84° | — |

## 3. Otros dos clips rotos encontrados al revisar
- **`a_restaurantMenu_putawayReversed_bar_x`** (adulto, guardar la carta en la barra): tenía los brazos rectos (codo a 6°) y saltaba 334 mm desde el final del bucle. Ahora es el reverso exacto de `pullout_bar`: empalma con el bucle (1 mm) y termina en la pose inicial.
- **`c_glasswareBlueGlass_drinkDN_*_bar_x`** (niño bebiendo en la barra, 5 clips): era una conversión rota, con la pelvis en reposo, las piernas en la pose de referencia (muslo −88°) y la mano girada 155°. Ahora se construye a partir del vaso del niño en mesa, a la altura del taburete y con las piernas de la carta del niño en barra: muslo −13/−16°, rodilla 88°, mano 44–63°. Empalmes entre clips ≤ 1,4 mm (antes, 126 mm).

Sin cambios en ningún clip: eventos, actor, número de cuadros e instancias (se comprueba en cada uno).

## Paquete
- Base: 0.36.15 exacta (`728cc433…`).
- Cambian la DLL (solo la versión: 0.36.16.0) y los 38 CLIP de cliente, con las mismas instancias.
- Los otros 8136 recursos quedan idénticos byte a byte.
- Un único `.package`, sin DLL en Overrides.
- Gate: `compile.py` + 59 suites PASS.
- SHA-256: `742197f55a696d3a16e1e7aa5ebc8f8abf9e3136c27fb0d5d160795ed32e08b5`.

## Banco de pruebas en el juego
![antes y después](../previews/clientes_codos_piernas_03616.png)

- **Arriba** (franja oscura): carta en el podio con la cámara frontal de siempre. Izquierda, 0.36.15 (ejecución `20261202_150205`); derecha, 0.36.16 (ejecución `20261202_163729`), en el mismo momento del bucle. El antebrazo ya no se ensancha ni se retuerce junto a la manga.
- **Centro**: 0.36.16 en el podio, con vistas laterales nuevas de cada codo durante el bucle de lectura (ejecución `20261202_170236`). Los dos codos se doblan limpios, sin pliegue ni pellizco. Desde delante, el codo queda oculto detrás del torso.
- **Abajo**: 0.36.16 sentado, con vista lateral nueva durante la carta (ejecución `20261202_164629`). Los muslos quedan apoyados en el asiento y las rodillas dobladas sobre el borde: la misma pose que el idle nativo de la silla (tercera imagen, después de la carta).

Escenarios `podium,seated` del banco con 0.36.16 instalada: PASS en las tres ejecuciones.
- **Podio:** adulto y niño completan `Begin`, `Read` y `End`, y vuelven de pie.
- **Sentado:** la carta, los 3 sorbos con dejar el vaso y el agua servida terminan en el idle de la silla (`mode=seated_idle`).
- **Producción restaurada:** en la ejecución `20261202_170236` la copia de restauración del banco falló por un error de E/S del disco (WinError 1117). El paquete 0.36.16 se restauró a mano desde la copia del release, verificando el SHA, y la limpieza se terminó a mano: scriptCache del laboratorio apartado, partida de prueba borrada, `ACTIVE_RUN.json` cerrado. Las otras dos ejecuciones restauraron solas.

## Límites
- El banco no tiene barra: los clips de barra (carta y vaso, adulto y niño) se verificaron fuera del juego (bisagra, piernas a la altura del taburete, empalmes), no en el juego.
- La mano izquierda sujeta la carta del podio con unos 105° de giro respecto al antebrazo, más que el máximo de los clips nativos medidos (~73°). Lo reparte el auxiliar de muñeca de 0.36.15. Cambiarlo movería la carta, así que no se tocó.
- Falta un servicio completo con clientes NPC reales.
