# Elanvr — Abren Negocios TS3 0.40.0

Paquete único y completo. Reemplaza al 0.39.8 con el mismo nombre de archivo y sin DLL en Overrides.
Cambian el ensamblado de script y la ventana «Comprar una mascota», y se añade la ventana de color de mascota. Los demás recursos son idénticos byte a byte a los del 0.39.8.
Incluye todo lo de la 0.39.6, la 0.39.7 y la 0.39.8.

## Qué cambia: la ventana «Comprar una mascota» hace lo mismo que el CAS de mascotas
Se mantiene el esqueleto aprobado: panel izquierdo con nombre, vista 3D y aro de cámara; pestañas verticales; precio y compra. Las páginas usan los controles nativos del CAS de mascotas, sin marcos de CAS. Detalle del diseño: `docs/MASCOTAS_CAS_COMPLETO_0_40_0.md`.

- **Panel izquierdo**
  - Nombre y apellido, y dado de nombre aleatorio. El apellido empieza siendo el de la familia que compra.
  - Deshacer y rehacer (hasta 40 pasos).
  - Tres dados: todo aleatorio, forma aleatoria y pelaje aleatorio.
  - Adulto o anciano, macho o hembra.
- **Raza:** cuadrícula de razas nativa, con perro grande, perro pequeño o gato.
- **Pelaje**
  - Pelajes de raza y pelajes guardados. Se pueden guardar, compartir y borrar, y hay filtro de contenido personalizado.
  - Colores de pelaje predefinidos y selector de color. Los colores se pueden guardar y borrar.
  - Formas de pelo.
  - **Avanzado**
    - Capas: nueva, copiar, borrar y subir o bajar.
    - Marcas libres y por región (cabeza, pecho, vientre, lomo, cola, cuatro patas, cuerpo entero), con filtro.
    - Color por capa, opacidad y rotación.
    - Posición y tamaño de las marcas en el mapa del animal: se arrastra el cuadro y la rueda del ratón cambia el tamaño.
    - Mezclas de pelo, con total, densidad, tamaño de rizo y número de rizos.
    - Pelajes guardados.
- **Forma**
  - Preajustes de Todo, Cuerpo, Cabeza, Ojos, Hocico y Orejas.
  - Colores de ojos, con color personalizado (se guarda como en el CAS) y borrado de los propios.
  - Color de la nariz.
  - **Avanzado:** deslizadores por región con sus nombres del juego. Los de dos sentidos funcionan como en el CAS.
- **Accesorios:** collares (o ninguno) y «Crear un estilo» para recolorear el collar.
- **Personalidad**
  - Rasgos con la ventana nativa de rasgos, hasta 3, como en el CAS de mascotas, y rasgos aleatorios.
  - Prueba de voz y tono de voz.
  - Biografía.

**Se quita** lo que no existe en TS3:
- zodiaco;
- los 5 ejes de personalidad de TS2 (los sustituyen los rasgos);
- los 16 colores fijos;
- los 5 tipos de pelo de TS2;
- la sección de colas;
- la casilla «Crear un perro/gato».

## Pendiente de validar en el juego por el usuario
- El arrastre del cuadro de las marcas en el mapa y el cambio de tamaño con la rueda del ratón. El banco usa clics sintéticos y no mueve el ratón real.

## Instalación
- Cierra Los Sims 3.
- Sustituye `Mods/Packages/Elanvr_OpenForBusiness_TS3.package` por el de esta carpeta. No pongas ninguna DLL en Overrides.
- La 0.39.8 sigue en su carpeta de lanzamiento por si hay que volver atrás.
