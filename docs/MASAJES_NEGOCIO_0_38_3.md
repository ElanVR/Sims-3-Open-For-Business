# Abren Negocios TS3 0.38.3: precio de masajes y limonada como en TS2, y negocio de masajes completo

## 1. Cambiar el precio usa la ventana de TS2

**Por qué no salía.** En la 0.37 el precio del masaje y el de la limonada se pedían con un cuadro de texto genérico de TS3. Así quedó cuando se portaron la mesa y el puesto, que se hicieron antes de tener la ventana de precio de TS2. En TS2 los dos abren la misma ventana de precio de Abren Negocios:
- mesa de masajes: «Interaction - Set Price», que llama a «Interaction - Shops - Sell Price»;
- puesto de limonada: «Stand - Change Price», que abre el diálogo de tipo 0x28 (OFB Set Price).

**Ahora.** «Fijar precio» de la mesa y «Cambiar precio» del puesto abren la ventana de precio de TS2 que el mod ya tenía porteada (la de las máquinas de entradas), con:
- la foto del objeto;
- las siete franjas sobre el precio base: 50, 80, 105, 115, 125, 150 y 200 %. La base del masaje es 100 § y la de la limonada 13 §, como en TS2;
- el botón de precio personalizado con ±.

La franja elegida se guarda en el objeto: al volver a abrir la ventana sale marcada la misma. El tope de precio de los dos objetos sigue siendo 100.000 §.

Comprobaciones de la ventana:
- Si al aceptar ya no tienes permiso (el objeto se destruyó, saliste del solar o dejó de ser tu negocio), el precio no cambia.
- Cancelar no cambia nada.
- No se pueden abrir dos ventanas de precio a la vez.

## 2. Massage Business Mod (simler90, UPDATE9)

En TS2 Abren Negocios la mesa de masajes iba a funcionar como negocio, pero quedó sin terminar y desactivada. El mod de simler90 la reactiva y la completa. Se revisaron sus BHAV una a una y se portó su lógica:

| Mod (TS2) | En el mod de TS3 |
|---|---|
| «Be Masseuse»: el dueño, su familia o un empleado se pone de masajista | en «Asignar masajista…» aparece también tu propio Sim (además de los empleados). El dueño o su familia sigue de masajista mientras el solar tenga negocio; un empleado, mientras esté de servicio |
| Cobro en el solar del negocio | pedir, dar o aprender un masaje en un solar con negocio se cobra (el precio de la mesa; aprender cuesta 500 §, como antes) y va a la caja y al libro del negocio |
| El cliente decide por sus necesidades | un cliente autónomo solo compra con hambre y vejiga por encima de −80 y sin haberse dado un masaje en las últimas 24 h; después decide por el precio (decisión de compra de TS2) |
| Vender un masaje («Sell») | primero se comprueba que pueda pagarlo, después sus necesidades y por último el precio |
| El masaje se corta | si al masajista o al cliente le baja el hambre o la vejiga a −90 |
| La familia del dueño no es cliente | nadie de la familia del dueño compra un masaje por su cuenta |
| Después de dar un masaje | si quien lo dio es de la familia o empleado, y la mesa no tiene masajista, vuelve a quedarse de masajista |
| El gerente no toca al masajista | el gerente no da otra tarea a quien está de masajista (asignado a la mesa, esperando clientes o dando un masaje) |

Adaptaciones que decidiste (6/12/2026):
- **Motivo oculto del mod → pausa de 24 h.** En TS2 el mod usa un motivo oculto que sube con cada masaje y no baja nunca. Aquí es una pausa de 24 horas del juego antes de que el mismo Sim vuelva a comprar o a aceptar uno.
- **Toalla → siempre se viste.** Al acabar, el cliente vuelve siempre a su ropa de diario.

Equivalencias ya aprobadas que se aplican aquí:
- TS3 no tiene el motivo Comodidad: la condición «Comodidad < 90» del mod no se usa.
- El bañador de TS3 hace de toalla.

No portado (sin equivalente o ya cubierto):
- La charla del mod sobre la ropa (TS2): no tiene equivalente en TS3.
- «Get Back To Work as Masseuse»: aquí el empleado vuelve solo a la mesa al terminar el descanso, lo que ya cubre ese caso.

## 3. Fallo corregido de paso

La comprobación periódica de la mesa podía volver a mandar a la mesa a un empleado que estaba en su descanso o al que habías mandado a casa. También podía mandar a uno de tus Sims jugables. Ahora:
- no manda a nadie que esté en su descanso, enviado a casa o despedido;
- a tus Sims nunca los mueve.

## 4. Fallos que encontró el banco de pruebas en el juego (corregidos)

El escenario nuevo del banco (`massage_business`) juntó en un mismo solar la mesa, el puesto de limonada, una masajista empleada, un gerente y clientes NPC. Así aparecieron cuatro fallos que no se veían por separado:

1. **La masajista asignada se quedaba en el puesto de limonada.** Si el gerente la había mandado al puesto, la orden de ir a la mesa quedaba en cola detrás y no llegaba nunca. Ahora, al asignarla, deja lo que estaba haciendo y va a la mesa.
2. **La orden pendiente del gerente se la volvía a llevar.** La orden de limonada sigue «pendiente» unos minutos por si el social no llega a hacerse. Al asignarla como masajista, ese respaldo la devolvía al puesto, y en cuanto empezaba un masaje se iba de la mesa. Ahora esa orden se descarta, y el puesto nunca coge a quien está de masajista. El gerente cubre el puesto con otra persona (en la prueba, él mismo).
3. **El masaje de un cliente NPC se cortaba a medias.** La compra autónoma tenía prioridad «autónoma», así que cualquier otra acción del juego la interrumpía. En una prueba se cortó en la animación de inicio; ya estaba cobrado y no hubo masaje. Ahora, en cuanto el masaje empieza, pasa a prioridad alta, como la masajista. Si el cliente cambia de idea antes de empezar (en una prueba se fue a una pelea de bolas de nieve), la mesa queda libre y no se cobra nada.
4. **El cliente NPC se vestía tumbado en la mesa.** A mitad del masaje el juego le volvía a poner su ropa de calle (vestido y botas) mientras seguía tumbado. Ahora conserva el bañador (la toalla aprobada) hasta terminar y después se viste como siempre.

## 5. Archivos

- `ui/pricing/ticket/scripts/TicketPriceDialog.cs`: `ServicePriceDialog`, la ventana de precio de TS2 para objetos de servicio.
- `modules/services/massage_lemonade/MassageLemonadeObjects.cs`: franja de precio guardada en la mesa y en el puesto.
- `modules/services/massage_lemonade/MassageInteractions.cs`: precio, «Asignar masajista» con tu propio Sim (la masajista deja lo que hacía), cobro en solares con negocio, orden de comprobaciones al vender, corte a −90, vuelta a la mesa, prioridad del masaje de un NPC y bañador hasta el final.
- `modules/services/massage_lemonade/LemonadeInteractions.cs`: precio de la limonada.
- `modules/services/massage_lemonade/LemonadeService.cs`: el puesto nunca manda a la masajista.
- `modules/services/massage_lemonade/MassageService.cs`: reglas del mod (necesidades, pausa de 24 h, decisión por precio), quién puede trabajar de masajista, `ManagerMassage`.
- `modules/shared/employees/BusinessManagers.cs`: el gerente no reasigna al masajista y descarta las órdenes pendientes que tuviera.
- `modules/core/business/BusinessModel.cs`: hora del último masaje de cada Sim (pausa de 24 h).
- Versión: `modules/core/lifecycle/Bootstrap.cs` (0.38.3).
- Paquete: `tools/package_massage_business_0383.py`, hecho sobre la 0.38.2 exacta. Solo cambia la DLL.
- Instalación: `tools/install_massage_business_0383.py`, solo con TS3 cerrado. La 0.38.2 se conserva para volver atrás.

## 6. Validación

- Pruebas propias de la 0.38.3 (`tools/verify_massage_business_0383.py`): PASS.
  - La ventana de precio real se probó con la maqueta de TS2: franjas, precio personalizado, tope, cancelar, permiso perdido con la ventana abierta y que no se abran dos a la vez.
  - El coordinador real del gerente se probó con una masajista simulada: no la reasigna y descarta la orden pendiente.
  - 6 controles negativos rechazados: si se quita cualquiera de estas reglas, la prueba falla.
  - 20 contratos de código para la parte que solo corre en el juego.
- Verificadores anteriores de masajes y limonada (`verify_massage_lemonade_0370`, `verify_massage_fixes_0372`) y catálogo de textos (`verify_text_catalog_03626`, 0 textos sin traducción): PASS.
- 59 suites de regresión: PASS.
- Banco de pruebas en el juego, escenario nuevo `massage_business`: PASS en `D:/TS3_Modding_Diagnostics/test_bench/20261207_000803` (antes, PASS también en `20261206_232730`). Las ejecuciones que fallaron antes destaparon los cuatro fallos del apartado 4.
  - **Mesa de masajes:** «Fijar precio» abre la ventana de TS2. Marca «Barato» con 100 §; se pulsa la franja de 50 % («Absurdamente barato», 50 §) y se acepta. La mesa guarda 50 § y la franja 1.
  - **Puesto de limonada:** se pulsa 200 % («Absurdamente caro», 26 §) y se cancela. El precio sigue en 13 §.
  - **Asignar masajista:** en «Asignar masajista…» salen el dueño (tu propio Sim) y los empleados. Se elige a Lucia, que estaba en el puesto porque el gerente la había mandado; deja el puesto y va a la mesa.
  - **Gerente:** descarta su orden pendiente con Lucia, no le vuelve a dar ninguna en 5 a 7 pasadas y cubre el puesto él mismo.
  - **Cliente NPC:** una vecina compra un masaje sueco por su cuenta y paga 50 §, que van al libro del negocio. Recibe los 12 ciclos, se viste al terminar y no vuelve a comprar en 24 h. Lucia vuelve a esperar en la mesa.
- Vídeo revisado cuadro a cuadro:
  - la ventana de precio se ve bien en los dos objetos (foto, abanico de franjas, «Precio actual»);
  - el cliente cambia al bañador, se sube, recibe el masaje con el aceite y se baja; la masajista espera junto a la mesa antes y después;
  - en `20261206_232730` se vio al cliente vestirse tumbado (fallo 4, ya corregido);
  - el letrero del puesto, que parece escrito al revés, es la letra simlish de la textura original de TS2: no es un fallo.
- Nota del entorno: los verificadores antiguos de gerentes (`verify_manager_parity_0382`, `verify_managers_0290`, `verify_manager_call_0290`) no llegan a compilar su prueba en este equipo (falta `OFBLocalization` en su lista de archivos). Pasa igual con las fuentes exactas de la 0.38.2, así que no lo causa esta versión. El cambio del gerente de la 0.38.3 está cubierto por las pruebas nuevas y por el banco.
- Pendiente: tu validación en el juego.
  - La ventana de precio desde el menú de la mesa y del puesto.
  - Ponerte tú de masajista con tu propio Sim.
  - El bañador durante todo el masaje de un cliente NPC: la corrección no llegó a activarse en la última ejecución, porque ese día el juego no intentó vestirlo.
