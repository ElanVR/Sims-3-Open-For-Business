# Restricción de laptops — 0.31.4

La prohibición general de computadoras en negocios abiertos ahora reconoce exclusivamente la clase nativa `ComputerLaptop`, incluidas sus subclases. Las computadoras de escritorio vuelven a sus pruebas y autonomía nativas. Se conserva la excepción de uso dirigido de la unidad doméstica activa, junto con las demás restricciones de guitarra, lectura y tareas. Las obligaciones propias de los empleados durante el trabajo no cambian.

En `BusinessUseRules.Restricted` solo cambia `target is Computer` por `target is ComputerLaptop`. La clase se contrasta con el código nativo de `Computer` instalado, que utiliza esa misma distinción para las operaciones de laptops. No se alteran observadores, persistencia, limpieza de callbacks ni protección del último propietario. `Bootstrap` solo actualiza la versión.

Verificación: compilación con las referencias reales de TS3; 43 comprobaciones de restricciones, menús, autonomía y colas, más 13 de restauración de callbacks. Los límites con el motor son simulados. Se conserva la identidad del callback antiguo exigida por las partidas previas. El gate completo ejecuta las 59 suites existentes antes de la entrega.

El paquete reemplaza únicamente S3SA; sus otros 4734 recursos y las 23 tablas de idioma permanecen idénticos a 0.31.3. No hay textos visibles nuevos ni cambios en compra, cobro, inventario, animaciones o modelos. La prueba de las interacciones en la partida real queda pendiente del usuario.

Etapa y respaldo: `D:/TS3_Modding_Build/OFB/laptop_policy_0_31_4/`.
