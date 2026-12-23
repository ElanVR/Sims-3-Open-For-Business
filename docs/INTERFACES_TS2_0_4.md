# Interfaz original de TS2 en TS3 — revisión 0.4.0

## Objetivo

Copiar las interfaces originales de **Los Sims 2 Abren Negocios**, incluyendo su tipografía, gráficos y distribución. El objetivo ya no es diseñar una interpretación con el aspecto de TS3. Esta revisión inicia esa sustitución; **todavía no es una copia completa ni una equivalencia 1:1 certificada dentro del juego**.

## Lo incorporado al paquete

- Indicador circular original de negocio: seis accesos, marco de rango y control de expansión.
- Los cinco paneles originales adyacentes: información, caja, empleados, fidelidad y herramientas de venta. Las consultas se abren a la izquierda del indicador como en TS2.
- Ventana original de contratación: candidato seleccionado arriba, lista de nombres a la izquierda, insignias y habilidades a la derecha, botón de contratar/quitar y controles de aceptar/cancelar.
- Árbol de ventajas con las cinco ramas en el orden original y las **25 imágenes originales**. La selección es provisional: aceptar gasta puntos; cancelar no los gasta. Quitar una selección intermedia también quita sus dependencias pendientes.
- Ventana original de precios por bandas, con siete segmentos, cara, etiqueta, aceptar y cancelar. Sus máscaras de clic respetan la transparencia para evitar que un segmento tape el área de otro.
- Las **21 imágenes originales** de insignias, con sus tres grados y paginación.
- Tipografía original **ITC Benguiat Gothic Bold** y tamaños de estilos utilizados por estas pantallas. Se convirtió la fuente local de Type 1 a OpenType CFF, sin cambiar la forma de sus 422 glifos ni sus anchuras. Se conservaron los estilos anteriores de TS3 y se añadieron identificadores exclusivos para el mod.

Los gráficos se extraen en modo de lectura de `EP3\TSData\Res\UI\ui.package` y `EP3\TSData\Res\Objects\objects.package` de tu instalación. El magenta que TS2 trata como transparente se convierte a transparencia real. Los botones se separan en sus estados originales; no se redibujan. El paquete de esta revisión contiene 221 recursos PNG derivados de esas imágenes, una fuente y siete hojas de estilos con el contenido anterior preservado.

## Lo que sigue pendiente de copiar

- Diálogos de precio personalizado de un producto, salario y uniformes.
- Confirmaciones y selectores secundarios que todavía recurren a ventanas nativas de TS3.
- Algunos elementos dinámicos, como el relleno de las gráficas de caja y la consulta avanzada del negocio, aún requieren reproducir sus estados originales.
- Integración del modo mayorista con Construir/Comprar. Su botón original está visible y deshabilitado; ya no abre una acción distinta.
- Verificación visual dentro de TS3: carga de la fuente, escalado, retratos, foco, clics y posición frente al HUD del juego. Las vistas previas son renders estáticos del paquete, **no capturas de una partida**.

Los Sims mostrados en los retratos y los valores de habilidades proceden de TS3. Se conservan los equivalentes nativos acordados para sus objetos y criaturas. Las mecánicas pendientes del port general siguen documentadas en el manifiesto; cambiar el aspecto no las completa.

## Prueba manual

1. Abre una copia de tu partida y entra en **Negocio…** desde el teléfono o la computadora.
2. Revisa los cinco paneles desde el indicador circular. Comprueba en particular que las letras se vean como las de TS2 y no aparezcan en blanco.
3. Abre contratación. Selecciona un candidato desde su nombre, revisa el retrato y marca otra contratación. Cancelar debe mantener el personal actual.
4. Abre ventajas. Comprueba todas las ramas; si tienes puntos, selecciona dos niveles consecutivos y desmarca el primero. Ambos deben desmarcarse. Cancelar debe mantener los puntos.
5. En la caja, abre **Ajustar el precio a todo** y pulsa los siete segmentos. La cara y el nombre deben corresponder a la banda seleccionada. Cancelar debe mantener los precios.
6. Cambia de Sim y abre otra ventana del juego para comprobar que el panel deja pasar los clics y se oculta durante los diálogos modales.

Una captura de cada pantalla permitirá comparar el resultado real con tus referencias originales. Si aparece un error, conserva el `ScriptError` más reciente.

## Compilación reproducible

Los archivos originales del juego no se modifican. El ZIP de código no incluye imágenes ni fuentes originales; para reconstruir este paquete se necesita tu instalación local de TS2 y las bibliotecas de TS3.

1. Instalar Pillow y FontTools en el entorno de Python; el conversor también busca FontTools en `build/python_lib`.
2. Ejecutar `tools/extract_ts2_ui_assets.py` y `tools/convert_ts2_font.py`.
3. Ejecutar `tools/build_ts2_layouts.py`. El generador antiguo `build_business_layouts.py` pertenece al diseño anterior; no se debe ejecutar como generador de esta revisión.
4. Compilar con `compile.py --refs <directorio de bibliotecas originales de TS3>`.
5. Ejecutar `tests/run_tests.py --refs <mismo directorio>`, `package_mod.py` y `tests/verify_package.py <directorio de salida>`.
6. Generar las vistas estáticas con `tools/preview_ts2_layouts.py`.

Las comprobaciones de compilación, lógica y formato no ejecutan el simulador de TS3. La fuente y las hojas de estilos también necesitan confirmarse en la prueba manual. En los paquetes instalados de este equipo no se encontró otro recurso de fuente/estilos que compita con esta revisión; futuros mods que reemplacen esas hojas pueden requerir combinarlos.

## Referencias técnicas

- [Catálogo de formatos de TS2](https://modthesims.info/wiki.php?title=List_of_Sims_2_Formats_by_Type).
- [Formato de layouts de TS2](https://modthesims.info/wiki.php?title=00000000).
- [Descripción del contenedor MXF por quien lo descifró](https://community.simtropolis.com/forums/topic/228-discovery-file-formats-the-unknown-formats-edirabae-etc/?page=2&tab=comments).
- `FontStyle.ini`, layouts y atlas de tu instalación de TS2; enums de controles y tipos de fuentes de las bibliotecas locales de TS3.

Las notas 0.2 y 0.3 incluidas en el código son registros históricos del diseño anterior.
