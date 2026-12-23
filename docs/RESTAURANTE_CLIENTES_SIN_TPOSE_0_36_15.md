# Restaurante 0.36.15 — clientes sin pose en T al sentarse y sin muñecas retorcidas

## Qué se corrige
El usuario veía tres fallos en los clientes del restaurante:
- Pose en T al terminar de leer la carta sentado.
- Pose en T al terminar de beber agua.
- Brazos deformados en los clientes NPC al mirar la carta en el podio.

Se revisó el flujo completo del cliente, escena por escena:
1. Podio: `Browse`, adulto y niño.
2. Sentarse.
3. Carta sentado: `MenuRead`.
4. Vaso: `Glass`, sorbos 1–3, dejar el vaso.
5. Agua servida: `SeatedWater`.

Para revisarlo se usaron el log del usuario de 0.36.14, el banco de pruebas en el juego y los propios CLIP.

## 1. Pose en T después de la carta y del agua (DLL)
**Causa.** Al terminar, las escenas sentadas pedían su estado `Exit`, que está vacío. Después, `Dispose` reiniciaba el controlador. Ningún código devolvía al cliente al idle de su silla:
- El bucle de mesa (`SmallLoop`) elige la siguiente acción sin llamar a `LoopIdle`.
- En una silla de comedor, la conversación de grupo no reanima al Sim sentado.

En el log del usuario (0.36.14), el cliente 235 pasa 5,6 s sin animación entre `MENU_READ_END` (13:49:20,85) y el siguiente vaso (13:49:26,46), y 5,3 s después de dejar el vaso. En el banco, con la cámara de frente, se ve al Sim inmóvil en el último cuadro, sin respirar, durante los 6 s (ejecución `20261202_145021`).

**Comprobado y descartado.**
- Los 18 grafos de cliente (Browse, MenuRead, Glass, SeatedMenu y SeatedWater, en sus variantes de niño y de barra) referencian clips que existen. No hay un clip ausente que caiga en la pose de referencia.
- Las escenas no se interrumpen a mitad de clip: solo hay 2 `SEATED_GRACEFUL_END` en todo el log.

**Cambio.** `RestaurantAnimationBridge.Exit` hace con el Sim sentado lo mismo que ya hacía con el Sim de pie. Pone el `Exit` de la escena como origen de puente y llama a `SittingPosture.Idle()`, que es exactamente lo que ejecuta `Sim.LoopIdle` nativo. La máquina de estados de la silla consume ese origen y pasa al idle sentado mientras el controlador de la escena sigue vivo. La traza ahora dice `ANIM_HANDOFF_END; mode=seated_idle`.

Sin cambios:
- Con cancelación, o si el asiento no tiene objeto, se conserva la postura sin esperar (`posture_preserved`).
- El camino de pie y el del transporte (bandeja) no cambian.

## 2. Brazos deformados (CLIP)
**Causa.** Los CLIP convertidos de TS2 ponían todo el giro del antebrazo en `b__X_Hand__`, con la mano girada entre 65° y 122°, y dejaban en la pose de referencia los dos huesos auxiliares de giro de TS3:
- `b__X_Wrist__`: hijo del antebrazo, pesa la piel de la muñeca.
- `b__X_ShoulderTwist__`: hijo del brazo, pesa la piel del hombro.

El resultado es la muñeca «envuelta como un caramelo». Los clips nativos (`a2o/c2o_trashPile_carry`) mueven siempre esos dos huesos con una fracción fija del giro:
- Muñeca = +0,5 × giro de la mano. Por ejemplo, mano 17° → muñeca 8°.
- Hombro = −0,5 × giro del brazo. Por ejemplo, brazo 34° → hombro −16°.

**Cambio.** `tools/twist_helpers_03615.py` reconstruye cuadro a cuadro los dos auxiliares con esa regla y desenvuelve el giro en el tiempo para que nunca dé la vuelta. Se aplica a los 38 CLIP corporales de cliente:
- Podio: begin, loop y end, adulto y niño.
- Carta: pullout, loop y putawayReversed, en mesa y barra, adulto y niño.
- Vaso: start, breathe, loop01, loop02 y stop, en mesa y barra, adulto y niño.

Sin cambios: el resto de pistas, eventos, actor y número de cuadros (se comprueba en cada clip).

| Clip (ejemplo) | Mano | Muñeca antes → ahora | Hombro antes → ahora |
|---|---|---|---|
| podio, loop, adulto | D 65°, I 45–52° | 0° → 33° / 23–26° | 0° → −15° / 15° |
| vaso, loop02, adulto | D hasta 115° | 0° → 58° | 0° → −14° |
| carta, loop, niño | D 122°, I −94° | 0° → 61° / −47° | 0° → −9° / 8° |

## Paquete
- Base: 0.36.14 (`6df9ec11…`).
- Cambian la DLL (0.36.15.0: `RestaurantAnimationBridge.cs`, `Bootstrap.cs`) y los 38 CLIP, con las mismas instancias.
- Los otros 8136 recursos quedan idénticos byte a byte.
- Un único `.package`, sin DLL en Overrides.
- Gate: `compile.py` + 59 suites PASS. La suite del puente añade 4 comprobaciones del caso sentado.
- SHA-256: `728cc433ab6012beb75bce5a9a5effb7aad14650f6a4f7495b6c47443b4c7ecf`.

## Banco de pruebas en el juego
![antes y después](../previews/clientes_tpose_brazos_03615.png)

**Arriba** (franja oscura): 0.36.14 con la salida sentada antigua (ejecución `20261202_145021`). **Centro** (franja verde): 0.36.15 (ejecución `20261202_150205`). Cada fila son los 3 s posteriores a la carta, uno cada 0,6 s, con cámara de frente a la mesa.
- **Antes:** la clienta queda inmóvil en el último cuadro, sin respirar.
- **Ahora:** suelta la carta y pasa al idle sentado nativo, con las manos en el regazo y la cabeza moviéndose.

**Abajo:** muñeca derecha en el podio leyendo la carta. Las dos imágenes de la fila superior son 0.36.14 (ejecución `20261202_142757`) y las dos de la inferior son 0.36.15, en el mismo momento del clip. La unión de la mano con la manga ya no se estrecha ni se retuerce.

Escenarios `podium,seated` del banco, con el paquete 0.36.15 instalado:
- **Resultado:** PASS.
- **Podio:** adulto y niño completan `Begin`, `Read` ×2 y `End`, y vuelven de pie (`mode=standing`).
- **Salidas sentadas:** la carta, los 3 sorbos con dejar el vaso y el agua servida terminan con `ANIM_HANDOFF_END; mode=seated_idle`, sin bloqueos.
- **Huecos sin `LoopIdle`:** tras la carta, el vaso y el agua se esperan 5 s sin conversación, como en el bucle real. En los tres casos el Sim está en el idle de la silla desde el cuadro siguiente al fin de la escena.
- **Segundo comensal:** la escena simultánea del otro comensal también termina bien.
- **Producción restaurada:** al terminar el banco, el paquete instalado vuelve a ser 0.36.15.

## Límites
- En el banco, el hueco sin animación se vio como pose congelada, no como pose en T. La pose en T la observó el usuario en el juego real. La causa se deduce del log (los mismos huecos sin animación) y del código nativo; falta confirmarlo con un servicio completo con clientes NPC reales.
- `putawayReversed_bar` empieza con los brazos 20° más abiertos que el final de `loop_bar`; la transición del grafo lo mezcla. No se tocó.
