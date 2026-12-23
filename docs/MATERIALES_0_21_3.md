# Open For Business — candidata 0.21.3

## Correcciones de objetos

- Coordenadas UV de los materiales ajustadas a la escala real de cada malla. Se eliminaron las escalas heredadas de los objetos donantes.
- Recortes de textura y cristal: TS3 recibe el umbral alfa en su escala nativa y el mapa de opacidad que requiere su shader.
- Restaurada la opacidad original de los cristales de Food Shrine / Food Temple y del efecto de la plataforma para coches. El cambio conserva los bloques RGB de todos los mipmaps.
- Acabados de los swatches: mapas especulares RGB obtenidos de los materiales originales, con una receta de texturas propia por objeto. Se conservaron los 418 estilos y sus identificadores de selección.
- Se conservaron la geometría, los UV originales, los rigs, las animaciones, los slots y los anclajes.

La lógica de tiendas, restaurantes, ropa y Electrón-Ticket coincide con la 0.21.2. Los únicos cambios de código del juego son los números de versión del diagnóstico.

## Qué se ha comprobado

El paquete se vuelve a leer con un lector independiente: 332 recursos de modelos, sus materiales, dependencias y estilos. Las 59 suites de regresión locales se ejecutaron de nuevo. Los informes de esta carpeta detallan las comprobaciones.

También se generó una vista externa de seis objetos y sus colores con las mallas y texturas reales. Su iluminación es aproximada; no es una captura de TS3 ni confirma el resultado de su renderizador. Esta candidata necesita la comprobación visual dentro del juego.

## Prueba breve en TS3

1. Coloca un Food Shrine / Food Temple, un Decra-Chill, un Just Shelves y un Stock Stack Cube en un solar de prueba.
2. Comprueba que se vean las repisas a través del cristal y que las piezas sólidas permanezcan opacas.
3. Cambia varios swatches. En los objetos que ya estaban colocados, vuelve a seleccionar el color para aplicar la nueva receta de acabado.
4. Si ves un fallo, adjunta una captura indicando el objeto y el color. Para los registros del mod puedes usar `ofbcloth dump` o el recopilador de diagnóstico incluido.

## Alcance del acabado

Los colores, la opacidad y los coeficientes especulares RGB proceden de los materiales originales. El exponente del brillo sigue siendo el del material base: en TS3 es un parámetro uniforme del shader y no puede trasladarse al canal alfa de una textura. Las variantes originales que cambian ese exponente se enumeran en `specular_assets.json`; no se presentan como una equivalencia visual exacta entre los dos motores.

El instalador verifica el paquete anterior, conserva una copia de seguridad y requiere que TS3 esté cerrado. No modifica partidas ni elimina cachés.
