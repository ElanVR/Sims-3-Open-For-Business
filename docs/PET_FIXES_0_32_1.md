# Mascotas y rendimiento del catálogo — 0.32.1 candidata

Corrige los cuatro problemas reportados sobre la 0.32.0. Las trazas de esa sesión se conservaron en `D:/TS3_Modding_Build/OFB/pet_fixes_0_32_1/logs/` antes de modificar código.

## Interacciones

`GameObject.RemoveInteractionByType` retira una sola coincidencia. La gestión de mascotas retiraba una y añadía tres opciones en cada vinculación; además se vinculaba dos veces en la misma actualización. Ahora se retiran todas las coincidencias propias y se añade una definición por acción. Se conservan las interacciones de otros mods y se elimina la opción de reponer cuando deja de haber un registro de venta.

Las pruebas ejecutan la implementación nativa original de eliminación, no una imitación que borra todos los tipos de golpe. Cien vinculaciones seguidas conservan el mismo número de opciones.

## Selector original de razas

Se portea el layout original `00000000:A99D8A11:FEEDA015`, con sus bitmaps originales, título, iconos de perro grande/perro pequeño/gato, nueve miniaturas en tres filas, navegación horizontal y botones de confirmar/cancelar. Las miniaturas usan el mismo contrato nativo TS3 de CAPBreeds: outfit de raza, cámara corporal, tamaño ExtraLarge y especie adulta. Navegar no crea mascotas del mundo; únicamente confirmar genera el nuevo animal técnico.

El selector de compra conserva el visor 3D estable. Ambos modales establecen el orden de capas explícitamente. El LAYO guarda los hijos de frente a fondo, y los fondos no capturan el ratón. Los botones de compra recuperan los gráficos originales de confirmar/cancelar. Las imágenes se liberan al cambiar de página y al cerrar, y seleccionar otra raza en la misma página no vuelve a solicitar las nueve miniaturas.

Los recursos originales y sus hashes se documentan en el manifiesto `ui/manifest.json` de esta etapa. Las pruebas locales no demuestran el render nativo.

## Vitrinas privadas y públicas

En un solar con negocio propio, las vitrinas nuevas permanecen vacías hasta usar «Poner a la venta», incluida la herramienta de venta del negocio. Ese marcado prepara la mascota expuesta y queda guardado. Quitar de la venta conserva el mueble y retira su mascota técnica. «Cambiar raza para vender» se ofrece cuando hay mascota a la venta.

Una migración se ejecuta una vez sobre las vitrinas privadas que la 0.32.0 pobló automáticamente. Quedan vacías y requieren marcado explícito. No afecta a mascotas ya compradas e incorporadas a sus hogares. En negocios comunitarios sin dueño continúa la preparación automática y la reposición pública.

## Rendimiento

La versión anterior recorría todo el árbol de Comprar/Construir cada 100ms. `ItemGrid.Items` también vuelve a consultar y materializar todas las casillas; además se volvían a asignar visibilidades de los distintivos aunque nada hubiera cambiado.

Ahora se descubren las cuadrículas a partir de los campos tipados del controlador y se observan sus eventos nativos de población, tamaño y desplazamiento. Las notificaciones se agrupan antes de actualizar. Una cuadrícula sin cambios no vuelve a enumerarse; las ocultas esperan hasta mostrarse. El filtro desmarcado evita crear una traza de pila. Se conservan el icono, los filtros combinados, los recolores y la gestión de referencias nativas. Al cerrar se registra `CATALOG_EVENTS` con los contadores acumulados y se retiran los listeners propios.

Las pruebas simulan cien ticks inactivos y comprueban cero enumeraciones adicionales y cero recorridos del árbol. Esto demuestra la eliminación de ese trabajo; el efecto sobre FPS debe comprobarse en TS3.

## Entrega y validación

Compila contra las DLL reales del juego. La entrega exige las 59 suites existentes y cuatro verificadores dirigidos para vínculos, política de venta/finanzas, UI y catálogo. Las 23 tablas STBL quedan idénticas a la 0.32.0: el texto de la ventana y los demás controles reutilizan sus traducciones existentes. Conserva 4811 recursos anteriores; cambia la DLL y el layout de compra, y añade 37 recursos de la ventana original.

La instalación requiere el juego cerrado, conserva la 0.32.0 como respaldo fuera de Mods y renueva scriptCache sin modificar partidas. No ejecuta TS3 ni guarda partidas. La comprobación del usuario debe incluir abrir/cerrar el selector, paginar, cambiar especie, confirmar/cancelar, marcar/quitar una vitrina propia y entrar/salir de Comprar/Construir mientras alterna categorías y filtros.
