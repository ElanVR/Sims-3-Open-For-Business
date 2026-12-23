# Abren Negocios TS3 — candidata 0.19.0

19 de octubre de 2026. Compilada contra las bibliotecas instaladas de TS3. Las pruebas automáticas comprueban código de producción con sustitutos explícitos de las API nativas; no ejecutan TS3, sus rutas, su renderer ni un guardado real. La validación visual y de partida la hace el usuario.

## Ropa adquirida o CAS normal

Al cargar la partida por primera vez con esta versión aparece una elección que se guarda **en esa partida**:

- **Ropa adquirida:** colección de prendas y diseños compartida por unidad doméstica. Las prendas se filtran por categoría, edad, sexo y especie compatibles. Se importan los atuendos que los Sims ya tenían; no se regala el catálogo completo. Cada edad se importa una sola vez, incluidos Sims nuevos o que crecen.
- **CAS normal:** conserva el selector CAS de compras y los accesos nativos del juego. No activa las restricciones ni una colección adquirida.

En modo adquirido, las cómodas, el menú personal de ropa, los probadores y los accesos de planear ropa del pedestal, casa de hadas, tráiler y cambio de imagen personal abren una selección propia sin CAS. Usa Conjunto / Parte superior / Parte inferior / Calzado, las flechas de página y ✓. Pulsar una prenda ya seleccionada la desmarca. El armario muestra solamente lo adquirido; en la tienda aparece el catálogo compatible. El diálogo utiliza imágenes originales de la selección de TS2 con controles nativos de TS3 y una miniatura del conjunto, no el control 3D del maniquí ejecutable de TS2.

Se pueden comprar piezas sueltas y combinarlas después. Se adquieren **al pagar**; cancelar o abandonar la cesta no entrega prendas. Comprar para otro miembro entrega las prendas a la misma colección del hogar y, cuando se forma un conjunto, al armario nativo del destinatario. La ropa interior tiene colección y predeterminado propios: su soporte de vestuario usa Sleepwear de TS3 sin reemplazar el pijama predeterminado.

Los uniformes laborales, disfraces temporales y cambios automáticos de necesidades del motor siguen usando sus categorías nativas. Los editores de depuración y los CAS de otros mods no se interceptan. El servicio de estilismo de TS3 conserva su flujo existente; esta candidata no reemplaza ese servicio por un salón TS2.

## Tiendas y probadores

- Una sugerencia selecciona categoría y cliente, pasa por aceptación/rechazo comercial y conserva la consideración independiente. Se resuelve fidelidad y práctica de ventas; no fija el interés a 99 ni compra automáticamente por aceptar el social. La interacción conversacional base sigue siendo el adaptador nativo TS3.
- La exploración varía sus fases y puede continuar por el probador. No todas las compras requieren probarse ropa. La elección autónoma usa el controlador comercial original convertido; la probabilidad específica de probarse ropa no se presenta como una reproducción demostrada del ejecutable TS2.
- La prueba manual recoge prendas, entra en una cabina libre, muestra la ropa frente al espejo, vuelve a cambiarse y devuelve el prop al perchero. Se añadieron los tres movimientos originales de espejo y la devolución invirtiendo el original clothesGet. La rama autónoma conserva su atuendo, como en la lógica original. No consume existencias. Si no hay espejo alcanzable, continúa el regreso y la restauración.
- Conserva los filtros originales comprobados para infancia y categorías durante embarazo. Se recuperan visibilidad, atuendo, huellas de ruta y objetos temporales al cancelar o cargar una partida.
- En un solar comunitario **sin propietario completo**, coloca percheros del mod y al menos una caja del mod sobre una superficie. Se configura una tienda pública interna y se genera un dependiente nativo cuando hay visitantes. No requiere abrir un negocio de un hogar. No hay inventario finito ni ingresos para un propietario jugador. Usa el circuito de caja existente.
- Tarifas públicas por prenda: diario §200, formal §400, pijama §75, bañador §150, deporte §50, interior §100 y exterior §300 con Estaciones. En un negocio propio manda el precio configurado del perchero.
- La reposición usa la rama Lua original de ropa: §200/196/190/182/172/160 por unidad para los seis niveles mayoristas. La confirmación muestra unidades financiadas y total. El mueble reduce su valor con las prendas faltantes. Los dos percheros básicos pasan a §2.500 de catálogo según EP3; los prémium conservan §5.000.
- Se copiaron los cambios finales de necesidades comprobados de los probadores y se registran los resultados románticos. Se conserva embarazo, celos y efectos nativos TS3. Los sistemas STR/LTR, personalidad y aspiraciones tienen diferencias de motor; no se afirma equivalencia exacta de toda la psicología TS2. El audio, los rostros y algunos materiales de los probadores siguen adaptados.

## Retirar el mod de la partida

Este comando **sí elimina los negocios, objetos y datos del mod** del mundo cargado. No se ejecuta automáticamente. Conserva una copia anterior y trabaja en una copia de la partida. No borra archivos, prendas del catálogo instalado, atuendos nativos guardados ni otras partidas.

1. Abre la consola con **Ctrl + Mayús + C**.
2. Ejecuta `ofbuninstall status`, cierra la consola y deja correr el juego. Guarda un diagnóstico del número de objetos, acciones y mundos conocidos.
3. Si utilizaste el mod en destinos de viaje, visita cada uno y ejecuta `ofbuninstall world`. Esto limpia ese mundo, conservando la configuración para continuar con los demás. También debes revisar mundos donde pudiste colocar objetos del mod sin registrar un negocio: un mundo descargado no puede inspeccionarse desde el actual.
4. Regresa al mundo principal y ejecuta `ofbuninstall`. Cierra la consola y acepta **Preparar retirada** en el diálogo. Deja correr el juego hasta recibir el mensaje de finalización.
5. El comando cancela acciones propias, recupera Sims, devuelve mercancías sin pagar, conserva contenidos nativos, restaura menús originales y retira objetos, posturas, interacciones y el registro persistente. Si falla una recuperación o quedan acciones, **se detiene sin borrar el registro** e informa del bloqueo. No retires el paquete en ese caso.
6. Al recibir **Retirada completada**, usa **Guardar como** en una ranura nueva, sal normalmente y retira `Elanvr_OpenForBusiness_TS3.package` de Mods/Packages. Conserva la partida anterior y el paquete de respaldo por si necesitas recuperarlos.

`ofbuninstall help` muestra la ayuda. El comando no puede limpiar mundos que no estén cargados ni certificar referencias desconocidas en archivos de viaje nunca registrados. Para quitar el paquete de una instalación con varias partidas, prepara cada partida que quieras seguir usando. No se ejecutó esta limpieza en la partida del usuario.

## Pruebas dentro de TS3

En una copia de la partida:

1. Seleccionar Ropa adquirida; abrir una cómoda y comprobar que no abre CAS ni permite prendas del catálogo sin comprar.
2. Comprar una parte superior y una inferior, pagar y combinarlas desde otra cómoda con un Sim compatible del mismo hogar. Guardar/cargar y repetir. Cancelar otra compra y comprobar que no concede sus prendas ni conserva el cobro.
3. Probarse ropa con espejo, cancelar dentro de la cabina y repetir; comprobar el regreso al atuendo anterior y que no baja el stock.
4. Comprar en un solar comunitario sin propietario con perchero y caja; comprobar dependiente, tarifa, cola y finalización del pago. Después repetir una compra en un negocio propio, también con mercancía ordinaria o un restaurante en el mismo solar.
5. En **otra copia desechable**, probar `ofbuninstall`, guardar con otro nombre, salir, quitar el paquete y cargar esa copia. Comprobar Sims, objetos nativos y menús de ropa. El éxito de las pruebas locales no sustituye este ensayo real de desinstalación.

Diagnóstico: `ofbcloth dump` para selección, colección, stock y probadores; `ofbtest start 3` para observar caja; `ofbtest dump` para su instantánea y `ofbtest stop` para dejar de observar. Escribe un comando por vez, cierra la consola y deja correr el juego. Ejecuta **Recoger_diagnostico.cmd** de esta distribución para recoger los logs. Ninguno de estos comandos de diagnóstico prepara una prueba destructiva ni genera Sims de prueba.

## Conservación de la base aprobada

Se parte del paquete 0.18.0 inmutable. Se cambia el script, se añaden recursos privados de UI/espejo/devolución y se corrige solamente el campo de precio de dos OBJD. Los meshes, rigs, CLIP y JAZZ anteriores, incluida caja, billete, bolsa y restaurante, se conservan byte por byte. No se modificaron partidas ni se controló el juego.
