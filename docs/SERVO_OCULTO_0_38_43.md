# Abren Negocios TS3 — 0.38.43: necesidades del Servo como un oculto nativo de TS3

Petición (14/12/2026): «independizar las necesidades del servo para que funcionen como las de un oculto de TS3 bajo
las mismas reglas que TS2. De manera que nada de lo que le pase pueda afectar el funcionamiento de estas».
Decisiones aprobadas: «Oculto nativo propio» y «Sumar la del oculto».

Base: el paquete exacto 0.38.42 (SHA256 `b03ab626…3a7a`). Solo cambia la DLL; el resto de recursos queda idéntico
byte a byte. Un único `.package`; ninguna DLL en Overrides.

## Antes

- El Servo era un Sim humano normal: el mod fijaba hambre, vejiga e higiene a tope y copiaba su energía (Power) en la
  barra de Energía nativa.
- Si algo quitaba una de esas necesidades (por ejemplo, convertirse en vampiro quita el hambre), el mod dejaba de
  controlar al Servo: sin gasto de energía, sin tareas, sin recarga.
- Con la energía baja, la autonomía nativa podía mandarlo a dormir (la Energía nativa significa sueño).

## Ahora

- Cada Servo lleva en su gestor de ocultos de TS3 una entrada propia «Servo», con el mismo mecanismo que el Plumbot.
  El juego la llama cada vez que reconstruye las necesidades del Sim (al crearlo, cargar, viajar, cambiar de edad o al
  ganar o perder otro oculto), así que es el propio motor el que vuelve a montar las necesidades del Servo.
- La entrada no marca al Sim como oculto: el resto del juego (CAS, oportunidades, la regla de un solo oculto) no la ve,
  y el Servo puede seguir convirtiéndose en vampiro, hada, etc.
- Necesidades del Servo (reglas de TS2, `ServoController 7F79182B`):
  - **Energía (Power):** usa la necesidad nativa de batería (la del Plumbot), con el valor que calcula el mod con las
    reglas de TS2. Las reacciones nativas de esa batería (apagado forzado, avisos) solo afectan a los Plumbot. La
    energía baja ya no hace dormir al Servo.
  - **Diversión y Social:** nativas (ningún oculto las quita).
  - **Entorno:** como antes, de la puntuación nativa del entorno.
  - Hambre, vejiga, higiene y la Energía nativa no son necesidades del Servo: quedan llenas y congeladas.
- **Servo que se convierte en oculto:** conserva sus cuatro necesidades y además funciona de forma nativa la necesidad
  propia del oculto (sed del vampiro, aura del hada, hidratación de la sirena, cerebro del alienígena…). El panel
  muestra esa fila junto a las del Servo. Un Servo vampiro gasta energía con la regla de TS2: 0 de noche, −3 bajo techo
  y −40 al sol cada 10 minutos (antes esa regla nunca llegaba a aplicarse).
- Si la entrada desaparece por cualquier motivo, el mod la vuelve a poner al minuto siguiente. Si un Sim tiene la
  entrada pero ya no es un Servo registrado, se le quita.
- Partidas existentes: los Servo ya creados reciben la entrada al cargar; su energía pasa de la barra de Energía a la
  de batería con el mismo valor.

## Retirada del mod

- La retirada desde el juego quita la entrada del Servo y su batería antes de convertirlo en Sim normal.
- Importante: la entrada queda guardada dentro del Sim. Si se quita el paquete sin usar la retirada del juego, la
  partida podría no cargar bien ese Sim.

## Validación

- Compilación, estructura (307 fuentes), catálogo de textos (0 literales fuera del catálogo) y batería de regresión
  (59 suites): correctas.
- Banco de pruebas en el juego (`servo_occult`, ejecución 20261214_081855): PASS, 9 comprobaciones, partida base sin
  cambios. Se crea un Servo real desde su pieza de taller y se comprueba:
  - Al arrancar: batería = Power del mod (100), Diversión y Social nativas, hambre/vejiga/higiene/Energía llenas y
    congeladas, sin marca de oculto nativo.
  - Power −60: la batería marca −60, la Energía sigue llena y el Servo no se va a dormir.
  - Reconstrucción completa de necesidades por el motor: la entrada las vuelve a montar y la Diversión conserva su valor
    (98,1 → 97,9). Antes de este arreglo volvía a 0.
  - Servo convertido en vampiro: sed nativa (bajando), sin hambre, el Servo conserva su estado; tick de energía de TS2
    al sol 50 → 10 (−40, el esperado).
  - Se quita el vampiro: vuelve el hambre congelada. Se quita la entrada a mano: el minuto siguiente la repone.
- Revisión cuadro a cuadro del vídeo: el panel muestra Energía, Diversión, Social y Entorno; con poca energía la barra
  va en rojo; el Servo vampiro añade la fila «Sed» con el marco morado nativo de vampiro. El primer banco mostró esa
  fila rotulada «Hambre» y sin marco: TS3 lee la primera entrada de ocultos para el panel y el vampiro quedaba detrás
  del Servo. Ahora la entrada del Servo vuelve siempre al final.

## Pendiente de validación nativa por el usuario

- Un Servo real en una partida: panel, recarga, tareas y avería con la nueva batería.
- Convertir un Servo en vampiro (u otro oculto) jugando y ver su panel.
