# Planificar atuendo y cambiarse de ropa — 0.26.6

La versión anterior abría el mismo selector de ropa para ambos comandos. El parámetro de planificación solo decidía si guardar la elección como predeterminada.

- **Planificar atuendo… → categoría:** abre el selector de prendas adquiridas, instala la combinación confirmada y guarda su clave como atuendo predeterminado del Sim para esa categoría.
- **Cambiarse de ropa… → categoría:** busca esa clave entre los atuendos guardados y se cambia directamente, conservando la animación de la cómoda o del vestidor. No abre el selector, compone prendas ni añade atuendos.
- Si una categoría todavía no se ha planificado, usa el atuendo nativo inicial de esa categoría. Si no existe uno válido, cancela sin vestir al Sim con otra categoría.
- Pijama y ropa interior conservan sus claves independientes, aunque TS3 almacena ambos en `Sleepwear`. La búsqueda por clave respeta un cambio de orden de la lista.

Se aplica a cómodas, acceso desde el Sim, editores alternativos interceptados por el sistema adquirido y ambos vestidores. En modo CAS normal se mantienen las interacciones nativas; el vestidor sigue permitiendo planificar entre atuendos guardados.

El usuario confirmó que el modelo 3D de la 0.26.5 aparece y se ve mejor. Su controlador se conserva byte por byte. Solo cambian `ClothingAccess.cs`, `ClothingWardrobe.cs` y la versión de la DLL; los 3941 recursos restantes se comparan con el paquete aceptado.

## Verificación

El flujo real de cómoda/Sim se ejecuta con límites nativos simulados para las siete categorías, cancelación del selector, cambio de partida durante la selección, ausencia de atuendo y fallo de ruta. También se comprueban los dos vestidores, los valores persistidos de las categorías, las 59 suites de regresión y la comparación aislada de toldos exigida por el proyecto.

Estas pruebas no ejecutan las animaciones ni el render de TS3. La comprobación en la partida queda a cargo del usuario.
