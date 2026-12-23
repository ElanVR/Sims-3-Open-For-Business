# Prueba manual de Abren Negocios 0.3.0

La revisión está instalada en este equipo. La copia anterior y la caché se conservaron en `outputs/Instalacion_OFB_0.3.0_20261007_141728`. Se abrió TS3 y se observó el menú principal; todavía no se verificaron las pantallas del negocio dentro de una partida cargada. El usuario realiza las pruebas en pantalla.

## Recorrido recomendado

1. **Apertura:** en casa, computadora/teléfono → **Negocio → Abrir Negocio en Casa**. En el Sim: **Smartphone → Negocio**. Cancelar debe conservar el estado anterior; confirmar debe mostrar el indicador circular. Si la partida ya tiene negocio, aparecerán Contratar/Cerrar y no hace falta eliminarlo para probar los paneles.
2. **Indicador y consultas:** pulsa cada uno de sus seis iconos. Clientes, Empleados, Caja, Información y Herramientas deben aparecer a su izquierda. Ventajas usa una ventana más grande. Minimizar oculta los controles; volver a pulsar los recupera. Comprueba que retratos y textos no se solapen.
3. **Contratación:** usa **Contratar empleados para este solar**. Revisa retrato, salario, ocupación, habilidades e insignias. Selecciona dos candidatos: ambos deben quedar marcados. Cancelar no contrata. Confirmar contrata la selección, sin superar ocho empleados contando los que ya existan. Las pestañas del panel de empleados deben mostrar los mismos datos.
4. **Productos:** en Herramientas, elige un nivel y pulsa **Poner a la venta**. Haz clic en un objeto decorativo sencillo, vacío y sin usar; vuelve a hacer clic para retirarlo. Pulsa Esc y comprueba que puedes volver a abrir menús normales del mundo. Prueba también salir de la herramienta cambiando de Sim.
5. **Caja:** usa una caja de compra de Trotamundos o Movida en la facultad sobre una encimera. Deben aparecer **Ser personal de Caja** y **Ajustar el precio a todo**. Este último debe abrir siete botones en semicírculo, una cara y el ejemplo de margen. Cancelar conserva precios; aceptar los aplica.
6. **Empleados presentes:** revisa el pequeño indicador sobre su cabeza, también al mover la cámara. Debe desaparecer si salen del solar o termina su turno. Su posición y escala todavía necesitan confirmación visual.
7. **Cierre con cartel:** cerrar al público debe detener visitas nuevas y permitir que paguen los que ya estaban esperando. El personal puede continuar limpieza/reposición. Enviar personal a casa termina el turno. Si un pago tarda demasiado, sigue existiendo el límite de paciencia de la cola.

**Cerrar Negocio desde el teléfono elimina el negocio doméstico después de confirmar.** Es una operación diferente del cierre al público con cartel. Para esta primera revisión conviene probarla al final o en otra copia de la partida.

## Resultados útiles

Una captura de la ventana que falle y la acción inmediatamente anterior suelen bastar. Los casos prioritarios son: panel lateral, candidatos de contratación, selector de precios y productos marcados. Si se produce una excepción, conserva el `ScriptError` más reciente de la carpeta de usuario y envía su nombre.

La revisión sigue siendo experimental. El port completo, los uniformes, el restaurante con mesas, el reportero y el modo mayorista de Comprar todavía están pendientes. No se deben interpretar las comprobaciones externas como una prueba de todo el simulador.
