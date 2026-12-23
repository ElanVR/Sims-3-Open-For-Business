# Empleados que ceden el paso — candidata 0.30.15

## Evidencia y causa

Se preservó el último `OFBDebug_Export_29C1C080.xml` en el staging externo `employee_yield_0_30_15/research/`, SHA-256 `e0108fbd4d430c4c732387d2ac0c18aa5b0881139b7cf676d9fa5de00d6d13fb`.

En el restaurante del solar `7787005369662497152`, grupo 1, Arlo Bunch (171) repite `Seat` sin sentarse. Su silla `0xf27500f4d92acf00` está libre y es utilizable. El segundo comensal (173) ya está sentado. El recepcionista `17470871381261611024` permanece en `(749.7003,58.3496,1351.3820)`, con `EscortArrived=True`, `HostReturned=False`, esperando a que todos se sienten. El registro conserva ese estado y los fallos; no registra directamente la llamada de obstrucción del motor.

La lectura de las DLL originales explica un defecto concreto que encaja con lo observado:

- `ChairDining` despeja las huellas de la silla mediante `GameObject.PushSimsFromFootprint`.
- Esta llamada utiliza `RoutingComponent.PushSimsStatic` con prioridad **Zero** y permiso forzado condicionado a prioridad.
- Si la interacción actual no implementa `IBePushedCanCancel`, el motor solo permite cancelarla con una prioridad superior. Los puestos del mod usan `CriticalNPCBehavior`.
- La interacción del recepcionista esperaba a `AllSeated`, por lo que el cliente y el recepcionista podían quedar esperándose mutuamente.
- `EmployeeDuty.CancelDistractions` tampoco distinguía las maniobras nativas de apartarse de las distracciones ordinarias.

Las fuentes de `Sims3GameplaySystems.dll` se descompilaron a `research/native_systems/` en el staging. Son evidencia del contrato gestionado real, no una ejecución de rutas del juego.

## Cambios

`EmployeeRouting` comparte la identificación tipada de `SimRoutingComponent.BePushed` y `Terrain.RouteAway`, el permiso nativo y la recuperación del puesto. El mod conserva la autonomía laboral restringida. El motor decide qué Sim estorba y dónde debe moverse, usando sus distancias y sus pruebas de ruta.

Los idles de recepcionista, cocinero, cajero y estilista implementan la interfaz nativa. Devuelven `Allow` únicamente durante una espera segura. No desplazan una transacción reservada de caja ni un servicio de peluquería reservado o en curso. Las tareas de cocina, servicio, comida y animaciones de trabajo no reciben ese permiso. Durante una ruta, el motor conserva su mecanismo `RequestMidRoutePush`.

El permiso no cancela por sí mismo la interacción: el idle termina normalmente por `StageComplete` cuando encuentra el movimiento nativo realmente encolado. Se invalida el estado de disponibilidad del puesto y el motor ejecuta la maniobra. El filtro de empleados conserva ambas clases de movimiento aunque su prioridad sea Zero.

Una intención efímera permite reanudar el mismo puesto, incluso si era voluntario, una vez que el movimiento desaparece de la cola. Se comprueban la generación del mundo, destrucción, retirada del mod, nueva orden, cancelación, cierre, asignación y reserva. Se conserva cualquier acción nueva en la cola. La intención caduca a los 15 minutos simulados y se elimina al cerrar el mundo. Las tareas periódicas de los empleados pueden haber retomado antes el puesto; en ese caso no se añade otro.

En el acompañamiento a la mesa, el recepcionista solo acepta ceder después de llegar. `HostCompleted` reconoce la llegada, sin dar por sentados a los comensales. Se difiere el regreso al podio mientras exista la maniobra nativa, tanto desde `Completed` como desde `Tick`; de otro modo la prioridad alta del regreso podría cancelarla. La reserva del recepcionista se conserva hasta su regreso físico.

## Localización y conservación

No se añaden textos visibles. El aviso de versión conserva su clave numérica localizada. Solo se sustituye S3SA; los otros **4715 recursos**, incluidas las 23 STBL y el panel de precios de 0.30.14, permanecen byte por byte iguales. No se modifica la partida guardada.

## Verificación

- Compilación completa contra las referencias reales de TS3.
- **59 pruebas dirigidas** de permisos, idles, movimiento de prioridad Zero, inmunidad nativa, movimiento durante ruta, protección de servicios y recuperación/cancelación de puestos.
- Estas pruebas ejecutan `EmployeeRouting`, `EmployeeDuty`, los métodos de permiso/espera reales y el despachador original `PushSimsStatic`. Se adapta únicamente la sintaxis del descompilado para C# 3.5. Las colas, rutas físicas, reloj y objetos son dobles declarados.
- Cuatro controles negativos rechazan: permitir solo prioridad superior, cancelar el movimiento nativo, restaurar la espera anterior del recepcionista y reanudar el puesto sobre una orden nueva.
- **72 pruebas del coordinador de restaurante**, incluidas cinco nuevas sobre el regreso al podio después de ceder, más **38 pruebas del controlador completo de trabajo del salón**.
- Gate obligatorio de **59 suites** y lectura independiente de todos los recursos del paquete.

Falta comprobar en TS3 que el recepcionista se aparte, Arlo pueda sentarse y el servicio continúe; también un cajero o estilista esperando cuando otro Sim necesita cruzar. Las pruebas locales no demuestran por sí solas la locomoción nativa.
