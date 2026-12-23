# Empleados y reposición del gerente — candidata 0.29.3

Corrección sobre la 0.29.2, a partir del registro real `OFBDebug_Export_62536E69.xml` conservado en el staging de esta entrega. Ese archivo contiene 37 062 entradas, unos 38 MB y un cierre completo. Confirma la escritura y conservación del diagnóstico en una sesión real de TS3. La investigación y la validación local de las correcciones de empleados se completan antes de empaquetar.

## Alcance

Esta entrega revisa la conservación de los puestos asignados y la elección de tareas del gerente cuando hay mercancía agotada. La asignación de un empleado se administra desde el panel del negocio; el rango de gerente conserva su tarea de trabajo y su salario contratado.

El registro confirma una orden de reposición dirigida a una cajera que aún tenía asignada Caja. También muestra al gerente atendiendo ventas mientras emitía esas órdenes. La corrección protege Caja en empleados sin rango de gerente y permite que el gerente termine la atención de ventas en curso antes de pasar a una tarea de mayor prioridad, sin cancelar esa atención para cambiar de puesto. Un gerente que cubre temporalmente una caja puede volver a las otras tareas de gestión al disminuir esa urgencia.

La elección de una nueva tarea también debe respetar sus límites de necesidades: la evaluación utiliza la tarea propuesta, para evitar una orden que se convierte inmediatamente en descanso al aplicarse. Los descansos y los servicios ya reservados mantienen sus protecciones.

Los objetos, modelos, texturas, swatches, clips, interfaces gráficas y demás recursos quedan fuera del cambio de esta entrega. El empaquetador verifica los 4161 recursos y admite únicamente la sustitución del recurso de scripts; los otros 4160 deben conservarse idénticos a la 0.29.2.

## Diagnóstico

Se conservan `ofbdebug on` y `ofbdebug off`. Las trazas del mod se escriben en el archivo `OFBDebug_Export_XXXXXXXX.xml` cuya ruta devuelve el juego. Los registros de la sesión anterior se conservan por separado de los informes de pruebas locales.

## Verificación y entrega

El gate exige la compilación de las 172 fuentes, las 59 suites generales, los verificadores específicos de puestos y gerente, y las cuatro regresiones de diagnóstico 0.29.2 ejecutadas sobre las fuentes actuales. Sus informes y entradas quedan vinculados por SHA-256 al candidato.

Los verificadores específicos son `verify_staff_dispatch_0293.py`, `verify_staff_needs_0293.py` y `verify_manager_restock_0293.py`. La política de gerente conserva su evaluación cada 30 minutos simulados y las prioridades originales; no se acelera el reloj ni se inventa reposición para ocultar la incidencia.

La instalación conserva un respaldo de la 0.29.2 y solo procede con TS3 cerrado. No edita partidas. Los resultados locales no equivalen a una comprobación dentro del juego; la candidata requiere observar otra sesión con los mismos puestos y mercancía agotada.

## Comprobación en el juego

1. Asigna **Caja** a la cajera desde sus interacciones: **Abren Negocios… → Gestionar empleado… → Asignar tarea…**. El rango de gerente se administra por separado de la tarea.
2. Permite que el gerente se encargue del negocio, o retira del solar a la familia propietaria. Mantén fondos suficientes para reponer. Para comprobar el relevo urgente, deja agotado al menos el 25 % del stock vendible; una falta pequeña puede tener prioridad inferior a la atención de clientes.
3. Activa `ofbdebug on`, cierra la consola y deja correr la simulación. Observa si el gerente atiende la reposición pendiente y si la cajera conserva Caja sin recibir tareas de reposición.
4. Finaliza con `ofbdebug off`. Conserva el archivo cuya ruta mostró la notificación; permite contrastar decisiones, colas, reservas y motivos de interrupción.

## Reproducción

Los scripts de esta entrega son `prepare_staff_0293.py`, `gate_staff_0293.py`, `package_staff_0293.py`, `install_staff_0293.ps1` e `index_staff_0293.py`, dentro de `tools/`. El staging es `D:/TS3_Modding_Build/OFB/staff_0_29_3`.

## Evidencia de la sesión

Gabino Del Solar (8318) fue ascendido y conservó Ventas. La orden 29908 reasignó a Susan Wainwright (394) de Caja a Reposición; sus acciones posteriores incluyen RestockItem y hubo dos reposiciones cobradas en el libro del negocio. Por tanto, el registro no demuestra ausencia total de reposición: demuestra que se la encargó a la cajera. La orden 32736 destinó a Claire Ursine (13063) a Reposición y el siguiente estado ya la mostraba descansando. La 0.29.3 protege Caja, permite el relevo seguro de Ventas y evalúa la aptitud para la tarea de destino. El análisis reproducible se conserva en logs/analysis.json y tools/analyze_staff_trace_0293.py.
