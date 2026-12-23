# Tipos nativos de buffers de sombra — 0.30.11

## Evidencia y fallo concreto

El usuario confirmó que la 0.30.10 sigue sin proyectar sombras sostenidas. Su captura conserva sombras de los muebles nativos junto a los objetos porteados. Las candidatas anteriores no quedan validadas por sus pruebas de archivos.

Se siguió la cadena de creación y carga `OBJD → OBJK/Model → VPXY → MODL → MLOD → buffers referenciados`, además de revisar los materiales y la documentación de conversión TS2/TS3. Ambos LOD solares están presentes. El error nuevo localizado está en los tipos de los **buffers activos dentro de cada MLOD solar**:

| Recurso referenciado | 80 sombras nativas de FullBuild0 | 490 sombras generadas en 0.30.9/10 |
| --- | --- | --- |
| Vértices de sombra | `0229684B` | `01D0E6FB` (tipo de malla normal) |
| Índices de sombra | `0229684F` | `01D0E70F` (tipo de malla normal) |

La causa en el exportador está identificada: al añadir los buffers nuevos se usó `b.ResourceType`. Los wrappers genéricos VBUF/IBUF de s3pi devuelven los tipos normales incluso si se construyen desde un buffer solar nativo. El archivo mantiene las etiquetas `VBUF`/`IBUF` y sus bytes, pero se pierde el tipo nativo de recurso en la tabla TGI. El lector gestionado lee esos cuerpos por sus etiquetas y referencias; las pruebas anteriores no verificaban los tipos de los streams activamente enlazados.

Además, los archivos anteriores ya contenían buffers solares correctos del donante **sin usar**. Buscar solamente la presencia de `0229684B/0229684F` habría ocultado el error: hay que resolver las referencias de la malla y comprobar a qué entradas exactas apuntan.

El nuevo exportador dedicado `ShadowResourceTool0311.cs` conserva los tipos solares. La reparación del paquete sustituye únicamente esos dos tipos por archivo; el C++ de TS3 todavía debe confirmar el resultado visual. No se presenta una prueba de serialización como observación del render.

También se contrastó el ejecutable nativo TS3W.exe en lectura estática. Sus cuatro funciones de consulta de tipo distinguen vértices/índices normales de vértices/índices solares: aceptan su propio tipo y devuelven cero al consultar el otro. Una reproducción acotada de las instrucciones originales conserva los bytes, direcciones, hashes y resultados en `research/native_type_checks.json`. No se llamó ni modificó el proceso del juego. Esto comprueba la distinción nativa que el wrapper gestionado no imponía; no sustituye observar la sombra en pantalla.

## Preservación

- 490 recursos solares: ocho bytes de metadatos por recurso (dos tipos TGI). Todos los cuerpos de chunks quedan idénticos: vértices, índices, escala, desplazamiento, skin, materiales, swizzle, bounds y referencias.
- Se conservan exactamente los MODL y MLOD visibles, la orientación, animaciones, colores, compositores, layouts, los 23 idiomas, las necesidades/empleados y las reglas de toldos.
- El código de juego cambia solo su número de versión. Las correcciones de intervalos y activación de 0.30.10 no se alteran en esta entrega.
- El paquete no modifica ajustes gráficos, objetos nativos ni partidas guardadas.

## Verificación que faltaba

1. Leer otra vez los 80 recursos solares directamente del FullBuild0 instalado y resolver sus referencias reales a buffers.
2. Exigir los tipos solares en las 490 mallas, incluyendo detalle cercano y lejano de los 245 modelos.
3. Comparar íntegramente cada cuerpo de chunk antes/después; solo dos campos TGI pueden diferir.
4. Volver a validar escala, topología y reproyección de la silueta con el lector geométrico independiente.
5. Generar las 490 sombras desde las mallas finales usando el exportador corregido y exigir igualdad byte por byte con las reparadas.
6. Rechazar con controles negativos el recurso anterior, una corrección parcial y el tipo de índice utilizado erróneamente como tipo de vértices.
7. Compilar con referencias reales, pasar las 59 suites y leer todos los recursos del paquete final para comprobar su preservación.

Evidencia y respaldo: `D:/TS3_Modding_Build/OFB/shadow_streams_0_30_11/`. El informe `research/stream_contract.json` registra las procedencias, claves y chunks activos. `verification.json` conserva las comprobaciones y hashes. La captura del usuario también queda archivada.

La habilidad computer-use no pudo inicializarse (`failed to write kernel assets … os error 3`); no se simula una observación en el juego. Tras instalar y reiniciar, la prueba manual debe verificar que la sombra permanece al terminar de cargar el objeto y al acercar/alejar la cámara.

## Referencias consultadas

- [Conversión TS2/TS3 y cuatro mallas por objeto](https://direct.modthesims.info/wiki.php?title=Tutorials:STF_Conversion_Tute_Step_10).
- [VBUF: tipos, formato y swizzle](https://modthesims.info/wiki.php?title=Sims_3:0x01D0E6FB).
- [IBUF: índices y codificación diferencial](https://modthesims.info/wiki.php?title=Sims_3:0x01D0E70F).
- [Generación de sunshadows y parámetros de posición](https://modthesims.info/t/584507).

La clasificación concreta de ambos buffers se contrasta con los recursos nativos completos, no se deduce únicamente del nombre de las etiquetas ni de la propiedad del wrapper.
