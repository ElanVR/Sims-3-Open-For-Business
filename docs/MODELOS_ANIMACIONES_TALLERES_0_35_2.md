# Modelos y animaciones de talleres · 0.35.2

Esta candidata corrige la sustitución de los recursos originales en la 0.35.0.
El paquete completo se encuentra en
`D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.2/Elanvr_OpenForBusiness_TS3.package`.

Las tres mesas, los productos fabricados, los accesorios y los cuerpos de los
robots utilizan las exportaciones originales de TS2 conservadas en el proyecto.
Servo utiliza la geometría original en piezas CAS privadas, adaptadas al
esqueleto humano de TS3. No se convierte en un SimBot ni adquiere otra identidad
oculta. Se incluye recuperación de la apariencia de los Servo creados con
la candidata anterior.

La fabricación vuelve a sus escenas originales con sus herramientas y materiales.
Los juguetes emplean clips de TS2 adaptados para adultos y niños; el giratorio
conserva sus escenas de niños y niños pequeños. También se conectaron las
animaciones originales de reparación y encendido, los cuerpos de los robots,
el transporte de comida y las reacciones de los espectadores del juguete.

La reparación de Servo vincula reparador, Servo y destornillador en una escena.
Suspende la pose de espera de Servo mientras se repara y libera esa reserva
al terminar o cancelar. Las solicitudes de fase y la salida son globales para
avanzar ambos actores juntos. La salida se solicita una sola vez; la limpieza
de accesorios y controladores continúa incluso ante una excepción nativa.

La entrega contiene 6.987 recursos y 269 fuentes compiladas. Incluye 527 CLIP
y 47 JAZZ nuevos respecto a la base 0.34.5. La comparación independiente preserva
los 6.960 recursos de la 0.35.1 ajenos a la DLL y añade 26 recursos de animación.
El código de otros sistemas permanece en la compilación actual del proyecto.
No se requiere un paquete adicional en Overrides.

La compilación real y las 59 suites generales pasaron. La lectura binaria
completó 1.377.941 comprobaciones. Los controladores pasaron 148 comprobaciones
de escenas de juguetes y 90 de las escenas adicionales, con controles negativos.
También pasaron las comprobaciones de creación y necesidades de Servo. Los
límites del motor en las pruebas de controladores están simulados.

La apariencia, la alineación, las rutas, la autonomía y el ciclo de guardado y
recarga requieren prueba en una partida de TS3. Esta candidata todavía no ha
sido ejecutada dentro del juego. El audio y los gestos faciales originales,
los demás usos de niños pequeños y la selección de presets dentro del diálogo
de fabricación siguen pendientes. El nombre y la descripción usan los diálogos
nativos conservados. No se presenta esta entrega como un port 1:1 terminado.

Los informes y los hashes están en `verification.json` y en el manifiesto
junto al paquete. Las fuentes y exportaciones están registradas en
`D:/TS3_Modding_Build/OFB/workbenches_0_35_0/`.
