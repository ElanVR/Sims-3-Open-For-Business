# Abren Negocios TS3 0.38.12: animaciones de percheros y probadores sin temblor

Lo pediste el 8/12/2026: «podrías revisar las animaciones de los percheros y de los vestidores? Siento que se ven algo saltarinas como se veían las del restaurante».

## Causa

Los clips de ropa se exportaron con el mismo exportador antiguo que tenía el restaurante. Ese exportador resolvía la IK fotograma a fotograma, por separado.

El resultado es que el tirón entre fotogramas (*jerk*) es de 2 a 6 veces el del ANIM original de TS2. Por ejemplo, en «entrar al probador» pasa de 25 mm (TS2) a 114 mm.

## Arreglo

Los clips se reconvierten desde los ANIM originales de TS2 con el mismo conversor que arregló el restaurante en 0.36.7 (`tools/reconvert_restaurant_scenes_0367.py`). La herramienta es `tools/reconvert_clothing_clips_03812.py`.

- **Se mantiene igual:** la instancia de cada clip, su tabla de eventos (byte a byte), el actor y el número de fotogramas.
  - Los grafos, las cortinas, los props y el evento de cambio de ropa no cambian.
- **Raíz alineada con el clip anterior:**
  - El exportador antiguo anclaba entrar y salir del probador en el punto de partida, a 1,49 m del objeto, y la salida estaba girada 180°.
  - Por eso se aplica un giro y un desplazamiento rígidos, ajustados sobre la pelvis, los pies y la cabeza.
- **Criterio para adoptar un clip:** el *jerk* tiene que bajar al menos un 20 % y el deslizamiento del pie apoyado no puede empeorar más de 1 cm respecto a TS2.

| Clip (ejemplos) | jerk p95 antes → ahora (TS2) | pie apoyado antes → ahora |
|---|---|---|
| Probador: entrar (adulto) | 113,7 → 27,0 mm (25,3) | 1,8 → 2,5 cm |
| Probador: salir (adulto) | 122,0 → 23,9 mm (22,5) | 11,3 → 3,8 cm |
| Probador: expulsado | 170,9 → 56,3 mm (56,2) | 34,4 → 21,0 cm |
| Probador: colarse | 68,1 → 24,0 mm (22,8) | 42,7 → 27,5 cm |
| Perchero: compararse | 49,3 → 11,6 mm (11,8) | 16,0 → 14,3 cm |
| Perchero: mover ropa a la derecha | 53,6 → 20,8 mm (21,1) | 8,7 → 7,3 cm |
| Perchero: coger ropa | 32,2 → 11,1 mm (11,4) | 9,2 → 4,7 cm |
| Taburete del niño: subir | 108,3 → 24,6 mm (24,5) | 13,6 → 1,6 cm |
| Taburete del niño: bajar | 146,5 → 21,5 mm (21,0) | 24,0 → 1,5 cm |

En total se reemplazan 29 de los 32 clips. Se conservan tal cual tres:

- el cambio de ropa de adulto y de niño, porque ocurre dentro del probador cerrado y el original de TS2 es un giro rápido;
- la respiración del niño en el perchero, porque no había mejora medible.

El DLL y todos los demás recursos quedan idénticos byte a byte respecto a 0.38.11.

## Pendiente

Falta validar en el juego cómo se mezclan los clips con el perchero y el probador. El informe completo está en `D:/TS3_Modding_Build/OFB/clothing_motion_0_38_12/report.json`.

## Comprobación visual (8/12/2026)

- **Renders fuera del juego** (`tools/preview_clothing_motion_03812.py`, en `previews/` de la release): 11 clips, versión antigua frente a nueva, con el cuerpo de TS3.
  - Las poses coinciden con las del clip anterior y desaparecen los picos de velocidad (las sacudidas).
  - El taburete del niño tenía un agachado al bajar que no está en TS2; el clip nuevo lo corrige.
- **Comparación con TS2:** manos y pies quedan a 0,3–1,2 cm como máximo del original. Antes llegaban a 11–29 cm.
- **Banco de pruebas** `D:/TS3_Modding_Diagnostics/test_bench/20261208_212446` (tienda de ropa, 1/1 PASS):
  - 3 clientes ojean los percheros y se prueban ropa.
  - Una niña sale del probador, espera y vuelve a entrar sin saltos ni teletransporte, alineada con la puerta (`ropa_animaciones_0_38_12_probador.jpg`).
  - Un niño ojea subido al taburete.
  - Los fotogramas se revisaron a 6–10 fps.
