# Abren Negocios para Los Sims 3

## Revisión actual: diagnóstico dentro del juego — 0.11.1 candidata

La 0.11.0 falló en el juego: Christopher encontró una referencia nula al crear la escena y Victoria no alcanzó la sincronización de ruta. La 0.11.1 permite al compañero reservado atravesar los bloqueos de interacción, comprueba la adquisición del controlador y añade `ofbtest start 3` para observar cobro y limpieza en TS3. **No se considera resuelto el pago sin evidencia del motor real.** Todos los recursos gráficos y de animación se conservan. Consulta [Prueba y fuentes de depuración](DIAGNOSTICO_PAGO_0_11_1.md).

## Revisión anterior: interacción de pago reconstruida — 0.11.0, fallos confirmados

Se reemplazan la interacción anterior y su sesión de pago: cliente y cajero tienen mitades nativas separadas, con un intento autenticado, fases de animación finitas y cobro atómico. Las comprobaciones previas registran el motivo del rechazo; las salidas y reintentos liberan la pareja sin esperas dentro de `finally`. Sólo se modifican cuatro JAZZ de coordinación y el script; modelos, texturas y CLIP coinciden con 0.10.6. Consulta [Reconstrucción, evidencia y prueba](RECONSTRUCCION_PAGO_0_11_0.md). El funcionamiento dentro de TS3 todavía requiere validación real.

## Revisión anterior: finalización del pago — 0.10.6 candidata

Los registros y el vídeo de 0.10.5 demuestran que el pago sigue bloqueado. La nueva revisión elimina la dependencia temporal entre el aviso final y los callbacks del billete: la finalización procede del retorno exitoso de la espera nativa Money y los eventos del dinero se comprueban por separado. Se contrasta la entrada, sincronización, cobro, salida y limpieza con la caja nativa. Consulta [Diagnóstico y alcance de 0.10.6](CORRECCION_FINALIZACION_PAGO_0_10_6.md). La ejecución real de esta revisión en TS3 sigue pendiente; las pruebas externas no certifican que todos los pagos funcionen en el juego.

## Pago y comienzo compartido — 0.10.5 experimental

Intentaba resolver el bloqueo de Esther y Jack aceptando el final conjunto `0x42207261` y solicitando cada fase una sola vez. La prueba real mostró que seguía fallando: aceptaba el aviso final únicamente si los cuatro callbacks del billete ya habían llegado. Esa condición dependiente del orden se reemplaza en 0.10.6. [Informe histórico de 0.10.5](CORRECCION_PAGO_CONJUNTO_0_10_5.md).

## Espera del pago y colocación — 0.10.4 experimental

El cobro espera los eventos originales del billete y la finalización nativa del cliente y cajero antes de cerrar la secuencia. La ruta del cliente y la colocación de la caja se ajustan usando las posiciones originales de TS2 y las ranuras de una encimera nativa de TS3. Consulta [Corrección de 0.10.4](CORRECCION_PAGO_POSICIONES_0_10_4.md). Las pruebas externas verifican la corrección; los cobros consecutivos y contactos visuales requieren prueba dentro de TS3.

## Animación de objetos y reintento de pago — 0.10.3 experimental

La caja, el billete, el portapapeles y el bolígrafo incorporan los componentes nativos **Animation/Sacs** que faltaban en los clones estáticos. Sus huesos conservan las marcas nativas para evaluar las pistas existentes. Pago y reposición ejecutan su salida antes de liberar el controlador; un pago fallido libera el vínculo y sincronización propios para reintentar. Los movimientos corporales mejorados, el agarre de la bolsa y las texturas permanecen idénticos a los aprobados. Consulta [Corrección de 0.10.3](CORRECCION_OBJETOS_REINTENTOS_0_10_3.md). **Vende y vuelve a colocar la caja del mod:** una instancia ya guardada conserva sus componentes antiguos. Los accesorios se crean de nuevo automáticamente. Comprobaciones externas aprobadas; el pago y la animación de objetos requieren prueba dentro de TS3.

## Movimiento, ciclos y material de la caja — 0.10.2 experimental

Se corrige el espacio de los controles de las manos y se regeneran las animaciones de cobro/reposición. El protocolo de estados sigue ahora los ejemplos nativos de TS3 con accesorios; el material de la caja usa las coordenadas de textura y coeficientes originales adaptados al formato de TS3. También se corrige la recuperación de bolsa después de un fallo de ruta. Consulta [Corrección de 0.10.2](CORRECCION_MOVIMIENTO_CICLOS_CAJA_0_10_2.md). **Vende y vuelve a colocar la caja del mod.** Compilación, lectura del paquete y comparaciones externas aprobadas; la apariencia, sincronización y finalización en TS3 requieren prueba dentro del juego.

## Materiales y sincronización — 0.10.1 experimental

Se corrigen las solicitudes de animación para cada Sim y objeto, las transiciones de cobro/reposición, la orientación de la caja, su sombra de apoyo y la lectura de las texturas originales. El portapapeles conserva sus dos materiales separados. Consulta [Corrección de 0.10.1](CORRECCION_CAJA_ANIMACIONES_0_10_1.md). **Vende y vuelve a colocar la caja del mod.** Las comprobaciones externas están aprobadas; la finalización real del cobro y la reposición aún necesita prueba dentro de TS3.

## Caja original, reposición y liberación de postura — 0.10.0 experimental

Se convierte la caja original de TS2 con su malla, jerarquía animada, cajón y texturas; se incorporan las secuencias de cobro y la reposición genérica con portapapeles y bolígrafo originales. La bolsa conserva el anclaje de 0.9.6 y ahora libera explícitamente su controlador de animación al retirarse. **Vende y vuelve a colocar la caja del mod para cargar el nuevo rig.** Consulta [Comparación, cambios y prueba de 0.10.0](CAJA_REPOSICION_Y_POSTURA_0_10_0.md). La conversión está comprobada externamente; todavía requiere prueba visual y de sincronización en TS3 y no certifica un port 1:1 completo.

## Giro de la bolsa después de aparecer — 0.9.6

La animación nativa del objeto añadía un giro de unos 105 grados al modelo después de colocarlo en la mano. Dos CLIP privados conservan ahora el anclaje de la bolsa durante el estado de llevar, para adultos y niños. El brazo, los dedos y la geometría de 0.9.5 se conservan. Consulta [Corrección 0.9.6](CORRECCION_ANCLAJE_BOLSA_0_9_6.md). Falta verificar el resultado visual dentro de TS3.

## Bolsa y reinicios de clientes — 0.9.5

Se corrige una transición de postura que producía reinicios registrados por NRaas. La animación recupera los controles nativos del brazo derecho, añade la conversión infantil y tiene en cuenta los desplazamientos de las ranuras de mano/muslo de la ropa. Conserva los dedos originales convertidos. Consulta [Corrección 0.9.5](CORRECCION_ANIMACIONES_Y_REINICIOS_0_9_5.md). Las comprobaciones externas están aprobadas; la apariencia y mezcla real necesitan prueba manual en TS3.

## Primera integración de animaciones originales — 0.9.4

Se investigaron los formatos ANIM y CLIP y se integró la postura adulta original de TS2. Sus limitaciones encontradas en la prueba del usuario se corrigen en 0.9.5. [Informe histórico](ANIMACIONES_TS2_TS3_0_9_4.md).

## Postura de bolsa y mercancía — 0.9.3

La bolsa usa una pose nativa colgante y se libera la postura al pagar. Se amplía la venta a decoración sobre superficies, muebles vacíos, puertas y ventanas. Consulta [Corrección 0.9.3](CORRECCION_POSTURA_MERCANCIA_0_9_3.md). Compilada y comprobada externamente; falta verificar agarre y arquitectura dentro de TS3.

## Letreros murales, bolsa al pagar y vendedor — 0.9.2

Los letreros murales clonan la colocación de un cuadro nativo; la bolsa se conserva durante el pago; la respuesta del cliente a la conversación del vendedor ya pertenece al negocio y no se cancela como distracción. Consulta [Corrección 0.9.2](CORRECCION_PAREDES_BOLSA_VENTAS_0_9_2.md). Vende y vuelve a colocar el letrero Abierto/Cerrado; prueba el cartel Agotado de una nueva venta mural. Compilación y comprobaciones externas aprobadas; la apariencia y las animaciones requieren prueba manual en TS3.

## Bolsas, fila y sombras — 0.9.1

Se corrige la postura de transporte que hacía que TS3 insertara «Dejar» al terminar cada interacción. Las bolsas apoyadas cambian a Pile, se protege la espera continua en caja y se desactivan las sombras rectangulares de la base de los objetos convertidos. Consulta [Corrección 0.9.1](CORRECCION_BOLSAS_COLA_SOMBRAS_0_9_1.md). Está compilada y comprobada externamente; requiere prueba manual dentro de TS3.

## Reconstrucción de clientes — 0.9.0

Se reconstruyen las decisiones de compra con las tablas originales, solicitudes de ayuda, cestas sin límite artificial de tres artículos, bolsas físicas, cola por caja, abandono, fidelidad, crítico y escaparates. «Mostrar producto» puede sugerir otro artículo y un comprador puede continuar después del pago con un recibo nuevo. Consulta [CLIENTES_0_9.md](CLIENTES_0_9.md) para el funcionamiento, las pruebas y los pendientes. **No es todavía un port 1:1 completo ni una revisión validada dentro del simulador.** Las secciones siguientes conservan el historial de versiones.

## Fidelidad, letreros murales y empleados — 0.8.0

Los retratos se repintan al cambiar de página; ambos letreros murales usan una huella real de pared. Se añade «Abren Negocios… → Gestionar empleado…» sobre los empleados y una esfera de satisfacción sobre su cabeza durante el turno. **Vende y vuelve a colocar el letrero de abierto/cerrado antiguo**. Consulta [Cambios y prueba de 0.8.0](FIDELIDAD_PAREDES_EMPLEADOS_0_8.md).

## Corrección del letrero de abierto/cerrado — 0.7.1

Se corrigieron la clave del modelo usada en modo Vivir, la escala UV que recortaba los símbolos y la orientación/anclaje nativos de pared. Conserva el precio, las interacciones y la identidad del objeto. **Vende y vuelve a colocar el letrero antiguo** para que el juego aplique los datos de colocación actualizados. Consulta [Corrección 0.7.1](CORRECCION_LETRERO_0_7_1.md).

## Letrero original de abierto/cerrado — 0.7.0

Se añade el **Letrero "Abierto/Cerrado" de Guerra y Comercio**, por **§20**, en **Comprar → Decoración → Varios** y decoración de pared. Usa la malla y las dos texturas originales de tu instalación de TS2. Sus tres acciones permiten abrir/cerrar al público, convocar empleados y enviarlos a casa. Todos los letreros del solar comparten el estado. Consulta [Funcionamiento y prueba del letrero](LETRERO_ABIERTO_CERRADO_0_7.md).

La apertura al público y la convocatoria del personal son independientes. Para manejar el horario con el letrero, desactiva los horarios automáticos del negocio. Esta revisión está compilada y comprobada fuera del juego; falta probar su colocación, rutas, cambio de estado y guardado dentro de TS3.

## Corrección anterior de carteles y cobro — 0.6.3

Se corrigieron el tipo de los bloques de vértices VBSI, el orden y los nombres de los grupos de la malla y los identificadores internos de materiales. El cobro reservado conserva la animación nativa sin aplicar la prueba de disponibilidad de conversaciones ordinarias a un cajero en servicio. Los identificadores de los carteles se conservan para actualizar los objetos ya guardados al reiniciar. Véase [Corrección de carteles y cobro](CORRECCION_CARTELES_0_6_3.md). La visibilidad, la reposición y el cobro con empleados necesitan tu comprobación dentro de TS3.

**Versión 0.9.0 experimental · 8 de octubre de 2026**

Esta revisión añade los carteles originales de agotado, retira la mercancía al entrar en la cesta, conserva su ubicación al reponer, conecta el menú del celular de la barra inferior y mejora el regreso del cajero tras cubrir necesidades. Consulta [VENTA_REPOSICION_Y_TURNOS_0_6.md](VENTA_REPOSICION_Y_TURNOS_0_6.md).

Este proyecto reconstruye en TS3 los sistemas comerciales de *The Sims 2 Open for Business*, usando objetos y animaciones nativos de las expansiones instaladas. La interfaz utiliza gráficos y tipografía originales extraídos de tu instalación de TS2. Consulta [INTERFACES_TS2_0_4.md](INTERFACES_TS2_0_4.md) para el alcance exacto, las pantallas pendientes y la prueba. El archivo instalable es **Elanvr_OpenForBusiness_TS3.package**. «PKG» se materializa aquí como un paquete DBPF `.package`, el formato que carga TS3.

## Estado real

Esta entrega contiene una implementación experimental, compilada y comprobada fuera del juego. **El port completo no está terminado. Los cambios de esta revisión requieren tu prueba dentro de TS3.** Consulta [COBERTURA_Y_CONTINUACION.md](COBERTURA_Y_CONTINUACION.md) para las diferencias pendientes. La compilación y los controles de metadatos no prueban que una animación, una ruta o una partida guardada funcionen.

El paquete de esta distribución se prepara separado de la instalación. Consulta el registro de instalación de esta sesión para saber qué revisión está aplicada. No se sustituyen archivos originales ni se actualiza LlamaEats.

Consulta [REFERENCIAS_Y_FLUJO_0_3.md](REFERENCIAS_Y_FLUJO_0_3.md) para la reconstrucción del flujo y las pantallas de TS2.

## Contenido de esta versión

- Negocios residenciales o en solares comunitarios que pertenezcan al hogar.
- Tienda, restaurante, salón de estilismo y local con entrada cobrada por tiempo.
- Gestión desde computadora, teléfono, solar y cajas compatibles: control no modal con seis accesos, retratos, cuentas y cuadrícula de 25 ventajas.
- Objetos reales a la venta, precios configurables, examen del producto, cestas NPC gobernadas por motivo de compras y fondos, bolsas físicas y pago en caja.
- Reposición de productos del catálogo; los productos fabricados requieren otra unidad real.
- Clientes NPC, fidelidad de −5 a +5 estrellas, rango de −5 a 10 y puntos concedidos solamente por rangos máximos nuevos.
- Contratación, tareas, salarios, descanso, satisfacción, renuncias y gerentes.
- Siete insignias prácticas, enseñanza y cinco ramas de cinco ventajas con efectos adaptados a TS3.
- Cocina, entrega de comida y cambios de imagen mediante interacciones nativas.
- Horarios automáticos, gestión por gerente, libro de cuentas y recuperación de datos al cargar.

## Expansiones y objetos

La compilación usa las bibliotecas locales de TS3 1.67.2.024002. No se garantiza compatibilidad con otras versiones hasta probarlas.

| Uso | Recurso necesario |
|---|---|
| Tienda | **Caja registradora — Abren Negocios**, §750, Comprar → Electrónicos → Varios, sobre una encimera. Modelo original de TS2; requiere recursos de colocación de Trotamundos |
| Cambios de imagen | Estación de estilismo de Triunfadores |
| Fabricación | Banco de invención, estación de escultura o estación de fabricación de bots, según el producto |
| Flores | Flores nativas de Las Cuatro Estaciones |
| Apertura y personal | **Letrero "Abierto/Cerrado" de Guerra y Comercio**, §20, Comprar → Decoración → Varios; se coloca en una pared |
| Robótica | Invenciones de Triunfadores y producción de Hacia el Futuro |
| Restaurante | Frigorífico, superficie de preparación y utensilios requeridos por las recetas; camarero y cocinero disponibles |

**Solo la nueva caja sirve para cobrar la mercancía del mod.** Las cajas originales conservan su uso habitual en TS3 y no muestran la gestión de Abren Negocios. El negocio no necesita objetos premium de la Store.

## Instalar para la primera prueba

1. Cierra TS3 normalmente.
2. Usa una partida nueva de prueba o una copia hecha con **Guardar como**. El comportamiento de guardado de esta versión aún no está validado.
3. Coloca `Elanvr_OpenForBusiness_TS3.package` en `Mods\Packages` de la carpeta de usuario que realmente use TS3, junto a su `Resource.cfg` de mods. En este equipo la carpeta utilizada anteriormente fue `D:\Sims 3 Saves\Los Sims 3`; comprueba que siga siendo la activa.
4. Si sustituyes una versión anterior del mismo paquete, conserva solo una. Con el juego cerrado, elimina únicamente `scriptCache.package` de esa carpeta de usuario para regenerar la caché.
5. Abre el juego y carga la partida de prueba. En modo Vivir, usa **Computadora → Negocio → Abrir Negocio en Casa**.

No coloques el archivo en la instalación de TS3 ni en `Downloads`. Es un script mod, no un Sims3Pack. Esta distribución no incluye un instalador automático.

## Abrir una tienda sencilla

1. Elige **Abrir negocio en casa**, o compra un local desde la gestión inmobiliaria y registra una **Tienda** en ese solar.
2. Coloca **Caja registradora — Abren Negocios** sobre una encimera y deja espacio delante y detrás. Está en Electrónicos → Varios, por §750.
3. Coloca tres objetos sencillos y vacíos del catálogo. Para la primera prueba evita muebles que contengan otros objetos y artículos interactivos complejos.
4. Usa **Herramientas → Poner a la venta** y haz clic en cada producto. Esc termina la herramienta.
5. Mantén al responsable en el solar, abre el negocio y usa **Atender caja**, o contrata un empleado y pulsa la caja → **Asignar empleado a esta caja**.
6. Deja pasar tiempo a velocidad normal. El controlador intenta atraer un cliente cada diez minutos simulados, sujeto al cupo y a la disponibilidad real de vecinos.
7. Un cliente examina artículos, decide si comprar y pasa a caja. Solo una compra confirmada transfiere objetos y fondos. Los muebles grandes van al inventario familiar si no caben en el personal.
8. Cuando el cliente elige un artículo, el cartel de agotado ocupa inmediatamente su puesto. El pago entrega esa unidad al cliente; reponer crea una unidad distinta en el mismo espacio.

Si no llega nadie, comprueba horario, fondos de clientes, responsable o gerente disponible, negocio abierto y caja. El mod no crea habitantes artificiales ni toma Sims que estén trabajando o tengan un rol de servicio.

## Restaurante y salón

**Restaurante:** configura su carta con recetas que sepa cocinar el responsable y que también pueda preparar el cocinero. Asigna cocina y camarero, o atiéndelos personalmente. Se produce comida real, se toma una porción y se intenta entregarla con el gesto nativo. No están implementadas todavía la recepción en mesa, la reserva de asientos ni la secuencia completa de cuenta de TS2.

**Salón:** coloca una estación de estilismo. El estilista y el cliente usan la interacción nativa sincronizada. El callback del resultado decide el cobro y la fidelidad. Un cambio fallido no cobra servicio. Las restricciones normales del juego siguen aplicándose.

## Empleados, gerentes y ventajas

Los salarios se acumulan por minutos realmente trabajados y se pagan al hogar del empleado. El impago conserva deuda y perjudica su satisfacción. Los descansos no generan salario. Si el empleado tiene otro trabajo, no se lo retiene durante ese trabajo.

Los negocios en casa no admiten gerentes ni gestión remota. En un local comunitario, un gerente necesita cinco niveles de insignia sumados: oro cuenta como tres y plata como dos. Con **Gestión remota**, el gerente puede operar el negocio cuando el responsable no está. TS3 simula físicamente ese solar; no se inventa una segunda ganancia remota sobre las mismas ventas.

Las ventajas pertenecen al Sim responsable, no al inmueble. Cambiar de responsable conserva el negocio y su historial, pero no copia sus ventajas ni concede puntos repetidos. El proveedor usa la mejor ventaja de reposición del responsable o de familiares y empleados presentes.

## Retirar el mod

1. En la partida de prueba, entra en cada negocio y usa **Retirar este negocio**. Esto cierra, libera participantes, intenta liquidar salarios con los fondos disponibles y elimina marcadores y plantillas internas.
2. Vende las cajas exclusivas del mod antes de quitar el paquete. Guarda con un nombre nuevo y cierra el juego.
3. Retira el `.package` de `Mods\Packages` y elimina `scriptCache.package` para regenerarla.

La eliminación del paquete por sí sola no es una migración validada de partidas con situaciones activas. Conserva la partida anterior a su instalación. Los solares, los objetos comprados y la propiedad inmobiliaria nativa no se borran al retirar un negocio.

## Archivos de esta entrega

- `Elanvr_OpenForBusiness_TS3.package`: mod experimental.
- `INVESTIGACION.md`: fuentes, análisis de TS2 y conclusiones.
- `ARQUITECTURA.md`: diseño y reglas de implementación.
- `COBERTURA_Y_CONTINUACION.md`: requisitos cubiertos, adaptados y pendientes.
- `PRUEBA_EN_JUEGO.md`: pasos y resultados esperados para validar esta versión.
- `manifest.json` y `comprobaciones.json`: versión, hashes y resultados verificables.
- `Codigo_fuente_y_herramientas.zip`: código propio; no incluye bibliotecas, gráficos ni código descompilado de EA.
