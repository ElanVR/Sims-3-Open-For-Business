# Bolsa y reinicios de clientes — 0.9.5

9 de octubre de 2026. Corrección de la integración 0.9.4.

## Reinicios encontrados en los registros

Dos archivos de NRaas ErrorTrap muestran `NullReferenceException` en
`Posture.FindTransitionInteraction → ShoppingBagPosture.GetTransition`.
Ocurrieron con Fiona McIrish (`Sim.CustomIdle`) y Homero Lápida
(`Sim.FollowParent`). Son reinicios de Sims compatibles con las desapariciones
reportadas; los registros no sitúan ambos fallos dentro de la interacción de pago.

La postura personalizada acepta transiciones con precondiciones nulas, pero
el selector genérico nativo accede a `PosturePreconditions.Sets` sin comprobarlas.
Ahora las acciones sin precondiciones o destino reciben directamente la
transición nativa de dejar el objeto. Las acciones comerciales conservan la
bolsa; las transiciones ordinarias válidas conservan el selector nativo.
La selección de transición no destruye la bolsa ni liquida la cesta.

La prueba utiliza el método de producción y un doble del selector nativo que
lanza la misma excepción con argumentos nulos. Incluye inactividad, seguimiento
del padre, destino nulo y una transición válida.

## Brazo y posición de la bolsa

La 0.9.4 exportó las rotaciones del brazo y los dedos, pero omitió la tabla
de objetivos IK de TS3 y sus controladores. Una animación superpuesta podía
volver a controlar el brazo. Se recuperan la tabla nativa de CarryTrash,
`R_slotOffset`, `R_slotInfo`, los diez `R_Info` y el polo del codo. La máscara
contiene el brazo derecho y esos controladores; la prioridad nativa de llevar
se conserva. La posición de los dedos convertida desde TS2 se mantiene.

Hay dos CLIP privados: adulto y niño, cada uno convertido desde su animación
original y su esqueleto correspondiente. El grafo resuelve la edad usando los
identificadores normales de TS3. Recoger, dejar y salir conservan sus estados
nativos.

También se incorporan los desplazamientos de mano y muslo encontrados en BOND
normales de la ropa instalada. El objetivo de la mano se calcula respecto al
muslo desplazado y la geometría se expresa respecto a la ranura real de la mano.
No se aplica un giro arbitrario de 90 grados. El modelo Pile conserva su malla.
La calibración usa datos normales de referencia: los cuerpos, prendas y
modificadores individuales pueden producir variaciones que requieren prueba.

Fuentes: recursos originales locales ANIM/CRES, RIG/CLIP/TkMk/Jazz y BOND;
lector [s3py](https://github.com/garthand/s3py);
[documentación del formato CLIP](https://modthesims.info/wiki.php?title=Sims_3%3A0x6B20C4F3);
[investigación de la autora de animaciones sobre controles IK](https://modthesims.info/showthread.php?t=637608);
[tutorial de la misma autora sobre ranuras y desplazamientos BOND](https://modthesims.info/t/showthread.php?t=668206).

## Verificación y límites

- Compilación con los ensamblados originales de TS3 y las 27 suites externas aprobadas.
- Lectura independiente de las curvas y tablas IK, contrastada con CLIP nativos de adulto, niño y objeto.
- Comparación binaria del grafo: solo cambian nombre privado, CLIP del estado de llevar y máscara.
- Comprobaciones de mezcla por restricciones fuera del juego para adulto y niño: caminar/girar e inclinación del torso. Los objetivos alcanzables no estiran el brazo; una inclinación extrema limita el alcance.
- Malla completa frente a la reconstrucción original: diferencia de 0,386 mm en la referencia adulta. Error del objetivo IK comprimido: 0,0254 mm.
- Relectura del paquete final, nombres por edad, recursos privados y DLL comprobada.

Estas comprobaciones no ejecutan el motor de animación de TS3. La apariencia
y mezcla reales todavía necesitan la prueba manual del usuario.

## Prueba breve

Con la nueva versión cargada, observa un adulto y un niño al caminar,
esperar y pagar: bolsa vertical, mano en el asa y brazo abajo mientras la
otra mano o la cabeza se animan. Al terminar el pago debe desaparecer la bolsa
y liberarse la postura. Comprueba también un cliente niño que sigue a su padre.
Si vuelve a desaparecer algún Sim, conserva el nuevo ScriptError y la hora:
permitirá distinguir la excepción corregida de una causa diferente.
