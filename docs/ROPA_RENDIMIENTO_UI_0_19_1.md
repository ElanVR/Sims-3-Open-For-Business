# Abren Negocios TS3 — candidata 0.19.1

19 de octubre de 2026. Corrección de carga inicial, selector y tres interfaces de ropa. Compilada contra las bibliotecas instaladas de TS3. Las pruebas locales ejecutan el código de producción con sustitutos explícitos del motor; no ejecutan TS3 ni certifican sus tiempos de carga, consumo de memoria o renderer.

## Causa de la pausa y cambios

La 0.19.0 importaba inmediatamente los atuendos de todos los Sims del mundo al elegir «Ropa adquirida». Para leer cada atuendo utilizaba `SimBuilder` y `OutfitUtils.SetOutfit`, que reconstruyen la apariencia y pueden cargar geometría y texturas. El registro de los menús volvía a solicitar importaciones; el catálogo también resolvía todos los diseños antes de abrir la ventana.

La 0.19.1 guarda la elección sin recorrer ni reconstruir el vestuario del mundo. Registra solamente los tipos de objetos que ofrecen accesos de ropa, mediante una tarea diferida. Al abrir un armario o una compra por primera vez, importa únicamente el hogar correspondiente, leyendo `SimOutfit.Parts` y `GetPartPreset`: esta migración no crea ningún `SimBuilder`. Cede entre miembros del hogar y se detiene si cambia el mundo. Conserva las prendas ya importadas y la elección guardada; no es necesario volver a elegir el modo ni reiniciar la colección.

El catálogo se obtiene por pestaña y filtro. Guarda claves de prendas e índices de diseño; lee el XML del diseño al seleccionarlo. Solo mantiene las miniaturas de la página visible y una vista previa. Construye un atuendo temporal al cambiar esa vista o aceptar una prueba, sin reconstruir todos los Sims ni conceder la ropa mostrada.

Esto elimina trabajo innecesario comprobado en el código. No se atribuyen todos los cierres del juego a esa causa: la confirmación de estabilidad y memoria con el catálogo instalado requiere probar esta candidata dentro de TS3.

## Tres diálogos distintos

Se extrajeron los diseños originales de los recursos EP3 `8C159255` (Probarse ropa), `8C159251` (Comprar ropa) y `8C159250` (Cambiar estilo de vestir), con sus marcos, botones, selección verde, estados desactivados, flechas y separaciones originales. Los recursos privados preservan los píxeles originales y su transparencia.

- **Probarse ropa:** panel compacto de 408 × 414; pestañas de parte superior, inferior y conjunto; cuadrícula, paginación, barra de desplazamiento y aceptar/cancelar. Una pieza separada puede usar un complemento temporal para mostrar un cuerpo completo; eso no compra prendas.
- **Comprar ropa:** panel de 603 × 495; vista previa, filtros de sexo/edad, pestañas de prendas, catálogo/cesta, añadir/quitar, cantidad, total y existencias en tiendas propias. Se pueden adquirir prendas para otras edades o sexos del hogar como licencias compartidas; no se instala un cuerpo incompatible en quien compra. Solo las prendas añadidas explícitamente forman la cesta. El pago existente sigue siendo quien cobra y entrega; cancelar el diálogo no cobra ni entrega nada.
- **Cambiar estilo de vestir:** panel de 554 × 570, con prendas adquiridas compatibles y vista previa. Las sugerencias usan la misma familia de panel con el título «Sugerir un atuendo». Conserva el cambio de ropa y cierre nativos de las cómodas.

Para el calzado separado de TS3, pulsa de nuevo la pestaña de partes inferiores. La categoría de ropa se elige antes del panel. En modo **CAS normal** se conserva el selector CAS existente.

**Diferencia pendiente con TS2:** la vista previa se dibuja con miniaturas nativas de atuendos o prendas de TS3. No es un maniquí 3D interactivo que se pueda girar. Se portearon los tres paneles y sus controles, pero esta diferencia impide presentarlos como una reproducción visual completa 1:1. No se abre CAS ni se crea un Sim oculto para simular esa vista.

## Error de cierre del selector

El ScriptError del 19 de octubre registró `ClothingCollectionDialog.Child → ClearImages → Choose`. En TS3, `EndDialog` destruye y anula la ventana antes de que `StartModal` devuelva el control. La versión anterior buscaba hijos de esa ventana al limpiar. Ahora desasocia las imágenes antes de destruirla y conserva referencias válidas para la limpieza; al regresar del modal solo consulta el estado administrado de la selección. Las pruebas reproducen expresamente ese orden nativo de cierre.

## Verificación y alcance

El informe de la distribución contiene las suites de regresión de caja, clientes, restaurante, probadores, inventario y retirada, más el flujo de los tres nuevos paneles y la auditoría de sus imágenes/layouts. El ensayo de importación incluye 300 Sims ajenos con 3000 atuendos: seleccionar el modo no los recorre y abrir el armario solo lee los tres atuendos del hogar de prueba, sin construir apariencias. Son contadores de llamadas con un sustituto del motor, no una medición de FPS o RAM de TS3.

El empaquetado parte de la 0.19.0 inmutable. Solo reemplaza el script y añade imágenes/layouts privados. Verifica por lectura independiente que los demás recursos de esa base siguen idénticos, incluidos modelos, rigs, CLIP, JAZZ y precios. No modifica partidas ni cachés del juego y no ejecuta el truco de retirada.

## Comprobación dentro del juego

1. Reinicia TS3 después de instalar; la notificación de carga debe decir **0.19.1**. Usa una copia de la partida para la prueba.
2. Si aún no existe elección guardada, selecciona «Ropa adquirida» y observa la pausa inicial. Si ya la elegiste, la optimización se aplica automáticamente.
3. Abre una cómoda: debe aparecer «Cambiar estilo de vestir» con la ropa adquirida. Cambia pestañas y páginas, acepta y luego repite cancelando.
4. Usa «Probarse ropa» en un perchero: comprueba el panel compacto, la elección, el cambio y el regreso normal del probador.
5. Compra en una tienda: añade dos diseños, revisa la cesta, quita uno y confirma. Paga en caja y comprueba la adquisición desde la cómoda. Cancela otra cesta y verifica que no aparece como adquirida.
6. Prueba filtros de otra edad/sexo, guarda/carga y revisa la colección compartida del hogar.

Diagnóstico: abre la consola con **Ctrl + Mayús + C**, escribe `ofbcloth dump`, pulsa Enter, cierra la consola y deja correr el juego. El registro incorpora `CLOTHING_IMPORT_PERFORMANCE` con atuendos/prendas leídos y milisegundos de la última importación; `CLOTHING_IMPORT` identifica el Sim. Ejecuta **Recoger_diagnostico.cmd** de esta distribución y adjunta el ZIP si hay una pausa excesiva, cierre o error de selección.

Las funciones de ropa y la retirada del mod se describen también en `FUNCIONES_Y_RETIRADA_0_19_0.md`. La 0.19.1 no altera el procedimiento de retirada.
