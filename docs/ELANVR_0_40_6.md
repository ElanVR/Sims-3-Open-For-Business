# Abren Negocios TS3 0.40.6

Sustituye a 0.40.5. Instálalo con el juego cerrado: es un único `.package` que reemplaza al anterior.

## Cambio
El repo-man, que se lleva objetos cuando no pagas las facturas, podía llevarse las piezas que crea la herramienta de toldos. Ahora ya no puede elegirlas.

Por precaución tampoco puede llevarse otras piezas internas del mod que no se compran por separado:
- el vaso y la cuchara del puesto de limonada;
- el aceite y las piedras de masaje;
- el cuerpo de los robots del banco de trabajo.

Los objetos comprados normalmente, incluidos los toldos comprados en el catálogo, siguen funcionando como antes.

## Validación
- **Pruebas automáticas:** 59 de 59 suites pasan. El catálogo de textos y la estructura del proyecto son correctos.
- **Sin comprobar en el juego:** la visita del repo-man. El banco de pruebas no tiene un escenario de facturas impagadas.
