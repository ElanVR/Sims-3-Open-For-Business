# Frente nativo de probadores y percheros — 0.26.7

## Causa

La conversión de los diez muebles de ropa aún usaba el marco antiguo: el eje +Y de TS2 se convertía a −Z de TS3. El frigorífico y la registradora corregidos usan `COORDINATES`, que lo convierte a +Z. La diferencia es una vuelta de 180° alrededor del eje vertical.

El arreglo histórico del probador corregía sus alias de ruta y forzaba al Sim a mirar hacia el interior, manteniendo el mueble con el frente antiguo. En los percheros, el acceso sur estaba en el lado correcto de la prenda, pero su dirección nativa apuntaba hacia fuera. El código giraba al Sim después de completar la ruta, provocando el salto que describe el usuario.

## Corrección conjunta

- Los dos probadores y las cuatro variantes de perchero, llenas y vacías, usan el mismo marco del frigorífico y la registradora.
- Se convierten juntos posiciones, normales, tangentes, límites, esqueleto, matrices inversas de skin, controles de morph, huellas físicas y puntos de interacción.
- Las cortinas y prendas móviles siguen a sus muebles. Se conserva el cuerpo de los Sims y los clips de las prendas transportadas; no se añade otro giro a sus raíces.
- Los alias de llegada se calculan desde la posición y dirección originales de TS2. La ruta nativa llega mirando a la ropa o hacia dentro del probador, sin girar al Sim después de llegar.
- Los exportadores usan el nuevo marco solo para los muebles de ropa. Bolsas, prendas en la mano, banquito infantil y los otros exportadores conservan sus marcos propios.

El acceso elegido del perchero sigue siendo el sur, que es donde las animaciones originales sacan la prenda. El lado de contacto no se sustituye por el norte. Los dos lados del perchero conservan sus puntos originales en el nuevo marco.

## Recursos conservados

Se mantienen las claves TGI y las clases. Los materiales, atlas, texturas, presets, swatches, máscaras, layouts, JAZZ y clips de los Sims se comparan con la 0.26.6. El controlador 3D y la separación de «Planificar atuendo» y «Cambiarse de ropa» permanecen intactos.

Los recursos nuevos se generan en `D:/TS3_Modding_Build/OFB/booth_orientation_0_26_7`. Las carpetas por objeto contienen su revisión 0.26.7; los snapshots anteriores permanecen conservados. No se deben ejecutar sobre esta revisión los reparadores históricos que añadían un giro a los alias del probador.

## Verificación y límite

La lectura nativa comprueba geometría, materiales, skin, colisiones, límites y alias. Se contrastan todas las muestras de los clips de cortinas/prendas, sus tiempos y eventos. Se ejercitan las fábricas en carpetas aisladas, las rutas de las cuatro variantes con adultos y niños y las 59 suites generales. También se contrasta la entrada de toldos histórica y actual, como exige el proyecto.

Estas comprobaciones no son una ejecución gráfica de TS3. El usuario valida el resultado en su partida. El cambio del frente real puede exigir girar 180° un mueble que ya se hubiera colocado mirando según su antigua orientación. No se reorientan automáticamente los objetos de la partida.
