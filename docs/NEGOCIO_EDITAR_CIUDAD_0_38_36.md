# Abren Negocios TS3 0.38.36: negocios comunitarios y herencia del negocio

Un único paquete completo, `Elanvr_OpenForBusiness_TS3.package`, que reemplaza al de la 0.38.35.
Cambian el DLL y las 23 tablas de textos de la barra de «Editar ciudad» (cuatro textos nuevos).
Todo lo demás es idéntico byte a byte. No hay ningún DLL en Overrides.

## Cambios de la 0.38.36 (petición del usuario, 12/12/2026)

### Negocios comunitarios (solares comunitarios que el mod gestiona con PNJ)
- **Abiertos siempre por defecto:** mientras no tengan horario propio, abren las 24 horas todos los días
  (como hasta ahora).
- **Horario desde «Editar ciudad»:** el botón del cronómetro abre la misma ventana de horario que los
  negocios con dueño. Al aceptar, el negocio abre y cierra solo según ese horario:
  - Fuera de horario cierra al público, termina las compras y comidas en curso y su personal PNJ se
    marcha del solar. Al empezar el siguiente horario vuelve a abrir y el personal regresa.
  - En la ventana no aparece la casilla «Abrir y cerrar automáticamente»: un negocio comunitario siempre
    sigue su horario. En su lugar, un texto explica que la misma hora de apertura y cierre significa
    abierto las 24 horas.
- **Ficha «Información del negocio»:** el propietario es «Negocio comunitario», sin foto, y «Hoy»
  muestra el horario real (por defecto «Abierto 24 horas»), sin la coletilla de apertura automática.

### Herencia del negocio (negocios con dueño)
- Si el dueño muere, se borra o deja de vivir en el hogar propietario, el título pasa, en este orden, a:
  su cónyuge, sus hijos (el mayor primero), sus padres y, si no hay ninguno, a cualquier Sim vivo de
  ese hogar (el mayor primero). Aparece un aviso «X hereda «negocio»».
- **Solo herederos del hogar propietario:** el solar (la casa o la escritura del solar comunitario) es
  del hogar, así que el heredero se elige entre los Sims vivos de ese hogar, en ese orden. Un cónyuge,
  hijo o padre que viva en otro hogar no hereda por ahora (pendiente de confirmar).
- **Sin nadie que herede:** el negocio se cierra por completo y sale del registro (salarios liquidados,
  etiquetas de venta retiradas, personal despedido). Aparece un aviso «… ha cerrado definitivamente».
- **Hogar desahuciado o borrado entero:** el negocio deja de existir. La barra de «Editar ciudad»
  desaparece al instante; el registro se limpia al volver al modo vivir (el mantenimiento del mod solo
  corre en modo vivir).
- **Viajes:** durante unas vacaciones, la universidad o el futuro no se hereda ni se cierra nada (los
  Sims que se quedan en casa no están cargados en el mundo de destino).

## Cambio de la 0.38.35
«Los iconos se ven demasiado grandes dentro del botón. Cambia el orden y pon primero el de la caja
registradora y luego el del reloj»:
- Los iconos ocupan ahora el 65 % del botón de cristal (antes el 90 %), unos 23 px. Es el tamaño de los
  iconos nativos de los botones de al lado.
- Primero va la caja registradora («Información del negocio») y después el cronómetro («Horario del
  negocio»).

## Cambio de la 0.38.34
«Cambia el icono de i por el de una caja registradora»: el botón «Información del negocio» muestra ahora
la caja registradora de Los Sims 3 (icono nativo `cba619a263e282f8`, en blanco como el cronómetro), en
lugar de la «i». La otra caja registradora nativa (`f62e83a7709bba40`, de frente y más moderna) queda
como alternativa.

## Barra del negocio (0.38.33)


En «Editar ciudad», al seleccionar un solar con un negocio activo, el panel del solar muestra una barra
más debajo de la fila de botones nativa (desahuciar, guardar en la biblioteca, editar…):

- **Fondo:** el mismo fondo hundido de los grupos de botones de ese panel.
- **Botones:** dos botones redondos de cristal oscuro, el mismo diseño que el botón de la papelera del
  Creador de Sims:
  - **Cronómetro – «Horario del negocio»:** abre la misma ventana de horario que se usa en el juego, para
    ese negocio en concreto. Se guarda al aceptar, como siempre.
  - **Caja registradora – «Información del negocio»:** abre una ventana con los datos del negocio.
- **Panel:** el panel nativo crece hacia arriba lo justo para que quepa la barra. En un solar sin
  negocio, la barra no aparece y el panel queda exactamente como en Los Sims 3.

### Ventana «Información del negocio»
Es de la misma familia que las otras ventanas ya aprobadas (contratación, mascotas, peluquería):

- **Ficha superior:** foto del propietario, nombre del negocio, propietario, horario de hoy y si la
  apertura automática está activada. A la derecha, «Abierto/Cerrado» y el nivel.
- **«Resumen»:** rango, estrellas de fidelidad, estrellas que faltan para el próximo nivel, clientes
  habituales, valor del negocio, ventas realizadas, ingresos, gastos, beneficio acumulado y precios.
  Son las mismas cifras que el panel del negocio.
- **«Personal: n/8»:** cada empleado con su puesto y su salario por hora. Si no hay empleados, lo indica.
- **Cerrar:** solo «Aceptar», en el borde inferior del marco.

Las dos ventanas se abren como las ventanas nativas de «Editar ciudad»: desde una tarea del simulador,
no directamente en el clic. Si se abrieran en el clic, se cerrarían al instante.

## Validación
- 0.38.36: compile y las 59 baterías (`Ticket gate PASS; suites= 59`). Banco nuevo `town_community`
  20261212_172247: PASS, 0 incidencias, revisado cuadro a cuadro:
  - Negocio con dueño en «Editar ciudad»: barra, horario (con la casilla automática), información, solar
    sin negocio y vuelta al modo vivir, como en la 0.38.35.
  - Negocio comunitario en «Editar ciudad»: la barra aparece; el horario sale con los 7 días a 24 horas, sin
    la casilla automática y con el texto de negocio comunitario; la información dice «Negocio comunitario»
    y «Hoy: Abierto 24 horas».
  - Con todos los días de descanso, el negocio comunitario cerró y su personal quedó fuera de servicio; al
    quitar el horario volvió a abrir.
  - Herencia: con el dueño registrado en otro hogar, el título pasó al Sim del hogar propietario que tocaba,
    con su aviso. Un negocio sin nadie que heredar se cerró, salió del registro y nunca mostró la barra.
  - Al cargar la partida de pruebas, un negocio antiguo cuyo dueño ya no existía pasó al Sim de su hogar
    («Bench chef hereda «Negocio de Gwen Glover»»): es la regla nueva aplicada a datos reales.
  - Un primer intento del banco se cerró por un fallo de memoria del juego (0xC0000005) justo después de
    cargar, antes de empezar las pruebas. Es el mismo cierre que ya ha aparecido en bancos anteriores sin
    relación con el mod. Los dos intentos siguientes terminaron bien.
- 0.38.35: banco `town_bar` con los iconos más pequeños y el orden nuevo, y las 59 baterías.
- 0.38.34: banco `town_bar` 20261212_133815 PASS con el icono de la caja registradora.
- Pasaron compile y las 59 baterías (`Ticket gate PASS; suites= 59`).
- Banco `town_bar` 20261212_124606: PASS, 0 incidencias. El recorrido, todo dentro de «Editar ciudad»:
  1. Entra en «Editar ciudad» por la vía normal; el aviso de guardar se respondió «Continuar sin más».
  2. Selecciona el solar del negocio: la barra aparece debajo de la fila nativa.
  3. Comprueba los textos de ayuda; abre el horario y lo cancela.
  4. Abre la información y la cierra.
  5. Selecciona un solar sin negocio: la barra desaparece y el panel vuelve a su tamaño.
  6. Vuelve a seleccionar el negocio: la barra aparece de nuevo.
  7. Vuelve al modo vivir: la barra ya no está.
- Revisión cuadro a cuadro del vídeo. Se corrigió un fallo: la frase «Necesitas N estrellas…» se cortaba
  con «…»; ahora ocupa dos líneas.

## Pendiente de validar en tu partida
- Pulsar los dos botones con el ratón real en tu partida (el banco usa clics sintéticos).
- Una muerte o un desahucio reales en tu partida: el banco probó la herencia cambiando el dueño registrado
  y con un negocio sin hogar, no matando ni desahuciando a un Sim.
- Un negocio comunitario con personal y clientes cerrando por horario (el de prueba no tenía personal).
