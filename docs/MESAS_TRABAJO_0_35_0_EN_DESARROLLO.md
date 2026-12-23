# Mesas de trabajo 0.35.0 — en desarrollo

No es una entrega terminada. La instalación conserva la **0.34.5**. No se ha
construido ni instalado un paquete 0.35.0, y no se ha ejecutado TS3 para validar
estos recursos. La DLL de desarrollo mantiene su versión hasta la entrega.

## Evidencia original

Etapa aislada: `D:/TS3_Modding_Build/OFB/workbenches_0_35_0`.
`research/original/EP3_logic.json` y `EP9_logic.json` conservan BHAV, BCON,
STR#, TTAs, OBJD y sus hashes. La resolución de constantes usa el semiglobal
real de cada GLOB. RobotGlobals es `7F9BFA55`, ServoController `7F79182B`,
CraftingGlobals `7F067AA0`. El mando original es `7F64C585`.

Las tablas de las 18 recetas están en `research/recipes.json`: coste de
materiales, tiempos, avance del 2%, insignias y riesgo de defectos. No cambiar
el 50% de fallo del MunchieBot de oro: es el valor de la tabla original.
La sustitución a mitad de fabricación afecta al material, no al objeto acabado.

## Adaptaciones aprobadas por el usuario

- Ánimo de TS3 en lugar de aspiración para la bonificación de riesgo.
- Conservar Diversión, Energía e Higiene; omitir únicamente Comodidad.
- Servo hereda habilidades, rasgos y deseo de toda la vida equivalentes de TS3.
- Producción del empleado al inventario personal del propietario. El familiar
  solo se usa si el personal no está disponible; un fallo de inserción no
  permite redirigir la unidad al familiar ni borrar la orden.
- Hidro-robot riega cultivos que necesitan agua y apaga incendios.
- Entorno de Servo se calcula con la valoración nativa de la habitación de
  TS3 y tendrá su medidor, junto con Energía, Diversión y Social.
- Reparación: Destreza y sus modificadores nativos de aprendizaje sustituyen
  Mecánica y el eje Serio/Juguetón. Conservar el avance y las reglas originales
  de reparación para el nivel equivalente. Aprobado el 15 de noviembre.
- Protección tras reparar: un día equivale a 1440 minutos simulados del reloj
  de TS3 y sigue transcurriendo aunque la familia esté en otro solar. Aprobado
  el 15 de noviembre.

## Implementado y comprobado localmente

Las fuentes canónicas están en `modules/services/crafting/` y
`ui/workbenches/`. Las tres mesas, las 18 recetas, variantes defectuosas,
materiales y útiles originales se exportan con la base COORDINATES. Los
aliases de contención siguen los huesos originales animados; no tienen un
segundo giro de 180°. Los materiales conservan las recetas de compositor,
vidrios separados y sombras solares del pipeline aceptado.

El ciclo de fabricación paga una sola vez mediante Transaction/Receipt,
guarda avance y resultado defectuoso, permite continuar y retiene el resultado
cuando el inventario no lo admite. Hacer uno deja el producto en la mesa;
hacer muchos lo guarda antes del siguiente ciclo. La asignación al empleado
usa la conversación de orden y solo se confirma tras su aceptación. El gerente
solo considera las mesas portadas cuando el empleado tiene una receta asignada.

La reposición manufacturada consume unidades reales compatibles por receta,
preset y defecto, sin clonarlas ni cobrar de nuevo. Los grafos son finitos,
con HoldAllPoses; LoopStop no está marcado como bucle. Los accesorios no
mezclan desde su pose de reposo. Las adquisiciones de animación publican una
reserva antes de ceder ejecución y difieren su liberación hasta el retorno.

La personalización usa el panel original y sus dos filas de colores. Hay
204 claves numéricas en 23 STBL privados. Se conservan los textos de TS2;
el griego es una traducción escrita para este port. Trece títulos vacíos del
original se resuelven desde el texto traducido de fabricación del mismo objeto.
Los textos portugueses que no muestran coste en TS2 conservan esa decisión.
El localizador seguro 0.30.3 y las 23 STBL anteriores siguen intactos.

Las cuatro piezas CAS de Servo contienen mallas originales en tres LOD, skin
con el esqueleto adulto de TS3 y referencias privadas. Los recursos CAS usan
TGI internamente, IGT en CASP e ITG en el encabezado RCOL: intercambiarlos
produce referencias corruptas aunque la escritura inicial no falle. No se
heredan los BOND de SimBot. `Servo_software_preview.png` es una proyección
externa de los GEOM serializados, no una captura ni una prueba de shader TS3.

La activación de Servo ya está conectada mediante una descripción nativa nueva,
creación de siete atuendos privados, pertenencia a la unidad doméstica y
registro persistente antes de consumir el objeto inactivo. No convierte al
creador ni activa el oculto SimBot. La creación completa aún necesita una prueba
real de la fábrica nativa. El helper de herencia ya copia nivel y total acumulado
`SkillPoints` sin pasar por modificadores de aprendizaje ni duplicar puntos.

Después del checkpoint de 246 fuentes se añadió `WorkbenchServoInheritance`:
son 247 fuentes. El gate de herencia pasa 174 comprobaciones y seis mutaciones.
La creación completa pasa 102 comprobaciones y diez mutaciones: excepciones en
AddOutfit, cambios de hogar/mundo/capacidad, reset, consumo y referencias ajenas.
Una inserción parcial en AddOutfit ya no libera la misma clave dos veces.
BootPending permite recuperar visibilidad si el arranque se cancela; un reset
posterior al compromiso conserva el nuevo residente y no deja el modelo oculto.
Estos tests ejecutan el código real con fábricas y callbacks nativos simulados.
La ejecución interior de una fábrica nativa que falla antes de devolver una
descripción queda fuera de la prueba de propiedad del script.

El controlador de Servo conserva Energía, Diversión, Social y Entorno; congela
solo las otras necesidades de esa instancia, sin modificar tuning global.
Entorno lee Decoration+Dirtiness calculados por TS3: el motor deja ambos a
cero en solares comunitarios. Energía usa la cadencia original de diez minutos;
agua y efectos de recarga usan el minuto del controlador original. Recarga,
apagado, mando y arranque tienen escenas privadas. El HUD reutiliza las áreas
nativas ya escaladas. Faltan tareas domésticas, averías, descontrol, reparación,
restricciones de apariencia y verificación real de HUD/colas/guardado.

La retirada conserva atuendos nativos sin dependencia del paquete, registrados
también en Special para su exportación. Un fallo al cambiar de modelo restaura
el mapa privado y sus índices. Solo tras confirmar el cambio se retira el
registro; no se liberan las claves nativas compartidas con el mapa de reserva.
El aviso y el error de retirada son textos nuevos en los 23 idiomas, con
procedencia diferenciada de las cadenas originales de TS2.

El juguete giratorio tiene lógica y 90 recursos de animación para niños y niños
pequeños, ambos puntos de entrada, las tres velocidades y sus salidas. Respeta
la condición original de Energía y la rama de baja velocidad que tiene ambos
destinos True. La diversión se aplica con los valores originales 45/60/75 por
hora; un ITUN privado anuncia Diversión a la autonomía sin duplicar ese flujo.
Las fases con piernas FK no consumen los controladores de pies inactivos del
CRES. Faltan espectadores y resolver la alternativa de vómito infantil pequeño;
no se ha reutilizado silenciosamente el esqueleto de un niño para ello.

`WorkbenchRobotRouting` añade un adaptador para el seguidor nativo. El método
EA no virtual GetRouteActionForSubPath no atiende GameObject genéricos.
Este adaptador no se ha probado dentro del juego. Se conecta ahora al ciclo
normal de Hidro-robot y robot de limpieza; no afirmar que sus rutas o puertas
ya funcionan en el motor.

La revisión de movimiento corrigió una omisión del staging anterior: RobotGlobals
7F9BFA55:2002, nodo 7, une el robot visible al slot 14 (`root_grip`) del NPC
invisible 7F743D18. Sus ANIM de objeto compensan la altura de ese NPC. Ahora
`OFB_attachment` incorpora el marco animado original, sin crear un Sim auxiliar
en TS3. Encendido/apagado usan el anclaje de contención; entrada/salida usan el
de ruta. El giro tras salir es el Snap Away original, no un giro adicional de
los slots. Los 44 CLIP se contrastan con la composición original de dos actores.
`Phase`/`Reframe` mantienen una
reserva durante RequestState, usan el evento privado 49001 para revelar después
del cambio de marco y difieren Dispose si la llamada nativa sigue pendiente.
El gate de poses pasa 81 comprobaciones y seis mutaciones con fronteras simuladas;
no prueba el orden de ese evento con el render real.

`WorkbenchRobotWorker` reserva la ejecución antes de programar una tarea.
Mantiene la reserva hasta que vuelve una llamada nativa cancelada, e impide
que dos robots atiendan el mismo objetivo. Encendido persistente y cuerpo
activo son estados distintos: sin tareas se regresa a la base y se espera,
sin desactivar el interruptor. Se conservaron los árboles del NPC original
de EP3/EP9 en `research/robot_runtime/primary.json`; los nombres se resolvieron
contra STR# 12F y el codificador de PJSE, incluida su numeración desde uno.

El ciclo normal de Hidro-robot prioriza fuegos y riega cultivos secos mediante
la API nativa. El de limpieza atiende basura, cenizas, periódicos viejos,
cajas de pizza vacías/estropeadas y platos vacíos/estropeados.
Revalida los objetivos después de ruta y animación: protege inventarios,
mercancía y sus padres, comida fresca, mesas de bufé y platos reservados del
restaurante, además de objetos en manos de Sims aunque carezcan de reserva
nativa de uso. Los charcos normales se enumeran con la misma llamada pública
`World.GetPuddles(lotId, LotLocation.Invalid)` de `Sim.MopPuddles`, y se eliminan
mediante `PuddleManager.RemovePuddle`. No se modifican sus tablas ni alarmas.
El acceso a objetivos se revalida también después de animar; no se ignoran los
Sims que obstruyen el charco. Quedan otros residuos originales,
averías, reparación, comida y seguridad. Las variantes defectuosas no se
presentan como funcionales mientras no exista su comportamiento.

El mando ya utiliza el ANIM y agarre originales de niño cuando corresponde,
con calibración BOND nativa infantil independiente. El grafo de adultos se
conserva. Las pruebas de la escena real cubren cancelación/cambio de mundo en
cada llamada que puede ceder ejecución y liberan solo su prop y controlador.
Se reprodujo y corrigió un fallo de limpieza del mando: un error en Reset,
Dispose o UnParent no impide intentar destruir el prop. Se retira solo el
BridgeOrigin del driver propio y se conserva el de un sucesor.
El restablecimiento al colocar las mesas/productos con la mano reactiva sus
controladores y vuelve a retirar la sombra plana que EA habilita al colocar.

## Verificación de este punto

- Compilación actual: 251 fuentes, sin advertencias. El checkpoint anterior
  `robot_work_250` conserva sus fuentes y sus 59 suites aprobadas. La revisión
  de charcos/mando tiene registros de regresión separados de 251 fuentes.
- `tests/service_verification.json`: 718 comprobaciones de producción,
  dinero e inventarios; seis mutaciones rechazadas, fronteras nativas simuladas.
- `tests/servo_cas_verification.json`: 76896 comprobaciones de los 12 GEOM,
  paletas, pesos, UV y 257 huesos; lectura independiente de los archivos.
- `tests/asset_verification.json`: 611892 comprobaciones, 1105 recursos,
  324 CLIP, 26 JAZZ y cinco controles negativos. Incluye hash de DLL y fuentes.
- `tests/use_route_verification.json`: 522 comprobaciones de los _RIG/RSLT
  serializados contra los CRES; 24 objetos, cuatro controles negativos.
- `tests/servo_needs_verification.json`: 2198 comprobaciones del controlador
  real, ocho mutaciones rechazadas, fronteras nativas simuladas.
- `tests/servo_removal_verification.json`: 29 comprobaciones de la transacción
  real y seis mutaciones rechazadas; fallos de cambio de modelo/metadata/cache.
- `tests/servo_inheritance_verification.json`: 174 comprobaciones y seis
  mutaciones, ejecutando la herencia real contra fronteras nativas simuladas.
- `tests/servo_creation_verification.json`: 102 comprobaciones y diez mutaciones
  de la creación/consumo/rollback reales, con fábricas y caché simuladas.
- `tests/twirl_verification.json`: 196780 comprobaciones de las reglas y la
  interacción real, siete mutaciones rechazadas; ruta, reloj y SACS simulados.
- `tests/twirl_motion_verification.json`: 2032 fotogramas emparejados de cuerpo;
  error máximo de simetría 4,08 mm y de raíz FK 2,77 mm tras compresión.
  `Twirl_serialized_skeletons.png` se inspeccionó como proyección externa.
- `tests/robot_motion_verification.json`: 24548 comprobaciones, 1651 fotogramas;
  error máximo de articulación 3,38 mm contra NPC+objeto originales. Incluye
  continuidad en los anclajes y un control negativo que omite el NPC.
- `tests/robot_work_verification.json`: 80 comprobaciones del controlador y
  objetivos reales, doce mutaciones; rutas/animación/fábrica simuladas.
- `tests/robot_puddles_verification.json`: 18 comprobaciones y seis mutaciones
  del adaptador real; enumeración/ruta/animación nativas simuladas. Incluye
  reserva de objetivo entre robots, cambios de mundo, obstrucción, fallo de
  ruta y cálculo de habitación actual tras cambios de Construir.
- `tests/remote_verification.json`: 52 comprobaciones de la escena real y siete
  mutaciones. `remote_motion_verification.json` lee los CLIP serializados y
  contrasta los agarres de ambas edades con BOND nativo y esqueleto original.
- El verificador de reglas volvió a pasar 1781 comprobaciones.

La investigación siguiente está en `research/robot_repair/EP3.json` y EP9.
Los argumentos de una llamada BHAV son descriptores de tres bytes. El argumento
`04 53 00` es SO[0053], no la constante 5304; interpretar mal esos bytes asigna
erróneamente un mismo umbral a todos los robots. Las bases reales de avería son
Hidro 1, limpieza 2, centinela 5 y Munchie 4. `WorkbenchRobotRules` se contrasta
contra un intérprete de los árboles originales: 80197 casos y ocho mutaciones.
Incluye la copia previa del contador antes de corregir un desbordamiento y el
truncamiento entero del progreso de reparación. El progreso ya está conectado
a la interacción manual; desgaste y tirada se aplican después de cada trabajo
completado de los dos robots terrestres, incluidos los charcos retirados.
No se incrementan por rutas fallidas, tareas canceladas o destinos invalidados.
Los dormitorios conservan la excepción original. La avería impide iniciar la
siguiente tarea y entra en la conducta defectuosa sin apagar artificialmente
el interruptor: Hidro-robot produce charcos y el de limpieza deja basura.
`WorkbenchRobotMalfunctions` conserva la activación espontánea del 10% tras
treinta ciclos de espera de un minuto. Pulsos adicionales y binds repetidos
no aceleran ni reinician esos ciclos. La elección de actuar usa el 35% original;
tras una acción vuelve a tirar inmediatamente, y solo la elección de esperar
introduce el Idle original de 60 ticks (dos minutos simulados).

La búsqueda usa el robot como referencia, posición normal y preferencia por
espacios vacíos, como el primitivo 0x10; conserva suelo plano para basura y
permite pendiente para agua. Exige el mismo solar/nivel y reserva la celda
antes de las rutas para que dos robots no creen basura en el mismo punto.
Usa `TrashPileIndoor` y `PuddleManager.AddPuddle` nativos de TS3. No crea
objetos ficticios para los charcos. Una orden de apagado interrumpe la tarea
antes de crear residuos y permite volver a la base con la marcha defectuosa.
Las comprobaciones de este controlador ejecutan 151 casos y rechazan once
mutaciones; el render, navegación, efectos y serialización nativos faltan.

`robot_repair_motion` añade 12 recursos privados: movimiento original de adulto,
las dos bases y el destornillador; eventos 121/122 y Loop/Loop2 finitos. Pasan
4791 comprobaciones de los CLIP serializados, incluidos 562 fotogramas de bases,
contactos de pies y el agarre calibrado. No equivale a ejecución/render de TS3.
La reparación original permite adolescentes/adultos/ancianos, no es autónoma,
admite visitantes y usa el SLOT radial global 0, no el slot de salida del robot.
La acción 2014 y su evento 2020 no llaman a la avería/electrocución genéricas:
no introducir ese riesgo solo por reutilizar el componente de reparación de EA.

`WorkbenchRobotRepair` incorpora esa reparación manual en las cuatro bases.
Conserva 1000 puntos iniciales, cadencia de 200 ticks originales, progreso entero
según nivel equivalente y avance guardado al cancelar. El Sim debe ser adolescente
o mayor; admite visitantes, no autonomía. Solo está disponible con el robot
apagado, desocupado y dentro de su base, fuera de inventarios/herramienta/venta.
La ruta usa el radio global de 1 a 3, no el slot de lanzamiento. Los eventos
121/122 muestran y retiran un destornillador propio; Start/Loop/Loop2/Stop/Exit
siguen aristas finitas. Reset no solicita otra animación; una cancelación durante
Acquire/Request conserva la reserva hasta que vuelva la llamada nativa. La
limpieza intenta liberar herramienta, driver y uso aun si falla UnParent,
Reset o Dispose, y no retira el bridge de una escena sucesora.

La adaptación de aprendizaje autorizada usa `Skill.AddPoints` de Destreza con
sus modificadores nativos. La escala se toma de `RepairableComponent` de TS3:
5 puntos por reparación completa, proporcional al trabajo realmente realizado;
no cambia el ritmo de aprendizaje de otras actividades. La fracción nativa de
progreso dentro del nivel también entra en el cálculo original de reparación.
Al completar se limpia el defecto y desgaste, se guarda el valor original 1 de
protección y se notifica una reparación general a Destreza/deseos de TS3. No
concede inmunidad del reto eléctrico. `WorkbenchRobotWear` consume la protección
con un plazo persistente de 24 horas simuladas, aun si la familia está en otro
solar o el aparato está apagado. No reinicia el plazo al cargar. Un cambio de
mundo/reloj conserva el tiempo restante; los registros antiguos reciben un
plazo finito. El azar de avería no se consulta mientras haya protección ni
en dormitorios. Las pruebas de la integración de reloj/desgaste ejecutan 22
comprobaciones y rechazan diez mutaciones; las de charcos, 20 y siete.

Las pruebas ejecutan la interacción real con fronteras nativas simuladas:
349 comprobaciones y once mutaciones rechazadas. Incluyen continuidad al
cancelar/reanudar, aprendizaje proporcional, cambio de mundo, servicio sucesor,
duplicados, reset del Sim —también desde un evento síncrono del útil— y errores
de limpieza. No prueban el motor SACS,
contactos, navegación ni serialización binaria de la partida.

`remote_pound_motion` prepara diez recursos de la escena original del mando
averiado: adulto y niño, mando calibrado a la mano izquierda, aparición 101,
intento de apagado 200 y retirada 102. `0529` repite hasta veinte ciclos;
cada evento 200 llama a `RobotGlobals:200D` y puede apagarlo con una tirada
de 0..99 inferior a 50. No equivale a una única tirada por interacción.
Loop/Loop2 permiten repetir el CLIP finito sin pedir una transición a sí mismo.
2362 comprobaciones leen 586 fotogramas, contactos, raíces y eventos reales
serializados. `WorkbenchRemotePound` conecta sus eventos y `WorkbenchRobotCommand`
repite un lote agotado de veinte golpes hasta apagar o cancelar, como `200F`.
La escena conserva la reserva hasta retornar de SACS, respeta ambas manos
ocupadas, retira solo su prop/driver y conserva el bridge sucesor. La prueba
del ciclo ejecuta 192 comprobaciones y nueve mutaciones; la integración con
la orden ejecuta 82 y seis. La orden normal conserva su escena anterior y
el controlador reevalúa trabajo después de liberar la reserva del actor.

Estas comprobaciones no certifican render, rutas, contactos, colas ni guardado
binario de TS3. No convertir esos resultados en una afirmación de ejecución
nativa.

## MunchieBot: decisiones, envases y movimiento preparados

El 20 de noviembre el usuario autorizó conservar los envases originales de
comida china y usar recetas y animaciones de comer de TS3. Esta adaptación no
autoriza cambiar las decisiones, precio, rutas o probabilidades del robot.
`research/munchie/EP3.json` y `EP9.json` preservan las tablas y funciones
originales, incluidos los recursos de los alimentos y los operandos de cobro.

`WorkbenchMunchieRules` conserva hambre ≤ −10 de Sims controlables, el recuento
original de comida no quemada/estropeada, las porciones de pizza y cajas chinas,
precio §40, cinco intentos y espera de treinta ticks. La elección china es una
tirada 0..999 estrictamente mayor que 500, condicionada a disponibilidad de ese
contenido. El oráculo ejecuta la enumeración y selección originales de EP3 y
EP9: 7978 comprobaciones y diez mutaciones rechazadas. El pagador original es
la familia del Sim seleccionado, no automáticamente el propietario del robot.
La transacción y entrega autónoma aún no están conectadas.

`munchie_motion` contiene quince CLIP nuevos y un grafo privado, que referencia
los CLIP de arranque/acople previos sin reescribirlos. Conserva tres transportes
y doce colocaciones: plato, bandeja y pizza sobre suelo, mesa baja, mesa de
comedor y encimera. La raíz incluye el marco `root_grip` del NPC invisible.
Los eventos 101/102 se toman del ANIM del NPC emparejado: el ANIM del objeto
no contiene el evento que suelta la comida. Cada registro produce un único
evento aunque su texto original repita `event=102`. Pasan 26063 comprobaciones
de 999 fotogramas; no prueban contactos ni rutas en el juego.

`food_assets` mantiene separados los envases originales y las formas de
bandeja completa, una caja y vacía. Las dos últimas se hornean desde los deltas
GMDC originales `foodboxesone` y `foodboxesnone`; no son escalas ni recortes
inventados. Se compararon 16992 vértices de triángulos serializados en MODL y
MLOD con esos originales, error máximo inferior a 0,05 mm. `food_localization`
añade once claves privadas en 23 idiomas: CTSS/TTAs originales y griego de
autoría explícita, sin alterar las tablas anteriores ni fuentes globales.

`WorkbenchTakeoutTray` usa el sistema nativo de comida/porciones/limpieza de
papel, conserva ocho cajas y cambia al modelo original de una/vacía al agotarse.
`WorkbenchMunchieDemand` adapta la consulta a Sims y comidas nativos. Sus
75 comprobaciones y doce mutaciones ejecutan esos controladores con fronteras
simuladas; dos controles adicionales detectan la omisión de los morphs de las
mallas. La exportación/importación añade una clave privada para la cantidad
real de cajas: el contador privado de `ServingContainerGroup` conserva ocho
porque este adaptador no lo decrementa. La lectura usa el contador nativo si
falta la clave propia y nunca rellena una bandeja vacía. Las pruebas del
contrato de streams no prueban la serialización binaria de TS3.
Todavía faltan fábrica de comida, transporte/colocación, transacción,
cancelación/recarga de entregas y la prueba nativa de tomar/comer las cajas.
Los recursos de caja individual y pizza transportada están preparados como
props; esto no demuestra aún su uso correcto en la escena.

El punto `checkpoints/munchie_food_261` congela 261 fuentes, la DLL, las
59 suites y la lectura de 1222 recursos, 357 CLIP y 31 JAZZ. Después de ese
punto se añadió la exportación/importación anterior: compilación y gate
específico correctos, nueva regresión completa pendiente antes de empaquetar.
La instalada sigue siendo 0.34.5; no se generó un paquete 0.35 de entrega.

## Plan histórico previo al diseño de la candidata

1. Completar los demás juguetes, espectadores, trucos, cometa y aspersor, con
   clips y eventos originales. Terminar la alternativa infantil pequeña del
   juguete giratorio y comprobar su autonomía en el motor.
2. Completar los demás residuos, efectos de avería,
   entrega de comida y seguridad. Conectar y probar los dos robots
   flotantes y comprobar los ciclos nuevos de Hidro-robot y limpieza en TS3.
3. Comprobar activación/herencia en TS3 y
   completar tareas, descontrol, averías y reparación de Servo. Conservar su identidad;
   no activar banderas de otro oculto ni sustituirlo por un SimBot.
4. Añadir localización original de todas esas interacciones nuevas.
5. Completar retirada, viaje/recarga, encargos cancelados y referencias de
   Servo. Verificar propiedad de cada unidad y limpieza de drivers pendientes.
6. Pruebas específicas de navegación/lifecycle, compilación y regresión final
   tras congelar fuentes; empaquetado aditivo, lectura posterior, documentación
   e instalación solo con TS3 cerrado. Pruebas visuales nativas pendientes.

No ejecutar los main de exportadores históricos ni escribir en sus snapshots.
El paquete de `baseline/` comparte un enlace duro con la copia preservada: no
escribir nunca a través de ese archivo.

Los exportadores esqueléticos no convierten todavía el audio ni los morphs
faciales originales. Estos faltantes impiden afirmar un port audiovisual 1:1.

## Integración de la lógica de los robots

La compilación de 265 fuentes conecta las siguientes mecánicas al simulador de TS3.

- El robot repartidor busca demanda en el solar, reserva el pedido y entrega pizza o dim sum de TS3. Cobra §40 después de colocar correctamente la comida. La avería produce comida estropeada sin cargo. Los envases y las animaciones al comer son los nativos de TS3. El desplazamiento usa la entrada y la cuadrícula de ruta del solar. La comida aparece al colocarla.
- El robot de seguridad prioriza el robo en curso y reconoce interacciones nativas específicas de vandalismo y pequeños hurtos. Comprueba el objetivo tras acercarse y usa las reacciones nativas de sobresalto y aturdimiento. En un negocio, la decisión de salir queda en el flujo de clientes para conservar el cobro.
- Servo intenta cuidado infantil, reparación, limpieza y jardinería en ese orden, con las interacciones de TS3. El descontrol parte del ánimo nativo. Si termina averiado, otro Sim puede repararlo con Destreza, con progreso que se conserva al interrumpir. El riesgo aumenta si quien lo repara está sobre un charco.

La validación específica ejecutó 32 comprobaciones de entrega, 17 de seguridad,
75 de comida y 5407 de reglas y necesidades de Servo. Las pruebas simulan las
fronteras del motor. La verificación de las tareas y la reparación en partida,
el guardado, las rutas y las animaciones sigue pendiente. Los juguetes
pendientes y la presentación de las mesas requieren recursos con un diseño
propio o nativo de TS3 para una versión distribuible. El material histórico
de staging se conserva como referencia de investigación. La versión instalada
sigue siendo 0.34.5.

La compilación y las 59 suites generales pasaron en el punto de control
`native_robot_jobs_265`. Su manifiesto registra la DLL, las fuentes
modificadas y los informes de la verificación. Es un punto de control
de desarrollo.

## Candidata 0.35.0 empaquetada

Se instaló en `Mods/Packages` el paquete único generado en
`D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.0/`. Combina la DLL
actualizada, 355 recursos nuevos y los 5574 recursos restantes de la 0.34.5.
El SHA-256 de la copia instalada coincide con el de la entrega. La versión
0.34.5 está disponible en la carpeta `baseline` de la etapa de talleres.

Los tres talleres ofrecen 18 recetas. El jugador puede fabricar una unidad
o una serie, reanudar el trabajo, desecharlo, guardar o vender el resultado
y asignar la fabricación a un empleado. Se conservan el nombre, la descripción,
el progreso y los cargos de materiales. Las recetas permiten personalizar
el nombre y la descripción. Los modelos se entregan con una paleta fija.

El diseño de los talleres y productos se creó para esta versión. Las
interacciones usan gestos y reacciones de TS3, con movimiento de las piezas
para la plataforma, la cometa, el camión y el robot de bolsillo. El robot
doméstico usa atuendos nativos de Triunfadores y su receta requiere esa
expansión. Los textos de esta versión abarcan los 23 idiomas del mod.

Se verificaron 59 suites generales, 718 comprobaciones de fabricación y
transacciones y las pruebas específicas de robots. La lectura independiente
comprobó 66 niveles de detalle, sus posiciones y los slots de ruta y
contención declarados. El manifiesto acompañante registra la lectura de los
5930 recursos del paquete. Queda pendiente probar en una partida de TS3
la compra, el render, las rutas y el ciclo de guardado y recarga.

## Corrección 0.35.1 con recursos originales

La candidata instalada en `Mods/Packages` se generó desde la base 0.34.5 y
las exportaciones originales que el usuario aportó al proyecto. El paquete
se encuentra en `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.1/`.

Las mesas, sus productos, herramientas y cuerpos robóticos vuelven a utilizar
sus modelos, esqueletos y texturas originales. La personalización usa los
diálogos nativos de nombre y descripción de la 0.35.0. Se recuperaron los
presets originales de catálogo. La selección de esos presets en el diálogo
de fabricación sigue pendiente.

Los controladores de fabricación, giro, reparación de robots y encendido de
Servo están conectados a sus escenas originales preparadas. El bloque, la
caja sorpresa, el camión, el robot de juguete, la cometa y el aspersor usan
los clips de TS2 adaptados para adultos y niños. El giratorio conserva las
dos edades infantiles originales de su implementación preparada. Los otros
usos de niños pequeños y las reacciones de los espectadores requieren trabajo
adicional. También quedan pendientes el audio y los gestos faciales de TS2.

La cometa vincula el carrete a la mano izquierda. La reparación del robot de
juguete usa el robot en la derecha y el destornillador en la izquierda,
siguiendo los eventos originales. Las piezas temporales se eliminan al
terminar o cancelar. El robot repartidor usa sus clips de transporte y
colocación. La comida china usa el recipiente original con receta de TS3.
Se añadió recuperación del atuendo original para los robots domésticos
creados con la apariencia de la candidata 0.35.0.

La validación completó las 59 suites generales, 718 comprobaciones de
fabricación, 148 comprobaciones del controlador de escenas y los controles
específicos anteriores de robots. La lectura binaria comprobó 505 CLIP,
43 JAZZ, los 24 objetos principales y los modelos de Servo. Las llamadas
nativas de las pruebas de controladores están simuladas. La ejecución de
las rutas, la alineación visual, el guardado y la recarga en TS3 continúan
pendientes de prueba en partida. El paquete conserva byte por byte los
5574 recursos de la base ajenos a la DLL.
