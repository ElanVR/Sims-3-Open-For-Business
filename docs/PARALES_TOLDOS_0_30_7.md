# Parales de toldos 0.30.7

La captura 0.30.6 muestra apoyos separados de la cubierta. La UI corregida queda
idéntica. El constructor colocaba los apoyos independientes en los vértices de
la cuadrícula; los bordes reales de estos modelos están retranqueados o curvados.

## Medición y corrección

Se leen los GMDC y CRES originales de los trece estilos. HCapPole determina la
separación lateral de sus apoyos; el remate HCap tiene otra geometría, por lo que
se mide su viga a la altura de la punta del Pole correspondiente. La casilla
Isolated aplica el mismo estiramiento/reflejo que su cubierta existente. Para
QCap y HCorner se mide la sección de la viga diagonal a esa altura. Las posiciones
se precalculan, sin leer archivos ni calcular intersecciones dentro del juego.

Los puntos giran con la pieza, respetan paredes y vecinos, y se conservan las
piezas que ya incorporan sus parales: HCapPole, HT, QT, HCross y QCross. No se
reexportan mallas, materiales, rigs ni texturas. Las posiciones nuevas son una
inferencia geométrica contrastada con los modelos originales; no una extracción
del algoritmo C++ de colocación de TS2.

`ToolSupportVersion` permite reconocer toldos anteriores. Recover solicita una
revisión; al entrar en Construir o abrir la herramienta se reemplazan sus piezas
por etapas, sin cambiar casillas, estilo ni saldo. Un fallo restaura los objetos
anteriores. La siguiente revisión es idempotente. Las partidas no se modifican
externamente; la reparación ocurre en el juego y se guarda con la partida normal.

## Verificación

- 941 comprobaciones de colocación, paredes, reparación gratuita, idempotencia
  y rollback usando el constructor de producción.
- 4675 comprobaciones existentes de toldos.
- Las posiciones emitidas por el constructor se contrastan con un lector
  independiente de MODL y MLOD actuales: 286 contactos en los trece estilos.
  La punta de cada paral queda dentro del margen de su geometría de apoyo.
- El constructor exacto 0.30.6 reproduce apoyos separados en todos los estilos;
  se conserva su exportación de posiciones y su fallo de recuperación.
- Compilación con DLL reales y las 59 suites generales. El paquete solo cambia
  S3SA: 4165 recursos quedan idénticos, incluidos todos los layouts y 23 STBL.

Las fronteras de ejecución no ejecutan el renderer C++ de TS3. Queda pendiente
la prueba visual del usuario en toldos aislados, rectangulares, junto a paredes,
extendidos y recortados. No se afirma igualdad visual 1:1 por las pruebas locales.

Etapa: `D:/TS3_Modding_Build/OFB/awning_supports_0_30_7`. Conserva la captura,
paquete y fuentes 0.30.6, perfiles, exportaciones y lectura independiente.
