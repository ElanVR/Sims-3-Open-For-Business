# Abren Negocios TS3 — candidata 0.19.2

Correcciones de contacto del perchero, ropa de prueba autónoma, bolsa y reservas. Compilada contra las bibliotecas reales de TS3. Las comprobaciones locales usan sustitutos explícitos del motor; la validación de imagen, ruta y animación dentro del juego corresponde a la prueba del usuario.

## 1. El Sim y la prenda quedaban a lados contrarios

Los CLIP originales de comparar ropa mueven la prenda hacia el lado sur del perchero. El código dirigía al adulto al slot norte 0 y al niño al norte 2. En la fuente original, la distancia entre los orígenes de agarre y de la prenda era aproximadamente 1,04 m usando ese acceso; con el slot sur se conserva la separación original de aproximadamente 0,08–0,09 m entre esos dos puntos distintos. Esto identifica el lado de contacto, no mide la precisión de la mano renderizada por TS3.

Ahora la ruta utiliza el acceso sur correspondiente a las animaciones: slot 1 adulto y slot 3 niño, orientados hacia el centro. Se contrastaron los cuatro rigs de perchero incluidos en el paquete instalado. Los meshes, rigs y animaciones conservan sus recursos aprobados. El lado de acceso necesita espacio libre; una ruta bloqueada termina con el fallo nativo y libera la reserva.

## 2. Ropa distinta al salir a mirar el espejo

La fuente TS2 incluye `7FE10572:2041` y `7F48AF7A:2018`, «Try On - Skip Actual Clothes Change?»: omiten el editor/cambio real cuando la interacción es autónoma o el Sim es un Servo. El port trasladaba esa omisión literalmente y por eso los clientes autónomos salían siempre con su atuendo inicial.

Para ofrecer la prueba visual solicitada en TS3, la rama autónoma ahora elige otra prenda compatible del catálogo y genera un conjunto temporal. Primero busca otra malla; si solo hay una, busca otro diseño. Puede combinar parte superior e inferior. Filtra edad/sexo/especie y aborta si no hay una alternativa válida. No abre CAS ni pide al jugador que elija ropa para un NPC.

El conjunto usa la entrada Special temporal existente: se muestra al salir y delante del espejo, y se restaura al regresar al probador. No compra prendas, no concede licencias ni reduce existencias. La selección manual mantiene el diálogo del jugador. Esta presentación automática distinta es una adaptación solicitada para TS3 respecto a la rama autónoma original; no se atribuye al BHAV una elección que no realiza.

La selección resuelve un diseño y construye un conjunto; no reconstruye todo el catálogo. La búsqueda de otro color está limitada a doce diseños cuando todas las entradas comparten la malla actual.

## 3. Continuar comprando con una cesta existente

`ShoppingBagPosture` solo reconocía las acciones generales de tienda y caja. Al llegar una acción de ropa, TS3 insertaba su transición nativa de dejar el objeto en el suelo **antes de ejecutar el código del perchero**. Ahora reconoce mirar, comprar y probarse ropa, también durante la comprobación de la siguiente interacción en la cola.

La bolsa se conserva durante el trayecto. Cuando la animación de prendas necesita la mano derecha, se retira su representación visual mediante el flujo existente; las mercancías, precios y destinatarios permanecen en la misma cesta. Después se vuelve a mostrar la bolsa con esa cesta. Una recuperación diferida de una interacción anterior no puede insertar otra bolsa mientras está en curso una escena de ropa.

En las fuentes TS2 se distinguen la representación visual «Bag - Create/Remove» de los tokens de ShoppingInventory y la acción «Throw Bag Down». Continuar comprando conserva el contenido de la cesta; este cambio evita que el planificador TS3 lo represente como dejar una bolsa en el suelo entre percheros.

## 4. Percheros ocupados

La lógica original `7FE10572:200C` comprueba «In Use?» antes de la entrada de mirar ropa. La selección del mejor probador `2020` también descarta objetos ocupados.

El port adquiría el perchero después de llegar y la acción de probarse ropa no lo compartía con las reservas de mirar/comprar. Ahora mirar, comprar, recoger para probarse, devolver y reponer usan una reserva común en la lista nativa de usuarios, tomada antes de cualquier ruta o selector que pueda suspenderse. La entrada/salida estándar no duplica esa reserva; cada ámbito libera únicamente su propia entrada, incluidas cancelaciones y rutas fallidas.

Al iniciar una prueba desde el probador, o si el perchero seleccionado se ocupó desde que se encoló la acción, se busca otro libre. Se libera al recoger las prendas para permitir que otros compren mientras el Sim está en el probador. Para devolver se prefiere el original o un alternativo libre. Si todos están ocupados, termina la devolución lógica de las prendas temporales y limpia el prop: no invade la animación de otro Sim ni queda esperando indefinidamente. La prueba no consume stock.

## Pruebas y empaquetado

Se conserva la base instalada 0.19.1. El paquete cambia únicamente el script; todos los recursos previos de modelos, rigs, CLIP, JAZZ y UI deben leerse idénticos al original en la comprobación independiente del empaquetado.

Las suites comprueban la reserva antes de una ruta simulada, dos actores en competencia, devolución con perchero ocupado y con todos ocupados, vistas temporales manuales/autónomas, cancelación, conservación de cesta, recuperación tardía de bolsa, selección compatible y carga acotada de diseños. Incluyen las regresiones de caja, restaurante, compra y UI existentes. No son una ejecución de TS3.

## Prueba dentro de TS3

Tras instalar, reinicia el juego y comprueba la notificación **0.19.2**. En una copia de la partida:

1. Deja espacio en el acceso del perchero y observa a un adulto y a un niño mirar/comparar ropa. La prenda móvil debe salir hacia el mismo lado del usuario.
2. Observa a un cliente autónomo probarse ropa y salir al espejo con otro conjunto; al terminar debe recuperar su atuendo inicial, sin bajar existencias.
3. Deja que compre en dos percheros antes de pagar. La bolsa debe acompañar los trayectos y la cesta conservar ambas compras, sin dejar una pila en el suelo.
4. Ocupa el perchero más cercano y ordena una prueba desde un probador. Debe usar otro libre o cancelar limpiamente si no existe ninguno. Ocupa el original mientras el cliente mira el espejo y verifica el regreso y la liberación del probador.
5. Cancela una prueba y repítela con otro Sim; verifica manos, ropa, visibilidad, reservas y pago posterior.

Diagnóstico: **Ctrl + Mayús + C**, `ofbcloth dump`, Enter, cerrar la consola y dejar correr el juego. Las trazas identifican reserva de perchero, slot de contacto, elección temporal y retorno con objetos ocupados. Usa `Recoger_diagnostico.cmd` de esta distribución y adjunta el ZIP si queda algún desfase o una interacción se cancela.

Los tres paneles de ropa de la 0.19.1 se conservan. Su vista previa sigue usando miniaturas nativas TS3; el maniquí 3D giratorio continúa pendiente.
