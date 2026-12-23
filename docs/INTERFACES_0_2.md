# Reconstrucción de las interfaces — versión 0.2.0

## Evidencia consultada

Se contrastaron capturas del juego original con las definiciones de pantalla de la instalación local. Los archivos originales se leyeron sin modificarlos.

- [Captura de las ventajas y del panel de negocio de TS2](https://www.hookedgamers.com/images/584/the_sims_2_open_for_business/screenshot_pc_the_sims_2_open_for_business026.jpg): confirma cinco columnas, cinco niveles y el control compacto en la esquina superior derecha.
- [Readme original de EA/Maxis, enero de 2006](https://oldgamesdownload.com/manual/the-sims-2-open-for-business-windows-readme-english/): confirma los accesos por teléfono/computadora, el cartel de apertura y la separación entre cerrar al público y despedir al personal por el día.
- `EP3/TSData/Res/UI/ui.package` y la versión final de `EP9`: se examinaron respectivamente 19 y 26 recursos relacionados con negocios, sin errores de descompresión. Las coincidencias incluyen pantallas y otros recursos; no representan 45 pantallas diferentes.

Las definiciones de interfaz permiten interpretar controles, etiquetas, geometría y agrupaciones. No contienen toda la lógica comercial del ejecutable nativo. La lectura de BHAV/BCON realizada anteriormente sigue siendo la fuente local para reglas y controladores.

| Recurso UIScript de TS2, grupo A99D8A11 | Evidencia directa | Equivalente implementado en TS3 |
|---|---|---|
| ABBA8000 | Paneles de negocio, empleado, cliente, caja y herramientas; botones de navegación y expansión | Control de negocio pequeño y pantalla específica para cada sección |
| ABBA8100 | Información del negocio | Responsable, rango, fidelidad, ventas, ganancias y apertura |
| ABBA8005 / ABBA8006 | Fidelidad de clientes | Retratos, estrellas positivas/negativas e historial individual |
| ABBA6500 | Gestión de personal y vestuario | Retratos, tarea, salario, ánimo, insignias y acciones de personal; uniforme todavía pendiente |
| ABBA4020 | Selección de ventajas | Cinco columnas por cinco niveles, progresión desde abajo, descripción, confirmación y gasto de un punto |
| 49063002 / 49060003 | Recursos de modo mayorista | Herramientas de venta y descuento de reposición; no se afirma un modo Comprar mayorista |

## Cómo se usa ahora

1. **Computadora o teléfono → Abren Negocios → Administrar negocios.** En un solar registrado que pertenezca al hogar se abre directamente su control. Fuera de él, el selector permite elegir un negocio, registrar la vivienda o comprar un local.
2. Al controlar un negocio aparece un panel compacto a la derecha, debajo de la zona habitual de notificaciones. Muestra nombre, rango, abierto/cerrado y estrellas totales.
3. Sus seis botones abren **Clientes, Empleados, Cuentas, Información, Mercancía y Ventajas**. Pasar el cursor muestra el nombre de cada icono.
4. Pulsar otra vez el mismo acceso cierra esa pantalla. **×** cierra únicamente la pantalla ampliada; **−** minimiza el control. El juego sigue funcionando: ninguna de estas dos ventanas crea un diálogo modal.
5. Las confirmaciones de compras, despidos o ventajas sí usan diálogos nativos de TS3. Mientras aparecen se oculta el panel comercial.

### Clientes

Seis retratos por página. Seleccionar uno muestra su fidelidad, visitas y compras. Se distingue entre un cliente presente y un registro histórico. Las estrellas negativas se indican con signo menos. No se crean clientes ficticios para rellenar la pantalla.

### Empleados

Seleccionar un retrato muestra tarea, salario por hora, salario justo calculado, satisfacción, deuda e insignias. Se puede asignar otra tarea, ajustar salario en pasos de §5, conceder descanso, ascender, enviar a casa o despedir. **Enviar a casa no elimina el contrato.** Convocar empleados inicia nuevamente su turno.

Los cuadros de selección nativos se conservan para elegir candidatos, tareas, solares, recetas y objetos. Ya no se usa una tabla de acciones como pantalla principal del negocio.

### Cuentas

Ingresos, coste de reposición, salarios pagados y beneficio acumulado se muestran por separado. Un gráfico de siete días agrupa los movimientos conservados en el libro de cuentas: verde positivo y rojo negativo. El historial guarda un máximo de 120 entradas, por lo que el gráfico no debe interpretarse como una auditoría completa si se supera ese límite. Los totales acumulados se conservan independientemente.

### Información y cierre

**Cerrar negocio** detiene la admisión y cancela la actividad de los clientes. El personal continúa en turno para limpieza/reposición según su tarea. **Enviar personal a casa** liquida los salarios posibles, conserva cualquier deuda y libera al equipo. El cierre automático usa la misma separación. Si falta el responsable y no hay gerente autorizado, el controlador cierra y libera al personal para no mantener turnos abandonados.

El cartel de pie nativo de Triunfadores `sculptureStandingStoreSign`, si se coloca como objeto del negocio, también ofrece abrir/cerrar, convocar y enviar personal a casa. Los carteles de reposición creados por el mod se excluyen de este controlador. El cartel de TS3 no adquiere una animación nueva ni un cambio de textura de abierto/cerrado: su estado se consulta en el panel.

### Mercancía

Las herramientas de marcar productos y fijar precios se separan de la información financiera. Se muestran el número de productos, los agotados, el precio general y el descuento actual de proveedores. Se mantienen las interacciones sobre cada producto y marcador para reposición.

### Ventajas

Orden de columnas: **Conexiones, Percepción, Dinero, Proveedores y Motivación**. El nivel inicial está abajo, como en la captura original. Verde y marca de verificación indican adquirido; el siguiente nivel se señala con una flecha. Los niveles futuros se atenúan. Seleccionar cualquier casilla muestra su nombre y efecto, pero solo se puede adquirir el siguiente nivel de la rama con un punto disponible. La acción vuelve a verificar el nivel antes de gastar, evitando que una ventana desactualizada compre otra ventaja.

## Estilo y seguridad de la interfaz

- LAYO originales del proyecto; fondos redondeados, botones, fuentes e iconos referenciados desde los paquetes instalados de TS3. No se distribuyen texturas ni bibliotecas de EA.
- Identificadores propios `D0FB1000–D0FB1FFF`, distintos de los del juego y LlamaEats.
- Las acciones que modifican el mundo se aplazan al simulador y verifican partida, Sim seleccionado y propiedad.
- Cambio de Sim, salida del mundo y cierre del controlador limpian u ocultan sus ventanas. No se modifica el tamaño de ningún panel nativo.
- Datos previos conservan las mismas clases y claves de recursos. Los campos nuevos de turno no sustituyen las listas de negocios guardadas.

## Validación pendiente en TS3

Compilar y resolver las imágenes contra la instalación confirma que los recursos existen. Las pruebas externas no confirman que el motor dibuje correctamente las ventanas. La primera prueba debe verificar seis secciones, retratos, tooltips, expansión/minimización, cambio de Sim y convivencia con notificaciones y la app LlamaEats. Después debe probar cierre con clientes y empleados, salarios, guardar/cargar y retirada del negocio.

Esta revisión reconstruye la interfaz y parte del flujo de gestión. El port completo de Open for Business continúa incompleto, especialmente restaurantes, uniformes, crítico, transmisión de ventajas y modo mayorista de Comprar.
