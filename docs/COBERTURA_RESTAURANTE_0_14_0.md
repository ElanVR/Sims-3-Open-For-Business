# Candidata 0.14.0: cámara y herramientas de negocio en Construir/Comprar

Panel/controles siguen objetivo de cámara y solar nativo de edición. Marcado entraComprar/saleVivir; candado mayorista aplica escalas por producto antes de selección nativa, conserva cobro/undo, autoetiqueta colocaciones y registra supervivientes. 53 suites locales PASS, cámara61, tools43, metadata72; runtime no probado. Sólo script, 539 assets previos idénticos. Catálogo inferior conserva controles TS3; reproducción visual completa TS2 y bloqueo genérico de uso/depreciación siguen pendientes. No declarar certificada paridad1:1 ni inferir de mocks la conducta C++ real. Ver LEEME_NEGOCIOS.

# Candidata 0.13.1: contexto por solar

Panel local siempre resuelve solar/mundo actuales, invalida acciones diferidas y herramienta de venta al viajar; selección explícita de otro negocio usa diálogo remoto y no fija el panel. Visitas preferidas por solar y lookup de negocio específico en caja/social/fidelidad. 54 pruebas nuevas de producción con dobles del motor; 52 suites completas PASS, diagnóstico31. Sólo script cambia, 539 assets anteriores exactos. Sin migración ni fusión de registros/cuentas; varios negocios del mismo hogar ya soportados por World/LotId. Presencia/gerente y fondos del hogar compartidos siguen sus reglas originales existentes. Ejecución nativa y persistencia en juego por confirmar. No modifica coreografía ni reglas del restaurante previas.

# Candidata 0.13.0: consideración y fidelidad del restaurante

Se conectan CustomerBrain, CustomerRules/OriginalCustomerTuning, CustomerSalesRules, CustomerReview y CustomerIndicators existentes a la recepción NPC. Oferta original del podio: porcentaje / valor100; hambre activa. Interés real con barra nativa, aceptación99, límites5 ciclos vacíos/15 totales, ayuda y rechazo seguro. Comida favorita/aleatoria y presupuesto real del plato después de aceptar; descuentos individuales. Ninguna cuenta por explorar. Grupos dirigidos y pedidos previos mantienen su ruta. Fidelidad persistida, rango, recurrencia, propinas y penalizaciones ya existentes reutilizados; actividades del crítico conectadas. 51 suites PASS, 46 casos nuevos, 61 del coordinador. Sólo script cambia; 539 recursos anteriores idénticos. No ejecutado en TS3. Sigue pendiente el port completo de coreografía y objetos restantes descritos abajo.

# Candidata 0.12.9: lectura y props de pedidos

Clips de carta corrigen las referencias de metas de manos/codos al torso. Infantil se adapta a hombros y alcance; no es un clip TS2 infantil original. Se importan malla/rig/textura de la libreta original accessoryRestaurantCheck y un bolígrafo original compartido con identidad de restaurante. Tomar pedidos ya no crea props de reposición. 50 suites locales PASS y auditoría de 3.302 comprobaciones de curvas/mallas/bindings. Comparación visual/motor TS3 pendiente; caras/sonidos aún pendientes. No certificar restaurante 1:1 completo ni sólo por auditoría.

# Candidata 0.12.8: limpieza asignada al camarero

Retira la continuación automática de limpieza del comensal antes del siguiente turno del motor, conservando plato y órdenes previas. La recogida exige rol de camarero. La recepción ahora termina en la silla reservada y añade trazas físicas de rechazo. 49 suites locales PASS; runtime pendiente. Sólo cambia script frente a 0.12.7. Un flujo observado en el ZIP anterior consumió/cobró una comida, pero la observación del usuario revela que la limpieza la hizo el cliente: no certificar ese caso como servicio correcto completo.

# Candidata 0.12.7: contrato sentado y exclusión Seat/Eat

Interacciones de esperar/comer declaran postura sentada, sin stand implícito; conserva comida/animación nativa. Diagnóstico tiene heartbeat y eventos recientes. Sólo script cambia frente a 0.12.6. Validación dentro de TS3 pendiente.

# Candidata 0.12.6: pase independiente y puesto del chef

Entrega conserva el plato exacto, exige colocación real y cede al camarero. Chef tiene interacción física de espera en cocina. Sólo RIG/proxy/slots de cocina cambiaron. No se ejecutó TS3. Bandeja/grupo y coreografía TS2 de cocina siguen pendientes.

# Actualización de diagnóstico 0.12.5

Sólo diagnóstico/registro de revisiones: nuevos comandos en mantenimiento, inicio mínimo, snapshot de modelo/cache y activación pasiva automática. El acceso nativo exacto del crash 0.12.4 no está identificado; falta confirmar en TS3. Mecánica, coreografía y assets del restaurante mantienen 0.12.4. La caja y pago aprobados permanecen protegidos.

# Cobertura y continuación del port de restaurante

Objetivo del usuario: lógica de restaurantes de TS2 OFB reproducida completa en TS3, con modelos originales requeridos para el podio y la cocina; equivalentes nativos para la comida. **El objetivo sigue abierto. 0.12.4 es una candidata para validar el núcleo, no una certificación de paridad 1:1.**

## Referencia primaria local

Se extrajeron selectivamente las rutinas BHAV/BCON/Lua y strings de la instalación de TS2. Los archivos de `research/restaurant` contienen los decodificados EP3/EP9, tablas de comidas, carta inicial y precios. Los principales grupos son podio `7FDFFE55`, anfitrión `7F57A034`, camarero `7FE2EAAA`, controlador `7F4178FD`, carta `7F6D549B` y salir sin pagar `7FC2FFB7`.

También se descompilaron las interfaces nativas reales de TS3 de mesas/comida/sillas, CarrySystem, Stove/Pot/CookingProcess, EatHeldFood, IndustrialOven y Bill/Mailbox. Los adaptadores nuevos usan esas APIs; la coordinación y las reglas del negocio pertenecen a este mod.

| Función | Implementación candidata | Verificación o diferencia pendiente |
|---|---|---|
| Recepción y reserva | Grupo persistente con anfitrión, mesa/silla/slot exactos; mesa libre suficiente o combinación de dos mesas; barras por asiento | Reglas y coordinación probadas localmente; rutas reales pendientes. Acompañamiento usa ruta nativa; falta escena original de bienvenida |
| Carta y precios | GUID original separado de receta equivalente; 17 platos iniciales cuando hay modelo disponible; comidas adicionales instaladas; precio del grupo congelado | Reglas originales; la lista efectiva depende de equivalentes presentes en TS3 |
| Planificador de carta | Arte original TS2, dos listas de ocho filas, scroll, miniatura, habilidad, añadir/quitar/confirmar | 61 comprobaciones de objetos/UI. Asociación del layout ABBA4750 con el diálogo de carta inferida por sus controles y contexto BHAV; binding C++ no disponible |
| Elección del cliente | Decisión original de interés/hambre/fidelidad con indicador nativo antes del favorito disponible o selección aleatoria; sin filtro por habilidad del chef; elección dirigida individual/grupo | El selector dirigido adapta el planificador; no es todavía la interfaz original exacta del comensal |
| Tomar pedidos | Conversión de los ANIM originales low/upscale; cuerpo, lápiz y libreta comparten fase y reloj; eventos de visibilidad; controlador único | 70 comprobaciones de recursos/contratos. Usa la libreta original accessoryRestaurantCheck y el bolígrafo original compartido con IDs de restaurante (0.12.9). Rostro/sonidos y comparación en TS3 pendientes |
| Cocina | Receta y plato nativos; cocina comercial específica; algoritmo original de quemado por habilidad; pasillo/salida de cocina con identidad de objeto | Cocina una porción nativa por tarea. Falta cocina por lote y bandeja original del grupo |
| Servicio | Camarero recoge el plato preparado exacto y lo coloca en el slot del cliente sentado | Servicio de platos individuales; faltan bandeja/campana y coreografía grupal original. **Diferencia funcional temporal: un miembro puede empezar a comer antes de que se sirva al resto** |
| Conversación/comer | Espera sentada, conversación del grupo nativa, EatHeldFood real; limpia también restos cuando el Sim terminó | Falta carta física, vaso de agua y secuencias originales de leer/beber. Contactos/ubicación reales requieren prueba |
| Caída de comida | Probabilidad original por atletismo/relación; sin cobro ni recocinado automático; penalización de fidelidad e higiene | Usa colocar el plato en el suelo; falta bandeja derramada, reacción sincronizada, recuerdos y puntuación de cita/salida |
| Cuenta | Solo comidas servidas; cuenta dirigida del grupo o automática por comensal; recibos contra repetición; comp local/global; comida invitada | Coordinación/contabilidad e invoices probados localmente. **Adaptación deliberada:** una falta de fondos no crea dinero; genera factura nativa, aunque la ruta AUTO original ignora el fallo de débito |
| Factura diferida | Objeto Bill en Mailbox; crédito al dueño al materializar; sin duplicar UnpaidBills; publicación distinta de pago | 29 comprobaciones de reentrada/fallos. Pago real/reposición nativa del buzón pendiente |
| Propina | Umbral 250 de fidelidad, tirada 0..39, importe 10..49 al hogar del camarero | TS3 no tiene motivo Comfort: se usa estado de ánimo como equivalente explícito. Falta animación original de propina |
| Demoras/fidelidad | Espera 45/90, intervalos de 20, servicio rápido, comida quemada, comida difícil y mal valor al resolver cuenta | 5582 comprobaciones de reglas de TS2 |
| Salir sin pagar | Cuenta positiva, excluye propietario; ventana 45 min; recepción en mismo cuarto a 3 m aplica §200 | Falta huida/captura coreografiada y efectos en recuerdos/cita/grupo. No certificado idéntico al original |
| Cargar/cancelar/cerrar | Generación e identidad de tarea; callback tardío ignorado; mesa/pedidos/platos conservados; cocina transitoria recuperada; cierre no admite más clientes | 28 comprobaciones del coordinador, con motor simulado; guardado y limpieza reales pendientes |
| Tienda | Recursos gráficos/animación anteriores idénticos; clases de pago y bolsa aprobadas sin cambios | Regresiones locales pasan; no se ha ejecutado tienda con la DLL nueva |

## Orden de continuación

1. Validar en TS3 recepción, asiento, cocinar/recoger/servir, comer, pago y limpieza; revisar trazas antes de añadir más coreografía.
2. Preparación por grupo y bandeja/campana, incluyendo sincronización de servicio y caída. El modelo y las escenas actuales no sustituyen esa parte del original.
3. Cartas y vasos físicos; lectura/bebida, propina, bienvenida y captura/huida.
4. Recuerdos y resultados sociales/cita equivalentes de TS3; comparar todas las ramas restantes del original.
5. Guardar/cargar en cada fase, combinaciones de mesas/barras, empleados externos, urgencias, cierre y prueba de regresión real de tienda.

## Disciplina de prueba

Las pruebas administradas y los auditores de bytes no reproducen SACS, routing ni renderizado. `in_game_tested` y `runtime_pass` quedan falsos. `complete_one_to_one` queda falso. No se modifican partidas ni se controla Windows. La prueba real la hace el usuario con `ofbdine` y sus logs.


## Actualización de objetos 0.12.1

Podio y cocina usan ahora las geometrías y texturas originales de TS2 sobre rigs privados con las rutas y slots nativos preservados. La cocina dispone de huella de dos casillas. Las pistas originales de movimiento de esos objetos y la reflexión cúbica permanecen pendientes. El registro en casa permite seleccionar Restaurante y el podio permite convertir un negocio previo y convocar empleados. Estos cambios no certifican el ciclo de restaurante en el motor de TS3.


## Mesas y asientos 0.12.2

Corregido uso erróneo de GameObject.Sittable: escáner usa SittingHelpers.CastToSittable, igual que Sit nativo, para sillas/taburetes con ISittable directo y componente alternativo. Slots de silla/plato siguen exactos; equipamiento separado de disponibilidad. 22 regresiones del escáner, 42 suites PASS. Diagnóstico por mesa/asiento. Ciclo dentro de TS3 pendiente de prueba del usuario. Sin cambios de modelos/texturas/rigs/CLIP/JAZZ desde 0.12.1.


## Actualización de coordinación 0.12.3

Espera de puesto de recepción; roles efectivos exclusivos; conserva porción preparada al fallar el punto de recogida; reintenta colocar/servir el mismo objeto sin recocinar; ejecución nativa interna ya no pierde el propietario de la tarea; espera del cliente termina sin cancelación por script antes de comer. 43 suites locales, 36 casos de coordinador y 20 casos de adaptador de entrega. Original bandeja/campana/servicio por grupo y coreografía restante siguen pendientes. Validación en TS3 de la candidata aún pendiente.


## Recepción 0.12.4

Llegada real al podio, grupo atendido uno por vez, carta física original y consulta de pie con escenas adultas/infantiles, elección previa solicitada, seguimiento de ruta real del anfitrión, sentarse tras llegada y regreso físico al podio. No se libera al anfitrión antes de ese regreso. Orden confirmada por mesera después. Guardar/cargar conserva decisiones y vuelve a comprobar pasos físicos. Grupo antiguo sin ReceptionFlow usa recorrido anterior para no invalidar su estado. Gesto social TS2 del anfitrión y rostros/sonidos pendientes; niños adaptan consulta adulta. La elección definitiva antes de mesa es la secuencia pedida, no certificada equivalente a todas las ramas originales. 28 recursos nuevos; 495 no-script de 0.12.3 preservados. 44 suites locales; falta TS3.
