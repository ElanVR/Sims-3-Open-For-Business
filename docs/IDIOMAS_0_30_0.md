# Idiomas 0.30.0

## Uso

El mismo `Elanvr_OpenForBusiness_TS3.package` selecciona los textos según el idioma de Los Sims 3. No necesita paquetes de traducción separados, TS2 instalado ni conexión a Internet durante el juego.

Incluye inglés, español de España y México, portugués de Portugal y Brasil, francés, alemán, italiano, neerlandés, danés, sueco, noruego, finés, checo, húngaro, polaco, ruso, griego, japonés, coreano y chino tradicional. También contiene las tablas reservadas del motor para chino simplificado y tailandés: 23 tablas en total. Estas dos tablas adicionales no añaden al juego idiomas que su instalación no ofrezca.

## Textos y procedencia

El catálogo contiene 1021 mensajes: interacciones, empleados, gerentes, insignias, necesidades, negocios, ropa, peluquería, restaurante, toldos, diagnósticos visibles y objetos. Cada idioma tiene todas las entradas. Las claves originales de los 288 textos del catálogo y encabezados permanecen disponibles.

Se reutilizaron traducciones de recursos originales de TS2 cuando el significado y contexto coinciden. Las habilidades exclusivas de TS3 toman sus nombres del juego nativo. Los mensajes nuevos de la adaptación tienen traducciones propias revisadas por contexto; parte de esos borradores recibió asistencia de traducción automática y correcciones posteriores. No se presentan como traducciones oficiales ni como revisión de hablantes nativos. Los archivos de procedencia distinguen cada caso.

Los nombres de Sims, negocios y otros datos introducidos por el jugador se conservan. Las acciones internas, comandos, nombres de animación y claves de recetas tampoco dependen del idioma. El comando sigue siendo `ofbdebug on` / `ofbdebug off`, y la confirmación de retirada sigue usando `RETIRAR`.

## Integración

- `modules/shared/localization/OFBLocalization.cs` consulta las STBL nativas y formatea las frases completas, incluidos sus argumentos.
- `resources/localization/catalog.json` registra claves, contextos y parámetros. `locales/` contiene un JSON por idioma; `provenance.json` y `authored/` identifican las fuentes originales o la revisión de las traducciones nuevas.
- Los textos iniciales de 57 controles, repartidos entre 21 layouts, se sustituyen al cargar el menú. Se conservan las áreas, IDs, máscaras y recursos visuales.
- Los alfabetos ausentes de la fuente portada utilizan los estilos de fuente del juego. Esto incluye griego, chino, japonés, coreano y tailandés.
- Los movimientos nuevos del libro contable conservan plantilla y argumentos separados para mostrar el idioma actual. Se mantiene la descripción histórica y la lógica contable original; los movimientos antiguos sin metadatos conservan su texto cuando no hay una coincidencia exacta.
- La colección reconoce los títulos de los demás idiomas y renombra la misma colección nativa. Cambiar de idioma o cargar otra partida no debe crear otra copia. Se conservan sus IDs, productos, variantes y añadidos del usuario.

## Verificación y entrega

El gate exige compilación con las bibliotecas reales de TS3, las 59 suites existentes, comprobaciones de formato y cobertura de los 23 idiomas, pruebas del helper y fuentes, layouts originales, persistencia del libro contable y continuidad de la colección entre idiomas. Los controles negativos comprueban que los verificadores rechacen errores de hash, caché, formato y reconocimiento de colecciones.

El empaquetador compara cada recurso con la 0.29.5. Sustituye la DLL y las tablas STBL; los demás recursos deben conservar exactamente sus bytes. El instalador guarda el paquete anterior y la caché de scripts, requiere TS3 cerrado y no modifica partidas.

Estas pruebas no ejecutan el render nativo. Queda pendiente comprobar visualmente en TS3 el ajuste de textos largos, los glifos y el recorrido por los menús traducidos. El usuario realiza esa comprobación personalmente.

Los informes y el paquete se conservan en `D:/TS3_Modding_Build/OFB/localization_0_30_0/`.
