# Bolsa que se gira después de aparecer — 0.9.6

9 de octubre de 2026.

## Causa localizada

El usuario confirmó que la bolsa aparece bien y se gira un segundo después.
El grafo privado todavía reproducía el CLIP de objeto nativo
`a2o_trashPile_carry_trashbag` en dos nodos del estado de llevar.
Ese CLIP anima `transformBone`: su primera clave tiene cuaternión
`(0.7926011, 0, 0, 0.6096932)` y una pequeña traslación. El giro es de
aproximadamente 104,86 grados. El modelo de la bolsa usa ese mismo hueso para
renderizarse, por lo que la animación altera el anclaje inicialmente correcto.

La comprobación anterior comparó la pose del Sim y la geometría estática,
pero no aplicó esa pista al modelo. Esto explica por qué no detectó el fallo.

## Cambio aplicado

Los dos nodos de llevar el objeto apuntan ahora a un CLIP privado que anima
explícitamente los cuatro huesos reales del modelo en su transformación de
referencia. Hay versión adulta e infantil con la resolución normal por edad
y se conserva el nombre de actor `trashbag` requerido por el grafo.

Se mantienen los CLIP del brazo, la máscara, los controles IK y la geometría
calibrada de 0.9.5. La nueva corrección impide que la animación del objeto
añada su propia rotación al anclaje. Los estados de recoger y dejar siguen
siendo nativos; el aspecto de esos movimientos transitorios requiere prueba.

## Verificación

La prueba de regresión reproduce el giro leyendo la pista nativa mediante el
lector independiente. Después comprueba todas las claves de posición y giro
de cada hueso del objeto privado y ambos nodos del grafo. Los demás cambios
del grafo siguen limitados a los identificadores privados del estado de llevar.
Se verifica también que adulto y niño se incluyan en el paquete con nombres
y claves de edad correctos.

La compilación y las comprobaciones externas no ejecutan TS3. Falta confirmar
manualmente que la bolsa conserve su orientación después de aparecer, al
caminar y durante el pago, tanto con adultos como con niños.
