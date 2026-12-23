# Corrección de las mallas de Agotado — 0.6.1

## Problema observado

Las capturas dentro de TS3 mostraron placas parcialmente negras, triángulos atravesando el poste y discontinuidades en la base. La verificación de 0.6.0 había comprobado las coordenadas originales con el mismo lector utilizado para escribirlas; no garantizaba que el juego interpretara correctamente los atributos y las cabeceras de los buffers.

## Errores encontrados y cambios

- Los buffers IBUF creados desde cero tenían versión **0**. Se sustituyeron por la estructura nativa **2**, con índices diferenciales de 16 bits.
- Se tomaba como plantilla el primer subconjunto del modelo nativo, que era una sombra proyectada. Ahora se utiliza su subconjunto de geometría visible.
- La declaración de vértices se había reducido a posición, normal y UV flotantes, sin skin ni tangentes. Ahora conserva la declaración nativa de 28 bytes: posición Short4, normal empaquetada, UV Short2, índices y pesos de huesos y tangente.
- Se creó un SKIN privado con el hueso raíz de TS3 y matriz inversa identidad, en ambos niveles de detalle. Todos los vértices están asignados rígidamente a ese hueso, con peso completo. No se reutiliza una paleta de huesos que carezca del raíz.
- Los metadatos VBSI se reconstruyen con el número real de vértices de cada subconjunto.
- Los materiales originales de TS2 usan la misma textura tanto en la placa como en el metal. La conversión anterior omitía la textura del metal. Ambos subconjuntos utilizan ahora Phong con los tipos y parámetros nativos de TS3, incluido Diffuse de cuatro componentes.
- Se conserva el atlas DDS original sin modificar sus píxeles. Las coordenadas UV con repetición, presentes en la variante de encimera, utilizan una escala de empaquetado que evita desbordar el rango Short2.

Se conservan las cinco variantes, sus identificadores y el funcionamiento de venta/reposición de 0.6.0. Los carteles existentes pueden cargar los modelos corregidos al reiniciar, sin comprar otros ni modificar su posición.

## Verificación

La prueba lee directamente los chunks del paquete y decodifica por separado los índices diferenciales, las posiciones y su divisor, las normales, las UV y los pesos. Comprueba el hueso raíz y su matriz, la declaración de vértices y el material de cada subconjunto. Contrasta los triángulos con los GMDC originales, tolerando únicamente la cuantización del formato nativo. También verifica las referencias conservadas del juego y los recursos del paquete.

Las pruebas del flujo comercial continúan pasando. Estos controles no ejecutan el renderizador de TS3: la confirmación visual final requiere otra captura dentro del juego. Las sombras dinámicas propias de TS3 siguen pendientes.

## Prueba breve

1. Reinicia TS3 con 0.6.1 y abre tu partida de prueba.
2. Examina un cartel de suelo existente desde ambos lados. La placa debe estar completa y el poste debe ser delgado, sin triángulos que lo unan a la base.
3. Acerca y aleja la cámara para comprobar los dos niveles de detalle.
4. Comprueba una venta y una reposición, incluyendo una mercancía de encimera o estante.

Referencia técnica consultada: [parámetros de shaders de TS3](https://modthesims.info/wiki.php?title=Sims_3:Shaders), contrastados con los recursos nativos de tu instalación. El diagnóstico de los buffers procede de los archivos locales, no de una confirmación de renderizado en esa referencia.
