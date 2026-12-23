# Abren Negocios TS3 0.38.35: barra del negocio en «Editar ciudad»

Un único paquete completo, `Elanvr_OpenForBusiness_TS3.package`, que reemplaza al de la 0.38.34.
Cambian el DLL (solo el número de versión) y el diseño de la barra (`Elanvr.OpenForBusiness.TownBar`).
Todo lo demás es idéntico byte a byte, incluida la ventana de información y sus textos. No hay ningún
DLL en Overrides.

## Cambio de la 0.38.35 (petición del usuario, 12/12/2026)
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
- Un negocio en un solar comunitario. El banco probó un negocio en casa (solar residencial con familia).
