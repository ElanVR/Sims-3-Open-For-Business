# Restaurante 0.12.9 candidata — carta y accesorios originales

## Cambios

Se revisaron los ANIM originales a2o-podium-browse-menu-general begin/loop/end, sus cadenas IK y accessoryMenu, además de los eventos 7FDFFE55:2034/2035 de tomar pedidos de EP9 y los OBJDs de EP3. La carta ya usaba su propia malla original; los brazos se deformaban porque se ignoraba el campo de referencia de las manos. Tomar pedidos sí reutilizaba el portapapeles de reposición.

- El exportador exclusivo de restaurante interpreta las metas de manos y los vectores de codo relativos a spine2 animado, usando los campos type=1/BoneCrc/TwistBoneCrc de estos recursos. Corrige la posición y la orientación antes de resolver el esqueleto TS3; no toca el exportador aprobado de la tienda. Esta interpretación se contrastó geométricamente con los datos originales, no ejecutando el motor TS2.
- Reconstruye los seis clips de lectura de adultos/niños, conserva eventos originales y los estados Begin/Read/End/Exit. Para niños, la versión adulta se adapta alrededor de cada hombro y al alcance del brazo: no hay una fuente infantil independiente en este conjunto. La malla de carta sigue siendo el modelo original compartido.
- Se importa la libreta ORIGINAL accessoryRestaurantCheck (GUID TS2 6F75034B), incluyendo malla, rig, skin y textura. Tiene una identidad exclusiva ElanvrOFBPropRestaurantNotepad. Ya no se crea el portapapeles de re-stock al tomar pedidos.
- El evento original crea también accessoryPen (GUID 6DC13E11). TS2 comparte este accesorio entre varias acciones. Se conserva su geometría/textura original validada y se le da una instancia exclusiva ElanvrOFBPropRestaurantPen para el restaurante, con sus pistas originales lowScale/upScale.
- Los props se enlazan antes de iniciar el JAZZ y comparten el reloj del cuerpo. Los eventos originales controlan cuándo se muestran/ocultan; el driver se detiene antes de separarlos y destruirlos.

## Verificación

50 suites locales PASS, incluida una auditoría nueva con 3.302 comprobaciones de los archivos exportados: curvas comprimidas, metas de manos y orientación de muñecas, geometría/skin, UV y productos NGMP/OBJK. Error máximo de manos de adultos frente a las metas originales: 0,62 mm; ángulo máximo de muñeca 0,107°. La adaptación infantil conserva el alcance sin estirar, con recorte de hasta 8,54 mm en comienzo/final. La lectura infantil central queda dentro de 0,56 mm. Esto es medición geométrica fuera del juego, no certificación de animación nativa.

El paquete preserva el servicio y la limpieza de 0.12.8. Sólo se permiten cambios en script/clips de carta/pedidos y 15 recursos nuevos de los accesorios del camarero. Los recursos y fuentes del pago/bolsa/reposición aprobados permanecen intactos. Continúan pendientes las caras/sonido originales y la comparación del mezclado del motor con cuerpos CAS variados.

Se consultaron la [documentación del formato ANIM](https://modthesims.info/wiki.php?title=ANIM) y el [lector primario OpenTS2](https://github.com/LazyDuchess/OpenTS2/blob/master/Assets/Scripts/OpenTS2/Files/Formats/DBPF/Scenegraph/Block/AnimResourceConstBlock.cs) para contrastar estructura/campos. La semántica de la referencia del torso se infiere de los recursos instalados y se comprueba en la reconstrucción; esas referencias públicas no ejecutan el motor TS2.

## Instalación y prueba

Reiniciar TS3 tras sustituir el paquete. No hace falta vender ni recolocar podio, cocina, mesas o caja. Los accesorios se crean de nuevo al empezar las interacciones.

Con un cliente nuevo, observar Presentarse en la recepción → Revisar la carta: manos sosteniendo la carta delante del torso, sin brazos cruzados ni deformados. Luego observar al camarero Tomar pedidos: debe usar la libreta del restaurante y bolígrafo, no el portapapeles de re-stock. Confirmar que las fases terminan y el cliente sigue hacia su mesa/comida normalmente.

No hace falta introducir comandos para activar las trazas. Si falla, esperar cuatro minutos Sim para heartbeat; `ofbdine dump` es opcional. Recoger con el script NUEVO de esta release para generar ZIP en `D:\TS3_Modding_Diagnostics\restaurant_0_12_9`. **Candidata no ejecutada en TS3: el usuario hace la prueba visual y de flujo.**
