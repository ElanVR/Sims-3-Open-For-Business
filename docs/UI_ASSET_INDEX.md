# Assets de interfaz

Clasificación basada en las referencias de los 15 layouts del paquete 0.21.4 y las claves dinámicas de HUD e insignias.

| Interfaz | Texturas del paquete |
|---|---:|
| [Indicadores de progreso de insignias](../ui/badges/headlines/README.md) | 35 |
| [Panel de negocio y sus vistas](../ui/business_hud/README.md) | 497 |
| [Comprar ropa](../ui/clothing/buy/README.md) | 49 |
| [Cambiar estilo de vestir](../ui/clothing/change_style/README.md) | 15 |
| [clothing/shared](../ui/clothing/shared/README.md) | 40 |
| [Probarse ropa](../ui/clothing/try_on/README.md) | 1 |
| [Armario adquirido](../ui/clothing/wardrobe/README.md) | 2 |
| [Contratar empleados](../ui/employees/hiring/README.md) | 21 |
| [Indicador de empleado](../ui/employees/indicators/README.md) | 1 |
| [Ventajas del negocio](../ui/perks/README.md) | 30 |
| [Precios](../ui/pricing/README.md) | 30 |
| [Carta del restaurante](../ui/restaurant/menu/README.md) | 27 |
| [shared](../ui/shared/README.md) | 47 |

Los 15 layouts empaquetados están en `layouts/packaged/` de sus respectivas interfaces. Los XML de autoría se conservan aparte en `layouts/source/`. `Tracker` pertenece al HUD del negocio; `Panel` es la ventana de ventajas.

Las texturas de prendas y Sims se obtienen dinámicamente mediante ThumbnailKey del juego: no son imágenes fijas del menú y no se duplican.

Los 59 usos de imágenes nativas de TS3 quedan identificados en `native_references` del inventario; sus recursos permanecen en los paquetes del juego.

Una imagen empaquetada de la exportación histórica de ropa (`499db772_a9b30110.png`) ya no tiene referencias en los layouts/controladores actuales. Se conserva en el snapshot y en el paquete; no se etiqueta como compartida.

La clasificación conserva todos los TGIs y bytes. Las rutas antiguas de exportación y `assets/` siguen disponibles. El cambio no requiere reinstalar el mod ni abrir el juego.
