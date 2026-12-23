# Abren Negocios TS3 — 0.38.44: trucos y tooltips nativos en las necesidades del Servo

Petición (14/12/2026), tras la 0.38.43: que Energía y Entorno respondan a los trucos de `testingcheatsenabled true`
como las necesidades nativas, y que tengan el mismo tooltip explicativo que las demás. Respuesta del usuario: «Si,
aplicalo todo, solo recuerda aplicar el estilo nativo de las tooltips de las necesidades».

Base: el paquete exacto 0.38.43 (SHA256 `c37cdc61…e260`). Cambian la DLL y las 23 tablas de texto principales (+2
textos cada una); el resto de recursos queda idéntico byte a byte. Un único `.package`; ninguna DLL en Overrides.

## Cambios

- **Arrastrar la barra (testingcheats):** arrastrar la barra de Energía del Servo cambia su energía real (de −100 a
  100), igual que se arrastra una necesidad nativa. Entorno no se arrastra: como en TS2, es el valor de la habitación y
  se recalcula cada minuto. Antes, el arrastre escribía en la Energía o la Higiene nativas (fijas en el Servo) y no
  cambiaba nada.
- **Buzón, «Hacer felices a todos»:** también llena la Energía de los Servo del hogar. El truco nativo solo sube las
  necesidades que no están congeladas, así que no se puede detectar desde fuera. Mientras el mod está activo, la
  entrada del buzón es un envoltorio con el mismo nombre y la misma condición que ejecuta el truco nativo sin cambios y
  después llena la Energía de los Servo. Al detener el mod (salir, cambiar de mundo o retirarlo) se repone la entrada
  original; si TS3 no dejara sustituirla, el truco nativo seguiría tal cual.
- **Buzón, «Necesidades estáticas»:** mientras está activo, la Energía del Servo se mantiene llena, igual que TS3
  mantiene llenas las necesidades nativas de los Sims controlables.
- **Tooltips:** Energía y Entorno usan el tooltip nativo de las necesidades (la misma plantilla «MotivesTooltip» de
  TS3, con su fuente y su posición): nombre, descripción y las dos imágenes de ejemplo.
  - Energía: «La batería del Servo. Se va descargando con el tiempo; cuando está muy baja, el Servo va a recargarse. Si
    se agota del todo, se apaga y alguien tiene que volver a encenderlo.» Imágenes: las nativas de la batería del Plumbot (si no
    está Hacia el Futuro, las de Energía nativas).
  - Entorno: «Lo agradable que es el lugar donde está el Servo. Sube con una buena decoración y baja con la
    suciedad.» Imágenes: las de los estados de ánimo nativos «Bien decorado» y «Entorno sucio».
  - Textos en los 23 idiomas del juego. TS2 no tenía descripciones de necesidades, así que son textos nuevos; en los
    idiomas de alfabeto latino se mantiene el nombre «Servo» de TS2 y en el resto se dice «robot».

## Validación

- Compilación, estructura (307 fuentes), catálogo de textos (0 literales fuera del catálogo) y batería de regresión
  (59 suites): correctas.
- Banco en el juego (`servo_occult`, ejecución 20261214_094058): PASS, 15 comprobaciones, partida base sin cambios.
  Además de lo de la 0.38.43:
  - Tooltips: los de Energía y Entorno salen con la plantilla nativa, junto a los nativos de Social y Diversión.
  - El arrastre: la fila de Energía tiene el gancho de arrastre y ya no lleva la etiqueta de necesidad nativa; el valor
    fijado (−25) llega a la batería.
  - Subir una sola necesidad (hambre) no llena la Energía (−40 → −41 por la descarga normal).
  - «Hacer felices a todos» desde el buzón: corre el truco nativo (Diversión 20 → 99,9) y la Energía pasa de −40 a 100.
  - «Necesidades estáticas»: la Energía se mantiene en 100.
- Revisión cuadro a cuadro: los cuatro tooltips tienen el mismo marco, fuente y tamaño. Energía muestra el cargador y
  el ordenador del Plumbot; Entorno, cuadro y escultura y el cubo de basura. Un primer intento dejaba vacío uno de los
  dos recuadros de imagen de Entorno; corregido.
- Descartado durante el desarrollo: detectar «Hacer felices a todos» por las necesidades fijas del Servo. TS3 ignora
  cualquier valor escrito en una necesidad congelada, y convertirse en vampiro las cambiaba igual que el truco (el banco
  lo detectó).

## Pendiente de validación nativa por el usuario

- Arrastrar la barra de Energía con el ratón (el banco no puede mover el ratón; comprueba que el gancho está puesto y
  que el valor arrastrado llega a la batería).
