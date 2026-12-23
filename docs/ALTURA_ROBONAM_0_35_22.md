# Altura de RoboÑam — 0.35.22

El usuario confirmó que el Centinela vuela correctamente con la 0.35.21 y autorizó continuar. La evidencia está en `.project/sentry_flight_confirmation_03521.json`. Esta confirmación corresponde a su vuelo; no certifica individualmente todos sus casos de ciclo de vida.

La candidata 0.35.22 extiende el mismo principio únicamente a RoboÑam (receta 17). El Centinela mantiene su rig, grafo y clips privados de la 0.35.21. Los robots terrestres conservan sus perfiles. La reserva inmediata es el paquete completo 0.35.21, SHA256 `8b5c446beaf179767d0c6aea032f122d2f776faae2dcd24ba52d79759b65087c`.

RoboÑam conserva un solo objeto visible, con su hilo, Steering, navegación, identidad, materiales y ranuras originales. Un hueso privado `OFB_munchie_hover_lift` se añade al final del rig, entre `transformBone` y `OFB_attachment`; los 33 índices anteriores permanecen intactos. Su elevación de 1.310240507 m se deriva del propio LoopWalk: altura de reposo del cuerpo 0.054477494 m, altura de vuelo original 1.364717996 m.

Se compensa esa elevación en la traslación Y de OFB_attachment en los 25 clips: diez fases del robot, tres de transportar comida y doce de depositarla. Así se conserva la escena original sin sumar dos veces la altura. Todos los otros bloques de curvas se copian sin recuantizarlos. No se cambian duraciones, eventos, IK, prioridad normal 10000, mezclas ni transiciones del grafo. El lector independiente s3pi comprueba sus 82 bloques.

La comprobación independiente recorre los 1357 fotogramas y todos los huesos anteriores, incluidas las dos ranuras. El error máximo de posición es 1.32e-11 m y el de rotación es 0; 118220 comprobaciones pasan. La ranura ContainmentSlot_1, donde se ancla la comida, conserva su trayectoria en todas las fases. No se modifica la lógica de demanda, pago, reserva, creación de comida ni elección de destino.

WorkbenchMunchieHover selecciona exclusivamente un cuerpo 17 vivo y perteneciente a su base. Aplica el rig privado antes de adquirir la escena y restaura el original después de disponer el driver, sin sobrescribir una escena sucesora. Se conserva la preparación oculta y revelación posterior a Start/On. El diagnóstico, solo con ofbdebug, registra MUNCHIE_LIFT_RIG, carrySlotHeight y clips/prioridades; libera el observador nativo mediante Dispose. El perfil del Centinela sigue pasando sus comprobaciones de selección y código compilado.

Se mantienen las reparaciones espaciales y de Construir/Comprar de la 0.35.20. No se crean Sims, controladores invisibles ni modelos hijos. No se cambian las opciones de ruta, LocomotionConfig, prioridades ni posiciones en cada fotograma.

El paquete completo añade 27 recursos privados: un RIG, 25 CLIP y un JAZZ. Sus 7007 recursos anteriores ajenos a la DLL, incluidos todos los del Centinela, se conservan byte a byte. No hay texto visible nuevo; las 23 traducciones anteriores permanecen idénticas.

La compilación, las pruebas dirigidas y las 59 suites comprueban código y recursos con fronteras nativas simuladas. No certifican el render, la navegación ni la colocación de comida dentro del juego. La prueba inicial debe hacerse sin guardar, con ofbdebug on: encender RoboÑam, dejar que una demanda real de comida inicie su encargo, observar la altura al viajar vacío y con comida, su entrega y regreso; comprobar también apagado y cambio de modo. Si falla, restaurar el paquete completo 0.35.21 con TS3 cerrado.
