# Panel superior derecho — candidata 0.14.1

Esta revisión usa el layout ABBA8000, el retrato ABBA8005 y los gráficos extraídos de la instalación local de TS2. Se comparó también el capítulo 4 de la [guía oficial Prima](https://www.scribd.com/document/53211579/The-Sims-2-Open-for-Business-Prima-Official-eGuide).

## Capas y apariencia

- El tracker se aloja en `UICategory.HUD` al vivir y en `UICategory.BuildBuy` al editar; se reconstruye una sola vez al cambiar de categoría. Antes era un hijo de MainWindow, junto al contenedor de toda la interfaz.
- Conserva los 512×177 puntos originales dentro del sistema de coordenadas de su capa. La conversión de coordenadas respeta el anclaje sin encoger el padre dejando hijos de tamaño completo.
- La botonera se dibuja encima del panel lateral; sus botones quedan encima del fondo. Los marcos de los retratos quedan encima de las miniaturas. El cristal de las barras de caja queda encima del relleno, incluida la línea central.
- Se añadió el círculo original situado detrás de la flecha de contraer, el icono original de carrito y el relleno verde/rojo del atlas original de caja. Las 221 imágenes existentes conservan exactamente sus bytes. Los identificadores del carrito y de las estrellas son distintos; la auditoría comprueba que todos los controles del tracker tengan un identificador único.
- Las esquinas transparentes y la zona lateral oculta dejan pasar clics al mundo. Los avisos nativos y los diálogos conservan sus propias capas. Los indicadores de empleados quedan en Gameplay, debajo del HUD.

## Funcionamiento

- Se mantienen negocio y contexto según el solar de la cámara y, al editar, el solar nativo de Construir/Comprar.
- Cambiar de Sim del hogar dentro del mismo negocio conserva pestaña, página y empleado seleccionado. Cambiar de negocio reinicia la selección y la paginación.
- Los clientes que están comprando aparecen primero, con borde de presencia y carrito. Cada página muestra los retratos correspondientes. El doble clic en un retrato de un Sim presente enfoca su ubicación sin convertirlo en Sim activo.
- Información muestra el nombre de rango en español original de TS2, estrellas necesarias y reseña vigente. El nombre personalizado del negocio se conserva en sus datos.
- Caja muestra cinco sesiones anteriores y la actual. En casa una sesión es un día de medianoche a medianoche; en un solar comunitario cada apertura inicia una sesión. Los cobros pendientes permanecen en la sesión actual hasta la próxima apertura. El historial independiente retiene cinco sesiones aunque el registro de diagnósticos supere 120 entradas.
- En partidas antiguas se reconstruye únicamente la historia disponible en ese registro; no se inventan sesiones perdidas.
- Al mostrar Herramientas se aplica la vista de objetos a la venta. Los cambios de vista y acciones de precios ya no ocultan brevemente toda la botonera mientras se procesa el comando.

## Verificación y prueba dentro de TS3

Compilación con las referencias reales de TS3 y .NET 3.5; 54 suites de lógica, contratos nativos y recursos pasan. La auditoría del tracker comprueba geometría original, estados de atlas, capas, marcos y rellenos. Se revisó la vista estática con los recursos reales. **No se ejecutó TS3 para verificar esta candidata.**

Para comprobarla en juego: recorrer las cinco pestañas, contraer y abrir, cambiar de Sim del mismo hogar, visitar otro negocio con la cámara, abrir un aviso nativo y entrar/salir de Comprar usando la herramienta de venta. Revisar retratos con clientes presentes/ausentes y doble clic. Los logs incluyen `BusinessHUD layer=... parent=... lot=...` al recrear la capa.

La colocación reserva el espacio de los avisos nativos de TS3. No está certificado un port completo de los atajos, popups ampliados ni todos los eventos de hover del código C++ de TS2.
