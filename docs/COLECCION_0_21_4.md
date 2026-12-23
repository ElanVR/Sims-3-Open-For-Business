# Open For Business — candidata 0.21.4

## Colección única

La búsqueda anterior usaba un lector hexadecimal que rechazaba el prefijo `0x` de los identificadores nativos de TS3. Por eso no reconocía la colección existente y creaba otra al iniciar una nueva sesión de juego.

La búsqueda ahora interpreta los identificadores e iconos en el formato que usa el juego. Consulta la lista global de colecciones y reutiliza la existente aunque la partida cargada no tenga guardado su identificador. Si la lista todavía no está disponible o contiene una fila de Open For Business que no se puede interpretar, espera; no crea otra colección.

## Copias anteriores

Al entrar en Comprar/Construir, el mod consolida las copias completas que coincidan en nombre, icono y catálogo del mod. Conserva las variantes de producto, confirma su presencia en la colección de destino mediante la API nativa y después elimina la copia redundante. Las colecciones con objetos ajenos al mod, otro icono o una selección personalizada parcial se conservan.

La carpeta `Collections_before_0.21.4` contiene copias de seguridad de las colecciones Open For Business encontradas y del orden original. El instalador conserva además una copia del paquete 0.21.3. No se modifican partidas ni se borran cachés.

## Comprobación

- Compilación contra las bibliotecas de TS3.
- 56 comprobaciones del código de producción: recargas, identificadores nativos, independencia de la partida, catálogo tardío, consolidación, fallo de escritura y preservación de colecciones personalizadas; también cubren las reglas existentes de expositores.
- 22 comprobaciones del flujo de retirada del mod.
- Lectura completa del paquete final: solo cambia el recurso de código. Todos los objetos, materiales, texturas, UI y animaciones conservan los bytes de la 0.21.3.

No se ejecutó TS3 automáticamente. Tras cargar la partida, entra una vez en Comprar/Construir. La consolidación se realiza ahí; al volver a cargar debe seguir apareciendo una sola colección automática.

Diagnóstico: las trazas `OFB_COLLECTION` y `OFB_COLLECTION_MERGE` indican la colección reutilizada y las copias consolidadas. Puedes recoger los registros con los archivos de diagnóstico de esta carpeta.
