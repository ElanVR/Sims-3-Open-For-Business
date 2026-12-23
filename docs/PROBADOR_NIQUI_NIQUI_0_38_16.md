# Abren Negocios TS3 0.38.16: ñiqui ñiqui en el probador, como en TS2

Paquete único que reemplaza al 0.38.15. Solo cambia la DLL; el resto de recursos es idéntico byte a byte. No va ninguna DLL en Overrides.

## Cómo funciona ahora (igual que en Los Sims 2: Abren Negocios)

### Desde el probador: «Hacer ñiqui ñiqui» / «Ir a por un bebé»
- Solo aparece cuando hay otro Sim **dentro del probador probándose ropa**. Con el probador vacío ya no sale nada; se quitó el selector de pareja.
- Tu Sim se cuela en el probador (animación de entrada a escondidas).
- **Decide el Sim que estaba dentro.** Usa la regla original 7F48AF7A:2007 con su social, su extroversión y su relación con el que entra:
  - con social > 15: acepta si LTR > 65, o STR > 85, o (extroversión > 800 y STR > 50);
  - si no: acepta si LTR > 70 o STR > 90.
- Si acepta: el probador se agita 6 veces y se aplican los efectos de motivos, el recuerdo, los celos y la reacción del público. Con «Ir a por un bebé», hay un 50 % de embarazo.
- Si no acepta: echa al que entró (animación de expulsión) y queda un recuerdo de rechazo.

### Desde el perchero: «Unirse a hacer ñiqui ñiqui» / «Unirse para ir a por un bebé»
- Es el «Ask To Join…» de TS2. Aparece en el **perchero del que salió la ropa** que se está probando el Sim de dentro.
- Tu Sim va hasta la puerta del probador y **decide él mismo** con la misma regla.
  - Si quiere, se cuela y hacen ñiqui ñiqui **sin preguntar** al de dentro.
  - Si no quiere, o el sitio ya está ocupado, hace un gesto de rechazo fuera (en desacuerdo, pensativo o cansado).
- En el probador ya no salen opciones de «Unirse…».

### Quién puede
- Adultos (joven adulto, adulto, anciano) humanos del mismo solar, que **no sean familia**. Familia es el parentesco de sangre o político de TS3, equivalente a los tipos familiares 1–8 de TS2.
- Ya no se exige la relación romántica de TS3, porque en TS2 la decisión la toma el otro Sim. Para «Ir a por un bebé» se aplican las comprobaciones de fertilidad de TS3: distinto sexo, la madre no anciana ni embarazada, y sitio en el hogar.
- Ninguna de estas opciones la usan los NPC por su cuenta (en TS2 «Unirse» tampoco es autónomo).

## Corrección de la 0.38.16 (tercer banco, revisando los cuadros del vídeo)
- Si el ocupante rechaza a quien pidió unirse desde el perchero, ese Sim reacciona en la entrada y después se aparta. El ocupante espera a que la entrada quede libre antes de salir. Antes salía atravesándolo.

## Correcciones de la 0.38.15 (segundo banco)
- Al elegir «Hacer ñiqui ñiqui» en el probador, el Sim camina primero a la entrada y solo entonces se une, como en TS2. Antes, si estaba lejos, la sincronización de la pareja caducaba y se cancelaba.
- Las agitaciones de la cortina se eligen al azar como en TS2, pero nunca repiten la que está sonando. El juego ignora la petición del estado que ya suena, así que esa agitación no terminaba nunca y la escena fallaba.

## Corrección de la 0.38.14 (encontrada con el banco del probador)
En la 0.38.13, la escena de pareja no esperaba a las fases que solo animan al segundo Sim o a la cortina:
- las 6 agitaciones duraban 0.3 segundos;
- el Sim que se colaba se ocultaba antes de terminar de entrar;
- su salida fallaba, así que se cancelaba el ñiqui ñiqui aceptado sin aplicar sus efectos.

Ahora esas fases esperan a sus propias marcas de final.

## Diferencias con TS2
- Familia: se usa la regla nativa de parentesco de TS3 en lugar de los tipos familiares de TS2.
- Al rechazar desde el perchero se guarda el recuerdo de rechazo, pero no se aplica el ajuste de relación de TS2.

## Pruebas
- Compilación, batería de 59 suites, catálogo de textos y contratos de masajes y limonada: PASS.
- Flujo del probador (`tests/run_clothing_booth_tests.py`): PASS con las comprobaciones nuevas de TS2:
  - nada con el probador vacío;
  - decide el de dentro;
  - unirse desde el perchero correcto, con decisión del que llega;
  - rechazo fuera;
  - sin nueva pregunta tras aceptar;
  - familia, niños y bebé del mismo sexo excluidos;
  - ventana abierta solo mientras se prueba ropa.
- Banco del juego `booth_romance` (OFB Test Bench): ver el resultado en el banco de la 0.38.16.
