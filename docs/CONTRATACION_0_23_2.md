# Contratación · candidata 0.23.2

## Selección solicitada

- Solo aparecen Sims con **solar residencial real asignado**: `SimDescription.LotHome` debe existir, tener identificador distinto de cero y ser residencial. No se utiliza su solar de visita, un identificador almacenado ni `VirtualLotHome`. Los NPC sin casa, incluidos los extraterrestres de hogares sin solar, quedan excluidos.
- Se conservan los filtros de edad, especie, empleo, servicios, roles y empleados ya contratados.
- **Cada apertura** del diálogo sortea hasta cinco candidatos entre los elegibles, sin reemplazo. Se muestra el orden del sorteo; no se ordena por nombre, habilidad ni insignias. Una coincidencia entre sorteos es posible, especialmente si hay pocos Sims elegibles.
- Cambiar de candidato dentro del diálogo no vuelve a sortear la lista.
- El requisito de vivienda también se comprueba al confirmar una contratación. Perder la vivienda antes de contratar impide añadir al Sim.
- Las insignias iniciales siguen siendo persistentes y se generan una sola vez. Reabrir el menú no regenera sus insignias ni altera la formación adquirida.

Esto sustituye la oferta diaria de 0.23.1 por la selección solicitada por el usuario. Los campos antiguos de oferta diaria se conservan por compatibilidad de partidas, pero ya no se consultan para seleccionar candidatos. Los textos del diálogo dejan de referirse a una oferta del día o pedir esperar hasta mañana.

## Recursos y verificación

Solo cambia la DLL del mod. Se conserva el layout de contratación 0.23.1, incluidas sus siete filas de habilidades, y el resto del paquete.

La prueba ejecuta la selección, elegibilidad, confirmación y diálogo de producción con límites nativos simulados. Incluye hogares sin solar, viviendas virtuales, solares comunitarios, identificadores inválidos, pérdida de casa antes de contratar, sorteos sucesivos, orden sin clasificar, población pequeña y conservación de insignias. Se reutilizan los 2.126 casos originales del controlador de insignias.

La evidencia y manifiestos se guardan en `D:/TS3_Modding_Build/OFB/hiring_0_23_2/`. El manifiesto de entrega registra las pruebas y hashes. **No se ha ejecutado TS3 para validar esta candidata.**

## Prueba en el juego

Abre y cierra contratación varias veces: debe sortear la lista cada vez, con hasta cinco humanos desempleados que tengan vivienda real. Comprueba que no aparecen los NPC sin solar y que las insignias de un mismo candidato permanecen iguales entre aperturas.
