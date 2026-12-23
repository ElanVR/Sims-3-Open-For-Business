# Abren Negocios TS3 0.38.31: cambios de puesto limpios, órdenes de «Dirección» y empleados sin zombis

Un único paquete completo, `Elanvr_OpenForBusiness_TS3.package`, que reemplaza al de la 0.38.30.
Solo cambia el DLL; los textos no cambian. No hay ningún DLL en Overrides.

## Cambios (peticiones del usuario, 10–11/12/2026)

1. **La ficha nombra el puesto real.**
   - En la 0.38.30, el cocinero, el recepcionista, el camarero y otros aparecían como «Ventas».
   - Ahora la ficha y el menú del empleado muestran el nombre de cada puesto, como antes.
2. **El puesto de limonada y la camilla son tareas propias (opción A).**
   - Al asignar a alguien a la caja, al sillón, a la cocina, a la recepción o a cualquier otra tarea, deja
     el puesto de limonada o la camilla y pasa al puesto nuevo. Antes podía quedarse en el anterior.
   - Si el empleado está preparando una jarra, deja de hacerla. Si está atendiendo a un cliente (vendiendo
     un vaso o dando un masaje), primero termina.
   - Quien estaba «Sin asignar» vuelve a quedar asignado al ponerlo en un objeto.
   - Al quitarle el puesto de un objeto, queda «Sin asignar».
3. **Las órdenes de «Dirección» llegan al empleado en cualquier puesto.**
   - Antes fallaban si estaba en la caja, el sillón de cosmética, la cocina o la recepción: esos puestos no
     dejan que otros Sims les hablen, y eso también bloqueaba tus órdenes.
   - Ahora tus órdenes y las del gerente pasan. Los clientes y otros Sims siguen sin poder distraerlo.
   - Si el empleado está esperando sin clientes, deja el puesto para atenderte. Si está cobrando, peinando o
     tiene un servicio reservado, el mod te pide que esperes, como antes.
   - Mientras tu Sim camina hacia él, ningún puesto lo vuelve a llamar.
   - Si tu Sim no consigue llegar hasta él (por ejemplo, porque está encajado entre objetos), el empleado se
     aparta a un sitio libre y la orden se reintenta, hasta 3 intentos.
4. **Los empleados no se vuelven zombis.**
   - En luna llena, el juego base convierte en zombis a Sims al azar, y un zombi no acepta órdenes.
   - Ahora el mod revisa a los empleados de tus negocios cada 2 minutos de juego y les quita ese zombi
     pasajero, y también la congelación que deja una mordida.
   - Un zombi permanente (por ejemplo, un Sim revivido) que contrates sigue siendo zombi.
5. **El vendedor de limonada no se queda dentro del puesto.**
   - Si una orden interrumpía su animación de entrar, se quedaba de pie dentro del puesto y nadie llegaba
     hasta él.
   - Ahora, si se interrumpe al entrar, sale con la animación de salida y queda de pie detrás del mostrador.

## Validación
- Pasaron compile y las 59 baterías (`Ticket gate PASS; suites= 59`).
- Banco de cambios de puesto 20261211_064254 PASS: **45/45** cambios guardados, sin errores.
  - Recorre la limonada, la camilla, la caja, el sillón, la mesa de trabajo y las tareas del restaurante.
  - Incluye 21 órdenes de «Dirección» desde el menú del empleado, también estando en la caja, el sillón y
    la cocina.
  - La luna llena convirtió a 3 empleados en zombis y el mod los devolvió a la normalidad enseguida.
  - En los cuadros del video, la vendedora de limonada sale del puesto y queda detrás del mostrador, sin
    atravesarlo.
- Regresiones PASS: limonada (20261211_071955), negocio de masajes (20261211_072854) y gerente
  (20261211_073934).
- Pendiente en tu partida: el reintento con apartarse existe, pero en el último banco no hizo falta;
  se probó solo de forma indirecta.

## Volver atrás
La 0.38.30 sigue en `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.30`.
