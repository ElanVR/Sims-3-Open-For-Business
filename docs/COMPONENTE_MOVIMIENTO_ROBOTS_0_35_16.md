# Componente nativo de movimiento — 0.35.16

La nueva revisión contrasta las definiciones de objeto OBJK, además del código C#. Los cuatro cuerpos de robot conservaban los componentes de un mueble donante: Transform, LotObject, Physics, Model, Sacs, Animation, Script y Location. Carecían de Steering y de steeringInstance. Añadir RoutingComponent mediante GameObject.AddComponent prepara la lógica gestionada; no añade el componente nativo definido por OBJK.

Se extrajeron los OBJK originales de MinorPetBirdLarge (0x02DC343F/0x48000000/0x98A9BD de FullBuild0_p10) y Shark (0x02DC343F/0x90000000/0x98B27C de FullBuild_p19). Ambos incluyen Steering 0x61BD317C y steeringInstance con control03 y valor Sim. Ninguno incluye componente Sim 0x22706EFA: el nombre del perfil no cambia su identidad a Sim. ComponentIds.kSteeringComponent y Metadata.ResourceComponentTypes.steeringInstance de los ensamblados nativos confirman las identidades de ambos campos.

La corrección añade ese componente y ese dato a los cuatro OBJK privados de los cuerpos. Conserva los datos anteriores en el mismo orden y los TGIs, mallas, rigs, clips, grafos y traducciones. Bootstrap solo cambia la versión visible/assembly a0.35.16. No se vuelve a cambiar el perfil de ruta ni su hilo; la última traza ya prueba que el hilo es correcto y la ausencia nativa es un defecto independiente.

RobotSteering03516Tool valida los cuatro recursos con S3PI, rechaza los originales, campo ausente, componente duplicado y control de datos incorrecto. Retirar exactamente lo añadido debe reproducir byte a byte el OBJK anterior. Un decodificador binario independiente comprueba el cambio exacto en los componentes/datos y la igualdad de la cola de TGIs. Los dos originales móviles son controles positivos sin identidad Sim. La lectura posterior del paquete compara todos los recursos conservados contra0.35.15.

Este defecto se demuestra en recursos reales y está corregido en la candidata. Las pruebas de estructura no prueban que Route.Start se acepte en TS3 ni certifican las animaciones al desplazarse. Tras instalar con TS3 cerrado, comprobar una unidad recién creada y una guardada, tareas y regreso, con ofbdebug on. Si la guardada conserva componentes nativos anteriores pero la nueva se mueve, será necesaria migración de los cuerpos transitorios; no reconstruir ni borrar robots del jugador por anticipado. La prueba del motor queda pendiente y debe registrarse como tal.

Los originales se leen únicamente de la instalación local del usuario. No se regeneran snapshots históricos. La instalación será un solo package completo.
