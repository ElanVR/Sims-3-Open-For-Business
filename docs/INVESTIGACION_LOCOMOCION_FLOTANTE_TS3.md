# Locomoción flotante nativa de TS3 y su aplicación a los robots

Investigación del23de noviembre de2026. Se estudiaron veinte tipos de los ensamblados locales, tres rigs nativos, seis CLIP de locomoción y los rigs/clips de los dos robots voladores del paquete0.35.18. La evidencia y sus hashes están en `D:/TS3_Modding_Build/OFB/hover_native_research_2026_11_23/`. No se ha sustituido el paquete ni ejecutado un nuevo movimiento en TS3 durante esta investigación.

## Resultado principal

El patrón nativo combina definición de objeto, lógica de rutas, estilo de locomoción, un rig preparado para acumulación de movimiento y clips compatibles con ese rig. La altura no se resuelve simplemente dando prioridad a una pose. Los robots tienen Steering, pero usan Walk/Adult/Male/Human sobre sus rigs originales convertidos. Los ejemplos nativos eligen estilos y rigs específicos. Esa diferencia se demuestra en los archivos; no certifica por sí sola la causa única de todos los defectos visuales ni una corrección ya funcional.

## Flujo del tiburón

1. El OBJK del tiburón tiene Animation, Sacs y Steering con steeringInstance=Sim. No incluye el componente Sim: sigue siendo un GameObject.
2. MarineLifeBase devuelve ScriptExecuteType.Threaded. Su Simulate ejecuta UpdateState y DoRoute desde su propia tarea. OnStartup añade MarineLifeRoutingComponent.
3. Make establece shark_rig mediante AnimationUtil.SetRig. TryToPlaceAndFadeIn busca un lugar válido y añade el offset inicial configurado, por defecto1m. Esto describe ese método de aparición, no una altura fija universal para todos los tiburones.
4. MarineLifeRoutingComponent usa clasificación17408 y RouteAsShark. También configura restricciones, evitación y planificación. No son opciones para aplicar sin cambios a un robot terrestre: contienen semántica marina.
5. Shark crea rutas circulares o de recorrido libre con coordenadas tridimensionales. MarineLifeBase puede insertar un enlace al inicio, teselar a segmentos máximos de1m y sustituir el recorrido activo para continuar sin interrupciones.
6. FollowRouteAction selecciona MarineLifeSteeringAdaptor. Este devuelve RouteAnimationSpec(Shark,32,0,17408), que llega a Route.Start mediante RouteContext/SteeringAdaptor.
7. LocomotionConfig define Shark con shark_turn_and_go, shark_swim y shark_turn_and_stop. Los tres controladores declaran rig=shark_rig y clips o_sharks_swimAround_*_shark. El seguidor y las animaciones pertenecen al mismo mecanismo.

## Flujo del ave grande

MinorPet también tiene hilo propio. Su escena de comportamiento se adquiere con AnimationPriority.kAPNormal. BirdRoutingComponent usa clasificación2048 y RouteAsFlier. El adaptador de movimiento devuelve BirdFlyAround/Adult/Bird; LocomotionConfig enlaza ese estilo con los controladores de despegue, ciclo, parada y giro, todos sobre minorPetBirdLargeMoac_rig.

RunFlyAroundBehavior valida jaulas y zonas de salida/llegada, crea enlaces desde las ranuras reales de la jaula y compone rutas circulares o entre jaulas. Las coordenadas conservan la posición tridimensional de las ranuras; no se parte de un punto de suelo al que luego se añada repetidamente altura.

El cambio de rig es explícito: el evento101desparenta el ave, aplica minorPetBirdLargeMoac_rig y la sitúa en la ranura de salida. El evento102restaura minorPetBirdLarge_rig. Al terminar se recupera el comportamiento del terrario. Por tanto hay una transición coordinada entre comportamiento estacionario, locomoción y llegada.

## Qué contienen realmente los rigs

El rig normal del ave tiene69huesos; el de vuelo70. La diferencia no consiste solo en añadir un hueso: desaparecen tres nodos, aparecen cuatro y cambian dos relaciones de parentesco.

El ave en vuelo y el tiburón comparten estas relaciones:

| Nodo | Padre |
| --- | --- |
| b_ROOT_bind__ | b__ROOT__ |
| b_ROOT_export__ | b__ROOT__ |
| offsetBone | b_ROOT_bind__ |
| orientation | b_ROOT_export__ |
| world_offset | b_ROOT_export__ |

Los cuatro controles nuevos tienen transformación de reposo neutra y flags35en los archivos examinados. La rama del modelo pasa por bind/offset/transform; los controles de exportación de movimiento están en otra rama. El ave incluye además __Sims2Convert__ y raíces __Root_trans__/__Root_rot__. Es una referencia útil de jerarquía de conversión. No se debe copiar su rotación de conversión sobre mallas del mod que ya tienen aplicada la conversión de ejes: eso duplicaría la transformación.

Los seis clips nativos contienen pistas para los cuatro controles. Los ciclos examinados tienen14fotogramas para el ave y91para el tiburón; sus controles de raíz cambian durante el ciclo. Son datos de acumulación de movimiento, no únicamente una animación visual en el sitio. Los valores de estas curvas no se han convertido aquí en una supuesta velocidad física: su interpretación y escala final dependen del controlador nativo.

## Comparación con los robots instalados

Los rigs actuales de Centinela y RoboÑam tienen19y33huesos. Ambos carecen de los cuatro controles anteriores; sus LoopWalk de30fotogramas tampoco contienen esas cuatro pistas. La escena sí incluye OFB_attachment y la composición del root_grip del NPC invisible original de TS2. Esa composición conserva la pose/altura visual en reposo, pero no constituye el contrato de locomoción nativo de aves/tiburones.

Además, Walk selecciona controladores de auRig en LocomotionConfig. Por tanto la configuración actual mezcla una locomoción humana con una escena de objeto original independiente. La regresión0.35.17demostró que elevar esa escena a High y habilitar subrutas no era una solución segura; no se ha aislado en el motor la contribución individual de ambos cambios. No volver a repetirlos como arreglo de altura.

Los perfiles nativos de barcos y de PlumbotHover también son específicos. El barco construye su RouteAnimationSpec a partir de su especie y estilo de barco; los estilos RobotHoverWalk/Run de Plumbot siguen siendo estilos para auRig. Cambiar el nombre del estilo del robot a uno de estos no convierte su rig ni sus clips en compatibles.

## Ensayo estructural realizado

El script `tools/research_native_hover_contract.py` añade de forma experimental los cuatro controles a copias de los dos rigs y cambia el padre de offsetBone, siguiendo el esquema nativo. Los nodos se añaden al final: se conserva el orden de los huesos anteriores. Se serializa y vuelve a leer el resultado.

En las copias, todas las posiciones de reposo anteriores y las poses de los30fotogramas de LoopWalk se conservan sin diferencias detectadas: error máximo0en ambos robots. El ensayo pasa31comprobaciones. Esto solo demuestra que la ampliación neutra puede conservar las poses; no aporta aún las curvas de acumulación, no registra un estilo y no demuestra movimiento dentro de TS3. Los archivos se llaman neutral_moac_EXPERIMENT y no están empaquetados.

Limitación del análisis: el lector independiente de CLIP usado para otros recursos no entiende todos los tipos de curva nativos de estos archivos. Los seis clips se leyeron con s3py; no se presentan como validados por dos lectores ni por el motor.

## Cómo trasladar el patrón a los robots

- Preparar un rig de locomoción que mantenga los nombres y la geometría originales y añada los controles de movimiento necesarios. Conservar el rig/escenas estacionarias durante activación, trabajo, carga y apagado.
- Preparar clips de viaje originales con curvas de acumulación compatibles: arranque, ciclo, parada y giro. La pose visible y los metadatos de desplazamiento deben tener una única definición de altura y avance; no sumar la elevación del camino y la del antiguo portador sin compensación.
- Usar un estilo exclusivo ligado a ese rig y esos clips. Durante el viaje, la animación de locomoción debe ser dueña de esa fase; al llegar se devuelve el control a la escena estacionaria. No mantener dos controladores compitiendo mediante prioridades altas.
- Decidir la navegación según el comportamiento de TS2. Un robot que flota a altura baja puede seguir necesitando la malla de navegación terrestre para respetar paredes y puertas. El ejemplo del ave no justifica permitirle atravesar obstáculos o saltar entre pisos; RouteAsShark tampoco es una opción genérica de altura.
- Probar primero un solo volador aislado, comparando salida, movimiento, giro, parada, trabajo y vuelta a la base antes de integrar los otros robots o sus pedidos.

## Registro de estilos y compatibilidad

La implementación directa de este patrón necesita definir los controladores/estilos en LocomotionConfig, el recurso compartido0333406C:00000000:E7BF9FF6C2C605C8de JazzData.package. No se ha encontrado un método para registrar extensiones de ese recurso en IAnimation ni IRouteManager; eso no demuestra la inexistencia de cualquier vía dentro del motor nativo.

Otros autores documentan que los reemplazos de LocomotionConfig entran en conflicto entre sí y requieren combinar sus cambios: [Simbots walk normally](https://modthesims.info/d/418670/simbots-walk-normally-updated-for-pets-please-redownload.html), y la explicación de la autora en los comentarios de [Child can ride horse](https://modthesims.info/download.php?c=1&t=691615). Se consultaron como fuentes primarias de compatibilidad, no como prueba del funcionamiento interno de los tiburones.

Antes de integrar hay que resolver esa compatibilidad. Otra arquitectura a evaluar es separar el actor que sigue la ruta de un hijo visual que conserva la escena original; evita pedirle al mismo rig que ejecute marcha humana y vuelo de robot. Todavía no es una solución validada: exige probar parentesco, visibilidad, sombras, ranuras de comida, cancelación, guardado y limpieza de referencias. No se recomienda instalarla basándose solo en este diseño.

## Comprobación nativa que falta

AnimationUtil.GetActiveClips permite registrar nombre y prioridad de cada clip activo; su resultado debe liberarse con Dispose. Animation.MeasureControllerDistanceTravelled permite medir el desplazamiento que el motor interpreta del controlador. Estas APIs permiten comprobar qué clips están activos y si el motor reconoce movimiento, en lugar de inferirlo solo a partir de la posición visible.

La prueba deberá contrastar posición mundial de la ruta, altura visible de un hueso del cuerpo, progreso/destino, clips activos y vuelta correcta al rig estacionario. También debe incluir comida transportada y una unidad guardada. Ninguna de esas pruebas se ejecutó en este análisis: el paquete instalado continúa siendo0.35.18.
