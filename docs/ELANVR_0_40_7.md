# Abren Negocios TS3 0.40.7

Sustituye a 0.40.6. Instálalo con el juego cerrado: es un único `.package` que reemplaza al anterior.

## Cambios

### Mosaicos sin huecos
Cada prenda con varios colores empezaba una fila nueva, y el final de la fila anterior quedaba vacío. Ahora los diseños ocupan todos los espacios, y los colores de una misma prenda siguen juntos. Solo puede quedar espacio libre al final de la última página.

Afectaba a:
- comprar ropa y sugerir un atuendo;
- los uniformes de los empleados;
- el salón: gafas, sombreros y maquillaje.

La ventana de mascotas no tenía este fallo.

### Crear un estilo se refleja en la miniatura
Al aceptar los cambios de «Crear un estilo», la miniatura seleccionada muestra el nuevo diseño. Mientras la ventana de estilo está abierta, el cambio se ve en el Sim. La miniatura cambia al aceptar.

- Funciona al comprar ropa, en los uniformes y en las gafas y los sombreros del salón.
- En la cesta, la prenda recoloreada también usa su propia miniatura.
- En uniformes y salón, la selección se queda en la prenda recoloreada. Antes podía saltar al primer color.
- Si eliges de nuevo esa miniatura, vuelve el diseño original.

## Validación
- **Pruebas automáticas:** 59 de 59 suites pasan. El catálogo de textos y la estructura del proyecto son correctos.
- **Banco en el juego:** se recorrieron las ventanas de comprar ropa, cambiar estilo, uniformes y salón. No hubo huecos ni miniaturas vacías, y el vídeo muestra las miniaturas recoloreadas.
- **Sin comprobar en el juego:** la miniatura dentro de la cesta.
