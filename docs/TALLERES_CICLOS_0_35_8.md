# Ciclos de talleres, activación y navegación — candidata 0.35.8

El usuario confirmó correcto el traje de Servo de 0.35.7. Sus CASP, BOND, texturas, GEOM y BONE permanecen idénticos. Se revisaron fotogramas de los cuatro vídeos del 22 de noviembre y se conservaron el dump `OFBDebug_Export_742B4ED1.xml` y los seis ScriptError de la sesión en `D:/TS3_Modding_Build/OFB/runtime_0_35_8/evidence/`.

## Causas y cambios

- La activación buscaba deliberadamente una posición a 1.5–2.3 metros de la carcasa. Ahora usa la posición y orientación de la carcasa colocada en el suelo. Deshabilita temporalmente sus footprints durante Instantiate, restaura esos footprints incluso si falla y fija la transformación del Sim antes de consumir el objeto. No elimina otro Sim ni ignora obstáculos del resto del solar.
- Los nodos Play de Servo, las tres mesas, los productos terminados y robots no tenían `HoldPose` (0x8000, enum del lector Jazz original). Se conserva la última muestra entre peticiones y durante el apagado, en vez de devolver los huesos al controlador idle. Se mantiene el tipo finito/loop, tiempos, eventos, transiciones y demás flags. Servo adquiere el controlador con prioridad NormalPlus para su pose explícita.
- El mando se colocaba y convertía respecto a la mano derecha. El controlador y los dos clips del accesorio (adulto/niño) usan ahora la mano izquierda. No se cambian los clips corporales.
- El material crudo de robótica estaba en `slot_robotcraftingstation_1`, hijo fijo de root_rot. El original tiene `slot_robotcraftingstation_2` bajo robotwrist_rot: la ranura sigue al brazo articulado. Se corrigen conjuntamente el alias de RIG y la matriz RSLT de ContainmentSlot_11; las matrices de las demás ranuras se conservan.
- El ScriptError de las 00:23:34 muestra `Attempting to yield in a non-yielding context`: WorkbenchPlay.finally → WorkbenchOriginalToyScene.Dispose → BusinessAnimationHandoff.Exit → StandingPosture.Idle → RequestState. La entrega a idle se realiza ahora en Finish, antes del finally. Dispose solo retira el driver y limpia accesorios sin esperas.
- GameObject.AddComponent antepone automáticamente el propietario a los argumentos del constructor (código nativo de GameObject conservado en research/object_clone). WorkbenchRobotBody pasaba además `this`, intentando encontrar un constructor con dos propietarios que no existe. Ahora pasa un array vacío y reemplaza un componente genérico anterior si lo hubiera. La prueba de reflexión del ensamblado compilado confirma que el constructor acepta el propietario único y rechaza el duplicado. Esto restablece el componente utilizado por desplazamiento, tareas y regreso a la base.

No se fuerza a un robot sin tareas a salir de la base: Hidro-robot espera plantas/incendios, Robocentinela amenazas y RoboÑam necesidad de comida. Las reglas originales y las adaptaciones autorizadas de esos trabajos permanecen iguales. Los otros errores observados incluyen navegación GoHome/Ts3Fixes y enumeración de roles en NRaas.Register; esas trazas no demuestran una causa en OFB y no se modifican esos mods.

## Verificación

`tools/build_runtime_0358.py` parte del hash exacto instalado de 0.35.7. Cambia 25 recursos privados: 21 grafos, dos clips del mando y RIG/RSLT de robótica. El empaquetador añade la DLL actualizada: 26 reemplazos, cero adiciones y 6963 recursos anteriores idénticos.

`tools/verify_runtime_0358.py` hace 403 comprobaciones de recursos, incluida equivalencia byte por byte de los grafos salvo el bit HoldPose y conservación de todas las otras matrices RSLT. El probe hace 63 comprobaciones de IL/contratos compilados; la DLL anterior falla deliberadamente la condición Dispose sin esperas. No ejecuta el renderizador ni el navegador nativos. La compilación utiliza las referencias reales del juego. Se exigen además las 59 suites generales antes de empaquetar.

La entrega queda como candidata pendiente de prueba visual: activación exactamente sobre la carcasa, apagado mantenido, mando izquierdo, continuidad de los tres talleres, material sobre el brazo de robótica, producto terminado visible y uso sin reset. Para comprobar robots hay que presentar tareas válidas, observar el trayecto y después apagarlos para verificar el regreso. No se afirma que la lectura de recursos o las fronteras simuladas certifiquen esos resultados en TS3.

No se crean textos visibles ni se modifican las 23 tablas de idiomas. Se instala reemplazando el package completo únicamente con TS3 cerrado; no se modifican las partidas.
