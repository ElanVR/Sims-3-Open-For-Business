# Letrero «Abierto/Cerrado» de Guerra y Comercio

**Abren Negocios para TS3 · revisión 0.7.1 · 8 de octubre de 2026**

Si sustituyes 0.7.0, **vende y vuelve a colocar el letrero existente**. La corrección mantiene sus claves pero cambia la colocación en pared. Véase [Corrección gráfica 0.7.1](CORRECCION_LETRERO_0_7_1.md).

## Comprar y usar

1. Registra el negocio mediante **Negocio → Abrir Negocio en Casa**, o usa un negocio comunitario que pertenezca al hogar.
2. En **Comprar → Decoración → Varios**, busca **Letrero "Abierto/Cerrado" de Guerra y Comercio**, por **§20**. También está clasificado como decoración de pared. Colócalo en una pared accesible del solar del negocio.
3. Si es una tienda, coloca la **Caja registradora — Abren Negocios** sobre una encimera y asigna las tareas del personal.
4. En modo Vivir, haz clic en el letrero con un miembro adolescente o mayor del hogar propietario, o un gerente contratado y cualificado.

El objeto se puede comprar en viviendas y solares comunitarios. Fuera de un negocio registrado muestra el estado cerrado y no permite controlar otro negocio. Los visitantes y los niños no pueden operarlo.

## Sus tres acciones

| Acción | Efecto |
|---|---|
| **Abrir negocio / Cerrar negocio** | Cambia la admisión de clientes. El texto depende del estado actual. La tienda requiere la caja exclusiva del mod para abrir. |
| **Convocar empleados** | Llama al personal contratado que todavía no esté de servicio. Respeta el descanso entre turnos y las incompatibilidades con otro trabajo o un rol de servicio. |
| **Enviar personal a casa** | Liquida el salario pendiente, libera las asignaciones laborales y manda a casa a los empleados NPC. Guarda el descanso requerido antes del siguiente turno. No elimina sus contratos. |

Abrir no convoca automáticamente al personal. Cerrar no lo despide del turno: puede continuar preparando y reponiendo mercancía con la tienda cerrada. Convocar o enviar empleados a casa tampoco cambia el estado de apertura. Estas acciones separadas proceden del letrero de TS2.

Al cerrar se retiran los clientes gestionados por el negocio y se cancelan sus compras pendientes. Los artículos de catálogo que abandonan se liquidan mediante la devolución mayorista ya existente; los productos fabricados se devuelven al inventario del hogar propietario. **Los puestos agotados siguen disponibles para reponer**, y una compra ya pagada no se devuelve. El mod no crea una bolsa de compra tirada en el suelo.

Los Sims del hogar activo conservan el control del jugador: enviarlos fuera de servicio libera su puesto, pero no les impone una orden de volver a casa.

## Aspecto y sincronización

- **Verde:** abierto al público.
- **Rojo:** cerrado al público.
- Todos los ejemplares del solar se actualizan desde el mismo negocio, incluidos los cambios hechos desde la interfaz o los horarios automáticos.
- La malla incluye el panel colgante y su soporte, ensamblados con las transformaciones originales de TS2 y orientados hacia el borde de pared nativo de TS3. Las dos texturas originales se conservan.
- Cambiar el estado sustituye el modelo de renderizado del mismo objeto: no destruye el letrero ni cambia su identidad guardada.
- Al cargar la partida o volver a colocar un letrero, recupera el estado del negocio de ese solar. El cambio al moverlo se comprueba en el siguiente ciclo del mod.

**Horarios automáticos:** si están activados, el negocio sigue su horario y puede revertir un cambio manual. Desactívalos para controlar la apertura solamente con el letrero. En horario automático la convocatoria del personal sigue formando parte del inicio del turno.

## Descanso y disponibilidad

La reconstrucción usa la tabla original de siete niveles de salario, la constante de 480 minutos y los ajustes de descanso de TS2: **+60, +30, +15, 0, −15, −30 y −60 minutos**, según el salario respecto al salario justo.

El cálculo también recibe un valor de estado al final del turno. El port usa el estado de ánimo nativo de TS3 y el salario justo que calcula este mod. La interpretación de ese valor interno de TS2 y su equivalencia exacta entre motores no están certificadas. El tiempo se mide en minutos del mundo abierto de TS3; no se simula el salto de tiempo entre solares de TS2.

Si un empleado necesita más descanso o está en otro trabajo, aparece una notificación con el motivo. Se convocan los demás empleados disponibles. Repetir «Enviar personal a casa» no reinicia el descanso de alguien que no ha trabajado. Al guardar y cargar se conservan las marcas de descanso y los estados independientes de apertura y personal.

## Qué se tomó del original

La investigación se hizo mediante lectura selectiva de los paquetes de tu instalación de **TS2 Legacy Collection**, sin modificarla. El grupo del objeto es **0x7F170050**; el OBJD original es **0x41A7**.

| Recurso de TS2 | Comportamiento reconstruido |
|---|---|
| BHAV 0x1002 / 0x1003 | Uso encaminado del letrero, comprobación de propietario/familia/gerente y cambio de estado. |
| BHAV 0x1004 / 0x1005 | Admisión del solar y retirada de visitantes comerciales al cerrar. |
| BHAV 0x1006 / 0x100B | Sincronización de los ejemplares y estado al cargar. |
| BHAV 0x1007–0x100A | Acciones separadas de convocatoria y salida del personal, con pruebas de disponibilidad. |
| BHAV 0x100C–0x100F | Transiciones de apertura/cierre y gestión del turno. |
| Global BHAV 0x0526; BCON 0x015F / 0x016B | Comprobación de descanso y ajustes según el nivel de salario. |
| GMDC, CRES y texturas LIFO del objeto | Geometría original, posiciones del soporte y panel, texturas verde y roja. |

Los recursos extraídos y sus identificadores están en `work/ofb_port/research/open_closed`. La conversión reproducible está en `tools/build_open_closed_sign.py`; los hashes de origen y claves del objeto están en el apartado `open_closed_sign` de `manifest.json`.

## Adaptaciones y comprobación

La lógica se ejecuta como script de TS3. **La animación original de voltear el letrero no está portada**: el Sim se acerca y utiliza un gesto nativo de TS3; después cambia el estado visual. Tampoco se añade la sombra de suelo del objeto donante, que no corresponde a un letrero de pared.

Las pruebas automatizadas ejecutan métodos de producción con dobles del simulador y decodifican los recursos gráficos reales del paquete. Comprueban permisos, independencia de apertura y turno, salarios, descanso, cancelación, sincronización, buffers de vértices/triángulos, texturas y referencias de recursos. **No ejecutan el juego.**

### Prueba en tu partida

1. Coloca dos letreros en paredes accesibles del mismo negocio. Comprueba su aspecto y que ambos estén rojos inicialmente si está cerrado.
2. Convoca empleados con el negocio cerrado. Deben incorporarse a sus tareas sin iniciar visitas de clientes.
3. Abre desde un letrero. Ambos deben ponerse verdes y comenzar la actividad comercial.
4. Cierra con un cliente que todavía no haya pagado. Debe abandonar la compra y retirarse; los puestos de mercancía deben seguir permitiendo reponer. Los empleados deben continuar de servicio.
5. Envía el personal a casa y vuelve a convocarlo enseguida. Si trabajó, debe aplicarse su descanso y aparecer el motivo de indisponibilidad.
6. Guarda y carga; comprueba el estado de ambos letreros y el personal. Repite las acciones con otro miembro adulto del hogar y con un visitante: este último no debe poder operarlos.

Para revertir la instalación, usa el paquete anterior guardado por el instalador. Retira primero los letreros nuevos de una copia de la partida si vas a cargarla con una versión que no contiene su clase de objeto.
