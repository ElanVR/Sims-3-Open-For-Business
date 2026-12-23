# Abren Negocios TS3 0.38.32: ventana de contratación con aspecto nativo de Los Sims 3

Un único paquete completo, `Elanvr_OpenForBusiness_TS3.package`, que reemplaza al de la 0.38.31.
Cambian el DLL y se añade un diseño de ventana nuevo (`Elanvr.OpenForBusiness.Hire.Native`).
Todo lo demás es idéntico byte a byte. No hay ningún DLL en Overrides.

## Cambio (petición del usuario, 11/12/2026)

«Sims disponibles para contratar» se rediseñó para que parezca nativa de Los Sims 3. Abrirla desde el
teléfono («Contratar empleados para este solar») o con el social «Ofrecer trabajo» abre la misma ventana.

Conserva el esqueleto de la ventana de TS2 y usa arte instalado de TS3, de la misma familia que las otras
ventanas ya aprobadas (adopción de mascotas, peluquería, ropa, uniformes, «Asignar»):

- **Arriba:** el título con el nombre del negocio debajo; una ficha con la foto del candidato, su nombre,
  el salario que pide y su empleo actual (al pasar el ratón avisa de que dejará ese empleo).
- **Panel izquierdo:** «Sims restantes que puedes contratar», los candidatos (hasta 5), el botón para
  marcar o desmarcar al candidato que estás viendo y el paginador «1 / 1».
- **Panel derecho:** las insignias de talento (4 por página, con flechas cuando hay más) y las 7
  habilidades con su nombre y su barra.
- **Aceptar y cancelar:** en el borde inferior del marco, como en las otras ventanas.

### Diferencias con TS2
1. La marca junto a cada nombre es la casilla nativa de TS3 de las listas de selección múltiple. También
   se puede pulsar para marcar o desmarcar al candidato.
2. El botón de contratar es un botón redondo de cristal con el icono «persona +» del Creador de Sims.
3. Para quitar a un candidato marcado, en el mismo sitio aparece el botón de la papelera (el de «Asignar»).
4. Cada habilidad lleva su icono del panel de habilidades de TS3 y la barra de burbujas de TS3.
5. Las insignias siguen el orden del panel de insignias del mod.

Las reglas no cambian: el límite de 8 empleados, el aviso cuando el candidato ya tiene empleo y
«Aceptar» solo se activa con al menos un candidato marcado. Si el diseño nuevo no se pudiera cargar, se
abre la ventana anterior.

La foto del candidato aparece alrededor de un segundo después de abrir la ventana. Los Sims 3 carga los
retratos en segundo plano, igual que en sus propias ventanas.

## Validación
- Pasaron compile y las 59 baterías (`Ticket gate PASS; suites= 59`).
- Banco `hire_native` 20261211_125451 PASS, 0 incidencias:
  - la ventana nativa se abre desde el teléfono, con 3 candidatos y 5 contrataciones restantes;
  - elegir a un candidato actualiza la ficha (con 6 insignias, el salario pasa de §30/h a §90/h);
  - las insignias muestran 4 en la página 1 y 2 en la página 2, con las flechas correctas;
  - la casilla marca al candidato (quedan 4) y activa la papelera y «Aceptar»;
  - la papelera lo desmarca y el botón de contratar lo vuelve a marcar;
  - «Aceptar» contrata: los empleados pasan de 3 a 4.
- Se revisaron los fotogramas del vídeo. La casilla quedaba 4 píxeles por debajo de la fila y se subió.
- Recorrido `ui_tour` 20261211_130559 con la casilla ya corregida:
  - la ventana nueva vuelve a abrir, seleccionar, pasar insignias, marcar, quitar y volver a marcar bien;
  - el empleo actual aparece («Empleo actual: Submarinista») y sale el aviso nativo «ya tiene un trabajo»;
  - el banco no consigue pulsar «Aceptar» en ese aviso nativo con un clic simulado, así que esa contratación
    no se completa. Con la ventana anterior pasaba igual (banco del 07/12/2026, 0.38.3). El aviso y su código
    no cambiaron.
  - Las demás incidencias del recorrido también son del banco y no vienen de este cambio. El rastreador y el
    disco ya fallaban el 07/12. El paso de uniformes busca la ventana antigua de TS2, que ya no se usa.
- Se instaló con TS3 cerrado (SHA256 913695e6…). Queda pendiente tu validación en tu partida, sobre todo
  contratar a un Sim que ya tiene empleo (pulsando «Aceptar» en el aviso).

![Ventana de contratación nativa](ventana_contratar_marcado.png)
