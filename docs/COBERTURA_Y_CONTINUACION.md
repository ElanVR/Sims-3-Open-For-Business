# Cobertura y continuación del port

## Estado actual — 0.9.0

La revisión de clientes de tiendas se detalla en [CLIENTES_0_9.md](CLIENTES_0_9.md). Sustituye las simplificaciones de decisión, máximo de tres artículos, espera fija y liquidación invisible de cestas abandonadas. Incluye crítico físico, premio con modelo nativo, escaparates y continuidad después de pagar. Se compila contra TS3 y pasa pruebas externas; falta la prueba nativa. Siguen pendientes restaurante completo, efectos de conversaciones ordinarias, estados específicos de mercancía, expiraciones y ramas de otras expansiones. **El objetivo completo permanece abierto.** Las matrices siguientes son el historial y no describen por sí solas la cobertura actual.

## Cómo interpretar el estado

- **Implementado:** existe código compilado en 0.2.0; su ejecución en TS3 no está validada aún.
- **Adaptado:** existe código con una equivalencia explícita para TS3, no una reproducción exacta.
- **Pendiente:** no debe anunciarse como parte terminada del paquete.

**El objetivo sigue siendo recrear la funcionalidad completa. Esta primera distribución no cierra ese objetivo.**

## Actualización 0.6.0

Los cambios de mercancía, carteles, reposición, celular y turnos se detallan en [VENTA_REPOSICION_Y_TURNOS_0_6.md](VENTA_REPOSICION_Y_TURNOS_0_6.md). Incluyen objetos propios con las mallas originales, retiro inmediato a la cesta, reposición en la ranura exacta, colores persistentes, acceso desde el teléfono del HUD y regreso tras necesidades. Su ejecución requiere la prueba del usuario. Las bolsas abandonadas se liquidan automáticamente; su objeto y las sombras de los carteles siguen pendientes.

La siguiente matriz conserva el estado histórico de la primera versión y no sustituye las notas de revisiones posteriores.

## Matriz funcional de la primera versión

| Sistema de Open for Business | Estado en 0.2.0 | Alcance y diferencia |
|---|---|---|
| Negocio en casa | Implementado | Registro sobre vivienda del hogar |
| Negocio comunitario | Implementado | Propiedad completa mediante inmobiliaria nativa |
| Varios negocios | Implementado | Registro separado por mundo y solar; talentos personales compartidos |
| Apertura y cierre | Implementado | Control manual y horario; cerrar al público separado de enviar empleados a casa |
| Cartel de abierto/cerrado interactivo | Pendiente | Estado actual en la gestión; falta objeto controlador equivalente |
| Propiedad y sucesión | Adaptado | Responsable elegible del mismo hogar; transferencia entre hogares e herencia aún pendientes |
| Panel empresarial permanente | Pendiente | Gestión nativa por ventanas y pestañas disponible |
| Marcado de mercancía | Implementado | Artículos compatibles colocados o importados del inventario |
| Modo visual de marcar venta en Comprar | Pendiente | Falta herramienta y resaltado integrado |
| Precios y descuentos | Adaptado | Precio fijo/porcentaje y oferta social de descuento |
| Objetos reales y compra | Implementado | Transferencia a inventario personal/familiar |
| Cesta de compra | Adaptado | NPC hasta tres artículos reservados lógicamente; jugable compra un artículo por confirmación |
| Cola y caja | Implementado | Sincronización nativa y espera máxima de 45 minutos |
| Pago y compensaciones | Implementado | Una confirmación por cesta; fallos probados fuera del juego |
| Reposición de catálogo | Implementado | Coste y plantilla persistente |
| Reposición de fabricación | Adaptado | Unidad real del mismo nombre; falta resolver todas las variantes |
| Colocar productos en estantes complejos | Pendiente | Se preservan ranuras simples; requiere pruebas por expositor |
| Clientes NPC | Adaptado | Vecinos reales disponibles; cupos originales por rango |
| Clientes jugables | Implementado | Compra dirigida y entrada por tiempo sin controlar su autonomía |
| Interés de compra y efectos del precio | Adaptado | Fórmula nueva, atención social y espera |
| Ayuda, oferta, descuento, insistencia y deslumbrar | Adaptado | Gesto social nativo; efectos nuevos de interés y fidelidad |
| Insignia de ventas | Adaptado | Experiencia práctica y requisitos por acción |
| Insignia de caja | Adaptado | Experiencia por artículos cobrados |
| Insignia de reposición | Adaptado | Tiempo de reposición menor por nivel |
| Insignia de cosmetología | Adaptado | Cambios de imagen nativos |
| Insignias de flores, juguetes y robótica | Adaptado | Actividades equivalentes de TS3; unidades de progreso propias |
| Enseñanza de insignias | Adaptado | Experiencia limitada por instructor |
| Enseñanza de ventajas comerciales | Pendiente | No confundir con enseñanza de insignias |
| Fidelidad individual | Implementado | Umbrales originales; incrementos por acciones adaptados |
| Rango y puntos máximos | Implementado | Rangos originales y prevención de puntos repetidos |
| Primera venta y recuerdo | Adaptado | Notificación; falta objeto equivalente al primer simoleón enmarcado |
| Cinco ventajas de dinero | Adaptado | Ayudas únicas por nivel; importes pendientes de contraste final |
| Cinco ventajas de contactos | Adaptado | Relación, contactos y consulta de presupuesto |
| Cinco ventajas de percepción | Adaptado | Ánimo, interés, cliente probable, persuasión y manipulación |
| Cinco ventajas de motivación | Adaptado | Ánimo y necesidades; TS3 no tiene los mismos puntos de influencia |
| Cinco ventajas de proveedores | Adaptado | Porcentajes originales para reposición, no para modo Comprar |
| Contratación y tarea | Implementado | Ventas, caja, reposición, limpieza, fabricación, cocina, estilismo, camarero, gerente |
| Salarios y deuda | Adaptado | Pago real entre hogares; salario justo calculado con fórmula nueva |
| Descansos, satisfacción y renuncia | Adaptado | Conserva autonomía; ritmo propio |
| Despido | Implementado | Libera trabajador e intenta liquidar deuda |
| Uniformes y diseño de uniforme | Pendiente | Sin reemplazo de ropa en esta versión |
| Gerente | Adaptado | Cinco niveles sumados de insignia y gestión física remota |
| Consulta telefónica al gerente | Pendiente | Hace falta conversación y estado de supervisión |
| Ganancias remotas | Adaptado | Son ventas reales del mundo abierto, sin estimación duplicada |
| Estilismo y resultados | Implementado | Estación y callback nativos; falta validar CAS y rutas |
| Carta, cocina, porción y entrega | Implementado | Recetas y comida reales |
| Recepcionista, asignación de mesa y toma de pedido | Pendiente | Necesario para completar el restaurante |
| Cuenta del restaurante y comensales agrupados | Pendiente | Cobro por entrega actual; falta flujo completo |
| Entrada por tiempo | Adaptado | Cobro proporcional, confirmación jugable y fidelidad por estancia |
| Bandatron y decisión visual de admisión | Pendiente | Falta controlador de acceso y animación equivalente |
| Crítico comercial | Pendiente | Reseña agregada diaria provisional; no crítico presencial |
| Placa del mejor negocio | Pendiente | Requiere criterio del crítico y objeto nativo equivalente |
| Flores y arreglos | Adaptado/parcial | Se venden flores de TS3; sin recetas nuevas de ramos |
| Juguetes y robots | Adaptado/parcial | Invenciones y bots nativos; falta venta y entrega segura de bots-personaje |
| Bluewater Village y objetos arquitectónicos | Equivalentes nativos | No se crea un mundo nuevo; se usan solares y catálogo existentes |
| Guardar, cargar y desinstalar | Implementado, sin validar | Procedimiento y limpieza programados; falta prueba real |
| Turismo, mundos de viaje y cambio de hogar | Pendiente | Identificación por mundo disponible, compatibilidad completa sin validar |

## Secuencia para completar el objetivo

### Puerta de validación 1: núcleo de comercio

Validar carga inicial, gestión, una compra, pago, reposición, cierre, cambio de Sim, guardado y carga. Corregir los errores nativos antes de sumar más controladores. Comprobar si el comerciante original asignado por la caja compite con los empleados del mod; no se afirma resuelto sin ejecutar el caso.

### Puerta de validación 2: mano de obra y operación prolongada

Turno de varias horas, descanso, impago, renuncia, despido, gerente, dos negocios, cierre durante ruta, compra durante cierre y cambio de familia. Añadir uniformes, traspaso/herencia y consulta telefónica al gerente.

### Puerta de validación 3: servicios completos

Restaurante con recepcionista, grupos, mesa reservada, pedido, preparación, entrega sentada, cuenta y retirada de platos. Salón con CAS, resultado fallido y separación de la profesión nativa. Local de pago con terminal y cancelación de entrada.

### Puerta de validación 4: paridad de reglas y presentación

Completar efectos de las 25 ventajas, transmisión de conocimiento y descuento en modo Comprar. Validar el panel empresarial no modal reconstruido en 0.2.0 y completar herramientas de modo Comprar y recompensas visuales equivalentes. Implementar crítico físico y placa.

### Puerta de validación 5: fabricación y compatibilidad

Lista de artículos seguros, calidad y variantes, bot-personaje, mesas/estantes especiales, mundos de viaje, combinación con mods comerciales y de autonomía, localización completa y desinstalación validada.

## Criterio de finalización

El port se considerará completo cuando cada función solicitada tenga implementación o equivalencia aceptada, sus pruebas nativas estén registradas y las partidas puedan guardarse, cargarse y migrarse sin duplicación de objetos, fondos ni participantes retenidos. Un paquete que compila, o una lista de 25 ventajas, no satisface por sí solo ese criterio.


## Revisión 0.3.0

Implementados en código: flujo telefónico de apertura/cierre doméstico, indicador circular con consultas laterales, contratación múltiple hasta ocho empleados, panel de habilidades e insignias, precios por siete bandas con confirmación, herramienta de selección en el solar, indicadores proyectados de empleados y pago de clientes en cola al cerrar el cartel. Véase REFERENCIAS_Y_FLUJO_0_3.md. La ejecución dentro del simulador sigue siendo un gate separado; ninguna prueba externa confirma esos recorridos. La recreación completa de Open for Business sigue pendiente.
