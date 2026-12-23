# Producto terminado de juguetería — candidata 0.35.11

El usuario informa que el juguete continúa hundiéndose al terminar. La corrección anterior de HoldPose no resolvía la dependencia entre el producto terminado y el esqueleto animado de la mesa.

## Causa comprobada en los recursos

ContainmentSlot_0, usado por el producto, era hijo de `slot_containment`, que a su vez depende de `blockmaterial_rot`. Los dos materiales usan aliases distintos (10 y 11), pero los tres aliases terminaban en ese mismo hueso móvil.

La escena original `o2a-toyBench-build-lowSkill-loop` sitúa slot_containment a 0.9990234375 metros durante el trabajo. Al finalizar Leave, WorkbenchAnimation.Dispose restablece el controlador de la mesa y el hueso vuelve a su bind, a 0.5600000024 metros. El producto baja exactamente 0.4390234351 metros al heredar ese movimiento, aunque conserve su propia pose correctamente.

## Corrección acotada

El alias de salida ContainmentSlot_0 se ancla al hueso raíz estable `b__ROOT__`, en la posición y orientación mundial originales de trabajo, convertidas al marco del mueble. Se actualiza también la matriz de ese único slot en RSLT. La altura no es una aproximación manual: procede del ANIM y CRES originales.

Los aliases 10 y 11 siguen unidos al mecanismo móvil. Todos los demás huesos, matrices de slots y flags permanecen iguales. Dentro de RSLT solo se escriben los 48 bytes de la matriz del contenedor de salida; el resto es idéntico. No se alteran modelos, clips, materiales, recetas, precios, cantidades, pagos, inventarios o interacciones.

Se conservan IDs de modelo y slot y el orden de los huesos. La corrección se aplica al recurso de la mesa, tanto para mesas existentes al cargar como para las que se coloquen después. La comprobación de ese comportamiento en una partida real sigue pendiente.

## Verificación

`tools/build_toy_output_03511.py` genera exclusivamente RIG y RSLT privados de ToyWorkbench desde la 0.35.10 exacta. `tools/verify_toy_output_03511.py` relee ambos recursos y reproduce los 1218 fotogramas de los doce clips de la mesa usando sus matrices serializadas, además del restablecimiento a bind. Hace 4621 comprobaciones: salida fija, movimiento de los dos materiales conservado, todos los otros huesos intactos y bytes RSLT ajenos a la matriz idénticos. Rechaza expresamente el recurso anterior porque cae más de 43 cm al restablecer la mesa.

Esta reproducción es geométrica y no ejecuta el motor TS3. Se exige compilación y regresión de 59 suites antes del empaquetado. El paquete completo conserva 6989 recursos: reemplaza RIG, RSLT y la DLL de versión, con los otros 6986 recursos idénticos. No hay textos nuevos ni cambios en las 23 STBL.

Etapa y evidencias: `D:/TS3_Modding_Build/OFB/toy_output_0_35_11/`. Instalar solo con TS3 cerrado, reemplazando el único package completo. No se modifican partidas. La prueba nativa pendiente es fabricar uno de cada juguete, dejar el producto al terminar y comprobarlo después de que el Sim abandone la mesa, además de guardarlo en inventario.
