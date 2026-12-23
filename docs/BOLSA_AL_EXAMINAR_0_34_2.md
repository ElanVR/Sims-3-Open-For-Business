# Bolsa al examinar — 0.34.2

Las capturas del usuario invalidan la corrección visual de 0.34.1: el brazo sigue los gestos de examinar y eleva/gira la bolsa. La preparación de espera y el aislamiento de controladores no bastaron para conservar la pose dibujada.

Esta revisión añade variantes privadas de las 24 fases de examinar, para adulto y menor. Conserva los movimientos de cuerpo, cabeza, piernas y brazo libre. Sustituye las curvas del brazo derecho y sus controles por la pose original de transporte TS2 ya usada por la bolsa. En cada fotograma resuelve hombro/codo/muñeca para conservar la orientación de la mano respecto a la raíz, con longitudes de huesos constantes. Mantiene los controles IK nativos y los dedos de la pose de agarre. La bolsa conserva malla, rig, anclaje y controlador propios.

BusinessSoloScene elige estas variantes solo para etiquetas Browse y ShoppingBagPosture. Las animaciones sin bolsa, los servicios sociales, Contratar, ¡Somos una piña!, ropa/probadores, compras y caja no se sustituyen. Se conservan las correcciones de ventas y retorno a espera de 0.34.1.

La verificación vuelve a leer los CLIP exportados con un lector independiente y recorre todos sus fotogramas. Exige orientación de muñeca dentro de 0,15 grados, tiempos y cantidad de muestras originales, y curvas ajenas al transporte dentro de la precisión del códec: 0,15 grados y 1 mm. El informe incluye el desplazamiento de alcance no alcanzable; no se alargan brazos para ocultarlo. Son comprobaciones sobre rigs de referencia; no certifican las mezclas/morphs/render del juego.

El paquete añade 48 CLIP y 48 JAZZ y sustituye únicamente la DLL. Los 5478 recursos previos restantes y los 23 STBL deben conservar sus bytes exactos. Se ejecutan las 59 suites y las 18 comprobaciones del controlador corporal con frontera nativa simulada. La validación visual en TS3 queda pendiente.

Etapa y evidencias: `D:/TS3_Modding_Build/OFB/bag_browse_0_34_2/`.
