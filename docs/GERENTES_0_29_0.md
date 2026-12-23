# Gerentes — candidata 0.29.0

La entrega incorpora la gerencia del negocio y permite que el personal continúe trabajando cuando sale la familia propietaria. La verificación local y la comprobación dentro de TS3 se registran por separado en el manifiesto de la candidata.

## Funcionamiento

- La promoción requiere **5 puntos de insignias**: bronce vale 1, plata 2 y oro 3. Las combinaciones de niveles cuentan, no solo el número de insignias.
- El rango de gerente se guarda separado de la tarea. Promover o degradar conserva la tarea asignada; no convierte al gerente en cajero, recepcionista o cocinero de manera indiscriminada.
- El gerente puede dirigir al personal y atender necesidades del negocio. La evaluación se realiza cada **30 minutos simulados**, siguiendo las prioridades originales según demanda, colas, reposición, limpieza y servicios.
- La selección favorece al trabajador libre, a los empleados frente al propio gerente y después a sus insignias y ánimo. Una necesidad urgente puede desplazar una tarea menos importante. Los descansos, las necesidades y las acciones ya reservadas siguen teniendo prioridad sobre una nueva orden.
- Cuando está presente la familia propietaria, la orden de encargarse del negocio activa su gestión automática. Cuando la familia se ausenta, un gerente contratado mantiene autorizado el funcionamiento del negocio y su personal.
- El salario justo del gerente incorpora la prima original de **70 § por hora**. La promoción no escribe por sí sola un nuevo salario contratado; las reglas de pago y satisfacción usan el rango actualizado.
- El rango, la tarea y la configuración de gestión se conservan al guardar y cargar. Despedir, degradar o perder al gerente deja de autorizar su supervisión; cerrar el negocio manualmente conserva su efecto.

## Adaptaciones para el mundo abierto

En TS2, la promoción solo se ofrece en solares comunitarios. Esta entrega conserva esa restricción por petición del usuario: no se puede ascender a gerente en un negocio doméstico.

TS2 convierte al gerente en un Sim temporalmente seleccionable en el solar. TS3 vincula la selección a la unidad doméstica; aquí se conservan su hogar y su condición de empleado y se ofrecen las órdenes mediante las interacciones de gestión.

En TS2, el solar comercial descargado produce una transferencia abstracta calculada a partir de datos guardados. En TS3, el gerente mantiene la sesión real: llegan clientes, se prestan servicios y se contabilizan ventas y salarios. No se añade además una renta abstracta ni una penalización por solar descargado sobre esos ingresos reales. Los informes de gestión consultan las cuentas y el estado actuales del negocio. La consulta por teléfono es una interacción encolada que utiliza `Phone.Call` nativo: selección del negocio, llamada con etapa de progreso y duración original según rango, y entrega del informe al terminar. Solo una consulta completada por negocio y día simulado; cancelar, cambiar de partida, perder la propiedad o al último gerente no consume la consulta. El informe general del panel sigue disponible.

Los gerentes antiguos que se guardaron como tarea `Manager` migran una sola vez al rango independiente. Esas versiones no conservaron el puesto anterior; su tarea inicial pasa a Ventas y puede reasignarse. Las promociones nuevas conservan la tarea exacta. Los trabajos de fabricación nativos ya existentes siguen usando sus propios materiales e interacciones; no se añaden barista, DJ ni puestos de limonada por medio de la gerencia.

## Evidencia y verificación

La investigación está en `D:/TS3_Modding_Build/OFB/manager_0_29_0/research/`. `original_manager_audit.json` conserva los paquetes EP3 y EP9, TGIs, SHA-256 y ramas examinadas. Se contrastaron requisitos de promoción, rango y tarea, salario justo, autoridad de las órdenes, prioridades y llamadas de gestión.

El empaquetado exige la compilación 0.29.0.0, pruebas específicas de gerencia y las **59 suites generales** vigentes, con hashes de las fuentes y los informes. La candidata cambia únicamente la DLL: los otros **4160 recursos** del paquete 0.28.10 deben permanecer idénticos.

Las pruebas locales no ejecutan el planificador nativo ni demuestran por sí solas el comportamiento visual. La comprobación pendiente en TS3 comprende salir del solar con el negocio abierto, cubrir distintas tareas con el gerente, cambiar de hogar activo, guardar/cargar y cerrar o retirar la supervisión.

## Uso

1. En el local comunitario, pulsa sobre un empleado: **Abren Negocios → Gestionar empleado → Ascender a gerente**. Debe reunir cinco niveles de insignia.
2. **Encargarse del negocio** activa la coordinación automática cuando la familia está presente. Al salir toda la familia, se activa automáticamente para el gerente disponible.
3. El negocio respeta sus horarios. El cierre manual y enviar empleados a casa conservan sus efectos; tener un gerente asignado autoriza que el local siga abierto sin familia incluso si ese gerente descansa.
4. Desde **Negocio → Consultar negocio con el gerente**, elige el local y deja que termine la llamada. El panel de gerentes ofrece el informe general y permite gestionar rangos cuando estás junto al empleado.

La investigación también se contrastó con el [readme original de Maxis/EA](https://oldgamesdownload.com/manual/the-sims-2-open-for-business-windows-readme-english/), apartado Talent Badges. Los requisitos numéricos y las prioridades proceden de los recursos originales EP3/EP9, conservados con sus TGIs y hashes.

Resultado local: **59 suites generales**, **281 comprobaciones específicas** (88 reglas/campos, 122 integración de gerente/apertura/salario, 55 menú y órdenes, 16 llamada) y **20 controles negativos** rechazados. La prueba en una partida real sigue pendiente. La consulta hereda los teléfonos, rutas, animaciones y limpieza de `Phone.Call` de TS3. La fabricación conserva el puesto nativo genérico que ya tenía el mod; las estaciones y servicios no implementados no se añaden a través del gerente.
