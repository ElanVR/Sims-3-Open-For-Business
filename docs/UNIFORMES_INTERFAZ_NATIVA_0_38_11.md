# Empleados: «Planificar uniforme de trabajo» con interfaz nativa de TS3 — 0.38.11

Base: el paquete exacto de la 0.38.10. Peticiones del usuario (8/12/2026):

- «Bien, ahora haz lo mismo con la interfaz de Planificar Uniforme de Trabajo por favor»;
- icono de la pestaña «Ropa interior»: «Icono de bañador de TS3».

![Crear y Guardados en el juego](uniformes_interfaz_nativa_0_38_11.jpg)

## Qué cambia en la ventana

La ventana convertida de TS2 (765×615) se sustituye por una hecha con arte nativo de TS3 (712×536). Se construye con `tools/build_uniform_native_ui_03811.py`. Sigue el mismo esquema que peluquería y ropa, con el margen derecho a W−35.

- **Título** en el brillo superior, con el nombre del empleado (o del uniforme elegido) debajo, como el nombre del cliente en peluquería.
- **Izquierda.** Vista 3D sobre la placa de miniatura y el control de cámara de CAS: detalle, cuerpo entero y giro a izquierda y derecha.
- **Crear / Guardados.** Son pestañas sobre el borde superior izquierdo del panel, como tienda y cesta en «Comprar ropa» (TS2 las tenía a la derecha; el usuario pidió alinearlas con las otras ventanas).
  - Crear lleva el icono de ropa diaria de CAS.
  - Guardados lleva el icono de guardar de CAS.
- **Categorías.** Siete pestañas verticales a la izquierda de la tarjeta, como en peluquería, con los iconos blancos de CAS:
  - peinados, diario, formal, ropa interior, pijama, bañador y deportivo;
  - ropa interior usa el icono de bañador, porque el CAS de TS3 no tiene esa categoría.
- **Tipo de prenda.** Botones redondos de CAS: parte superior, parte inferior, conjuntos y calzado. Calzado tiene su propio botón.
- **Guardar y borrar.** Son los botones de cristal del panel de ropa de CAS, al final de la primera fila. Guardar se ve en Crear y Borrar en Guardados.
- **Guardados.** Se ocultan las categorías y la tarjeta se estira 40 px sobre su columna, a petición del usuario; la rejilla y el paginador siguen centrados y Borrar queda en el extremo derecho.
- **Rejilla.** 12 fichas cuadradas (4×3) por página. El paginador «n / m» con flechas sustituye a la barra deslizante.
- **Aceptar y cancelar.** Van en el saliente inferior del marco.

No hay textos nuevos: las tablas de cadenas no cambian.

Diferencias con TS2:

- **Ya aprobadas en otras ventanas:**
  - fichas cuadradas;
  - paginador «n / m»;
  - calzado en un botón aparte;
  - anillo de cámara con giro (antes, botón lateral/frontal);
  - pestañas Crear / Guardados a la izquierda, al estilo de «Comprar ropa»;
  - nombre bajo el título.
- **Nueva:** icono de bañador en «Ropa interior», elegido por el usuario.

## Código

- **`BusinessUniformDialog.cs`.**
  - Abre `Elanvr.OpenForBusiness.Uniform.NativeSelect` (base `0xD0FD9000`) con los mismos IDs relativos.
  - Nuevos: `0x23` calzado, `0x34` contenedor de pestañas (`0x30` / `0x31` son `TabControl`) y `0x58` texto de carga de la vista 3D.
  - 12 fichas por página (`PerPage`).
  - El orden de dibujo viene del layout; la pestaña de categoría elegida se trae al frente.
- **`OFBLayoutLocalization.cs`.** Se quitan las entradas de la ventana retirada.
- **`Bootstrap.cs`.** Versión 0.38.11.

## Recursos

- Se sustituye la DLL.
- Se añade el layout nativo.
- Se retiran el layout antiguo `Elanvr.OpenForBusiness.Uniform` y las 95 imágenes de TS2 que solo usaba él.

El resto de recursos de la 0.38.10 se conserva byte a byte: 8056 recursos. El paquete es único y completo, sin DLL en Overrides.

## Validación

- **Generador del layout.**
  - Están todos los controles que usa el controlador.
  - No hay IDs duplicados.
  - Todas las imágenes son arte instalado de TS3.
- **Compilación** y **puerta de regresión**: 59 suites PASS.
- **Prueba de empaquetado** en carpeta temporal: PASS. Recursos conservados byte a byte; sin referencias del código a lo retirado.
- **Banco de pruebas `uniform_native`, ratón real** (`tools/bench_mouse.py`), ejecución `20261208_195126`: PASS, 29/29 comprobaciones.
  - Recorre fichas, páginas, giro, detalle/cuerpo, los 4 tipos de prenda, las 7 categorías, guardar, pestañas Crear / Guardados, un uniforme guardado, borrar y aceptar.
  - Cuadros revisados: pestañas a la izquierda; en Guardados la tarjeta cubre la columna de categorías; las miniaturas muestran el color aplicado.
  - Una ejecución anterior (`20261208_194235`) terminó con el cierre de TS3 durante la carga del solar, antes de abrir la ventana, con C: casi lleno; la repetición pasó.
- **Pendiente:** validación del usuario en partida.
