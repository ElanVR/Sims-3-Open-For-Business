# Elanvr Open for Business TS3 — 0.40.3

Fecha: 23/12/2026. Sustituye a la 0.40.2; no hay que tocar nada en Overrides.

## Novedad: «Extras de negocio» y la carta del restaurante con aspecto de Los Sims 3

Las dos ventanas siguen funcionando igual y conservan la distribución de Los Sims 2, pero ahora están hechas con piezas de los menús del propio juego, como las ventanas de mascotas, peluquería, ropa, uniformes, personal y contratación.

**Elegir un extra de negocio**
- Marco nativo con el título y, debajo, el nombre del negocio.
- «Puntos disponibles» con el número sobre una placa nativa.
- Cinco columnas blancas, una por rama (Conexiones, Percepción, Dinero, Al por mayor, Motivación), con el nivel 1 abajo. Una línea fina une los niveles.
- Cada extra va sobre una ficha nativa: brillante si se puede elegir, plana si aún está bloqueado y azul si ya es tuyo o lo acabas de marcar.
- Los iconos de los extras no cambian: son los mismos de antes, como pediste.

**Planificar carta / Elegir plato**
- A la izquierda, «Platos disponibles»; a la derecha, la carta actual (o tu pedido). Las dos listas tienen la barra de desplazamiento nativa.
- En el centro, una ficha del plato elegido: foto, nombre y precio, y la cocina necesaria con el medidor de habilidad del juego (las mismas burbujas que el panel de habilidades).
- Los botones «Añadir» y «Quitar» son los mismos que usa el supermercado de TS3.

## Corregido

- Al cerrar la carta del restaurante saltaba un error interno (una referencia nula, invisible para el jugador). Ya no ocurre.

## Comprobado

- Banco de pruebas en el juego: se abrió «Elegir un extra de negocio» desde el rastreador, se marcó el primer extra de Conexiones (se volvió azul y se desbloqueó el siguiente) y se aceptó (2 → 1 puntos, nivel 0 → 1). Se abrió la carta, se eligió un plato (foto, precio y medidor correctos), se añadió y se canceló sin errores.
- Fotos: `docs/ventajas_carta_interfaz_nativa_0_40_3.jpg`.
- Regresiones (59 suites), catálogo de textos y comprobación del proyecto: correctos.

## Volver atrás

La carpeta de la 0.40.2 conserva su .package completo: basta con volver a poner ese archivo, con el juego cerrado.
