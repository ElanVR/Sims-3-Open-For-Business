# Mercancía, agotados y empleados — 0.6.0

## Referencias comprobadas

Se revisaron los paquetes locales de TS2 EP3 y sus modificaciones en EP9. El objeto de agotado pertenece al grupo `7F905E60`: incluye `Set Graphic`, `Visibility Hide/Unhide SO`, `Verify Containment` y `Replace Item Snap Into`. El controlador comercial (`7F7DD023`), las rutinas de caja (`7FA083E3`) y `Business - Employee Motive Exits` completan la separación entre mercancía, compra y trabajo. Es un análisis del bytecode disponible; las primitivas del motor no se han descompilado íntegramente.

La [guía oficial de Prima](https://www.scribd.com/document/53211579/The-Sims-2-Open-for-Business-Prima-Official-eGuide) confirma el código visual: artículos marcados amarillos, otros oscurecidos y agotados translúcidos. El catálogo excluye artículos incompatibles mediante gris. También diferencia selección y pago; las compras abandonadas recuperan mercancía fabricada o su coste mayorista al limpiarlas. No respalda pintar verde/rojo todos los objetos del solar. El [Readme oficial de EA](https://oldgamesdownload.com/manual/the-sims-2-open-for-business-windows-readme-english/) documenta el modo comercial y las órdenes de empleados.

## Qué cambia en el paquete

### Carteles originales

Se convirtieron las mallas de suelo, estante, encimera, pared y techo de tu instalación, junto con la textura original de la bolsa tachada. Cada variante tiene recursos de objeto y modelo propios, y utiliza la clase `RestockSign`. El cartel muestra el nombre del artículo agotado y permite **Reponer mercancía**. Se crea automáticamente: no hace falta comprarlo ni colocar un marcador genérico.

El cartel conserva la referencia del expositor y su ranura. La variante de encimera adapta su altura al punto de anclaje de TS3. Los carteles provisionales de versiones anteriores se sustituyen al cargar.

### Seleccionar, reponer y pagar

1. El cliente examina y elige el producto.
2. Esa unidad sale del expositor y queda guardada como mercancía pendiente de pago. El cartel ocupa su puesto inmediatamente.
3. Un reponedor puede colocar otra unidad en ese mismo puesto mientras el primer cliente espera.
4. La caja transfiere al cliente la unidad que eligió y cobra su precio reservado. El artículo recién repuesto continúa disponible.

Cada unidad conserva su identidad, estado y precio. Una cesta puede contener varias unidades del mismo puesto si se ha repuesto entre selecciones. El límite actual sigue siendo tres artículos. Un fallo de inventario cancela el cobro y conserva la mercancía pendiente; una compra completada no vuelve a cobrarse.

La limpieza de compras abandonadas se liquida automáticamente en esta revisión: un objeto fabricado vuelve al inventario familiar del propietario; uno del catálogo reembolsa su coste mayorista y se elimina. El expositor continúa agotado. Las devoluciones que fallen conservan una referencia persistente y se reintentan. **Todavía falta el objeto físico de bolsa abandonada y su animación de limpieza.**

### Ubicación exacta

La reposición utiliza la ranura original de la superficie o las coordenadas y orientación originales del objeto de suelo. Se eliminó la búsqueda de un punto cercano. Si la ranura está ocupada, desapareció el expositor o el lugar está bloqueado, la reposición falla sin cobrar; no traslada el producto a otro lugar.

### Modo de venta

Los colores permanecen mientras está activa la herramienta, incluso sin pasar el cursor. Los productos del catálogo agotados muestran una vista translúcida de su modelo original. Al salir, se restauran colores, opacidad y las huellas de colocación. La recuperación al cargar retira cualquier vista temporal guardada. Cuando un producto fabricado no tiene una plantilla visual segura, se muestra su cartel translúcido.

Esta herramienta opera en **Vivir**. La integración con el catálogo de Comprar y sus precios mayoristas sigue pendiente; no se presenta como terminada.

### Teléfono

Las cuatro opciones de **Negocio…** se registran en las interacciones del celular del inventario. Ese es el menú que usa el icono del HUD y también el submenú nativo de Smartphone al pulsar el Sim. Se retiran las rutas propias duplicadas; se conservan las interacciones de teléfono de otros sistemas.

### Trabajo y necesidades

El cajero bloquea las conversaciones ajenas mientras atiende, conserva la sincronización del cliente que paga y filtra las conversaciones que otros Sims intentan iniciar con él. Una necesidad física urgente libera su autonomía local para atenderla. Conserva acceso al solar y suspende la autonomía mundial que podría enviarlo a casa.

Al mejorar esa necesidad, retoma su asignación en el siguiente mantenimiento. La acción de comer, dormir, usar el baño o ducharse puede terminar antes de volver a caja. Las emergencias continúan permitidas. El descanso manual mantiene su duración.

**El regreso automático y el bloqueo adicional de conversaciones durante una pausa por necesidades son políticas solicitadas para TS3; no equivalen exactamente al descanso libre de TS2.** Los umbrales usan los motivos de TS3. Los tiempos y unidades de los dos motores no son idénticos.

## Prueba dentro del juego

1. Con el propietario y el negocio abierto, activa el modo de venta. Comprueba el amarillo persistente y el oscurecimiento; sal con Esc y confirma que los colores vuelven a la normalidad.
2. Observa un cliente elegir un artículo: debe aparecer el cartel **antes** del pago.
3. Repón ese puesto mientras el cliente espera. Al pagar, el nuevo producto debe seguir allí.
4. Repite con un objeto sobre una ranura lateral de encimera o estante. Comprueba su posición y rotación, además de un artículo de pared.
5. Intenta reponer una ubicación bloqueada. Comprueba que no se cobra ni se mueve el producto a otro punto.
6. Abre el celular desde el icono inferior y desde tu Sim. Confirma que aparece **Negocio…** una vez en cada menú.
7. Proporciona baño y comida a un empleado. Observa una necesidad urgente, su atención y su regreso al mismo puesto; prueba que otro Sim no lo retiene conversando.
8. Guarda y carga una copia de prueba con un puesto agotado. Confirma que se conserva el cartel y permite reponer.

## Verificación y límites

Se compila contra tus bibliotecas de TS3. Las pruebas de flujo ejecutan los métodos de recogida, reposición y pago del código de producción con objetos, inventarios y colocación simulados. Las mallas empaquetadas se vuelven a leer y contrastar con las originales, sus índices y sus coordenadas UV. Estos controles **no ejecutan el simulador de TS3**.

La apariencia y el anclaje de las cinco variantes necesitan tu prueba real. Los carteles convertidos todavía no tienen las sombras dinámicas de TS3; se omitieron los planos de sombra propios de TS2. No se afirma equivalencia visual o funcional completa de toda la expansión.
