# Caja, bolsas y postura de Rally — candidata 0.33.6

Integra la salida hacia caja preparada en 0.33.5. Esa candidata no llegó a instalarse: esta entrega sustituye directamente a 0.33.4 e incluye ambas reparaciones.

## Interacciones de caja

La referencia es TTAs 54544173:7FDE81DC:1 de EP3/EP9, con sus BHAV y hashes conservados en research/register_EP3.json y register_EP9.json. El original distingue «Ser personal de caja» de «Cobrar a estos clientes». La primera mantiene un turno; la segunda acaba cuando la cola queda vacía. Se ofrecen ambas sobre las registradoras OFB. Las otras acciones utilizan los títulos originales «Pagar por los artículos», «Ajustar precio a todo» y «Asignar». El menú genérico de gestión se retira de estas cajas; teléfono, ordenador y otros accesos conservan sus funciones.

El fallo del turno activo tenía dos partes: WorkRegister.DutyLoop finalizaba cuando se reservaba cualquier cobro, incluso antes de existir la acción receptora del cajero; además, el receptor se insertaba con prioridad superior, que el motor interpretaba como cancelación del turno anterior. Los empleados recibían un turno nuevo mediante el despachador de trabajo; el propietario activo no.

Ahora el receptor adopta la prioridad exacta del turno que está atendiendo esa caja. El turno cede solo cuando el receptor de su propio CheckoutCycle está efectivamente en cola. Utiliza ShouldReenque y Resume, el protocolo nativo de InteractionQueue. El motor coloca la misma instancia original detrás del cobro y la reanuda después; no se sustituye por turnos nuevos tras cada cliente. Cancelar esa instancia impide su reanudación. No se emplea MustRun ni una prioridad que impida emergencias.

El modo «Cobrar a estos clientes» termina al vaciarse la cola. El modo continuo permanece esperando nuevos clientes. La retirada del objeto, invalidación del negocio y las interrupciones nativas de emergencia siguen pudiendo finalizarlo. La modalidad nueva se conserva en su Definition; las antiguas definiciones guardadas mantienen por defecto el modo continuo.

Bootstrap retira primero todas las definiciones antiguas y agrega después las dos modalidades: al compartir tipo, retirar y agregar alternativamente eliminaba una de ellas. Los registros nativos de EA no reciben estas acciones.

## Recoger compras abandonadas

CleanShoppingBag llamaba StandardEntry(), que añade al actor a la lista de uso del objeto. CarrySystem.PickUp comprueba primero InUse y por ello rechazaba esa misma bolsa como ocupada. La interacción usa ahora StandardEntry(false); la adquisición y retirada de la lista de uso quedan a cargo del flujo nativo de transporte y la limpieza existente.

Se mantienen los filtros de propietario/empleado, la ruta, la negativa ante otro usuario y la devolución de artículos mediante Market.ReturnBasket. No se elimina una bolsa ni se devuelven artículos si falla la recogida. La traza añade BAG_CLEANUP_BEGIN y BAG_CLEANUP_PICKUP.

## Brazos y piernas de ¡Somos una piña!

El usuario precisó deformación de ambas extremidades. La herramienta de captura no pudo inicializarse (failed to write kernel assets; os error3), por lo que esta candidata no se presenta como observada en el render de TS3.

Se sustituyen únicamente los cinco CLIP corporales de Rally. Los originales contienen contactos propios con mouth_grip y contactos con slot_centerpoint_ik del megáfono. El convertidor compartido los trataba como contactos entre actores y dejaba algunos sin resolver; otros controladores se interpretaban en el espacio del modelo en vez de la referencia de boca/objeto.

La conversión aislada construye la escena fuente con el megáfono sujeto al grip derecho, resuelve primero la mano derecha y después los objetivos dependientes de la izquierda, y conserva las influencias ContactIk. Para estas fases, root_trans/ContactIk es cero: se conservan las articulaciones físicas de los pies y el plano original de las rodillas, en vez de arrastrarlas a controladores que pueden quedar bajo el suelo. En Loop2 a4100ms el controlador derecho antiguo queda a−0.353m y el pie físico original a+0.132m. No se cambia el convertidor global ni las animaciones ya aceptadas de ropa, restaurantes o cobros.

Se mantienen los495 fotogramas, frecuencia30Hz, eventos100/101/102 y sus tiempos, grafos, tres ciclos finitos, accesorios, mallas y calibración de agarre. La reconstrucción fraccional del ANIM sigue teniendo los límites conocidos de su muestreador; la comprobación es de recursos y esqueleto, no certificación del skinning o mezcla del motor real.

## Salidas de clientes incluidas

Se conserva CustomerDeparture de la candidata 0.33.5: un NPC retenido con compras pendientes pasa por la caja normal antes de retomar un GoHome, cambio de solar o salida laboral. No reinicia paciencia ni realiza cobros ficticios. Respeta las órdenes de la familia activa, emergencias, acciones no cancelables y abandono original por falta de atención. Véase SALIDA_CLIENTES_0_33_5.md y las capturas de la etapa anterior.

## Localización, verificación y entrega

Las cuatro etiquetas de caja se toman de las tablas originales en22 idiomas; griego está redactado expresamente. Las23 STBL conservan sus otras entradas. El prefijo ejecutable del localizador numérico0.30.3 permanece idéntico.

verify_retail_service_0336.py ejecuta el DutyLoop, Resume, elección de prioridad receptora y las políticas nativas RemoveLowerPriorityInteractions/ConsiderReenqueing originales. Incluye cinco cobros sucesivos sobre la misma instancia, modo temporal, cancelación manual y emergencia, con controles negativos de cada regresión. Prueba también la recogida y rechaza el StandardEntry anterior, relee los cinco CLIP, conserva eventos/reloj y comprueba las longitudes de las extremidades en cada fotograma. Reejecuta la política de salida de clientes y su correlación con los registros. El gate general mantiene59 suites.

El paquete contiene5122 recursos y209 fuentes. Se reemplazan S3SA,23 STBL y5 CLIP; los5093 restantes permanecen idénticos. No se modifican partidas. Queda pendiente observar en TS3 la recogida, la postura de Rally y el ciclo real de dos o más clientes sin que desaparezca el turno original de caja.
