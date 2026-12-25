# Abren Negocios TS3 0.40.8

Sustituye a 0.40.7. Instálalo con el juego cerrado: es un único `.package` que reemplaza al anterior.

## Cambios

### El mesero ya no se queda trabado junto a la mesa
Si a la mesa le faltaba alguna silla (por ejemplo, dos sillas en una mesa de cuatro sitios), el mesero no podía recoger el plato. Lo intentaba una y otra vez, y la mesa no quedaba libre aunque el cliente ya hubiera pagado.

- El fallo venía de la 0.40.5, al comprobar si quedaba alguien sentado a la mesa.
- Ahora los sitios sin silla se saltan.
- No hace falta empezar otra partida: el mesero vuelve a intentar recoger los platos pendientes.

## Validación
- **Pruebas automáticas:** 59 de 59 suites pasan. Se añadió una prueba con mesas a las que les faltan sillas.
- **En el juego:** en un restaurante de prueba con mesas a las que les faltaban sillas, el mesero recogió los platos, también con el cliente sentado, y las mesas quedaron libres.
- **Límite de la prueba:** el banco agotó su tiempo antes de dar su informe final; el resultado sale del registro y del vídeo.
- **Sin comprobar:** la partida donde se vio el fallo.
