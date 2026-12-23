# Restaurante — candidata 0.12.3

Esta entrega prepara el ciclo de restaurante para probarlo en TS3. Compila con las bibliotecas reales del juego y pasa las pruebas de reglas, coordinación, contabilidad y recursos. **Esta candidata corregida aún no se ha ejecutado en TS3 y no es un port 1:1 terminado.** La matriz adjunta identifica los detalles pendientes.

La tienda conserva los 433 recursos anteriores que no son el script, incluidos sus modelos, CLIPs y JAZZ. El código de Checkout, CheckoutScene, CheckoutResult, ShoppingBagPosture y TradeAnimationSession sigue siendo el aprobado en 0.11.7.

## Servicio y consumo 0.12.3

Correcciones de esta candidata:

- Recepción tiene una interacción de puesto: enruta al podio, permanece allí mientras espera, sale para atender un grupo y regresa. Cierre, descanso urgente, cancelación o cambio de trabajo terminan esa espera.
- La asignación de empleado prevalece sobre antiguas asignaciones del propietario: un cocinero no se selecciona como camarero por una tarea anterior que seguía activa.
- Al crear un plato, se conserva su identidad y su estado preparado. Si falla la colocación en el punto de recogida de la cocina, se reintenta colocar ese mismo plato con su cocinero; no se cocina otro. La mesera recoge solamente comida preparada confirmada en la cocina y la coloca en el slot reservado del cliente.
- Las tareas conservan su propietario mientras ejecutan acciones nativas internas de sentarse/comer/limpiar. La espera del comensal termina por su bucle normal, sin marcar al cliente con CanceledByScript antes de comer.
- Fallar la entrega no borra el plato ni cobra la comida. Si se pierde físicamente una porción preparada, se cancela el pedido mediante la recuperación existente, sin generar comida de reemplazo. Sigue pendiente la coreografía original por grupo con bandeja.

**Reinicia TS3. No necesitas recolocar el podio, la cocina ni las mesas desde 0.12.2.** Revisa que Recepción, Cocina y Camarero estén asignados a Sims distintos y convoca al personal. Para una observación clara, comienza con puestos libres y las mesas vacías.

Con el propietario en el restaurante: Ctrl+Mayús+C → `ofbdine start 3`. El informe registra ahora `ASSIGNED`, `COOK_PREPARED`, `COOK_PASS_READY`, `PASS_READY`/`PASS_REFUSED`, `SERVED_IN_RESERVED_SLOT` y `NATIVE_EAT_DONE`/`NATIVE_EAT_REFUSED`, junto al actor, puesto, plato, padre, mano y razones de salida. Si se atasca, ejecuta `ofbdine dump` durante el problema y recoge el ZIP antes de cerrar con el script de esta carpeta.

Compilación con referencias TS3 y 43 suites locales PASS, incluidas 36 pruebas del coordinador y 20 del adaptador de entrega con motor simulado. No hay validación de esta candidata dentro de TS3. Los 495 recursos anteriores que no son script siguen idénticos a 0.12.2.

## Corrección previa de mesas 0.12.2

La 0.12.1 exigía `GameObject.Sittable`. Las sillas de comedor y taburetes nativos implementan `ISittable` directamente con `PartComponent<SitData>`; ese componente opcional normalmente es nulo. El escáner ahora usa `SittingHelpers.CastToSittable`, igual que el Sit nativo.

**Desde 0.12.1 basta reiniciar TS3 y volver a abrir el restaurante. No hay que vender ni volver a colocar objetos por esta actualización.** Los 495 recursos anteriores que no son script son idénticos. Las instrucciones de volver a colocar podio/cocina más abajo corresponden a actualizar desde la antigua 0.12.0.

La detección es automática: la mesa/barra debe implementar la superficie nativa de comer; cada silla/taburete debe estar acoplado a su slot del mueble. No se registra cada mesa ni se requiere una mesa exclusiva. Estar cerca visualmente no crea esa asociación. Un objeto decorativo sin función de mesa de comedor no sirve.

El equipamiento se reconoce aunque alguien esté sentado o haya un plato en la mesa. Para sentar grupos nuevos se sigue exigiendo sitio disponible: mesas ordinarias reservadas por grupo; barras por asiento. Los platos u objetos que ocupen el slot exacto de comer bloquean ese puesto, no necesariamente toda la decoración de la mesa.

Si falla, selecciona al propietario en ese solar, abre Ctrl+Mayús+C y escribe `ofbdine dump`. El informe incluye `TABLE`, `TABLE_SEAT`, `TABLE_SCAN`, nombre/tipo de mesa, pares de slots, silla asociada, plazas libres y motivo: `no_attached_chair`, `not_sittable`, `seat_parts_missing`, `no_sit_data`, `chair_occupied`, `food_slot_blocked`. Recoge el ZIP con el script adjunto. `ofbdine start 3` observa el ciclo real de servicio.

La corrección de mesas sigue cubierta por 22 casos del escáner de producción. No se ejecutó TS3 para certificar esta candidata.

## Corregir el negocio de prueba anterior

La 0.12.0 registraba siempre una tienda al usar **Abrir negocio en casa**. Eso pedía caja y ejecutaba el controlador de comercio. El restaurante puede funcionar en una vivienda del propietario; esta candidata permite elegir el tipo al registrarlo.

1. Vende y vuelve a colocar **el podio y la cocina** para que los nuevos objetos carguen los modelos, rig y huella correctos. Conserva libres las dos casillas de la cocina y su frente.
2. Con el propietario seleccionado, pulsa el podio → **Restaurante... → Establecer restaurante en este solar**. Convierte la tienda existente conservando empleados y cuentas. Termina antes cualquier compra pendiente. También existe **Configuración → Cambiar tipo de negocio**.
3. Asigna tres Sims distintos a **Recepción**, **Cocina** y **Camarero** desde el podio. Pulsa **Convocar empleados**; asignar un puesto no convoca por sí solo a un empleado enviado a casa.
4. Revisa la carta y abre el negocio desde su panel. No hace falta una caja registradora para el restaurante.
5. Ejecuta **ofbdine start 3** y deja correr el juego. Si llegan clientes y no hay servicio, ejecuta **ofbdine dump** y recoge el ZIP.

Los nombres y descripciones del catálogo incluyen desde 0.12.1 español de España y México con los identificadores correctos de TS3. La previa `modelos_restaurante.png` muestra las mallas empaquetadas fuera del juego; no certifica su aspecto en TS3. Se mantienen animaciones de cocina nativas: aún no se conectaron las pistas originales de movimiento de ambos objetos ni el cubo de reflexión de TS2.

## Preparación

1. Instala solamente con TS3 cerrado. Conserva una copia de la partida.
2. En el solar propiedad del hogar, registra un negocio de tipo **Restaurante** desde Negocios → Administrar negocios o selecciona Restaurante al usar Abrir negocio en casa. Un negocio ya registrado puede gestionarse desde su panel. No es necesario usar la caja de la tienda para cobrar comidas.
3. Coloca **Podio de recepción — Abren Negocios**, §200, en **Decoración → Varios**. Ahora usa la malla y texturas originales del podio de TS2. Mantiene la plantilla de rutas de Movida en la facultad, expansión instalada.
4. Coloca **Cocina de restaurante — Abren Negocios**, §2500, en **Electrodomésticos → Cocinas**. Ahora usa la malla y texturas originales de la cocina de TS2, con dos casillas de ancho y los puntos de cocina de TS3. Deja espacio para que el chef y el camarero accedan a su frente.
5. Coloca mesas con sillas o barras con taburetes. Cada silla debe estar asociada a un sitio nativo de la mesa y tener su lugar para el plato libre. Una mesa ocupada o reservada no se comparte entre grupos; las barras admiten reserva por taburete.
6. En el podio, **Restaurante → Planificar carta** permite añadir y quitar platos. Confirma con el visto bueno. **Establecer precios de la carta** cambia el precio de nuevos grupos; los grupos ya admitidos conservan su porcentaje.
7. Asigna empleados a **Recepción**, **Camarero** y **Cocina**, convócalos y abre al público. También puedes asignar esas tareas a Sims propietarios con **Trabajar de recepcionista/camarero/en la cocina**. Cada Sim tiene una tarea principal: hacen falta trabajadores distintos para atender varias etapas simultáneamente.

## Flujo a comprobar

Recepción → reserva de mesa → sentarse realmente → elegir comida → tomar pedidos → cocina → recoger el plato preciso de la cocina → servir en el sitio reservado → comer sentado → resolver la cuenta → limpiar → liberar el grupo.

Los NPC eligen entre la carta, incluyendo sus comidas favoritas cuando tienen equivalente. El chef no necesita conocer todas las recetas: una receta demasiado difícil puede quemarse. Los Sims controlados usan **Pedir mesa** en el podio y **Elegir plato** o **Elegir plato para el grupo** al estar sentados. Al terminar, **Pagar cuenta** cobra la mesa a quien paga. Los NPC pagan por comensal al finalizar la visita.

No se cobra al crear o entregar un plato. Los ingredientes se descuentan al servir. Hay descuentos de relación, comidas invitadas, penalizaciones por demora/comida quemada/mal precio y propinas al hogar del camarero. Una cuenta sin fondos se publica como factura nativa en el buzón; el diagnóstico la distingue de un pago de contado.

El cierre al público impide admitir nuevos grupos. Los grupos ya sentados terminan su ciclo si se mantiene el personal. Despedir al personal o abandonar el solar puede cancelar tareas; por eso hay una prueba separada de esos casos.

## Consola y diagnóstico

Abre la consola con **Ctrl + Mayús + C**, escribe un comando y pulsa **Enter**. No hace falta `testingcheatsenabled`.

```text
ofbdine start 3
```

Selecciona un Sim en el solar del restaurante antes de empezar. Este comando observa tres grupos reales con comida, pago de contado y limpieza terminados. No crea clientes, teletransporta Sims ni completa tareas por tiempo. Deja correr a velocidad normal.

```text
ofbdine status
ofbdine dump
ofbdine stop
ofbdine help
```

`status` muestra el progreso. Si un grupo se atasca, usa `dump` inmediatamente; incluye el tipo de negocio, equipamiento faltante y empleados (tarea, convocado, presente, descanso, otra ocupación), además de fase, cliente, receta/GUID, silla, slot, plato/parent, acción, razones de salida y cuenta. `stop` escribe el informe y termina la observación.

**PASS** exige tres ciclos observados con pago y limpieza. Una factura, comida caída, comida invitada o salida sin pagar no cuentan como pago exitoso. Un informe con menos ciclos es **INCONCLUSIVE**. El resultado prueba solamente los casos observados.

Después abre **Recoger_diagnostico.cmd** de esta carpeta. Recoge informes recientes del mod y crashes, con límite de 16 MB, sin copiar partidas ni controlar el juego. Indica el ZIP creado en `D:\TS3_Modding_Diagnostics\restaurant_0_12_3`.

## Pruebas después del ciclo básico

- Dos grupos distintos: no deben sentarse en la misma mesa normal.
- Un grupo de dos o tres Sims: recetas y cuentas conservan su cliente y silla.
- Empleados ajenos al hogar, y propietario trabajando de chef o camarero.
- Guardar/cargar esperando mesa, esperando comida y con platos ya servidos.
- Cerrar al público con un grupo sentado; cancelar una acción y dejar reintentar.
- Plato con dificultad superior al chef y cuenta sin fondos.
- Probar una compra de tienda con `ofbtest start 3`, para verificar la integración en el juego además de las regresiones locales.

## Volver a la versión aprobada

Con TS3 cerrado, sustituye el paquete por el de `D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.11.7`. Usa la copia de la partida anterior a colocar objetos nuevos: esa versión no conoce las clases nuevas del restaurante.
