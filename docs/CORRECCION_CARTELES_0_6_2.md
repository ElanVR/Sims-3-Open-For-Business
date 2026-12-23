# Carteles invisibles — revisión 0.6.2

## Informe del jugador

Después de actualizar a 0.6.1, al tomar un producto desaparece la mercancía pero no se ve el cartel de Agotado. Los registros recientes disponibles no contienen un error de creación de estos objetos. Esto no demuestra que se hayan creado: la versión anterior tampoco registraba los casos de éxito.

## Ajuste de las mallas

0.6.1 sustituyó la unión original de las mallas por una paleta de un solo hueso `b__ROOT__`. Ese hueso sí existe en el RIG nativo; no se puede afirmar que la desaparición se deba a un hueso inexistente. Sin embargo, esa sustitución no conserva la unión de dibujo del objeto original.

0.6.2 conserva exactamente las referencias a huesos y el SKIN del subconjunto visible nativo, por nivel de detalle. La malla cercana utiliza la paleta original `transformBone`, `b__ROOT__` y el SKIN completo del recurso fuente; el nivel medio utiliza `transformBone` y su SKIN original. Los vértices del cartel se asignan rígidamente al primer hueso de la paleta, que es `transformBone` en ambos niveles.

Los cinco objetos mantienen sus identificadores. La textura, los triángulos originales de TS2, el formato de vértices, las UV y la posición de reposición no cambian en esta revisión. La corrección se aplica también a los carteles ya guardados al reiniciar TS3 con el paquete nuevo.

## Diagnóstico dentro del juego

Al crear un cartel se escribe un registro `OpenForBusinessTrace` con variante, identificador, estado `inWorld`, posición y nombre del producto. Solo se escribe al crear el objeto, no en cada actualización. Si falla la fábrica o la colocación, el registro indica cuál falló. La selección fallida conserva la compensación del producto; no se elimina silenciosamente la mercancía.

Esto permite diferenciar un cartel creado pero invisible de un fallo al generar o colocar el objeto.

## Comprobaciones y límites

La verificación relee los buffers del paquete, contrasta los SKIN byte a byte y las paletas con los recursos nativos de TS3, y comprueba los huesos contra el RIG que resuelve la instalación. Se mantienen las verificaciones de geometría, UV, índices y flujo comercial.

Estas pruebas no ejecutan el renderizador. La causa visual sigue pendiente de confirmar con la prueba del jugador; esta versión corrige la desviación de la unión nativa y añade los datos necesarios para continuar si persiste.

Referencias técnicas: [estructura MLOD](https://modthesims.info/wiki.php?title=Sims_3:0x01D10F34) y [estructura RIG](https://modthesims.info/wiki.php?title=Sims_3:0x8EAF13DE), contrastadas con los archivos locales.

## Prueba

1. Reinicia TS3 y confirma que la notificación de Abren Negocios dice **0.6.2**.
2. Deja que un cliente tome un producto colocado en el suelo. El cartel debe aparecer antes del pago.
3. Acerca y aleja la cámara para comprobar ambos niveles de detalle. Comprueba también un artículo de encimera.
4. Si no aparece, los nuevos registros permiten revisar creación y posición sin controlar tu pantalla. No hace falta comprar carteles nuevos.
