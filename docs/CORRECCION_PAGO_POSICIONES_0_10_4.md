# Pago y colocación de la caja — 0.10.4

## Evidencia de la partida

Se revisó `Video-5.avi`, de 26.83 segundos, y los registros de la versión 0.10.3. Cinco registros de cobro contienen eventos de dinero incompletos, con `customerExit=None` y `cashierExit=None`: dos contienen únicamente 301/302, dos contienen 301/201 y uno no contiene ninguno. El registro de las 17:26:03 corresponde al intervalo del vídeo y contiene únicamente los eventos del cajero.

El vídeo muestra al cliente esperando mientras el cajero ejecuta su secuencia. Estos datos permiten localizar el fallo en la coordinación de los participantes; no demuestran por sí solos que toda interrupción posible tenga la misma causa.

## Finalización del pago

`StateMachineClient.RequestState(true,"y",...)` espera los avisos del actor solicitado. Su retorno no garantiza que `x` haya terminado. El código anterior comprobaba inmediatamente los cuatro eventos y solicitaba Exit; podía detener al cliente mientras aún tenía una transición pendiente.

Ahora el pago espera los cuatro eventos originales de mostrar y retirar el billete —201/202 del cliente y 301/302 del cajero— y los avisos nativos de finalización de ambos actores. Los avisos de un bucle anterior no completan el pago: cada actor debe haber retirado primero su billete. Se vacía la cola de eventos al esperar, y se comprueban cancelación, cambio de mundo y límite de espera. Ningún evento se inventa ni se repite Money para forzar un cobro.

Exit, liberación del controlador y liquidación ocurren después de esa barrera. Si falta un evento o se cancela la interacción, la cesta sigue impagada. Los nuevos registros identifican cliente, cajero, variante de animación, fase y avisos recibidos.

## Colocación

El CRES original de TS2 separa las posiciones de cajero y cliente **1.530 metros**: +0.8745927 y −0.6554073 respecto de la caja. El cliente de TS3 llegaba a una zona radial de hasta 1.9 metros del centro de la encimera, con margen angular amplio; el resultado podía quedar demasiado lejos o en diagonal.

La ruta se calcula ahora desde el puesto real del cajero, conservando la distancia de la pareja original y su eje de orientación. La cabeza de la cola usa la misma posición. La ruta conserva las comprobaciones normales de obstáculos.

La encimera nativa coloca al cajero a +0.655 metros y su ranura central de objetos a −0.072. Para conservar la relación original entre cajero y caja, el origen del modelo debe quedar a −0.2195927 respecto de esa encimera. Se adapta el modelo y su enlace de huesos de forma coherente; el cajón animado conserva sus pistas originales. Esta medida procede de los recursos originales, no de una estimación del vídeo.

## Verificación y límites

Las pruebas ejecutan el código de pago con avisos atrasados, intercalados, ausentes y cancelados, además de la selección de posición y orientación. Se comprueban compilación contra las bibliotecas de TS3, geometría, huesos, recursos del paquete y conservación de las animaciones corporales, texturas y transporte de bolsa aprobados anteriormente.

Estas pruebas externas no ejecutan el motor de TS3. La prueba final debe comprobar varios cobros consecutivos, incluido Dorie Hart, el billete entre ambas manos y los contactos con teclas y cajón, en la encimera usada en la partida. Encimeras de contenido personalizado pueden tener ranuras distintas.

La versión y su recibo de instalación se guardan en `D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.10.4` para evitar ocupar más espacio en C:.
