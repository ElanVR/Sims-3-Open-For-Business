# Orientación de los objetos comerciales — 0.21.5 candidata

## Causa y alcance

El conversor comercial usaba la rotación de −90° sobre X para los objetos. Las animaciones de los Sims y la caja registradora usan otra conversión, equivalente a añadir un giro de 180° sobre Y. Por eso las posiciones del modelo y las posiciones/facing de interacción no coincidían en ese sistema de coordenadas.

Se revisaron 126 modelos y variantes: Electrón-Ticket y sus props/pantallas, plataforma de coches, tres letreros y estados apagados, módulos de toldo, familias de expositores, contenedores, congeladores y secciones de los dos mostradores. Se incluyen los expositores originales identificados, no un objeto ficticio llamado Slim Line.

## Corrección

- Mallas y normales, tangentes, límites de render y proxy, rigs e inversas de bind usan el marco corregido.
- Los slots propios trasladan su posición al mismo marco; las rutas convierten además la dirección de TS2 (+Y) a la nativa de TS3 (+Z).
- Los seis RSLT de los mostradores ya eran nativos de TS3 y se conservan exactamente. La caja registradora, sus animaciones y el flujo de pago no se modifican.
- Los letreros giran conservando la profundidad de montaje que ya tenían respecto a la pared, tanto encendidos como apagados.
- Se corrigen 13 clips de objetos: máquina, boleto en la mano, boleto impreso, plataforma y puertas de congelador. Los clips de los Sims, Jazz, eventos y relojes de fase se conservan.
- Las posiciones de esos clips usan el formato nativo `VECTOR3_INDEXED` (regla `0x0103`), leído también en clips originales de TS3 y descrito en la [especificación CLIP de SimsWiki](https://modthesims.info/wiki.php?title=Sims_3%3A0x6B20C4F3). Así no se vuelve a cuantizar su altura o posición. El offset de mano compensa el cambio de base del boleto.
- Se corrigen los puntos de entrada del exportador para que los nuevos exports no vuelvan al marco anterior. El cambio de ejes se limita al contexto comercial y se restaura antes de exportar ropa.

Las texturas DDS, swatches, materiales MATD/MTST, UVs, pesos, índices de triángulos, catálogos e interfaces del paquete aprobado se conservan. El código del juego cambia solo la versión y el texto de bienvenida.

## Verificación y límites

La auditoría lee los recursos serializados mediante s3pi y s3py. Incluye 52,273 comprobaciones, 108,664 vértices y 1,080 materiales; conserva el contacto del boleto en 668 muestras y la altura del coche durante las 983 muestras de la vuelta completa. Cinco exports nuevos coinciden en 3,032 vértices con la corrección. Pasaron las 59 suites de regresión existentes, 56 comprobaciones de colección y 22 de retirada del mod.

Esto no equivale a una prueba dentro de TS3. Queda por comprobar visualmente la colocación desde Comprar/Construir y el contacto con cada modelo en la partida.

## Prueba en el juego

Después de reiniciar TS3 con la candidata:

1. Coloca Electrón-Ticket y comprueba el frente indicado por Comprar/Construir; abre el cobro y deja que un adulto y un niño impriman su boleto.
2. Retira y vuelve a colocar un producto en un expositor y un congelador; comprueba el lado de acceso y la puerta durante la recogida.
3. Coloca una caja sobre cada mostrador y comprueba el lado del cajero. La caja mantiene el comportamiento aprobado.
4. Coloca un coche sobre la plataforma y déjalo girar. Comprueba que se conserve su altura.
5. Revisa los toldos y los tres letreros, incluidos sus estados apagados, desde el lado exterior de la pared.

Si algo falla, usa **Ctrl+Mayús+C → `ofbcloth dump`** y recoge el diagnóstico de la carpeta de esta versión. Indica el nombre del objeto y si estaba colocado antes de instalar la candidata o se colocó después. No hace falta reiniciar una partida ni retirar todos los muebles para iniciar la prueba.

La instalación guarda una copia de la 0.21.4, exige que TS3 esté cerrado y verifica los hashes. No toca partidas ni cachés.
