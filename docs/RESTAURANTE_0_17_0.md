# Restaurante 0.17.0 — candidata para pruebas

Esta versión amplía el servicio de restaurante con escenas y accesorios originales de TS2. Compila contra las bibliotecas reales de TS3 y tiene pruebas locales de reglas, transacciones y recursos. **Todavía no se ha ejecutado esta candidata en TS3 y no se declara un port 1:1 terminado.**

## Cambios incluidos

- El chef prepara una bandeja para la mesa con las tres variantes de cocina originales. Bandeja, campana, cuchara y condimento tienen malla, textura, rig y movimiento originales convertidos.
- El camarero recoge esa bandeja y sirve al grupo. Los platos reales se colocan en las ranuras reservadas al llegar el evento original de servicio. Nadie inicia la comida antes de que esté servida la ronda completa.
- Bienvenida del recepcionista, lectura de carta sentado y bebida de agua con accesorios propios. Se conserva el flujo de recepción, acompañamiento y regreso al podio.
- Propinas mediante una escena sincronizada de cliente y camarero, con transferencia real y única al hogar del empleado.
- Caída de bandeja con reacción simultánea y consecuencias una sola vez. No se cobra comida que no llegó a servirse.
- Huida sin pagar y captura con la escena original de reprimenda y su multa. No se confunde abandonar el solar con pagar.
- Se puede pedir otra ronda antes de pagar. El camarero retira los platos anteriores; la cuenta conserva el importe de todas las rondas pendientes y respeta platos gratuitos y pagos ya hechos.
- Eventos nativos de comida en restaurante y en grupo, publicados después del consumo real. Práctica del camarero según la tabla original, adaptada a Atletismo de TS3.
- Recuperación de referencias tras guardar/cargar: una animación cancelada no crea comida nueva ni repite un cobro. Los accesorios temporales se registran para retirar huérfanos al recuperar la visita.

Las visitas que ya estaban guardadas mantienen su servicio anterior hasta terminar. **Prueba con clientes que lleguen después de instalar la versión.** Los modelos de cocina/podio ya colocados pueden seguir usándose.

## Prueba dentro del juego

Usa una copia de tu partida de prueba. Abre el restaurante con recepcionista, chef y camarero distintos. Conserva espacio para acceder al podio, a la cocina y a las sillas.

1. Abre la consola con **Ctrl + Mayús + C**.
2. Escribe `ofbdine start 3` y pulsa Enter. Cierra la consola y deja correr el juego. Este comando observa tres visitas; **no crea clientes, no fuerza el servicio y no modifica sus resultados**.
3. Comprueba recepción, mesa, toma de orden, bandeja del chef, recogida del camarero, entrega, comida, cuenta y limpieza. Prueba también un grupo de dos o más comensales.
4. Con un cliente controlable, después de comer pide otro plato antes de pagar. La cuenta debe sumar ambas rondas; el camarero debe retirar los platos anteriores.
5. Comprueba una mesa con taburetes y un niño si el restaurante los admite. La propina y la caída dependen de las condiciones/probabilidades originales y pueden no aparecer en tres visitas.
6. Para el estado, usa `ofbdine status`. Si algo se atasca, usa `ofbdine dump` y ejecuta **Recoger_diagnostico.cmd**, incluido en esta carpeta. El ZIP se guardará en `D:\TS3_Modding_Diagnostics\restaurant_0_17_0`.
7. `ofbdine stop` termina la observación. `ofbdine help` muestra los comandos. Los comandos sólo publican una solicitud; el trabajo se procesa después, fuera del callback de la consola.

Una etiqueta PASS del diagnóstico sólo corresponde a las visitas observadas que terminaron con sus platos consumidos, cuenta resuelta y limpieza confirmada. No valida visualmente animaciones ni todos los casos del restaurante. Guarda/carga durante una visita y comprueba también la salida normal de TS3.

## Diferencias que siguen pendientes

No están convertidos los canales faciales ni el audio original de estas escenas. El sistema completo de recuerdos/deseos/miedos y puntuación de citas de TS2 tampoco se reproduce: se publican los eventos equivalentes de TS3. Comer, limpiar, recetas y rasgos usan los sistemas nativos de TS3. El ánimo sustituye el motivo Comfort y la factura de TS3 gestiona falta de fondos. La reacción infantil al accidente de bandeja está adaptada de la escena adulta.

Estos límites están registrados en el manifiesto. La validación real de rutas, sincronización, accesorios, guardado/carga y cierre del juego sigue pendiente.

## Instalación y reversión

El instalador sustituye sólo `Elanvr_OpenForBusiness_TS3.package` cuando TS3 está cerrado, verifica hashes y archiva `scriptCache.package`. No edita partidas. La versión 0.16.0 existente se reutiliza como respaldo para evitar duplicar paquetes grandes.

Para volver a ella, cierra TS3 y restaura el paquete de `D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.16.0`. Haz la prueba de reversión con la copia anterior de tu partida.
