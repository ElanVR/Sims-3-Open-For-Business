# Llegadas de NPC, espera y acceso al pago — 0.31.2

## Evidencia de la sesión del 2 de noviembre de 2026

Se preservan el registro `OFBDebug_Export_6DE036B8.xml`, ambos informes ErrorTrap, el informe de excepción, su minidump y el volcado de Windows `TS3W.exe.21112.dmp` en `D:/TS3_Modding_Build/OFB/staff_arrivals_0_31_2/evidence/`. La base instalada 0.31.1 y sus 189 fuentes también quedan congeladas en esa etapa.

La traza de Pablo Martínez (SimDescription 29207) muestra una visita al negocio mixto del solar 7787005369662497152, en `Browsing`, con `activity=Shopping`, `basket=1`, `pending=False`, `paid=False` y sin caja/cajero asignados. No registra un grupo de restaurante para él. Esa cesta impide correctamente iniciar otro servicio. El usuario confirma que tampoco encontraba una opción para pagar.

El defecto de pago es verificable en el código: `PayAtRegister.Definition.Test` pedía `Market.CanCheckout`, que exige `WaitingForCheckout`. Sin embargo, la interacción `Pagar compra` debe permitir pasar de `Browsing` a esa cola. El cliente no podía iniciar el flujo que la condición ya exigía.

## Cambios

**Llegada del personal público.** Ambas rutas —generación de personal nuevo y recuperación de empleados públicos sin instancia— usan `StaffArrival`. Se elige una ubicación nativa de llegada y se buscan posiciones de una fila con separación de 1.8 metros, alternando a ambos lados del origen. Cada posición debe superar la búsqueda nativa de espacio libre, ser transitable y mantener al menos 1.25 metros respecto a otros Sims en la misma altura y reservas pendientes. La reserva se toma ANTES de `Instantiate(Vector3)` y se libera en `finally`: otra tarea puede ejecutarse mientras la creación nativa cede ejecución. Hay hasta 41 candidatos; si ninguno sirve, se aplaza la creación. Nunca se recurre al punto ocupado por defecto. Los Sims ya instanciados conservan su posición.

El contrato nativo se contrasta con `SimDescription.Instantiate(Lot)`, `Service.GetPositionInRandomLot`, `World.FindPlaceOnRoadOffScreen` y `World.FindGoodLocationParams` de las DLL instaladas. La selección automática original devuelve habitualmente el primer resultado de la acera y no reserva una fila para esta generación por lotes. Las orientaciones del resultado son `Quaternion[]`, convertidas mediante `Quaternion.VRotate`.

**Espera.** `BusinessIdlePolicy` activa por Sim el interruptor nativo `IdleManager.DisallowUniqueIdleAnimations`, utilizado también por el código nativo de ascensores. Esto excluye los gestos especiales de rasgos y estados durante los roles del negocio, conservando los clips explícitos de caja, cocina, restaurante, ropa y peluquería. Se recuerda el valor anterior y se restaura al abandonar el rol, salir de servicio, descansar o cerrar el mundo. No se cambian las tablas globales de idles, los rasgos ni las habilidades. Los Sims seleccionables conservan el control normal del jugador.

**Pago.** La nueva comprobación `PayAtRegister.Available` permite entrar desde `Browsing` con artículos impagados en un negocio abierto, o mantener una cola de caja existente mientras siga abierta o quede personal de turno. Revalida actor, solar, registro del negocio, caja, visita y compra pendiente. Excluye pagos completados o en ejecución y visitas en otras fases. Tanto la visibilidad de la opción como su ejecución usan esa comprobación. Se conserva `Market.CanCheckout` como validación estricta del cobro real; no se alteran precios, transferencias, recibos ni liquidaciones.

**Pedir mesa.** La restricción de terminar la compra se conserva, pero ahora proporciona un tooltip localizado con el motivo cuando esa compra o servicio sigue pendiente. Se reutiliza la frase ya traducida en los 23 idiomas. Tras pagar y liberar la visita, vuelve a ser posible pedir mesa.

## Investigación del cierre

El cierre ocurrió el **2026-11-02 a las 09:57:28**, hora local. El informe nativo registra `ACCESS_VIOLATION reading address 0x00000041`, en `TS3W.exe` a `0x0093ad73`. El volcado confirma `ECX=0x41` y la instrucción `mov edx, dword ptr [ecx]`. La pila incluye el puente de llamadas y el intérprete nativos, pero no un método administrado identificado del mod. El análisis y los bytes desensamblados están en `research/crash.json`; el escaneo adicional de punteros queda en `research/crash_pointer_scan.json` dentro de la etapa.

La memoria física estaba al 92 %, con unos 863 MB disponibles; el informe aún muestra 1653 MB de espacio virtual libre. Estos valores no demuestran por sí mismos agotamiento de memoria ni explican la referencia inválida. No se presenta una causa concreta sin evidencia.

El registro contiene dos excepciones SACS al retirar/recuperar una bolsa durante una prueba de ropa a las 09:42:30, aproximadamente quince minutos antes. No hay una excepción administrada del mod inmediatamente antes del cierre que permita vincular ambos hechos. Los dos archivos ErrorTrap contienen correcciones de objetos, no la pila del cierre nativo. Las correcciones de llegadas y pago no se presentan como solución confirmada del crash.

## Validación y límites

La suite dirigida ejecuta los dos controladores nuevos y el método real de elegibilidad de pago: 110 comprobaciones de separación, reservas durante creación intercalada, fallos, cambios de mundo, espera, restauración de idles y transición a la cola. Rechaza tres regresiones inducidas: omitir separación, dejar activado el flag de idles y volver a exigir una cola previa al pago. Los límites nativos de colocación, creación, cola y animación se simulan; no prueban locomoción, colisiones ni render reales de TS3.

El paquete conserva los 4734 recursos ajenos a S3SA y las 23 tablas de idioma. No se modifican las partidas ni los demás mods. La validación de la fila, los gestos, el menú deshabilitado y el ciclo completo compra → pago → mesa requiere la prueba del usuario en TS3. El cierre nativo sigue sin causa exacta identificada.
