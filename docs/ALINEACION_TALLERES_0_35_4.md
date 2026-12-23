# Alineación de las mesas de trabajo · 0.35.4

El usuario observa al Sim desplazado hacia la izquierda al colocar el material
en la mesa de robótica y al abrir la puerta de la mesa de floristería.

La exportación de los tres talleres centra el mueble restando el centro
original `(0.5, 0, 0)` y convierte sus ranuras de ruta al mismo marco. Los
clips corporales reconstruyeron la escena original completa, pero omitieron
restar ese centro antes de volver a la ranura del actor. El resultado era
un desplazamiento de medio metro hacia la izquierda en el marco del mueble.

La corrección resta ese vector en las curvas de traslación de la raíz de los
36 clips del Sim, incluidas entrada, suministro, niveles de fabricación y
salidas de las tres mesas. No cambia ranuras, geometría, orientación del Sim,
rotaciones, otros huesos, eventos, fotogramas, herramientas ni animaciones de
los muebles. Se utiliza una etapa nueva y se conserva intacta la 0.35.3.

La verificación lee los clips serializados y las RSLT reales del paquete.
Compara cada raíz con el ANIM original situado en el marco CRES del taller;
comprueba 3.256 fotogramas y rechaza los 36 clips anteriores por su error de
medio metro. El máximo error horizontal restante es 0,00224 m, dentro de la
precisión del códec. Todos los bytes ajenos a la codificación de traslación
de la raíz permanecen idénticos.

El paquete completo reemplaza esos 36 CLIP y la DLL con el aviso de versión.
Los otros 6.950 recursos permanecen idénticos a la 0.35.3, incluidos los
recursos CAS corregidos de Servo. No hay nuevos textos visibles que traducir.

La comprobación es geométrica y binaria. La alineación dibujada, los contactos
y las transiciones necesitan confirmación visual dentro de TS3.

Fuentes, manifiesto y evidencia de cada fase:
`D:/TS3_Modding_Build/OFB/workbench_alignment_0_35_4/`.
