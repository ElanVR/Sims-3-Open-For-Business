# Identidad del catálogo — 0.32.0

La colección generada conserva su ID, sus objetos y los añadidos del jugador. Su icono anterior se reconoce como legado y se sustituye por el PNG proporcionado por el usuario con el exterior negro retirado. La migración comprueba la escritura leyendo de nuevo el registro nativo. Las colecciones personales con otro icono conservan su identidad y su tratamiento previo.

Comprar y Construir añaden una fila a la cuadrícula nativa del filtro: **Los Sims 3™ Abren Negocios**. La fila conserva el scroll, las casillas y los eventos originales. Es combinable con otras expansiones mediante la misma unión que utiliza TS3. El nombre completo reutiliza el subtítulo localizado existente de TS2 en los 23 idiomas del mod y añade la marca localizada de TS3; el prefijo de TS3 es una adaptación explícita.

## Investigación e integración

Se leyeron los métodos reales de `CatalogProductFilter`, su clase privada `Cell`, `BuyController`, `BuildController`, `CustomContentIcon`, `ItemGrid`, `UserToolUtils`, `IUserToolUtils` y `ResourceUtils`. Los layouts originales se extrajeron de `Game/Bin/UI/UI.package`; la evidencia queda en `D:/TS3_Modding_Build/OFB/catalog_identity_0_32_0/research`.

La lista de expansiones está cerrada por `ProductVersion` y `GameUtils.IsInstalled`. Los filtros por texto solo admiten `BuildBuyProduct`, por lo que no sirven para las colecciones que contienen `BuildBuyPreset`. Cambiar los grupos de los objetos para inventar una expansión rompería sus identidades y requisitos. Se conservan todos los TGIs y las dependencias de los productos, incluidos los de mascotas que requieren EP5.

La fila utiliza una celda nativa de versiones como candidato; el predicado previo consulta una lista generada de TGIs completos del mod. `CatalogToolProxy` reenvía los 65 métodos de `IUserToolUtils` y solo filtra diez consultas de listas cuando el primer consumidor directo es el controlador de Comprar o Construir con esta fila seleccionada. Las llamadas de mantenimiento de colecciones, exportación, juego y otros consumidores reciben los resultados originales. No se modifica `AppDomain`, ninguna DLL de EA ni el registro de expansiones instaladas.

El servicio anterior se conserva por composición. Al terminar se restaura únicamente si el campo sigue perteneciendo al proxy propio. Si un tercero lo ha envuelto, la instancia conservada queda en modo de paso directo mientras el componente está detenido. La selección del filtro es efímera y no introduce estado persistente nuevo.

Las listas nativas contienen handles con propiedad. La decisión completa precede a cualquier liberación; los handles de productos o pares de presets descartados se liberan una vez por referencia. Los wrappers usados solo para examinar esos handles tienen su finalizador suprimido, pues no adquieren su propiedad. Los handles conservados pasan al empaquetador nativo normal. Las consultas fuera del filtro activo devuelven la misma referencia de array original.

Ante una excepción ordinaria de metadatos o del matcher por reflexión, no se libera ninguna referencia y se devuelve el array original. En el siguiente tick se desmarca solo la fila propia, conservando las expansiones nativas elegidas. Si una liberación falla después de iniciar el proceso, se devuelve exclusivamente el subconjunto conservado, nunca el array original que podría incluir referencias ya consumidas. La referencia ambigua no se reintenta porque el fallo puede ocurrir después de su liberación; se continúa con las demás y se anota el incidente. Esto puede dejar pendiente la referencia cuya liberación no llegó a ocurrir, pero evita una doble liberación. ResetException se propaga y el guardia de reentrada se libera en finally.

## Distintivos e imagen

El icono se coloca dentro de los tres contenedores de tamaño de `CustomContentIcon`, usando las áreas originales de EP5: 24, 18 y 9 píxeles. Se conservan sus anclajes y la transparencia al ratón. Cada distintivo pertenece al producto de la casilla o al producto del preset, nunca a su título traducido. Al reciclar una casilla para otro objeto, se ocultan los controles propios y se restaura la lógica visual nativa de su nueva categoría. Al cerrar se liberan los controles propios.

No se reemplaza el icono global de contenido personalizado ni los de las expansiones oficiales. Los objetos ocultos siguen ocultos. No se añaden los módulos internos de toldos a Comprar.

La imagen original y el recorte están en `ui/catalog_collection/textures/source/`. Se utilizó la herramienta integrada `image_gen` con este encargo: retirar únicamente el fondo negro exterior, conservar el emblema y producir PNG transparente. Las reducciones son formatos de empaquetado del mismo recorte; no se modifica el archivo original del usuario. `assets_manifest.json` identifica diez recursos nuevos: siete PNG y tres LAYO privados.

## Verificación y límites

`tools/verify_catalog_identity_0320.py` ejecuta el controlador, el proxy y la membresía reales con límites nativos explícitos. Comprueba la interfaz completa, productos y recolores, unión de filtros, separación de Comprar/Construir, mantenimiento de colecciones, liberación de handles, reciclaje de casillas y diez ciclos adicionales de apertura y cierre. Seis controles negativos deben fallar al retirar la membresía, la unión, el límite de consultas, la liberación de handles, el fallback de consulta o la protección ante liberación parcial. Se ejecutan 125 comprobaciones, incluidas excepciones de metadatos y reflexión, fallos antes/después de liberar una referencia y propagación de ResetException. También verifica los 23 STBL y las áreas/tamaños contra el layout extraído del juego.

La compilación usa las DLL reales de TS3. Estas pruebas no ejecutan el render, las entradas del ratón, las pilas del motor de TS3 ni la serialización nativa. La revisión visual en el juego sigue pendiente. El paquete y la instalación se coordinan con la entrega conjunta de mascotas; este componente no instala una entrega independiente.
