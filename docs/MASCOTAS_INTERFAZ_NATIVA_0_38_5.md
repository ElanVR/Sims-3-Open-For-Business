# Abren Negocios 0.38.5 — ventana de compra de mascotas con arte nativo de TS3

**Peticiones (7 y 8/12/2026):** una ventana alternativa de compra de mascotas que parezca nativa de TS3, probar que todos los botones funcionen, y después: «implementa esa interfaz y quita la anterior».

## Qué cambia

- **«Comprar»** en un expositor de mascotas abre ahora la ventana nueva, la única. La ventana convertida de TS2 (`PetShop.Select`) ya no existe: se han quitado del paquete su layout y las 236 imágenes que solo ella usaba. También desaparece la opción provisional «Comprar (interfaz TS3)».
- **La ventana nueva** usa el esqueleto de TS2 con arte de diálogo nativo de TS3, sin marcos de CAS, y la fuente nativa:
  - un solo panel izquierdo con nombre, vista 3D y control de cámara (el anillo del CAS, ya aprobado);
  - precio bajo el título;
  - tabla de capas con barra de desplazamiento nativa y 5 filas («Capa base», «Capa N»);
  - cuatro herramientas de capa redondas;
  - pestañas de cuerpo en columna, con deslizadores rotulados;
  - personalidad con rasgos y signo del zodiaco.
- **Selección visible:** los mosaicos de raza, la especie, el sexo, la edad, los colores, el pelaje, las pestañas y los rasgos se quedan marcados. Antes de este cambio, un clic en un botón borraba la marca de los demás.
- **Pestaña «Colas» del gato:** se desactiva, porque TS3 no tiene formas de cola para gatos. Para perros funciona.
- **Zoom:** la cámara puede acercarse más a las mascotas.
- **Marcas:** solo se ofrecen las que el juego conserva al crear la mascota (arreglo de la 0.38.4, que no llegó a publicarse).
- **Texto nuevo:** «Capa {0}», en los 23 idiomas, con la palabra que usa TS3 en cada uno.

## Validación

OFB Test Bench, escenario `pets_native`, con clics de ratón reales del sistema sobre cada control:
- runs 22 y 23: todos los botones correctos;
- run 23: resultado PASS completo; la compra cobra §399 y añade la mascota;
- cuadros revisados uno a uno.

Puerta de 59 suites de regresión, catálogo de textos y contratos de masajes y limonada: todo correcto.

## Pendiente de validación nativa

- La pestaña «Facciones completas» del **perro** muestra el marco pero no el icono. La pestaña funciona. Una copia exacta del icono nativo con clave propia tampoco se dibujó, así que la causa no es la imagen.
- La miniatura del mosaico «Crear un…» y la del cuerpo tardan unos segundos en repintarse tras un cambio, mientras TS3 renderiza la imagen.
- Prueba en partida real por parte del usuario.

Paquete único que reemplaza al anterior; ninguna DLL en Overrides.
