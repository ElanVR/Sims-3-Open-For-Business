# Ropa y probadores — candidata 0.15.0

## Objetos

En **Comprar → Ordenar por función → Almacenamiento → Cómodas** aparecen cuatro percheros originales y dos probadores, con el sufijo «Abren Negocios». Los básicos cuestan §3000 y contienen diez prendas; los prémium, §5000 y quince prendas. Probador colonial §690, de diseño §370. Los paquetes de prendas y el banquito infantil son props automáticos, ocultos en el catálogo.

Los percheros se usan como expositores: marca el perchero con **Poner objetos a la venta** en un negocio de tienda. Al agotarse, permanece vacío; no se sustituye por un cartel de suelo. El precio configurado se aplica a cada prenda. La reposición manual o por empleados también admite existencias parciales y respeta dinero y descuento mayorista.

## Compras y probadores

* Los clientes NPC miran ropa con las animaciones y el interés de compra del flujo existente. Toman una prenda simulada y pagan en la misma caja que las demás mercancías. Esa compra ordinaria no altera su apariencia, como el token fake original.
* **Comprar ropa / Comprar ropa para…** selecciona prendas en CAS sobre una descripción temporal. Se pueden elegir varias prendas y destinatarios del hogar. Al añadir a la cesta baja el stock; la ropa real sólo se entrega al pagar. Una inserción fallida revierte la ropa y los fondos. Elegir o cancelar no cambia el armario real.
* **Sugerir ropa para…** permite al dueño o vendedor dirigir una compra real de un cliente; las prendas de diario sugeridas a NPC pueden vestirse tras el pago.
* **Probarse ropa** recoge el prop original, usa el probador y restaura el atuendo al terminar. No consume existencias. Los niños utilizan su ruta y banquito original. Los NPC autónomos conservan el atuendo real, según la rama original.
* **Planear atuendo / Cambiarse de ropa** utiliza ropa ya disponible en el armario. No crea mercancías gratis.
* **Ñiqui ñiqui / Ir a por un bebé / Unirse** incluye ocupación de dos Sims, entrada normal/surrepticia, cortinas originales, aceptación/rechazo, salida, reacciones públicas y efectos de celos/embarazo de TS3. La probabilidad original de intentar un bebé es 50%; siguen aplicándose las restricciones nativas de embarazo. La decisión original usa sus umbrales de relación/social; TS3 requiere adaptar STR y personalidad a sus relaciones y rasgos.

La inspección de los TTAB/BHAV originales no encontró botones propios de robar ropa, bromas o juego infantil en estos probadores. «PlayIn» es el nombre interno de ñiqui ñiqui, y «kickedOut» es la salida por rechazo. No se inventaron botones con esos nombres.

## Diagnóstico y pruebas dentro de TS3

Abre la consola con **Ctrl + Mayús + C**. Escribe el comando, pulsa Enter, cierra la consola y deja correr el juego unos segundos. Los comandos sólo publican la solicitud; el trabajo se procesa en el mantenimiento del mod.

* `ofbcloth status`: cuenta y estado de los percheros/probadores del solar del Sim activo.
* `ofbcloth dump`: guarda stock, precios, ocupación, ropa provisional y tokens pendientes en un informe.
* `ofbtest start 3`: observa tres pagos reales, también compras de ropa. No genera clientes artificiales.
* `ofbtest dump`: captura el pago actual.

Prueba una compra NPC, una compra real con varias prendas, cancelar CAS, probar ropa con adulto y niño, agotar/reponer, y guardar/cargar durante una prueba de ropa. Para las interacciones de pareja, prueba aceptación, rechazo y unirse al ocupante. Los informes se recogen con **Recoger_diagnostico.cmd** en la carpeta de esta versión.

## Alcance de la verificación

Compilación con las DLL reales de TS3/.NET 3.5; pruebas de las reglas extraídas de TS2, compensación de armario/dinero y controles de sesión; lectura independiente de mallas, UV, pesos, contactos, morphs y CLIP/Jazz empaquetados. Todos los 952 recursos anteriores que no son script permanecen idénticos; el núcleo de checkout, su escena, la postura de bolsa y la sesión de reposición no se reescribieron.

**No se ejecutó TS3 ni se controló Windows.** Esta candidata necesita validación del usuario dentro del juego; las comprobaciones locales no garantizan por sí solas la apariencia, rutas, sincronización o CAS.

Adaptaciones pendientes de fidelidad exacta: diálogo TS2 nativo sustituido por CAS/picker TS3; ropa interior usa pijama; personalidad/STR/memorias usan los equivalentes TS3; canales faciales y audio originales sin convertir; normales animadas de morph y pulso UV de la bombilla del probador moderno aproximados. La compra comunitaria antigua sin negocio registrado de TS2 queda fuera de esta versión. No se presenta como un port íntegro 1:1 de toda la expansión.
