# Escenas de negocio — candidata 0.34.0

La 0.34.0 conecta las escenas ausentes identificadas en la auditoría 0.33.8. Conserva exactamente los nueve clips de Contratar y ¡Somos una piña! que el usuario confirmó correctos. Las nuevas escenas requieren comprobación visual en TS3; las verificaciones locales no certifican el render ni las rutas del motor.

## Cobertura

- Órdenes a empleados: asignar/cancelar tarea, salario positivo/negativo, descanso, vuelta al trabajo con respuesta por necesidades, despedida, ascenso/degradación, despido, uniforme y ropa informal, atención de la tienda y su cancelación. Los menús existentes despachan ahora una interacción social en cola; los cambios se aplican al terminar la escena, conservando las reglas anteriores de autoridad, salarios, necesidades y servicios reservados.
- Renuncia: el empleado comunica su salida al propietario presente. Si no existe un interlocutor disponible conserva la salida administrativa; no teletransporta al propietario ni bloquea una renuncia por carecer de escena. La decisión laboral ya tomada se liquida también si se interrumpe la comunicación.
- Venta básica/agresiva, descuento, deslumbrar, manipular, ofrecer ayuda, mostrar producto y sugerir ropa: respuestas originales de aceptación/rechazo. La decisión se calcula una vez; el efecto comercial se confirma después de la escena. No reproduce primero Charlar.
- Animar, discurso motivacional, Red/Red de poder, transmisión de conocimientos y petición de influencia. Se conservan las adaptaciones jugables previamente autorizadas. Una transmisión completada sigue contando como un intercambio; no concede el extra por un clic.
- Mostrar producto enlaza propuesta y señalamiento dentro del mismo grafo. Red enlaza su respuesta aceptada y el apretón de manos. Cada secuencia tiene un solo emparejamiento y finalización social.
- Examinar mercancía: inicio, ciclos y final originales a tres alturas. Recogida genérica: clips originales; conserva las escenas específicas ya existentes de frigoríficos/expositores alimentarios. Esperar ayuda usa indecisión y búsqueda visual originales.
- Ajustar todos los precios: gesto original de examinar el entorno, convertido con el lector corregido. La confirmación del precio se aplica después del gesto.
- Abrir negocio en casa, contratar y cerrar desde un dispositivo: `Phone.Call` para teléfono fijo, celular/smartphone e inventario; `Computer.ComputerInteraction` para computadora. Abrir negocio en solar comunitario propio usa también la computadora real. El motor nativo conserva auricular, postura, mesa/silla, animaciones y cierre del dispositivo. Consultar al gerente y Memoria numérica conservan sus llamadas nativas existentes.

## Conversión y ejecución

`research_business_scenes_0340.py` registra ANIM y recetas de participantes desde los paquetes TS2 originales. `build_business_scenes_0340.py` usa `AnimCurve`/tangentes explícitas, reloj cuantizado de 30 Hz, pesos IK por cadena, pies independientes de ContactIk de raíz y reparto continuo de giro de bíceps/muñeca de la corrección 0.33.8. Añade actores de escena, esqueleto infantil y estrategia LookAt de cabeza. Los pocos clips sin equivalente infantil se adaptan al esqueleto infantil, conservando la elegibilidad ya existente.

`complete_business_graphs_0340.py` integra las secuencias compuestas sin liberar el controlador entre fases. Los 204 CLIP y 147 JAZZ son privados de esta versión, finitos y con HoldAllPoses; no reemplazan assets históricos ni regeneran recursos aceptados. Los controles de muñeca mantienen la continuidad de signo del cuaternión. Las mezclas entre marcos de contacto conservan también el hemisferio durante la transición: evita un salto espurio del apretón infantil cuando sus objetivos pasan por 180 grados. Se conserva un clip previo como control negativo; no se suavizan las claves FK rápidas del original.

`OriginalBusinessSocial` conserva la herencia nativa de las clases guardadas. Usa `BeginSocialInteraction`, receptor propio, posiciones/orientaciones de ruta nativas, una escena finita y un `FinishLinkedInteraction` seguido de `WaitForSyncComplete`. Revalida mundo, actor actual, cancelación e identidad del receptor. La liberación excepcional no solicita nuevas animaciones. Se retiran los temporizadores de Charlar de cinco minutos que cortarían las escenas nuevas. El transporte de bolsas conserva su postura protegida.

## Validación y límites

La verificación versionada ejecuta el controlador social real con fronteras nativas simuladas y controles negativos para doble finalización, cambio de mundo y cancelación. Lee por separado todos los clips empaquetados, eventos, cuaterniones, relojes y referencias de los grafos. Contrasta 1620 poses físicas con el solucionador de Contratar confirmado por el usuario. La reflexión de la DLL comprueba que el teléfono hereda `Phone.Call.Run` y que la computadora llama los métodos nativos de uso/vídeo/salida. El gate general exige las 59 suites.

Se conservan byte por byte todos los recursos previos salvo la DLL: modelos, uniformes, materiales, escenas aceptadas, layouts y 23 STBL. No hay textos nuevos; se reutilizan las traducciones existentes. Se conservan también las reglas económicas y los umbrales de relaciones autorizados. El paquete sigue siendo autocontenido y no modifica partidas.

Las elecciones expresivas nuevas no sustituyen las reglas laborales por un sistema de personalidad de TS2. El port usa el esqueleto, morfología, sincronización y enrutamiento de TS3. Queda pendiente observar las escenas nuevas en el juego, especialmente contactos de manos, los enlaces de fases y la convivencia con bolsas.

Etapa y pruebas: `D:/TS3_Modding_Build/OFB/business_scenes_0_34_0/`.
