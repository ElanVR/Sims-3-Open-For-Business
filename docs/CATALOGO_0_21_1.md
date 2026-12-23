# Abren Negocios — candidata 0.21.1

## Correcciones

- Nombres y descripciones de los 124 objetos visibles comprobados en las tablas de inglés y español ES/MX. Se corrigen los identificadores de idioma de los objetos nuevos y las cadenas que faltaban en algunos percheros anteriores.
- Anclajes físicos propios para las ranuras de los expositores y mostradores. Las matrices de cada hueso se comparan con las posiciones y orientaciones reales de sus RSLT. Los perfiles se identifican por la clave del producto.
- La colocación de mercancía compatible supera la intersección con el propio cuerpo del expositor y las restricciones heredadas del objeto donante. Se mantienen las comprobaciones de tamaño, ocupación, solapamiento y apilamiento.
- Los recortes de textura utilizan el canal alfa y su umbral original. Los cristales uniformes usan el material nativo de cristal. Las capas aditivas conservan su comportamiento aditivo.
- Variantes originales de color en el catálogo de los objetos comerciales, muebles y toldos de las versiones 0.20/0.21. Las opciones se guardan como presets nativos, con un compositor privado que conserva RGBA. Los materiales de luces encendidas/apagadas no se ofrecen como colores; los originales sin recolores conservan una sola variante.
- Las secciones rectas, superiores y esquinas de cada mostrador reciben las texturas de su acabado correspondiente, aun cuando los modelos originales tenían colores predeterminados diferentes.
- Se comparten las texturas de variantes idénticas, sin cambiar sus píxeles. La colección «Open For Business» actualiza sus referencias antiguas al primer preset y conserva las variantes añadidas por el jugador.

Se conservan los identificadores de los objetos. Los recursos de animación y las interacciones de compra, pago, ropa y restaurante no se modifican en esta corrección.

## Comprobación dentro del juego

Después de reiniciar TS3:

1. Revisa los nombres y descripciones de los objetos en el catálogo, y selecciona varios colores de un estante, un toldo y un mostrador.
2. Coloca decoración pequeña en diferentes niveles de un expositor; comprueba también Magisplay y un coche sobre la plataforma. Los objetos grandes necesitan una ranura de su tamaño y las posiciones solapadas no pueden ocuparse a la vez.
3. Revisa los bordes recortados de los toldos y los cristales de Decra-Chill/Magisplay. Comprueba que cambiar el color no cambie el encendido de los letreros.

Para guardar el detalle de las ranuras: **Ctrl+Mayús+C → `ofbcloth dump`**, cerrar la consola y dejar correr el juego unos segundos. Las líneas `DISPLAY` y `DISPLAY_SLOT` incluyen clave de producto, nombre localizado, ranuras que reconoce el motor, posiciones, capacidad y ocupación. Usa el recopilador de diagnóstico si algo sigue fallando.

## Alcance de las pruebas

Se compila con las bibliotecas reales de TS3. Las suites locales comprueban las rutas de negocio existentes, colocación, frescura y colección. La auditoría independiente lee los recursos nativos del paquete final y comprueba traducciones, presets, texturas, alfa y correspondencia RIG/RSLT. También compara byte a byte los bloques de geometría, pesos y límites con la 0.21.0.

Estas pruebas no ejecutan el renderizador ni la herramienta de colocación de TS3. La candidata requiere la comprobación visual del jugador; no se declara probada dentro del juego.
