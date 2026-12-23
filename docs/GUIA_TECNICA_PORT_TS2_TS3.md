# Guía técnica: port de objetos y animaciones de TS2 a TS3

**Proyecto:** Abren Negocios para TS3  
**Revisión:** 15 de octubre de 2026 · referencia de código: candidata 0.17.0  
**Alcance:** procedimiento real del proyecto, su investigación y sus comprobaciones.

Este documento describe cómo se convierten animaciones de Sims y de objetos, mallas, rigs, texturas, materiales y anclajes; cómo se coordinan en TS3; y cómo se verifica el resultado. La evidencia principal es el código y los recursos locales. Las referencias públicas complementan esa evidencia.

Se distinguen tres estados:

- **Implementado:** existe en los conversores o en el script actual.
- **Comprobado localmente:** hay lectura de recursos, cálculos o pruebas administradas que lo verifican.
- **Validado en TS3:** requiere observar la versión y el caso concretos dentro del juego. No se deduce de una compilación ni de un contador de pruebas.

La tienda tiene confirmaciones del usuario en el historial. La candidata de restaurante 0.17.0 conserva `runtime_pass=false` e `in_game_tested=false`. Una confirmación de la caja no valida automáticamente una nueva escena del restaurante.

## Índice

1. [Mapa general y formatos](#1-mapa-general-y-formatos)
2. [Investigación y extracción selectiva](#2-investigación-y-extracción-selectiva)
3. [Ejes, escala y referencias espaciales](#3-ejes-escala-y-referencias-espaciales)
4. [Port de mallas, rigs y skinning](#4-port-de-mallas-rigs-y-skinning)
5. [Texturas y materiales](#5-texturas-y-materiales)
6. [Slots, colocación y objetos de pared](#6-slots-colocación-y-objetos-de-pared)
7. [Animaciones de Sims](#7-animaciones-de-sims)
8. [Animaciones de objetos y accesorios](#8-animaciones-de-objetos-y-accesorios)
9. [Exportación a CLIP y JAZZ](#9-exportación-a-clip-y-jazz)
10. [Sincronización de los participantes](#10-sincronización-de-los-participantes)
11. [Bolsas, bandejas y posturas de transporte](#11-bolsas-bandejas-y-posturas-de-transporte)
12. [Eventos, lógica, cancelación y persistencia](#12-eventos-lógica-cancelación-y-persistencia)
13. [Casos reales y errores aprendidos](#13-casos-reales-y-errores-aprendidos)
14. [Validación y empaquetado](#14-validación-y-empaquetado)
15. [Receta para un port nuevo](#15-receta-para-un-port-nuevo)
16. [Herramientas, fuentes y límites](#16-herramientas-fuentes-y-límites)

## 1. Mapa general y formatos

El proceso tiene tres ramas que deben coincidir en nombres, posiciones, tiempos y propiedad de los recursos.

```mermaid
flowchart TD
    A["Recursos originales y lógica TS2"] --> B["Extracción selectiva y manifiesto"]
    B --> C["GMDC + CRES + TXMT/TXTR"]
    B --> D["ANIM + objetivos IK + eventos"]
    B --> E["BHAV/BCON + interacciones nativas TS3"]
    C --> F["Mallas, rig, materiales y slots TS3"]
    D --> G["Retarget y CLIP de cada actor"]
    F --> H["JAZZ y enlaces entre actores"]
    G --> H
    E --> I["Interacción y recibo persistente"]
    H --> I
    I --> J["Auditorías, package y prueba real"]
```

### Equivalencias utilizadas

| Recurso de origen | Función | Resultado o adaptación en TS3 |
|---|---|---|
| DBPF `.package` | Contenedor e índice de recursos | Otro DBPF con identidades privadas |
| GMDC | Geometría, índices, UV, pesos y datos de deformación | MODL/MLOD y sus bloques de geometría/skin |
| CRES | Jerarquía y transformaciones del objeto/esqueleto | `_RIG`, huesos de anclaje y transformaciones de referencia |
| SHPE/GMND | Subconjuntos y relaciones del scenegraph | Se investigan para resolver geometría y materiales; no se ejecutan en TS3 |
| TXMT | Parámetros del material original | MATD y shader compatible de TS3 |
| TXTR y LIFO | Textura y mipmaps, algunos externos | DDS dentro de recursos IMG de TS3 |
| ANIM | Curvas, cadenas IK y eventos | CLIP de Sim/objeto más eventos traducidos |
| BHAV, BCON y STR# | Flujo, constantes y nombres de animaciones | Código C#, reglas y estados explícitos |
| OBJf/OBJD y demás configuración TS2 | Comportamiento y catálogo originales | OBJD/OBJK, clase de script y catálogo TS3 |

No hay una traducción automática de todo el objeto de TS2. Las relaciones funcionales se reconstruyen con componentes del motor de TS3.

La documentación del formato identifica ANIM como recurso de animación de Sims y objetos y distingue sus curvas y eventos. El lector del proyecto añade validaciones y una interpretación propia de los campos investigados. [Formato ANIM](https://modthesims.info/wiki.php?title=ANIM).

### Recursos de destino que intervienen

| Tipo TS3 | ID hexadecimal | Uso en este proyecto |
|---|---|---|
| CLIP | `6B20C4F3` | Movimiento y eventos de cada actor |
| JAZZ | `02D5DF13` | Estados y programación de los clips |
| _RIG | `8EAF13DE` | Huesos, jerarquía y propiedades del rig |
| RSLT | `D3044521` | Transformaciones y nombres de slots |
| VPXY | `736884F1` | Referencias visuales/físicas y bounds |
| MODL | `01661233` | Recurso de modelo, con bloques RCOL |
| MLOD | `01D10F34` | Recurso de detalle de malla |
| IMG | `00B2D882` | DDS de la textura |
| OBJD | `319E4F1D` | Catálogo y definición del objeto |
| OBJK | `02DC343F` | Clase de script y capacidades/componentes |
| FTPT | `D382BF57` | Huella física |
| TKMK | `033260E3` | Máscara de pistas/huesos para overlays |
| NGMP | `F3A38370` | Resolución de nombres de productos/objetos |

MODL/MLOD no equivalen a un OBJ con textura. Contienen referencias y bloques como VRTF, VBUF, IBUF, MATD, SKIN y VBSI que deben ser coherentes entre sí. [MODL](https://modthesims.info/wiki.php?title=Sims_3:0x01661233), [MLOD](https://modthesims.info/wiki.php?title=Sims_3:0x01D10F34).

## 2. Investigación y extracción selectiva

### 2.1 Reconstruir la escena antes de convertirla

Para cada interacción averiguo:

1. Qué BHAV inicia la acción y qué condiciones la permiten.
2. Qué STR# y grupo/semi-global resuelven los nombres de ANIM.
3. Qué actor interpreta cada animación y qué variantes existen: adulto/niño, nivel de insignia, mesa/barra, entrada/bucle/salida.
4. Qué objetos y accesorios usa; si cambian de mano o de referencia.
5. En qué eventos aparecen, se ocultan o se transfieren.
6. Cuándo ocurre el efecto funcional: entregar, reponer, servir o cobrar.
7. Cómo termina y qué hace si se interrumpe.

La selección de animaciones de TS2 depende de listas y contexto de objeto/semi-global/edad; buscar sólo una cadena de texto no basta. [Resolución original de animaciones en SimAntics](https://modthesims.info/wiki.php?title=How_SimAntics_chooses_and_Animations).

### 2.2 Extraer dependencias con trazabilidad

Las herramientas leen el índice DBPF, seleccionan recursos y descomprimen los necesarios. Para cada uno se conserva nombre original, package de procedencia, tipo/grupo/instancia, tamaño y SHA-256.

Ejemplos locales:

- [Fuentes iniciales de animación](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/research/animations/selected_sources.json>).
- [Recursos de caja y accesorios](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/research/register_port/assets.json>).
- [Animaciones adicionales de restaurante](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/research/restaurant_completion/animations/sources.json>).
- [Modelos/materiales adicionales de restaurante](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/research/restaurant_completion/assets/assets.json>).

Hay que resolver también texturas LIFO, materiales sin imagen y piezas montadas bajo nodos distintos de un CRES. No se extrae toda la instalación para cada port.

### 2.3 Elegir un objeto de TS3 como envoltura

Se toma como referencia un objeto nativo con capacidades adecuadas: objeto de pared, de superficie, cocina, prop animado, etc. Se conservan únicamente los componentes necesarios y se reemplazan las referencias visuales y de script por identidades privadas.

La envoltura aporta contratos del motor, no decide por sí sola cómo debe verse el objeto. Hay que revisar huella, slots, sombras, componentes de animación, catálogo y condiciones de uso.

## 3. Ejes, escala y referencias espaciales

### 3.1 No confundir cambio de ejes con cambio de tamaño

En los conversores del proyecto, la geometría usa unidades tratadas como metros y se conserva normalmente un factor de escala **1**. Esto es una decisión comprobada para los recursos trabajados, no una garantía sobre cualquier asset de cualquier versión.

No se aplica un factor universal 100, 0,01 o 1000. Los milisegundos de ANIM son tiempo, no escala geométrica. Se comprueban dimensiones con un referente de TS3 y con los bounds del recurso exportado.

| Magnitud | Qué cambia | Cómo se comprueba |
|---|---|---|
| Escala física de la malla | Dimensiones y contacto | Bounds y distancias en unidades del mundo |
| Proporciones del Sim | Longitud de brazos, piernas y postura | Rig nativo y alcance de IK; no un escalado global |
| Desplazamiento de colocación | Origen sobre suelo, pared o superficie | Transformaciones de CRES, RSLT y slot padre |
| Escala UV | Zona o repetición de la imagen | UV serializadas y parámetro UVScales del material |
| Tiempo/velocidad | Duración de la fase | Milisegundos, frames, frame_duration y velocidad Play |

Si un objeto nuevo necesita un factor físico distinto de 1, el procedimiento a aplicar es escalar coherentemente geometría, traslaciones del rig, slots, huella, objetivos y trayectorias de contacto, y recalcular el bind. No hay en el proyecto un ajuste universal que haga eso correctamente para cualquier escena. Cambiar únicamente el mesh deja al Sim y a sus props actuando sobre las dimensiones anteriores.

El sistema de objetos de origen trabaja con Z como altura; el destino utiliza Y como altura. Hay dos conversiones habituales en el código:

```text
D = rotación X de -90°
(x, y, z) -> (x, z, -y)

A = COORDINATES, con un giro horizontal adicional para escenas como la caja
(x, y, z) -> (-x, z, y)
```

Ambas son rotaciones propias, no espejos. El giro adicional no se debe aplicar otra vez si ya está en la ruta o en el exportador. La caja, cocina, podio y accesorios no utilizan necesariamente el mismo marco.

Implementación: [animation_retarget.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/animation_retarget.py>) y [build_trade_objects.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_trade_objects.py>).

### 3.2 Mantener separados estos espacios

| Espacio | Ejemplo | Error si se confunde |
|---|---|---|
| Local del hueso | Transformación respecto a su padre | Se aplica dos veces la pelvis o el giro |
| Modelo del Sim | Objetivo de mano respecto al esqueleto | El brazo apunta fuera del objeto |
| Modelo del objeto | Cajón o tirador respecto a la caja | La pieza se anima desde otro origen |
| Slot nativo | Mano o punto de ruta en TS3 | La bolsa gira al comenzar su carry |
| Mundo | Posición y orientación colocadas en el solar | La escena sólo funciona en una orientación |

Para una jerarquía rígida:

```text
p_mundo_hijo = p_mundo_padre + R(q_mundo_padre) · p_local_hijo
q_mundo_hijo = q_mundo_padre · q_local_hijo
```

Para cambiar la base de un objeto completo:

```text
p_destino = A · p_origen + desplazamiento
q_destino = q_A · q_origen · inversa(q_A)
```

En Sims el retarget usa además la jerarquía y proporciones del esqueleto de destino; no consiste en conjugar todas las rotaciones y copiarlas sin más.

### 3.3 Alinear la escena, no sólo centrar la malla

La caja se alinea con la ruta nativa del cajero y con `ContainmentSlotCenterBase` de la encimera. El desplazamiento horizontal se calcula a partir de esos puntos y de la ruta original del CRES.

Ese desplazamiento se aplica a un ancestro estable, `transformBone`, que el clip del cajón no sobrescribe. Si se guarda sólo en un hueso animado, el objeto puede verse bien inicialmente y volver al centro al empezar la animación.

Referencia: `register_registration()` y `build_one()` en [build_trade_objects.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_trade_objects.py>).

## 4. Port de mallas, rigs y skinning

### 4.1 Geometría y subconjuntos

Se leen vértices, normales, UV y triángulos de cada grupo GMDC. Se reindexan los vértices usados por cada grupo conservando los atributos asociados. Los subconjuntos de sombra/null del original se excluyen cuando no tienen un equivalente preparado.

No se fusionan automáticamente partes con materiales o huesos distintos. Las normales se transforman con la rotación del modelo; las tangentes se recalculan a partir de posiciones, UV y normales, incluyendo el signo de orientación.

### 4.2 Rig híbrido

Para objetos articulados se conserva una base nativa de TS3 y se añade la jerarquía CRES original debajo de un ancestro privado, como `OFB_attachment`.

El rig resultante contiene:

- Huesos nativos que necesita la envoltura.
- Huesos originales que animan cajones, percheros, cortinas o accesorios.
- Anclajes de escena.
- Alias de slots nativos cuando hacen falta.

Los huesos nuevos reciben propiedades compatibles con el rig nativo. En el conversor de accesorios se verifica el valor `0x23` de flags y se configura `opposite` con el propio hueso para esos huesos de objeto sin espejo. Son valores comprobados para esas plantillas, no una receta para todos los rigs de Sims.

### 4.3 Pesos, paletas e inversas de bind

Hay varios índices distintos: índice local del GMDC, paleta del grupo, hueso del CRES y hash del hueso de TS3. No son intercambiables.

El conversor:

1. Resuelve cada índice local mediante la paleta del subconjunto.
2. Lo vincula al nombre correcto del CRES.
3. Obtiene su hash FNV32 para TS3.
4. Normaliza los pesos y reconstruye el peso implícito cuando procede.
5. Emite hasta cuatro influencias por vértice; la entrada debe ser compatible con ese límite.
6. Cuantiza los pesos para que sus bytes sumen 255.
7. Genera las matrices inversas de bind en el mismo marco de coordenadas que la malla.

Conceptualmente:

```text
v_deformado = suma_i [ peso_i · M_hueso_i(t) · inversa(M_hueso_i(bind)) · v ]
```

En reposo ese cálculo debe devolver el vértice exportado, dentro de la tolerancia de cuantización. Que todos los vértices tengan pesos que suman 1 no demuestra que estén unidos al hueso correcto.

La biblioteca de origen conserva índices de huesos e inversas del GMDC; el proyecto los transforma al destino y verifica la deformación en reposo. [Implementación GMDC/CRES de djalex88](https://github.com/djalex88/io_ts2_gmdc).

### 4.4 Escritura de bloques TS3

`RestockMeshTool.cs` y `RestaurantMeshTool.cs` reconstruyen VRTF/VBUF/IBUF, materiales, paleta de joints, SKIN y metadatos VBSI.

Dos detalles que importan en este proyecto:

- Los índices se escriben con el formato nativo esperado por la plantilla, incluida su codificación diferenciada.
- Después de agregar bloques se vuelve a obtener la instancia que quedó almacenada en el RCOL antes de escribir los buffers. No se presupone que modificar una copia de un bloque modifique el recurso final.

Los bounds del mesh/modelo/proxy también se recalculan. Cada LOD utilizado debe tener geometría y referencias coherentes; reutilizar una malla en dos niveles no equivale a haber creado una simplificación de detalle nueva.

### 4.5 Morphs de objetos

En algunos objetos de ropa hay deformaciones que no son una simple articulación. El conversor crea huesos privados `OFB_morph_...` para adaptar desplazamientos de vértices a controles animables y divide grupos para mantener paletas de dibujo acotadas —60 en ese conversor—.

Esto no es un conversor universal de morphs. Los canales de normales animadas y otros casos siguen teniendo límites. Tampoco resuelve los morphs faciales de Sims.

Referencia: `build_weights()` y `split_palette()` en [build_clothing_objects.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_clothing_objects.py>).

## 5. Texturas y materiales

### 5.1 Extraer píxeles y mipmaps

El lector TXTR identifica tamaño, compresión, número de niveles y referencias externas LIFO. Para las texturas comprimidas admitidas reconstruye DDS con DXT1/DXT3/DXT5 y comprueba el tamaño de cada bloque/mipmap.

No todas las entradas pasan por el mismo lector: por ejemplo, el banquito infantil necesitó una rama específica para una textura BGR24 sin compresión. Un formato no admitido se debe identificar y añadir explícitamente.

Código: `texture()`, `dds()` en [build_trade_objects.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_trade_objects.py>); `clothing_texture()` en [build_clothing_objects.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_clothing_objects.py>).

### 5.2 Resolver el material de cada subconjunto

Se consulta TXMT y se conserva la relación entre grupo y material. Se revisan:

- Textura base.
- Coeficiente difuso.
- Coeficiente especular y potencia.
- Alpha y modo de mezcla.
- Repetición de UV.
- Materiales sin textura.
- Referencias a reflejos/cubemaps.

Copiar únicamente la primera imagen del objeto no reconstruye sus materiales.

### 5.3 Atlas y repetición

Cuando varias partes usan imágenes o colores distintos, el conversor de restaurante construye un atlas con separación de cuatro píxeles y bordes extendidos. Ajusta las UV por subconjunto. Hornea la repetición que originalmente quedaba fuera de 0–1, antes de recolocarla en el atlas.

La caja tiene una solución particular: atlas 4×2, con UV transformadas a `((u+1)/4, (v+1)/2)`. Sus bloques comprimidos de origen se reutilizan y se tratan también los mipmaps pequeños. No es el atlas genérico del restaurante.

Si el original repite una textura y TS3 recibe UV recortadas o una escala equivocada, el modelo puede parecer tener una textura corrupta aunque la imagen DDS sea correcta.

Las UV también se cuantizan según el VRTF y UVScales del destino. En los carteles fue necesario tratar el redondeo de valores apenas superiores a 1: redondearlos al siguiente entero duplicaba la escala y mostraba una parte incorrecta del atlas. Esa escala UV no modifica el tamaño físico del cartel.

### 5.4 Traducir TXMT a MATD

El conversor de restaurante selecciona Phong o PhongAlpha según el modo de mezcla; ajusta difuso/especular/potencia y retira mapas del donante que ya no corresponden al objeto.

En ese camino el color difuso se hornea parcialmente en el atlas con compensación respecto al difuso 0,8 de la plantilla. La caja tiene parámetros particulares derivados de su TXMT; el metal del portapapeles usa otra rama. No existe aún un intérprete completo de todos los shaders TXMT.

**Límite:** igualdad de números entre motores no garantiza igualdad de iluminación. Reflejos por cubemap, sombras, alpha, mipmaps, normales y perfiles de color deben contrastarse en juego. El flujo actual no reproduce universalmente todos esos efectos.

Fuentes de implementación: [build_restaurant_models.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_restaurant_models.py>), [RestaurantMeshTool.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/RestaurantMeshTool.cs>) y [RestockMeshTool.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/RestockMeshTool.cs>).

### 5.5 Sombras heredadas

Una sombra negra rectangular puede proceder de un subconjunto o flags del objeto donante. No implica necesariamente un error en la textura base.

En estos ports se excluyen las piezas de sombra originales que no se convierten, se anulan las piezas de sombra horneada del donante y se ajustan flags de dibujo. El conversor de restaurante elimina los bits `0x18` para su plantilla; otros conversores tienen su propia política. Algunos props desactivan además la drop shadow mediante su script.

Eso evita sombras ajenas a la malla nueva; no significa haber reconstruido todas las sombras del objeto original.

## 6. Slots, colocación y objetos de pared

### 6.1 Son sistemas diferentes

- **Mesh:** dónde están los vértices.
- **Rig:** dónde están los huesos y qué puede animarse.
- **RSLT:** dónde y cómo se interpretan los slots de ruta, contención, efectos y objetivos.
- **FTPT:** qué área ocupa o bloquea el objeto.
- **OBJD/OBJK:** qué clase de colocación y capacidades tiene.
- **Script:** qué slot usa realmente cada interacción.

Una huella de una casilla no obliga a que la malla esté centrada. Un objeto visualmente pegado a la pared tampoco tiene necesariamente el routing correcto.

### 6.2 Leer el RSLT real

`native_animation_slots.py` lee las matrices RSLT por tipo de slot. No sustituye sus valores por los del hueso de igual nombre. En este lector los offsets adicionales no nulos se rechazan hasta componerlos de forma explícita.

Para crear un alias, el nombre, hash, hueso referenciado y transformación del RSLT tienen que coincidir con el rig y con el código que lo llama.

### 6.3 Pared

Los carteles se ajustan con el plano de pared de un cuadro nativo, `PaintingHomeSweetHome`, obtenido de los bounds de su VPXY. Se orienta la pieza y se alinea la superficie posterior del soporte con ese plano.

No se deduce el plano a partir del centro de la huella. Tampoco se cambia sólo la posición del objeto entero, porque se perdería el contrato de colocación de pared.

Implementación: [wall_profile.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/wall_profile.py>), [build_open_closed_sign.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_open_closed_sign.py>) y [build_restock_signs.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_restock_signs.py>).

### 6.4 Orientación de probadores

Las rutas originales del probador miran según la convención +Y de origen, mientras el slot de TS3 interpreta su frente según +Z. En ese caso se añadió un giro de 180° al **alias nativo de ruta**, conservando los huesos originales de la escena.

Girar toda la malla para corregir a un Sim de espaldas habría desalineado la puerta y las animaciones. La solución se limita al nivel que tenía la convención distinta.

## 7. Animaciones de Sims

### 7.1 Decodificar ANIM

`ts2_anim.py` reconstruye cabecera, canales, componentes, claves, cadenas IK y eventos de ANIM versiones 6/7. Comprueba límites de lectura, tipos admitidos, valores finitos, orden temporal y consumo de todos los bytes.

Los valores comprimidos incluyen signo, punto fijo y, en ciertos canales con tiempo, un bit adicional almacenado en el campo temporal. Leerlo como un entero corriente puede producir saltos grandes.

**Incertidumbre vigente:** el muestreo de tangentes usa una reconstrucción Hermite con valores binary16 y derivadas por frame de 30 Hz. Es la interpretación empleada por el proyecto, todavía marcada como provisional. No debe presentarse como una especificación del motor original completamente certificada.

### 7.2 Reconstruir FK y resolver IK de origen

FK calcula las transformaciones de cada hueso siguiendo la jerarquía. Después se resuelven las cadenas IK para reconstruir la pose que el juego original buscaba.

La investigación de OpenTS2 explica por qué copiar sólo rotaciones da resultados distintos: TS2 conserva objetivos IK que el motor resuelve durante la reproducción. [Investigación del autor sobre IK de TS2](https://modthesims.info/showthread.php?t=684630).

Un caso concreto son `l_handcontrol0` y `r_handcontrol0`: el CRES los muestra bajo `root_trans`, pero las curvas los usan respecto a la raíz del modelo. El lector del proyecto corrige esa relación preservando su transformación de reposo. La misma anomalía está descrita en [SetupAnimationRig de OpenTS2](https://github.com/LazyDuchess/OpenTS2/blob/master/Assets/Scripts/OpenTS2/Components/SimCharacterComponent.cs).

### 7.3 Referencias IK externas

El camino de restaurante distingue:

| Tipo investigado | Referencia | Composición |
|---|---|---|
| 0 | Espacio de modelo | Objetivo del controlador |
| 1 | Otro hueso del mismo actor | Transformación animada de ese hueso + objetivo local |
| 2 | Hueso de otro objeto | CRES y animación del objeto de referencia + objetivo local |

Para un objetivo relativo:

```text
p_objetivo = p_referencia(t) + R(q_referencia(t)) · p_controlador(t)
```

Se combinan los pesos de contacto, rotación, influencia de cadena y polo del codo. Una referencia externa que no se resuelve debe producir un error explícito; no se reemplaza silenciosamente por el origen.

En cocina se evalúan las ranuras de la cocina animada. En la recogida de bandeja la referencia cambia a la mano y a la animación local de la bandeja a los 833 ms. Ese dato pertenece a esa escena.

Código: [restaurant_scene_motion.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/restaurant_scene_motion.py>).

### 7.4 Retarget sobre el Sim de TS3

El destino es el rig nativo de adulto o niño, no el esqueleto de TS2 instalado encima de un Sim de TS3.

Se mapean, entre otros:

| TS2 | TS3 |
|---|---|
| root_rot | b__ROOT_bind__ |
| pelvis | b__Pelvis__ |
| spine0/1/2 | b__Spine0/1/2__ |
| r_upperarm | b__R_UpperArm__ |
| r_forearm | b__R_Forearm__ |
| r_hand | b__R_Hand__ |
| l_... | Equivalentes izquierdos |

Se conservan las longitudes locales de los huesos de destino. El algoritmo reconstruye orientaciones mundiales deseadas y vuelve a expresarlas respecto al padre de TS3.

Después:

- Corrige contacto de pies con las longitudes nativas y, si hace falta, baja la raíz para alcanzar el suelo sin estirar segmentos.
- Distribuye la flexión de las falanges según la estructura de TS3; el dedo anular adicional recibe una adaptación del medio.
- Resuelve de nuevo las manos con un solver de dos segmentos para alcanzar los puntos de contacto.
- Mide residuales de mano/pie y detecta objetivos fuera de alcance.

No se arregla un contacto escalando arbitrariamente el cuerpo completo.

### 7.5 Edad y variantes

Se usa la fuente infantil original si existe. Si no existe y se adapta una adulta, queda documentado como adaptación. En la reacción infantil a una bandeja caída, las metas de mano se expresan respecto al hombro y se escalan a las longitudes infantiles, porque esa reacción no tiene un contacto de mano con un objeto que obligue a conservar una coordenada absoluta adulta.

Un adolescente o una variante corporal no se consideran certificados por haber probado sólo el adulto canónico. Las variantes de CAS, asiento, edad y objeto requieren prueba real.

## 8. Animaciones de objetos y accesorios

### 8.1 Un objeto articulado conserva sus huesos

La animación del cajón se aplica al rig portado de la caja. La mano del Sim y el cajón son actores distintos de la misma escena.

Los clips de objeto emiten traslaciones y rotaciones de su jerarquía. No basta con asignar una posición al objeto al inicio ni con mover todo el objeto en cada frame.

### 8.2 Anclaje a la mano y corrección BOND

El objeto se vincula al slot de mano de TS3, pero su ANIM fue creado para el grip de TS2. Se calcula una compensación privada en `OFB_attachment`:

```text
T_compensación ≈ inversa(T_slot_TS3_canónico_con_BOND) · T_grip_TS2_convertido
```

La implementación usa posición/orientación del grip, el BOND de referencia del atuendo/edad y la base del objeto. Es importante conservar el orden de multiplicación: no todos esos términos viven en el mismo espacio.

El slot de TS3 sigue perteneciendo al Sim y puede responder a sus morphs. La calibración canónica no prueba automáticamente todos los cuerpos ni todos los atuendos.

### 8.3 Dos billetes para una transferencia visual

El pago usa un accesorio de billete del cliente y otro del cajero. Se preparan ocultos y anclados antes de vincular los actores al driver. Los eventos alternan su visibilidad.

En `CheckoutScene` los eventos **no** cambian el padre del billete mientras se reproduce Money. Reanclar un objeto ya animado puede cambiar su base y hacerlo saltar.

Este contrato es específico del pago. En otras escenas, como cocina/recogida, los eventos sí hacen cambios de anclaje previstos y los clips se exportan para esa transición.

### 8.4 Aparición diferida y objetos que caen

Si un objeto aparece en el tiempo t0 pero su animación local empieza en cero:

```text
t_local = limitar(t_escena - t0, 0, duración_local)
```

Primero se compensa el comienzo de la aparición y después se aplica el límite de duración local. Limitar prematuramente el tiempo total puede dejar el clip congelado antes de que llegue a avanzar.

Los props que caen al suelo se separan de la referencia de mano y se exportan con su referencia independiente. Dejar su track bajo una mano/BOND hace que sigan al Sim cuando deberían caer.

### 8.5 Capacidad de animación del objeto

Además de rig y CLIP se revisan componentes/capacidades OBJK. Un objeto decorativo puede dibujarse correctamente y no tener las capacidades esperadas por SACS.

Referencia: [verify_trade_object_capabilities.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/verify_trade_object_capabilities.py>).

## 9. Exportación a CLIP y JAZZ

### 9.1 CLIP

Se muestrea normalmente a 30 Hz:

```text
n_frames = max(2, ceil(duración_ms · 0,03) + 1)
frame_duration = 1/30 segundos
```

Se incluye el extremo final y se igualan las duraciones de los actores de una fase. Los quaternions se normalizan y se corrige la continuidad de signo entre frames. El clip de Sim emite orientación de huesos y posición de raíz; el de objeto necesita también posiciones locales.

Se asignan nombre, identidad de actor y hashes de pistas. La serialización usa s3py y se vuelve a leer con parsers de verificación. El formato CLIP contiene pistas, tabla de actores/slots y eventos; no almacena por sí solo la interacción completa. [Especificación CLIP](https://modthesims.info/wiki.php?title=Sims_3:0x6B20C4F3).

Los hashes son contratos diferentes:

- CRC de referencias ANIM de TS2: en el resolvedor investigado, CRC32 no reflejado, polinomio 04C11DB7, semilla FFFFFFFF, sin XOR final, ASCII en minúsculas.
- Huesos y nombres internos de TS3: FNV32 donde lo exige el formato.
- Identidad de recursos privados: hash de recurso/nombre según el tipo.
- Identidad de CLIP y edad: `ClipResource.create_key`; no se sustituye por un FNV64 genérico sin sus reglas de nombre/edad.

### 9.2 JAZZ

JAZZ define actores, estados, decisiones, raíces Play/Stop y transiciones. Los roles del gráfico deben coincidir con el actor_name del CLIP y con `SetActor` en C#.

Ejemplo del pago:

```text
x            = cliente
y            = cajero
register     = caja
customerCash = billete del cliente
cashierCash  = billete del cajero
```

Todos los Play de Money usan el mismo reloj de fase. Los clips de objetos llevan el flag ObjectOnly correspondiente —`0x2000` en estos gráficos—. Las fases finitas no se dejan como bucles que bloqueen la finalización.

El tutorial del autor de JAZZ muestra la relación entre gráfico, clips, objeto y script; los flags y decisiones concretos de este proyecto se contrastan además con recursos nativos. [Tutorial de JAZZ para objetos](https://modthesims.info/showthread.php?t=642029).

### 9.3 Eventos

Los eventos de comportamiento 1005 de ANIM se traducen a eventos SACS reconocidos por el código. El texto SimAntics original se conserva como evidencia, pero no se ejecuta como código de TS3.

Los eventos de sonido/facial/efectos necesitan sus propios recursos y adaptadores. Conservar la hora y el nombre de un sonido no equivale a haberlo porteado.

## 10. Sincronización de los participantes

Hay que coordinar **tres contratos**: colas de Sims, colocación espacial y reproducción de la escena.

### 10.1 Colas reales y reserva

Un ciclo identifica cliente, trabajador, objeto, visita, mercancía/mesa y generación del mundo. Impide que otra operación reclame el mismo puesto o actor.

Cada mitad de una interacción entre dos Sims ocupa una acción real de la cola. No se usa una llamada síncrona a una interacción hija como sustituto de la acción receptora: el protocolo nativo consulta la interacción que está ejecutándose en el otro Sim.

El código establece el enlace al crear el receptor y utiliza el protocolo nativo para la relación de ambas acciones. La validez se comprueba de nuevo después de las operaciones que pueden suspender el simulador.

### 10.2 Rutas y barrera

Cada actor llega a su ruta/posición y orientación. Entonces:

1. El iniciador configura su rol, objetivo y nivel de sincronización.
2. Ambos lados ejecutan `StartSync` con sus roles.
3. El receptor confirma `Routed`.
4. El iniciador espera ese nivel con límite de tiempo.
5. Se inicia la coreografía sólo si el ciclo sigue siendo válido.

En la caja se usa un patrón derivado de interacciones nativas y de la ruta de registro; en restaurante las parejas utilizan sus posiciones relativas y precondiciones de asiento cuando corresponden.

### 10.3 Un propietario para esta coreografía de objetos

**El pago actual usa un gráfico UnilateralActor.** Un único controlador solicita la fase que contiene a ambos Sims y todos los objetos como raíces Play paralelas. No se solicitan por separado cinco animaciones con cinco temporizadores.

`CheckoutScene.Play` usa una petición bloqueante:

```csharp
driver.RequestState(true, "x", estado);
```

Ese `true` permite esperar la devolución nativa de la petición. No es una pausa artificial por la duración estimada del clip.

La escena actual se basa en el contrato nativo de TattooChair: un controlador inicia la coreografía con Sims y accesorios. La **sincronización de colas** entre los dos Sims sigue existiendo; eso no obliga a marcar como bilateral Synchronized cada estado JAZZ.

**Advertencia histórica:** `tools/verify_trade_synchronization.py` conserva en su función `verify()` una hipótesis anterior de gráfico bilateral/AnimateJoinSims. Otros módulos reutilizan su parser `inspect()`, pero esa conclusión antigua no describe la caja actual. Para el contrato actual hay que leer `CheckoutScene.cs`, `checkout_object_graphs.py` y `tests/verify_checkout_object_graphs.py`. Esta distinción evita reproducir una implementación ya sustituida.

### 10.4 Salida completa

Después de la escena y de resolver el efecto funcional:

- Se solicita Exit de la escena mientras aún se permite suspender.
- Se ejecuta `FinishLinkedInteraction` y `WaitForSyncComplete` en las dos acciones según su rol.
- Se liberan reservas, handlers, driver, props y posturas propios.
- Una cancelación despierta/libera al otro participante por el protocolo previsto.

**No se ejecutan operaciones que puedan ceder el simulador dentro de finally.** En este motor, usar ahí una salida de animación, una ruta o una transición nativa que suspende puede dejar una acción sin terminar o provocar un error del simulador.

```mermaid
sequenceDiagram
    participant C as Acción iniciadora
    participant R as Acción receptora
    participant S as Driver JAZZ
    participant L as Estado/recibo
    C->>R: Crear acción enlazada en cola real
    C->>R: StartSync / esperar Routed
    R-->>C: Routed
    C->>S: Vincular Sims y props
    C->>S: RequestState de fase compartida
    S-->>C: Eventos y devolución nativa
    C->>L: Revalidar y comprometer efecto una vez
    C->>R: Finalización nativa enlazada
    R-->>C: Confirmar salida
    C->>S: Liberar driver y recursos propios
```

Esquema conceptual: la posición exacta de Exit, commit y limpieza depende de la interacción. En la caja actual se detiene la escena antes de liquidar, con otra validación posterior. No se debe copiar el diagrama como código literal.

Fuentes actuales: [Checkout.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/Checkout.cs>), [CheckoutScene.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/CheckoutScene.cs>), [RestaurantPeers.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/RestaurantPeers.cs>) y [RestaurantServiceScenes.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/RestaurantServiceScenes.cs>).

## 11. Bolsas, bandejas y posturas de transporte

### 11.1 Por qué una pose de mano no basta

Una animación de caminar o conversar puede reemplazar la postura del brazo. Para mantener el brazo abajo, el proyecto usa un carry privado que conserva parte del contrato nativo:

- Máscara de pistas del brazo.
- Metadatos y cadenas IK de carry.
- Objetivo nativo que sigue al cuerpo.
- Controladores `R_slotOffset`, `R_slotInfo`, `R_Info1…10`.
- Clip del accesorio, además del clip del Sim.
- Postura que reconoce las interacciones compatibles.

El punto de referencia nativo, como `b__R_ThighTarget_slot`, mantiene el transporte relativo al cuerpo cuando éste se mueve. El offset compensa la diferencia de la pose original.

### 11.2 Evitar que el carry del donante gire el accesorio

El objeto de basura usado como referencia tiene su propio clip de objeto. Ese clip no es una transformación identidad y puede girar el accesorio después de haberlo anclado correctamente.

Para bolsa y bandeja se prepara también el clip de su rig de dibujo. Ajustar sólo el mesh o ParentToSlot no evita que otra pista lo vuelva a girar al segundo siguiente.

### 11.3 Liberar la postura al terminar

Se conserva la referencia al driver de carry propio. Al terminar se reinicia/libera ese driver, se retira sólo la postura correspondiente y se deja la postura anterior coherente.

Ocultar o destruir la bolsa no libera por sí solo la pose del brazo. Tampoco conviene vaciar indiscriminadamente todas las posturas del Sim: se podría romper otra interacción.

Fuentes: [build_business_animations.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_business_animations.py>), [ShoppingBagPosture.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ShoppingBagPosture.cs>) y las clases RestaurantTrayCarry/RestaurantTrayPosture de [RestaurantServiceScenes.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/RestaurantServiceScenes.cs>).

## 12. Eventos, lógica, cancelación y persistencia

### 12.1 La animación y la transacción tienen evidencias diferentes

| Caso | Evidencia visual | Evidencia funcional |
|---|---|---|
| Pago de tienda | Money y eventos de billetes | Visita/cesta válidas, fondos, traslado de mercancía y recibo comprometido |
| Reposición | Movimiento y accesorios del reponedor | Objeto real restaurado en transformación/slot conservados |
| Preparación de restaurante | Marcadores 161/171 de cocina | Bandeja real en el slot de pase y escena terminada |
| Servicio de restaurante | Evento 131 | Platos reales en sus ranuras reservadas |
| Propina | Dar/recibir billete | Transferencia al hogar del empleado con recibo propio |

En el pago actual, los eventos 201/202/301/302 muestran u ocultan billetes. **No son el cobro ni son la señal interna de finalización de la petición SACS.** Exigirlos como si fueran ambas cosas fue una diferencia de versiones antiguas que se retiró.

En el restaurante, ciertos eventos sí disparan cambios físicos necesarios para el servicio. Allí se comprueba el estado real resultante; si faltan los platos, terminar un clip no los inventa. Son contratos distintos y documentados por escena.

### 12.2 Revalidar después de suspender

Una ruta, un diálogo o una petición de animación puede permitir que cambien el mundo, la mercancía, el empleado o la visita. Al volver se comprueban identidad de ciclo, actores, asignación, generación y condiciones del efecto.

Los callbacks verifican que la escena todavía les pertenece. Se registran y retiran expresamente los handlers; no se deja un callback vivo sobre un objeto destruido.

### 12.3 Persistir estado estable

Se guardan referencias y decisiones necesarias para recuperar: pedido, plato, receta, importe, recibo, decisión de accidente/quemado y helpers de la visita.

Los StateMachineClient, enlaces de ejecución y guardas transitorias no se tratan como una segunda copia persistente de la lógica. Al cargar se reconstruye la ejecución desde el estado real.

Un reintento no debe volver a sortear resultados ni crear otro plato si el anterior ya existe. Un recibo completado impide cobrar otra vez. Un cambio de generación invalida acciones del mundo anterior.

### 12.4 Limpieza

La salida normal completa primero las operaciones que pueden suspender. Finally/Dispose retiran de forma acotada handlers, referencias, props y posturas propios.

En cierre del mundo se invalida la generación y se detienen los registros. Evitar yields durante cleanup no significa que cualquier llamada nativa sea segura cuando el mundo ya terminó: también se comprueba si sigue disponible.

Los helpers persistidos permiten retirar accesorios huérfanos al recuperar una visita guardada durante una escena.

## 13. Casos reales y errores aprendidos

| Síntoma observado | Causa o mecanismo identificado | Método actual / comprobación |
|---|---|---|
| Cartel con triángulos estirados | Paleta, skin, índices o formato de buffer incoherentes pueden deformarlo | Leer de vuelta índices, pesos, paletas y deformación en bind; no atribuir todo a DDS |
| Sombra rectangular bajo objetos nuevos | Piezas/flags de sombra de la plantilla | Anular esos grupos y comprobar flags y política de sombra |
| Cartel a media casilla de la pared | Origen/convención del objeto y plano de colocación distintos | Comparar con cuadro nativo y alinear la parte posterior |
| Sim de espaldas al probador | Frente del alias de ruta interpretado con otra convención | Corregir alias RSLT/rig, conservando la escena original |
| Bolsa bien al aparecer y girada después | Clip de objeto/carry vuelve a escribir la orientación | Revisar rig, BOND, anclaje y clip del accesorio en varios instantes |
| Brazo se mueve al conversar | Overlay parcial sin contrato nativo completo de carry | Máscara más IK/controladores y postura compatible |
| Mano vacía conserva pose después de pagar | Driver/postura de carry permanecen activos | Liberar los recursos de transporte propios |
| Billete rígido o en sitio incorrecto | Referencia de grip o tiempo local de aparición incorrectos | Compensación BOND/grip y muestreo temporal correcto |
| Sims terminan la animación y quedan esperando | Incompatibilidad de colas, propiedad del gráfico o finalización nativa | Dos acciones reales, barrera Routed, un propietario y handshake de salida |
| Cocción no declara bandeja lista | Los marcadores están en el clip del objeto cocina | Traducir eventos del objeto además del cuerpo |
| Niño estira un brazo en accidente | Objetivo absoluto de reacción adulta en proporciones infantiles | Adaptación relativa al hombro, registrada como tal |
| Cuenta repetida o acción sin efecto | Se confundió evento visual con commit/resultado | Estado físico y recibo separados de la reproducción |

Esta tabla resume mecanismos investigados. No demuestra una causa única para cada crash o captura histórica; varios fallos pueden producir el mismo síntoma.

## 14. Validación y empaquetado

### 14.1 Capas de verificación

1. **Procedencia:** nombre/TGI/SHA del original y del exportado.
2. **Matemática:** ejes, longitudes, bases, pesos, IK e inversas de bind.
3. **Lectura de vuelta:** CLIP/JAZZ/rig/mesh serializados, no sólo datos Python anteriores a escribir.
4. **Contratos nativos:** actores, componentes, slots, flags, posturas, colas y limpieza.
5. **Lógica administrada:** transacciones, repetición, cancelación, recuperación y resultados.
6. **Package:** identidades únicas, dependencias y comparación de bytes tras empaquetar.
7. **Juego real:** rendering, SACS, rutas, blending, variación corporal, cancelación, guardado/carga y cierre.

Un preview FK puede mostrar una caja animada y seguir fallando dentro de TS3 por un OBJK incompleto o un JAZZ incompatible. Una auditoría de JAZZ puede pasar y el Sim no llegar a la ruta. Cada capa tiene una función distinta.

### 14.2 Tolerancias existentes

No hay una tolerancia única para todo:

- La auditoría de contactos de props de tienda compara muestras con umbrales de 2 mm y 0,4°.
- La auditoría de recursos de restaurante exige residual de mano exportado menor de 4 cm y revisa que no queden referencias IK diferidas.
- La reconstrucción del bind de props de restaurante exige error menor de 1 mm.
- Las pruebas de carry tienen umbrales propios de mano, codo y cuantización.

Estos son criterios de aceptación del proyecto. Parte de las métricas procede del exportador y se combina con lecturas independientes; no todas las comparaciones son una medición de imagen ni una referencia al motor original.

### 14.3 Auditorías útiles

Ejecutar desde la raíz `work/ofb_port`, con el Python y las dependencias configurados. Estos comandos escriben informes bajo build y no arrancan TS3:

```powershell
python tools/test_animation_port.py
python tools/verify_trade_prop_contacts.py
python tools/verify_trade_object_capabilities.py --help
python tests/verify_checkout_object_graphs.py
python tests/verify_restaurant_completion.py
```

Para compilar y ejecutar el conjunto de regresión, después de cambios reales:

```powershell
python compile.py
python tests/run_tests.py
```

No ejecutar los exportadores históricos indiscriminadamente sobre assets de una versión validada. Algunos escriben en carpetas compartidas, tienen reglas específicas del objeto o dependen de snapshots de D:. Preparar primero una salida separada y comprobar qué builder de versión consume esos recursos.

### 14.4 Estado de referencia 0.17.0

Según los manifiestos e informes existentes:

| Dato | Valor registrado |
|---|---|
| Suites locales del release | 72 |
| Recursos de escenas adicionales de restaurante | 232 |
| Clips de esas escenas | 164 |
| Comprobaciones de la auditoría de restaurante | 716.093 |
| Recursos totales del package | 1.600 |
| Recursos anteriores idénticos | 1.367 |
| Cambios de recursos anteriores | Script y rig/RSLT aditivos de cocina |
| Estado de ejecución real de esta candidata | Pendiente |

Son resultados del release, no pruebas nuevas ejecutadas para redactar esta guía.

El builder comprueba DLL/fuentes, hashes de tests e informes, baseline exacta, clases protegidas y límites de los cambios permitidos. Vuelve a leer el package y compara cada recurso. La instalación exige TS3 cerrado y conserva la versión anterior como reversión.

Referencia: [build_restaurant_0_17_0.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_restaurant_0_17_0.py>) e [informe de recursos](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/build/restaurant_completion_audit.json>).

## 15. Receta para un port nuevo

### Paso A — Ficha de la escena

Crear una ficha con objeto, interacciones, edades, roles, fases, props, tiempos de aparición, espacios de referencia, slots, efectos y condiciones de cancelación. Registrar qué es original y qué será una adaptación.

### Paso B — Prueba estática del objeto

Extraer geometría/materiales/CRES, convertir ejes y conservar escala inicial. Construir rig y skin. Resolver UV y materiales. Preparar catálogo, capacidades y huella. Verificar bounds, bind y referencias antes de añadir animación.

### Paso C — Una animación corporal

Resolver la pose original con IK; retarget sobre el rig nativo de la edad adecuada. Exportar CLIP y volver a leerlo. Revisar raíz, pies, manos y extremos del movimiento.

### Paso D — Un accesorio o pieza móvil

Exportar su clip independiente. Calibrar grip/slot/BOND o referencia de suelo/mostrador. Comparar inicio, mitad, final y justo antes/después de cada evento de anclaje.

### Paso E — Coreografía completa

Crear un JAZZ privado con roles explícitos y reloj común. Usar el contrato de un ejemplo nativo semejante: no elegir bilateral/unilateral sólo por contar dos Sims. Vincular cada actor una vez por su rol y fase.

### Paso F — Interacción

Implementar reservas, dos acciones reales si hay pareja, rutas, barrera, inicio, devolución nativa, efecto funcional y salida. Diseñar la cancelación/reintento antes de sumar más fases.

### Paso G — Recuperación y transporte

Conservar recibos y referencias estables; reconstruir ejecución al cargar. Si el objeto se transporta entre fases, preparar carry/postura completos y su liberación.

### Paso H — Criterio de aceptación

- Objeto estático correcto en varias orientaciones.
- Clips y props alineados en fases y eventos.
- El objeto articulado se mueve, no sólo el Sim.
- Ambas acciones terminan sin participantes bloqueados.
- El efecto ocurre una sola vez y sólo con condiciones válidas.
- Reintento después de un fallo conserva contenido y fondos.
- Pruebas con edades/puestos/variantes aplicables.
- Guardar/cargar y cerrar TS3 no dejan recursos propios activos.
- Informes y manifiesto distinguen verificación local de prueba real.

Hasta completar esa última capa, el resultado es una candidata de port.

## 16. Herramientas, fuentes y límites

### 16.1 Mapa del código actual

| Área | Archivos principales |
|---|---|
| Lectura DBPF | [ts2_reader.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/ts2_reader.py>) para TS2 y [dbpf.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/dbpf.py>) para TS3 |
| ANIM y muestreo | [ts2_anim.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/ts2_anim.py>) |
| Matemática y retarget | [animation_retarget.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/animation_retarget.py>) |
| Objetos de caja/props | [build_trade_objects.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_trade_objects.py>) |
| Serialización y carry | [build_business_animations.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_business_animations.py>) |
| Exportación de escenas de tienda | [build_trade_animations.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_trade_animations.py>) |
| Corrección del contrato JAZZ de caja | [checkout_object_graphs.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/checkout_object_graphs.py>) |
| Geometría y materiales | [RestockMeshTool.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/RestockMeshTool.cs>), [RestaurantMeshTool.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/RestaurantMeshTool.cs>) |
| Objetos/materiales de restaurante | [build_restaurant_models.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_restaurant_models.py>) |
| IK y escenas nuevas de restaurante | [restaurant_scene_motion.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/restaurant_scene_motion.py>), [build_restaurant_completion_assets.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_restaurant_completion_assets.py>) |
| Slots y pared | [native_animation_slots.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/native_animation_slots.py>), [wall_profile.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/wall_profile.py>) |
| Objetos/animaciones de ropa | [build_clothing_objects.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_clothing_objects.py>), [build_clothing_animations.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_clothing_animations.py>) |
| Ejecución de caja | [Checkout.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/Checkout.cs>), [CheckoutScene.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/CheckoutScene.cs>) |
| Reposición y otras escenas de tienda | [TradeAnimationSession.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/TradeAnimationSession.cs>) |
| Transporte de bolsa | [ShoppingBagPosture.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ShoppingBagPosture.cs>) |
| Ejecución de restaurante | [RestaurantPeers.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/RestaurantPeers.cs>), [RestaurantServiceScenes.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/RestaurantServiceScenes.cs>), [RestaurantService.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/RestaurantService.cs>) |
| Comprobación del protocolo nativo | [verify_checkout_rebuild.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/verify_checkout_rebuild.py>), [verify_checkout_object_graphs.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tests/verify_checkout_object_graphs.py>) |
| Comprobación de recursos nuevos | [verify_restaurant_completion.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tests/verify_restaurant_completion.py>) |

### 16.2 Dependencias e investigación pública

- Python, NumPy y Pillow: lectura, transformaciones, atlas y auditorías.
- Herramientas C# y bibliotecas s3pi locales: contenedores RCOL, catálogo, buffers y materiales.
- [s3py](https://github.com/garthand/s3py): lectura/escritura de recursos TS3 usada por las herramientas. Snapshot de referencia local: `b1fce8d7d941ea0448ed2e55ea9fcae725e42516`.
- [io_ts2_gmdc / gmdc_tools](https://github.com/djalex88/io_ts2_gmdc): GMDC/CRES. Checkout local: `0f2929d0a104e6ac654b3f626385876047f31599`.
- [OpenTS2](https://github.com/LazyDuchess/OpenTS2): investigación de ANIM, IK y scenegraph. El inventario local registra `bdabb07f4689ed91803a3d86dcbc8870b8832878`; la consulta web de esta guía corresponde también al código publicado consultado el 15/10/2026. No se presupone que cada archivo local descargado pertenezca al mismo commit sin comprobarlo.
- ILSpy y bibliotecas locales del juego: lectura selectiva de las interacciones administradas de TS3, StateMachineClient, posturas y protocolos nativos.
- S3PE y Blender pueden servir para inspección/edición. El flujo automatizado actual convierte directamente con Python/C#; no requiere abrir Blender para cada recurso.

Las dependencias de conversión son herramientas de desarrollo. No se inserta OpenTS2 ni el intérprete de SimAntics dentro del mod para ejecutar TS2.

### 16.3 Qué no está resuelto de forma general

- Tangentes temporales de ANIM completamente certificadas contra el motor original.
- Todos los canales faciales, sonidos y efectos de TS2.
- Todos los shaders, cubemaps y morphs de normales.
- Retarget universal de cualquier edad, criatura, proporción o cuerpo modificado.
- Simulación externa exacta de SACS/routing/blending.
- Conversión automática de toda la lógica SimAntics a C#.
- Paridad completa por el simple hecho de conservar mesh y animación.

La guía describe un flujo reutilizable con adaptadores por escena. Cada conversión nueva necesita evidencia y pruebas propias.

### 16.4 Evidencia de esta revisión

El archivo [PORT_TS2_TS3_EVIDENCIA.json](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/docs/PORT_TS2_TS3_EVIDENCIA.json>) registra hashes de fuentes revisadas y de los manifiestos de referencia, además del resultado de la comprobación de enlaces locales. Permite detectar si el código cambió después de documentarlo.

La comprobación se reproduce con `python tools/document_port_pipeline.py`, implementado en [document_port_pipeline.py](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/document_port_pipeline.py>). Lee fuentes y hashes y escribe únicamente el JSON de documentación. Su baseline está fijada a 0.17.0; para documentar otro release hay que actualizar esa referencia de forma explícita.

Esta tarea de documentación no modifica los recursos instalados ni ejecuta el juego.

