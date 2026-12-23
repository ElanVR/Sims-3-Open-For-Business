# Tienda de ropa: «Comprar ropa» con interfaz nativa de TS3, y margen corregido en mascotas y peluquería — 0.38.8

Base: el paquete exacto de la 0.38.7. Peticiones del usuario (8/12/2026):

- «ahora haz lo mismo con la de Comprar ropa», como las ventanas de mascotas y peluquería;
- rediseño tras el primer banco:
  - Prendas/Cesta como pestañas con icono encima de la tarjeta;
  - cantidad y total centrados;
  - panel izquierdo ajustado a la nueva altura;
  - margen derecho estrecho, «una constante en las 3 UIs»;
- aprobación: «Ok, está bien, me agrada, solo aplica el fix del margen a las otras interfaces que re-creaste».

![Ventana nativa](ropa_interfaz_nativa_0_38_8.jpg)

## Qué cambia en «Comprar ropa»

La ventana convertida de TS2 se sustituye por una hecha con arte nativo de TS3. Se construye con `tools/build_clothing_buy_native_ui_0388.py`. Mide 712×536 y tiene la misma composición que las ventanas de mascotas y peluquería:

- **Marco y paneles.** Marco modal, brillo del título, paneles azules y tarjeta blanca.
- **Vista 3D.** Usa la placa de las fichas de adopción. Debajo está el control de cámara de CAS:
  - **+**: rostro;
  - **−**: cuerpo entero;
  - **flechas**: girar al Sim (nuevo).
- **Prendas / Cesta.** Son dos pestañas nativas de TS3 (SkewerTabControl, como las categorías de la ventana de mascotas) con iconos en lugar de texto, encima de la tarjeta.
- **Cesta.** La cantidad de prendas y el total van centrados bajo las pestañas.
- **Categorías.** Son los botones redondos de CAS: parte superior, parte inferior, conjuntos y calzado. Calzado es nuevo; antes compartía botón con la parte inferior.
- **Filtros.** Mujer/hombre y las 5 edades usan los botones de CASBasics.
- **Rejilla.** 8 fichas de 4×2, con el precio como descripción emergente. El paginador usa las flechas de ItemGrid y muestra «n / m» (nuevo).
- **Botones de acción.** «Añadir a la cesta» y «Quitar» usan los botones de la tienda del juego. «Quitar» lleva la descripción emergente «Quitar la prenda de la cesta».
- **Existencias.** Una barra verde muestra las unidades que quedan.

No hay textos nuevos: las 23 tablas de cadenas no cambian. Las descripciones emergentes reutilizan textos del catálogo o cadenas del propio TS3, que el juego ya traduce a todos los idiomas:

- **Sexo y edad:** los tooltips de CAS (`Ui/Tooltip/CAS/Basics:Female`, `Male`, `Toddler`, `Child`, `Teen`, `Adult`, `Elder`).
- **Pestañas:** «Tienda» y el contador «N prendas en la cesta».
- **Cámara:** «Ver rostro» y «Ver cuerpo entero». Las flechas de giro no llevan descripción, igual que en la peluquería.

Todas las imágenes son arte instalado del juego, salvo el anillo de la cámara, que ya iba en el paquete desde la ventana de mascotas.

## Margen derecho (las tres ventanas nativas)

El marco de diálogo de TS3 (`DialogDrawable`) tiene un borde más grueso a la derecha: 11 px de canto más 14 px de sombra. Los paneles terminaban en W−22, así que a la derecha quedaban 3 px de fondo claro frente a los 10 px de la izquierda.

Ahora los paneles terminan en W−35 en las tres ventanas. La ventana de ropa ya se construye así. Las de mascotas y peluquería se regeneran con sus mismos constructores, activando `MARGIN_FIX` (`tools/build_native_margins_0388.py`):

- **Mascotas.** El panel derecho y sus controles se desplazan 13 px a la izquierda. Los controles centrados se reajustan.
- **Peluquería.** La tarjeta se estrecha. La rejilla y el paginador se recentran, y la fila de zonas ◄ nombre ► se recoloca para no tocar la papelera.

Sin `MARGIN_FIX`, los dos constructores reproducen byte a byte los layouts de la 0.38.5 y la 0.38.7.

## Código

- **`ClothingCollectionDialog.cs`.** La compra abre `Elanvr.OpenForBusiness.ClothingBuy.NativeSelect` (base `0xD0FD6000`). Probarse ropa y cambiar estilo conservan sus ventanas. IDs nuevos:
  - `0x34` (contenedor) y `0x30`/`0x31` (pestañas);
  - `0x23`: calzado;
  - `0x61`: página;
  - `0x70`–`0x73`: cámara;
  - `0x100+n`: fichas;
  - `0x83`/`0x84`: barra de existencias.

  Las selecciones se redibujan después del clic.
- **`OFBLayoutLocalization.cs`.** Se quita la entrada de la ventana retirada. Sus textos los pone el código.
- **`Bootstrap.cs`.** Versión 0.38.8.

## Recursos

- Se sustituye la DLL.
- Se añade el layout nativo de ropa.
- Se sustituyen los layouts nativos de mascotas y peluquería por los de margen corregido.
- Se retiran el layout antiguo `Elanvr.OpenForBusiness.ClothingBuy` y las imágenes que solo usaba él.

El resto de recursos de la 0.38.7 se conserva byte a byte. El paquete es único y completo, sin DLL en Overrides.

## Validación

- **Banco de pruebas (escenario `clothing_buy_native`).** Ratón real, ejecución `20261208_100009`. Pasaron 23 de 23 comprobaciones y la aceptación devolvió la prenda. Se revisaron los cuadros del vídeo.
  - **Comprobaciones:** fichas, añadir ×2, páginas, giro, rostro/cuerpo, 4 categorías, filtros de sexo y edad, pestaña cesta, ficha de la cesta, quitar y pestaña tienda.
  - **Fallos de ejecuciones anteriores, corregidos:**
    - la vista 3D no cargaba porque se copiaba desde un XML de repositorio sin SceneMgrWindow;
    - la barra de existencias era invisible por un 9-slice más alto que la ventana.
- **Banco del margen.** Se revisaron los cuadros del vídeo en las dos ventanas.
  - **`pets_native`, ejecución `20261208_103207`.** Margen verificado y todos los controles responden. El único paso marcado (bajar la lista de capas) no tenía nada que desplazar porque la lista ya estaba al final; subir sí funcionó.
  - **`salon_native`, ejecución `20261208_110814`.** Pasaron 25 de 25 comprobaciones, incluidas las zonas ◄ ► junto a la papelera.
- **Textos de la ventana de ropa.** Las descripciones emergentes y el texto «Quitar» se ajustaron después del banco, solo con textos existentes. Usan la misma API nativa (`StringTable`) que ya usa el catálogo. Pendiente de verlos en partida.
- **Tests de interfaz de ropa del gate.** Ahora cubren la ventana nativa:
  - `run_clothing_ui_flow_tests.py`: 22 comprobaciones;
  - `run_clothing_ui_selection_tests.py`: 93 comprobaciones.

  Los dobles cargan controles anidados, pestañas TabContainer/SkewerTabControl y flags hexadecimales.
- **Puerta de regresión.** 59 suites.
- **Pendiente:** validación del usuario en partida.

## Conocido

- Las miniaturas de las prendas y la vista 3D aparecen progresivamente, mientras TS3 las genera.
- En la pestaña Cesta, las filas de filtros ocultas dejan un hueco encima de la rejilla.
- El separador entre la cantidad y el total es tenue sobre la tarjeta blanca.
