# Abren Negocios TS3 0.38.30: un puesto por empleado y menú de productos

Un único paquete completo, `Elanvr_OpenForBusiness_TS3.package`, que reemplaza al de la 0.38.29.
Cambian el DLL y las 23 tablas de textos (+1 texto: «Masajista»). No hay ningún DLL en Overrides.

## Cambios (petición del usuario, 10/12/2026)

1. **Un empleado solo tiene un puesto fijo.**
   - Antes, cada objeto guardaba su propio empleado asignado y una asignación nueva solo limpiaba los
     objetos del mismo tipo. Ejemplo: alguien asignado a la mesa de robótica y después a la caja seguía
     «Asignado aquí» en la mesa, y su ficha seguía diciendo «Fabricante de robots».
   - Ahora, al asignarlo desde cualquier sitio, se libera de todos los demás puestos del solar: puesto de
     limonada, mesas de trabajo, camilla, sillón de peluquería y caja preferida.
   - Vale para todos los caminos de asignación del jugador: caja, sillón, puesto de limonada, camilla,
     mesas de trabajo, tareas del restaurante y «Asignar tarea» / «Sin asignar» desde el menú del empleado
     o el panel del negocio.
   - Las órdenes automáticas de un gerente no borran los puestos fijos que puso el jugador.
   - Al pasar al puesto de limonada o a la camilla, un empleado que era cajero, estilista o fabricante
     pasa a «Ventas», para que su ficha no nombre el puesto que dejó.
   - La ficha muestra el puesto fijo: «Vendedor de limonada», «Fabricante de …», «Florista» o el nuevo
     «Masajista».
   - Los vínculos antiguos guardados en la partida se limpian la próxima vez que reasignes a ese empleado.
2. **Mesas de juguetes y flores: siempre aparece el menú de productos.**
   - Con insignia de nivel 0 solo hay un juguete y una flor disponibles, y antes se elegían solos.
   - Ahora el menú se abre siempre, como en la mesa de robótica.

## Validación
- Pasaron compile, las 59 baterías (`Ticket gate PASS`) y los contratos de masaje y limonada.
- Paquete instalado (con TS3 cerrado): SHA256 be34db383e4c59aef16816cdd2e6a24f8b14d0f221c6bc65e89cc42fdeb21c49.
- Banco 20261210_143721 PASS:
  - menú de productos con un solo juguete (Diego, nivel 0: «Señor Ladrillazo»);
  - Tania pasa de la camilla al puesto de limonada y la camilla la suelta;
  - con un puesto antiguo en la mesa de trabajo y oficio de fabricante, al asignarla a la camilla se liberan el
    puesto y la mesa, el oficio pasa a «Ventas» y su ficha dice «Masajista»;
  - Tania da un masaje completo al primer intento.
- Pendiente en tu partida: la caja, el sillón de peluquería y el restaurante usan la misma función de liberación,
  pero el banco solo recorre el puesto de limonada, la camilla y la mesa de trabajo.

## Volver atrás
La 0.38.29 sigue en `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.29`.
