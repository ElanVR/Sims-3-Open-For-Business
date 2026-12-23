# Servo: piel y mapas normales — 0.35.6

El usuario rechazó el aspecto nativo de la 0.35.5: la iluminación y los brazos/manos seguían mal. Después precisó que los clips de TS2 porteados se veían bien, mientras que caminar y actuar con movimientos nativos de TS3 mostraba el problema. La proyección de un único idle usada previamente no certificaba esa compatibilidad.

## Recursos corregidos

El exportador original construía BONE a partir de los 257 nodos del rig de animación auRig, incluidos controles y nodos auxiliares. La candidata usa el BONE real del LOD alto humano amTopNude, con sus 121 nombres, orden y matrices nativos copiados byte por byte a la clave privada de Servo. Su recurso original es 00AE6C67:00658921:000000002B20D557, SHA256 080544482c60df7175b641c4404bc9b3baec38737c538153c8f47a241281526d. Los doce GEOM se vinculan contra esos marcos humanos y todos sus huesos ponderados existen en ese controlador. Esto corrige la discrepancia de esquema identificada; su efecto exacto sobre la deformación del motor requiere prueba nativa.

El mapa normal anterior era verde RGBA(0,128,0,128). El formato CAS de TS3 replica el canal verde del normal convencional en R/G/B y almacena el rojo en alfa; el neutro debe ser aproximadamente RGBA(128,128,128,128). La captura de mapas nativos del juego y la [guía original de Elexis](https://modthesims.info/wiki.php?title=Tutorials%3ACreating_Bumpmaps_%28Normal_Maps%29_for_TS3_-_Main) confirman ese contrato. Se sustituye únicamente el mapa normal privado de Servo, conservando el color original y los parámetros metálicos de la 0.35.5.

No se cambia la identidad a SimBot ni se alteran los clips ya porteados. La revisión de apariencia 4 reconstruye una sola vez los atuendos/retratos de los Servo existentes para aplicar los recursos nuevos.

## Verificación

`tools/verify_servo_skinning_0356.py` lee los GEOM y el BONE serializados, comprueba todos los pesos, referencias y marcos humanos, y rechaza el controlador de 257 nodos y el mapa normal anteriores. El gate de apariencia ejecuta la recuperación, cancelación y reversión reales con fronteras CAS simuladas. La compilación se hace contra las referencias reales del juego.

Se reemplazan 18 recursos privados de Servo y la DLL. Los otros 6968 recursos son idénticos a 0.35.5: mesas, ranuras, arrastre, traducciones, clips y demás objetos permanecen conservados. No hay nuevas cadenas de interfaz.

Estos controles no ejecutan el render ni la mezcla de deformación del juego. La instalación requiere TS3 cerrado y el usuario debe comprobar Servo en reposo, caminando y en una acción nativa. Los originales porteados también deben conservar su aspecto correcto.

Etapa: D:/TS3_Modding_Build/OFB/servo_skinning_0_35_6/.

Al instalar con el juego cerrado, se renuevan únicamente las cachés regenerables CASPartCache, compositorCache, scriptCache y simCompositorCache para evitar una apariencia anterior. No se modifica ningún archivo de Saves.
