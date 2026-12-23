# Elanvr — Abren Negocios TS3 0.39.7

Paquete único y completo. Reemplaza al 0.39.6 con el mismo nombre de archivo y sin DLL en Overrides.
Cambian el ensamblado de script y la ventana «Crear un estilo». Los demás recursos son idénticos byte a byte a los del 0.39.6.
Incluye todo lo de la 0.39.6: ventanas de apariencia como el CAS nativo y recoloreado de ropa, accesorios y sombreros.

## Qué cambia

### Telas en «Crear un estilo»
- La ventana tiene ahora, a la derecha, el selector de telas del CAS: la lista de categorías y la cuadrícula de telas.
- Se elige un material de la prenda (arriba a la izquierda) y luego una tela de la cuadrícula. La tela reemplaza ese material con sus propios colores, como en el CAS.
- Después se pueden cambiar los colores de la tela nueva con las muestras o la rueda.
- La vista previa cambia en vivo. Cancelar deja la prenda como estaba. En la tienda, la prenda con la tela nueva es la que va a la cesta.
- Las categorías son las del CAS. «Varios» también reúne las telas de las categorías que el CAS no nombra, como hace el CAS.
- Las telas se cargan poco a poco para que la ventana no se congele.

### «Reponer» sin fondos
- «Reponer» sale en gris con el aviso «Fondos insuficientes.» cuando el dueño no puede pagar el precio de mayorista del ingrediente.
- Vale para los cajones de productos frescos y para los ingredientes colocados a mano.

## No se copia del CAS
- Las telas guardadas por el jugador, favoritas o compartidas, y el botón de filtro de contenido personalizado.
- Guardar o compartir estilos, deshacer y el modo aleatorio.

## Instalación
- Cierra Los Sims 3.
- Sustituye `Mods/Packages/Elanvr_OpenForBusiness_TS3.package` por el de esta carpeta. No pongas ninguna DLL en Overrides.
- La 0.39.6 sigue en su carpeta de lanzamiento por si hay que volver atrás.

## Pendiente de validar en el juego
- Elegir telas con el ratón y ver el cambio en vivo en el Sim. La prueba automática comprobó el cambio de tela por código y que la cuadrícula se llena, pero no puede pulsar celdas de la cuadrícula.
- El recoloreado en vivo y la barra de opacidad del maquillaje (de la 0.39.6).
