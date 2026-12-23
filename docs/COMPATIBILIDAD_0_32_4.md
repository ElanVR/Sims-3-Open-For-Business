# Compatibilidad de interfaz 0.32.4

Esta candidata aborda los textos corruptos observados en francés, las opciones internas deshabilitadas del menú y la integración opcional con Tiny UI Fix. Conserva las 23 tablas de traducciones y los recursos de objetos/animaciones de 0.32.3.

## Fuentes y textos

El paquete anterior reemplazaba siete hojas CSS globales del juego con copias obtenidas de una instalación local para añadir nueve estilos de OFB. Aunque los estilos añadidos tenían IDs privados, sus contenedores eran recursos globales y podían sustituir estilos de otros idiomas o parches. Esto afectaba potencialmente también al menú inicial, las descripciones de familias y los tooltips. No se ha reproducido el renderer del equipo francés; se elimina esta interferencia comprobable, sin afirmar que sea la única causa de sus capturas.

Se retiran las siete sustituciones CSS y la fuente convertida ya sin uso. Se modifican únicamente 90 referencias de fuente en seis layouts privados para usar estilos nativos de TS3. UiFontGuard también traduce los IDs privados de layouts antiguos antes de mostrarlos, sin medir ni modificar fuentes globales. No cambian las traducciones ni sus claves numéricas seguras de 0.30.3. El tipo de letra de esos controles pasa a ser el nativo del idioma instalado; el arte de TS2 se conserva.

## Tiny UI Fix opcional

Se implementa el contrato oficial `TinyUIFixForTS3Integration.getUIScale`, delegado estático sin parámetros y retorno float, con valor predeterminado 1. No hay referencia a otra DLL ni dependencia de Tiny UI Fix. Fuente: https://github.com/just-harry/tiny-ui-fix-for-ts3/blob/latest/README.md

Los píxeles escritos por los controladores se ajustan una vez a esa escala: tamaño y anclaje del tracker, su máscara de clic, espacios bajo las notificaciones, nueve controladores de diálogos (diez tamaños de ventana), miniaturas y filas de ropa/mascotas/empleados, insignias y sus barras de desplazamiento, controles de toldos y titulares. Se conservan sin volver a escalar los tamaños medidos del viewport, las conversiones de coordenadas del padre, las proyecciones del mundo y los deltas nativos de scroll.

Después de reemplazar el paquete de OFB, quienes usen Tiny UI Fix deben regenerar su parche con su .bat habitual. Ese paso actualiza los layouts y hojas nativas que escala Tiny UI Fix; no es necesario para jugar sin ese mod. La versión generada anteriormente puede seguir conteniendo copias de recursos que OFB ya retiró.

## Opciones internas del menú

SaleUse y BusinessUseRules conservan primero el resultado y tooltip de la prueba nativa. Solo si la interacción es válida aplican su restricción de negocio/venta. Antes, un bloqueo temprano podía reemplazar un rechazo interno sin tooltip por GenericFail y un tooltip de venta, exponiendo entradas internas deshabilitadas. No se ocultan etiquetas por comparar el texto «Common», ni se sustituyen nombres/traducciones nativos. Se conserva la clonación de parámetros hacia la definición original.

## Catalogue Lag And Memory Leak Fix

Se examinó el archivo exacto entregado por el usuario: `Catalogue Lag And Memory Leak Fix 242 1 2026-08-15T16-10Z kORiGCI4 (1).7z`. Su paquete contiene un único LAYO, CustomContentIcon, TGI 025C95B6:00000000:7D10CD00CC56EF3C. No coincide con ningún recurso de OFB 0.32.3 ni 0.32.4.

El layout mínimo conserva el hotspot, los tres grupos de tamaño y los tres iconos Local que exige la clase nativa. Retira 72 distintivos opcionales de expansiones/Store, cuyos accesos sí comprueban null. Por tanto, el primer análisis de que faltaban controles obligatorios era incorrecto. Los distintivos privados de OFB se añaden a esos grupos de tamaño conservados, sin necesitar los hijos opcionales. Las implementaciones de colecciones, proxy y filtro permanecen idénticas.

No se reprodujo la sesión francesa con las colecciones vacías y no hay log disponible del amigo. No se modifica su paquete, ni se reescriben colecciones del usuario, ni se entrega un parche especulativo que anule la optimización. Ese problema sigue pendiente de reproducción en la instalación afectada.

## Verificación y límites

Compilación con referencias reales de TS3, 59 suites generales y verificador específico de compatibilidad. El verificador ejecuta los helpers reales y los métodos reales de posición/máscara del HUD en cinco escalas, con viewport/padre/notificaciones simulados; tres mutaciones erróneas deben fallar. Ejecuta las restricciones reales con definiciones nativas en un assembly de prueba separado y demuestra que la guarda anterior falla el caso de rechazo interno. Comprueba el XML real del paquete de Catalogue Fix, la ausencia de colisión de TGI, y que los seis layouts cambian únicamente sus referencias TextFont.

La compilación y las pruebas locales no certifican el render francés/portugués, la generación y carga real de Tiny UI Fix ni el fallo de colecciones del amigo. Esos resultados requieren comprobación dentro de TS3. No se modifican partidas.
