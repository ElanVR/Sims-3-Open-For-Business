# Caja exclusiva y empleados — versión 0.5.0

## Usar la caja

**Nombre:** Caja registradora — Abren Negocios. **Precio:** §750.

En Comprar, abre **Electrónicos → Varios**. Colócala **sobre una encimera**, tanto en una vivienda como en un solar comunitario. Necesita espacio delante para el comprador y detrás para el cajero. Reutiliza el modelo, materiales, posiciones de uso y animaciones de una caja de Trotamundos; esa expansión debe estar instalada.

Desde esta caja puedes administrar el negocio, ajustar todos los precios, **Asignar empleado a esta caja** o **Atender caja** con el propietario. Los compradores con una cesta pendiente tienen **Pagar compra**. Las interacciones se filtran según propietario, empleado o cliente.

Contrata al empleado desde el teléfono o la computadora. En la caja, elige **Asignar empleado a esta caja** y su retrato. Su tarea pasa a Caja y la asignación queda guardada. Con el personal convocado, se dirige al puesto, cobra y vuelve a atender. Asignarlo no elimina un descanso vigente ni lo convoca fuera del turno. Puedes convocarlo desde el panel de personal.

Solo esta caja cobra mercancía de Abren Negocios. Las cajas originales conservan su funcionamiento normal, pero se retiran las interacciones del mod que las versiones anteriores les añadían. No se reemplazan objetos dentro de tu partida automáticamente. Una tienda abierta que carezca de la caja exclusiva se cierra al cargar, conservando negocio, productos y contratos; coloca la caja y vuelve a abrir.

## Flujo de compra

1. El cliente examina mercancía y decide qué comprar. La cesta puede contener hasta tres productos reales.
2. Entra en la cola. Repetir «Pagar compra» no cambia su posición ni reinicia el tiempo de espera.
3. El cliente más antiguo se asigna a una caja y un cajero disponibles. Cada uno solo puede tener un cobro activo; dos cajas con dos cajeros permiten trabajar simultáneamente.
4. El cajero termina su acción de espera y ejecuta la interacción sincronizada de cobro de TS3. Después vuelve a atender su caja.
5. El tiempo de procesamiento depende del número de productos y la insignia de Caja. Se transfiere la mercancía real, se cobra una sola vez y se registra la compra. Si falla una entrega al inventario, se revierte la operación según el sistema de transacciones existente.
6. La venta aumenta práctica y fidelidad y deja la mercancía pendiente de reposición.

El original de TS2 usa búsqueda de cajero, posición de cola, espera, animación, bolsas, dinero e insignias. El semiglobal `7FDE81DC`, constante `2004`, contiene `[500, 350, 200, 100]` para los niveles de caja. Aquí se conservan las proporciones y se adaptan a minutos simulados de TS3: **5, 3,5, 2 y 1 minutos por producto**. Esta conversión no representa una medición exacta del tiempo original de TS2. La cola se despacha por orden; todavía no se ha recreado su formación física completa ni sus bolsas y animaciones exclusivas.

## Empleados durante el turno

El controlador anterior impedía viajar por autonomía mundial, pero permitía que el Sim eligiera actividades locales. Esta revisión suspende ambas mientras el NPC está trabajando y cancela distracciones autónomas ordinarias que ya estaban en su cola. No cancela las acciones de trabajo emitidas por el negocio ni las reacciones de emergencia identificadas.

La caja mantiene una acción continua de atención, que cede cuando hay un cobro asignado. Un empleado no recibe otro cliente hasta liberar su compra actual. El empleado vuelve al puesto tras cobrar. Las tareas de ventas, reposición, limpieza, fabricación y cocina también usan el control de autonomía durante el turno.

Las necesidades siguen descendiendo normalmente. Hambre o energía por debajo de −40, o vejiga por debajo de −50, provocan una pausa de 30 minutos simulados. También funcionan los descansos manuales, renuncia, despido, envío a casa y cambio de tarea. Se libera la caja y se restaura la autonomía al dejar el turno, reiniciar al participante o cerrar la situación. Si otro mod ya había suspendido su autonomía, se conserva su bloqueo previo.

Al terminar un horario automático se cierran las ventas nuevas y, una vez atendidos o retirados los compradores pendientes, se envía al personal a casa. Un cierre manual permite conservar personal convocado para labores posteriores hasta que uses **Enviar personal a casa**, como en el flujo del negocio existente.

Los Sims controlables, los empleados que estén en su empleo convencional y los NPC con otro rol nativo activo no quedan sometidos a este controlador.

## Prueba manual recomendada

1. En una copia de tu partida, coloca la caja nueva en casa y comprueba su nombre, precio y categoría. Repite en un local comunitario.
2. Pon tres objetos sencillos a la venta. Contrata un cajero, asígnalo desde la caja y abre el negocio.
3. A velocidad normal, observa que atienda el puesto y cobre. Coloca una televisión u otro objeto tentador cerca para comprobar que no abandone su tarea por autonomía.
4. Añade otro empleado y otra caja. Asigna cada uno a un puesto y observa clientes simultáneos sin cobros duplicados.
5. Da un descanso al cajero y comprueba que libere el puesto. Al finalizar la pausa debe retomarlo.
6. Envía al personal a casa. Comprueba que recuperen su comportamiento habitual. Prueba también cambio de tarea y fin del horario automático.
7. Guarda, cierra y vuelve a cargar: los contratos y la caja asignada deben conservarse sin duplicar interacciones.

Las pruebas externas ejecutan lógica de cola, transacciones y control de autonomía con dobles del simulador; verifican además metadatos y recursos del paquete. **No ejecutan el simulador de TS3**: visibilidad en catálogo, rutas, animaciones y persistencia requieren esta prueba manual.

## Referencias técnicas y construcción local

- Código y recursos de tus instalaciones de TS2/TS3, leídos sin modificar los archivos del juego. Disassembly del registro: `research/object_clone/ts2_register.json` (no incluido en la distribución del código propio).
- [Guía de objetos con scripts de Mod The Sims](https://modthesims.info/wiki.php?title=Tutorial:Sims+3+Object+Modding): enlace de OBJK a la clase personalizada.
- [s3pi, herramientas y código de formatos](https://github.com/marcos4503/sims3-package-interface): lectura/escritura de OBJD/OBJK y formato del mapa NGMP.

`tools/build_register.py --game-root <instalación TS3>` extrae la caja general local y crea OBJD/OBJK propios. Requiere las dependencias s3pi separadas en `build/object_tools`; no están incluidas en el mod. `compile.py`, `tests/run_tests.py` y `package_mod.py` compilan, prueban y empaquetan. `tests/verify_register.py <distribución> --game-root <instalación TS3>` comprueba los filtros de catálogo, la clase del objeto y la resolución de referencias al modelo/materiales instalados.

Los registros originales no son sobrescritos. Antes de desinstalar, retira el negocio y vende las cajas exclusivas mientras su script todavía está cargado.
