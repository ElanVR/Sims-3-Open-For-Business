# Elanvr — Abren Negocios TS3 0.39.6

Paquete único y completo. Reemplaza al 0.39.5 con el mismo nombre de archivo y sin DLL en Overrides.
Cambian el ensamblado de script y cuatro interfaces (salón, comprar ropa, cambiar estilo, uniformes). Se añaden dos interfaces nuevas: el color del cabello y «Crear un estilo».
Los demás recursos son idénticos byte a byte a los del 0.39.5.

## Qué cambia: las ventanas de apariencia funcionan como el CAS nativo

### Correcciones
- **Peinados:** un solo recuadro por peinado, con su diseño por defecto, como en el CAS. Antes, cada peinado salía repetido por cada preset y algunos presets se veían corruptos.
- **Partes ocultas del CAS:** ya no aparecen las prendas y peinados que el CAS esconde (de carreras, NPC o mascotas), salvo que el Sim los lleve puesto o estén en el armario del hogar.
  - En el sillón de la estilista también se muestran los marcados para estilistas.
  - Los uniformes siguen mostrando las prendas de carrera a propósito.
- **Sombreros:** tienen su propia vista. Se cambia con el botón de sombreros junto a los tintes, como en el CAS.

### Novedades
- **Lo que lleva puesto:** al abrir una pestaña, la ventana va a la página de lo que el Sim lleva puesto y lo marca.
- **Color del cabello completo:** un botón abre la ventana «Color del cabello».
  - Tiene los cuatro canales del CAS: base, raíces, reflejos y puntas.
  - Se elige con muestras o con la rueda de color.
  - La vista previa cambia en vivo. Cancelar deja el color como estaba.
- **Maquillaje:**
  - Cada estilo con varios colores ocupa su propia fila.
  - Una barra de **opacidad** ajusta la intensidad del maquillaje puesto.
- **Ropa por filas:** en la tienda, los uniformes y el salón, cada prenda con varios diseños ocupa una fila con sus colores. Las prendas de un solo diseño se agrupan para no dejar páginas vacías.
- **Accesorios:** la tienda y «Cambiar estilo» tienen una quinta pestaña de accesorios, que reúne todos los tipos como el CAS: collares, pendientes, pulseras, anillos, guantes, calcetines, brazaletes y ligas.

- **Crear un estilo (recolorear):** un botón «Diseño», el pincel del CAS, abre la ventana «Crear un estilo».
  - Está en la tienda de ropa, en «Cambiar estilo», en los uniformes, y en el salón para sombreros y gafas.
  - Como en el CAS, se elige uno de los materiales de la prenda (hasta 4, con la miniatura de su tela) y después uno de sus colores (hasta 4).
  - El color se cambia con muestras o con la rueda. La vista previa cambia en vivo y Cancelar lo deja como estaba.
  - En la tienda, la prenda recoloreada es la que va a la cesta.

### No se copia del CAS
- Cambiar la tela o el estampado de un material: solo se cambian sus colores.
- Guardar o compartir estilos, deshacer y el modo aleatorio.
- El recuadro extra del «diseño de fábrica» al principio de cada fila de ropa. Se omitió para que las páginas carguen rápido.
- Los desbloqueos de Pasaporte.

## Validación
- Recorrido automático en el juego, sin el ratón: salón, color del cabello, comprar ropa, cambiar estilo y uniformes.
- Revisión de los fotogramas del vídeo.
- 59 suites de regresión.
- Pendiente: que lo pruebes en tu partida.
