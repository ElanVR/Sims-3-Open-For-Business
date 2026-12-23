# Correcciones de talleres y Servo — 0.35.5

Candidata basada en el paquete completo 0.35.4, sin cambios a las escenas corporales de las mesas ni a la floristería confirmada por el usuario. La entrega sustituye un solo `.package` en Packages.

## Evidencia de la sesión

La copia conservada del último OFBDebug contiene cuatro excepciones `Craft material slot unavailable` y seis `Attempting to yield in a non-yielding context!` desde `WorkbenchAnimation.Stop` llamado en el finally de la interacción. El material crudo y el trabajado de juguetería intentaban ocupar simultáneamente la misma ranura. La enumeración de nodos CRES también había asociado los aliases de la superficie robótica a los slots originales 1/0, en orden inverso.

Las definiciones OBJD de los 21 productos fabricados admitían inventario mediante ItemComponent pero no tenían LiveDraggingEnabled. Esto impedía extraerlos con el ratón en modo Vivir.

## Cambios

- Juguetería: materiales en aliases 10 y 11 distintos, ambos siguiendo el auténtico slot_containment; salida terminada en ContainmentSlot_0 sobre ese mismo anclaje, sin ocupar efectos o palancas.
- Robótica: salida y material trabajado sobre slot_robotcraftingstation_0; material crudo sobre slot_robotcraftingstation_1. Se corrigen conjuntamente RIG y RSLT.
- Cierre de fabricación: Stop y sus esperas ocurren en el cuerpo normal de Run. Finally solo libera el controlador y sus accesorios. Una preparación fallida no solicita estados de un grafo al que nunca entró.
- Los 21 productos fabricados habilitan el flag nativo de arrastre. Se conservan las restricciones mientras se fabrica, juega o trabaja un robot.
- Servo: corrección anatómica de los pies en los seis GEOM corporales de todos los LOD; la conversión anterior dirigía el dedo del pie verticalmente hacia la pantorrilla nativa. Se conservan topología, asignaciones de huesos y geometría fuera de los pies.
- Los doce GEOM de Servo recuperan reflexión metálica 0.091 y potencia especular 2 del TXMT original. Las cuatro texturas originales son opacas como exige su TXMT: solo se cambian los ocho bytes alfa de cada bloque BC3, conservando exactamente el RGB y todos sus mipmaps.
- Revisión de apariencia 3: renueva una vez los atuendos de los Servo existentes y sus retratos, conservando identidad, necesidades y atuendos Special de retirada. No se usa un oculto SimBot.

## Comprobación y límites

`tools/verify_workshop_repairs_0355.py` lee los recursos serializados, contrasta las seis ranuras con los padres animados reales, comprueba el arrastre de los 21 productos y compara la dirección anatómica de los pies con el esqueleto nativo. Ejecuta los controladores de producción con fronteras nativas simuladas e inspecciona el IL real del finally. Rechaza las versiones anteriores de la ranura compartida, el Stop antes de Enter y la espera en finally.

El paquete reemplaza 43 recursos y la DLL; los otros 6943 recursos permanecen idénticos a 0.35.4, incluidos los 36 clips corporales corregidos, los modelos de muebles y la floristería. No hay texto nuevo que requiera nuevas entradas STBL.

La proyección de un clip idle nativo sobre la geometría sirve como contraste adicional, pero no reproduce el render, los shaders ni toda la mezcla de posturas del motor. La apariencia completa de Servo, el contacto del cubo, la fabricación en juguetería y el arrastre deben comprobarse en TS3. No se declara igualdad visual confirmada por las pruebas de recursos o dobles.

Etapa: `D:/TS3_Modding_Build/OFB/workshop_repairs_0_35_5/`.
