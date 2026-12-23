# Abren Negocios TS3 — 0.39.2

Paquete único completo: `Elanvr_OpenForBusiness_TS3.package`. Sustituye al 0.39.1 con el mismo nombre de archivo y sin DLL aparte en Overrides. Instálalo solo con el juego cerrado.

## Corregido

### Letreros luminosos y otras imágenes desaparecidas

Afectaba a los letreros (que desaparecían al salir del modo Comprar o se veían corruptos al encenderlos o apagarlos), las pantallas de la máquina de entradas, el trofeo del primer simoleón, las insignias y la barra de caja del panel.

- **Causa:** el cambio de nombre de la 0.39.0 tradujo todos los nombres que aparecían escritos completos. Pero el mod construye algunos nombres durante la partida a partir de una plantilla: los modelos «Commercial», las cabezas de insignia y de fidelidad, el arte de insignias TS2, el relleno de caja del panel y las filas de los bancos de trabajo. Esos recursos conservaban la clave del nombre antiguo y el código buscaba la del nuevo, así que no los encontraba.
- **Arreglo:** 485 nombres cambiados de clave en el paquete. Se actualizaron:
  - las instancias;
  - las referencias internas (listas TGI de los objetos y modelos);
  - las claves en texto de las interfaces;
  - las filas de texto;
  - el mapa de nombres.

### Primer simoleón

El trofeo ahora se puede arrastrar en modo Vivir (marca nativa `LiveDraggingEnabled`): se coloca en la pared desde el inventario y se vuelve a recoger.

### Masajista en solares sin dueño

La mesa de masaje solo creaba a la masajista NPC si el solar comunitario no tenía ningún negocio registrado. En cuanto había una caja, una estufa o un sillón de peluquería, el mod registraba un negocio comunitario y la mesa quedaba esperando a un empleado asignado que nunca llegaba. Ahora un negocio comunitario sin dueño también cuenta como solar comunitario para la masajista.

## Novedades

### Limpieza en negocios sin dueño

Cada negocio comunitario sin dueño que tenga personal tiene también un empleado de limpieza, con uniforme nativo de asistenta de TS3. Recoge las bolsas abandonadas y limpia lo que esté sucio. No aparece en un restaurante que todavía no tiene mesas ni menú.

### Mesero ocioso en la cocina

Reproduce el comportamiento original de TS2 (`NPC - Server - Idle`). Cuando no tiene mesas que atender, el mesero va a la cocina, junto a la estufa del restaurante, y espera allí de pie. A veces, como mucho una vez por hora de juego, se lava las manos en un fregadero que esté a menos de 5 m. En cuanto una mesa lo necesita, deja la espera y la atiende.

## Validación

- Compilación y batería de regresión: 59 suites.
- La comprobación del paquete confirma:
  - no queda ninguna clave antigua de esas familias;
  - todas las nuevas existen;
  - el trofeo tiene la marca de arrastre.
- Banco de pruebas en el juego (17/12/2026), revisado fotograma a fotograma:
  - letreros: los tres modelos (encendido y apagado) existen; se encienden, se apagan y se vuelven a encender; siguen colocados tras el modo Comprar (6 de 6); texturas correctas;
  - primer simoleón: se puede arrastrar en modo Vivir y pasa al inventario;
  - masajista NPC en un solar con negocio sin dueño (caja registradora): atiende y cobra; aparecen la cajera y el limpiador;
  - mesero libre: espera junto a la estufa y se lava las manos en el lavabo cercano; el servicio completo del grupo del jugador funciona.
- Pendiente de ver en tu partida: el brillo del neón de noche (de día no se aprecia en el vídeo).
