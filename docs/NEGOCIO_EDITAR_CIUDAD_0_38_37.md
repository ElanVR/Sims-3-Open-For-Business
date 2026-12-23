# Abren Negocios TS3 0.38.37: herederos de otro hogar en solares con escritura y marco de la ficha

Un único paquete completo, `Elanvr_OpenForBusiness_TS3.package`, que reemplaza al de la 0.38.36.
Cambian el DLL y el diseño de la ventana «Información del negocio». Todo lo demás es idéntico byte a byte.
No hay ningún DLL en Overrides.

## Cambios de la 0.38.37 (petición del usuario, 13/12/2026)

### Herederos que viven en otro hogar: solo en solares comunitarios
Respuesta del usuario a la pregunta de la 0.38.36: «solo solares comunitarios».

- **Negocio en un solar con escritura** (solar comunitario comprado con el sistema de bienes raíces, o
  solar privado de Isla Paraíso): el orden de herencia es el mismo, pero un cónyuge, hijo o padre que viva
  en otro hogar también hereda:
  1. Cónyuge.
  2. Hijos, el mayor primero.
  3. Padres.
  4. Cualquier Sim vivo del hogar propietario, el mayor primero.
- **La escritura pasa a su hogar:** el hogar del heredero recibe la escritura gratis con las funciones
  nativas del juego, conservando el dinero pendiente de cobro, y el hogar anterior la pierde. Desde ese
  momento el negocio, la barra de «Editar ciudad» y la ficha son de ese hogar.
- **Condición:** el hogar del heredero tiene que vivir en la ciudad (tener casa). Si no, se pasa al
  siguiente de la lista.
- **Negocio en la casa familiar:** no cambia; lo hereda alguien de ese hogar.
- Lo demás sigue como en la 0.38.36:
  - Sin nadie que herede, el negocio se cierra y sale del registro.
  - Si se desahucia o se borra el hogar entero, el negocio deja de existir.
  - Durante los viajes no se hereda ni se cierra nada.

### Marco de la ventana «Información del negocio»
«el marco que le asignaste tiene espacio para un botón (X), hay un marco que no tiene ese espacio»:

- **Marco nuevo:** el de los avisos nativos de un solo botón (`SimpleMessageDialogPretty`,
  imagen `f27639c6ffaa8555`). Su saliente inferior derecho solo tiene sitio para el botón de aceptar.
- **Marco anterior:** el de «Aceptar/Cancelar» (`dc8f5eacd111df99`), con el hueco vacío de la X.
- **Botón de aceptar:** queda en la misma posición que en ese aviso nativo, centrado en el saliente.
- **Sin cambios:** el resto de la ventana (textos, tarjetas, fuente nativa).

## Validación
- **Gate y compilación:** compile y las 59 baterías (`Ticket gate PASS; suites= 59`).
- **Banco `town_community` 20261213_022153:** PASS, 0 incidencias, sin excepciones del mod. Revisado
  cuadro a cuadro:
  - **Marco:** las fichas del negocio con dueño y del comunitario muestran el marco de un solo saliente,
    con el ✓ centrado. El resto de la ventana no cambia.
  - **Herencia con escritura (prueba nueva):**
    - El hogar del banco recibe la escritura de un solar comunitario libre, y el negocio de ese solar se
      registra a nombre de una empleada de otro hogar.
    - Se le asigna temporalmente un hijo que vive en su hogar.
    - Al pasar la herencia: el título y la escritura pasaron a ese hijo y a su hogar (`kind=Venue`). El
      hogar anterior perdió la escritura, el nuevo dueño conserva el negocio y la barra aparece.
    - Salió el aviso «Diego Staff hereda «Bench deed»».
    - Después se deshizo todo (el banco nunca guarda).
  - **Negocio en la casa familiar:** lo heredó un Sim del mismo hogar, como antes.
  - **Negocio sin nadie que herede:** salió del registro.
  - **Horario comunitario:** cerró y volvió a abrir como en la 0.38.36.
- **Fallo encontrado por el banco y corregido antes de empaquetar:** `Check` con un hogar nulo (el
  negocio huérfano del banco) daba NullReferenceException. En el juego real no se llegaba a ese caso,
  porque el mantenimiento cierra antes el negocio sin hogar.
- **Intentos sin pruebas:** dos intentos no llegaron a probar nada porque salió el aviso de arranque
  «dispositivo 0», ajeno al mod. El banco reintentó y arrancó bien.

## Pendiente de validar en tu partida
- Una muerte o un desahucio reales con un pariente en otro hogar. El banco probó la herencia cambiando el
  dueño registrado y añadiendo un parentesco temporal.
- Pulsar los botones con el ratón real.
