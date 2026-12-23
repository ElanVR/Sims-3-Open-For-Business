# Hilo nativo del cuerpo de los robots — 0.35.15

## Lo que demuestra la sesión nueva

Las sesiones 1A9A74A7 y 8F0A56E1 de 0.35.14 registran respectivamente 563 y 149 ROUTE_NATIVE_START con started=False. El perfil Walk ya tiene age32/gender4096/species256, por tanto el cambio de clasificación de 0.35.14 no resolvió el rechazo del movimiento. Hay solicitudes reales de comida e intervenciones del Centinela: no corresponde atribuir todos los casos a ausencia de tareas. No aparece vigilancia de recorrido porque el seguidor nunca llega a comenzar.

## Diferencia de ciclo de vida

GameObject.GetScriptExecuteType nativo devuelve None. MarineLifeBase, un GameObject móvil nativo, devuelve Threaded y ejecuta su propio Simulate; el mismo modelo de actor aparece en las mascotas pequeñas móviles. WorkbenchRobotBody heredaba None y WorkbenchRobotWorker ejecutaba EnsureBody, animación y rutas desde un LiveTask de Bootstrap.Defer. Era una pieza estática animada, no un objeto móvil con tarea nativa propia. La corrección sigue el ciclo nativo del cuerpo visible, sin añadir un Sim, oculto o vehículo.

WorkbenchRobotBody devuelve Threaded y ejecuta BodyTick desde Simulate, cediendo al simulador. ResetException termina ese bucle; otros errores se registran y esperan antes de reintentar. BodyTick solo acepta Simulator.CurrentTask == body.ObjectId, cuerpo/base vigentes y mundo listo. La tarea auxiliar prepara el modelo y publica Prepared. BodyTick inicializa la escena original en el hilo del cuerpo y ejecuta la solicitud una vez, conservando las reservas, el apagado, la generación y las reglas de trabajo.

EnsureBody distingue modelo creado de escena lista. Una llamada auxiliar puede crear o recuperar el modelo, pero no adquiere ni revela su escena. El propio cuerpo adquiere el grafo, coloca la pose original y revela el modelo. Se conserva la protección de adquisición contra llamadas que ceden, duplicados y cancelaciones. Las escenas listas tienen un retorno rápido con validación de propietario para que la consulta por tick no genere tres registros completos por fotograma. El registro BODY_GRAPH_ACQUIRE incluye tarea y bodyTask; ROUTE_NATIVE_START también los incluye para contrastar la ejecución real.

## Alcance y comprobación

No cambian modelos, rigs, CLIP/JAZZ, traducciones ni configuración global de locomoción. Se conservan el acceso radial de Guardar/Vender, la clasificación de rutas y el tratamiento de planes vacíos de 0.35.14. No se trasladan objetos a mano, se omiten paredes o se fuerzan encargos.

El gate03515 compila una extracción literal de la clase Body de producción para comprobar Threaded, su bucle, Reset y recuperación. Ejecuta los controladores reales de dispatch y adquisición contra fronteras nativas simuladas y rechaza variantes con cuerpo estático, ejecución auxiliar, tarea ajena y adquisición de escena fuera del cuerpo. Un lector IL comprueba la DLL compilada. Los casos históricos de poses mantienen sus comprobaciones pero preparan el modelo y llaman desde el cuerpo para respetar el ciclo nuevo. La frontera del planificador/animación sigue simulada: no certifica movimiento visual ni la aceptación del seguidor por el motor real.

Antes de entregar se ejecutan además los nueve gates de robots, producción/inventario y Twirl, y las 59 suites generales. La prueba necesaria tras instalar es reproducir trabajo y regreso con ofbdebug on, y comprobar started=True y task==bodyTask. Si el motor aún rechaza iniciar, estas trazas conservarán esa evidencia: no se declara éxito físico basándose solo en los tests.
