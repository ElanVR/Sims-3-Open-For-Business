# Pago y transición compartida — 0.10.5

## Causa encontrada

El registro de Esther De la Soledad (Sim 257) contiene los eventos originales `301,302,201,202`, ningún motivo de salida en cliente o cajero y el aviso de finalización `42207261` en hexadecimal. Después, la 0.10.4 agota su espera de 60 minutos y conserva la cesta sin cobrar. El registro más reciente de Jack Bunch reproduce la misma combinación. La barrera de 0.10.4 era incorrecta: exigía avisos individuales de `x` e `y` que estos pagos completados no emitieron.

`StateMachineClient.RequestState` contempla expresamente la constante nativa `1109422689u` (`0x42207261`). No se calcula a partir del texto "$all", cuyo hash es diferente. El chequeo nuevo reconoce esa constante después de los cuatro eventos reales del dinero y de la espera nativa de la fase.

## Inicio de la secuencia

La interacción nativa `SocialInteractionA` solicita estados compartidos con actor `null`. El pago sigue ese mismo protocolo: una sola solicitud por fase. Cliente, cajero, caja y los dos billetes pertenecen al mismo grafo sincronizado y conservan la misma duración y velocidad; antes se solicitaba la misma fase por separado para los dos Sims. La reposición conserva su solicitud individual para el trabajador.

Los eventos de la fase anterior se vacían antes de habilitar la finalización de Money. La mercancía y los fondos siguen sometidos a los controles existentes: eventos incompletos, cancelación o tiempo agotado no producen un cobro. Los reintentos crean una sesión nueva y liberan los vínculos de la anterior.

## Verificación y alcance

Las pruebas reproducen el identificador literal observado en los registros, comprueban las solicitudes compartidas y los casos de cancelación, tiempo agotado, eventos incompletos y reintento. Una prueba adicional ejercita el método RequestState extraído del código nativo con eventos controlados; no ejecuta el simulador. La lectura del paquete compara todos los recursos ajenos al script con la 0.10.4 verificada para proteger animaciones, bolsas, posiciones, objetos, texturas e interfaz.

El código no distingue por nombre de cliente. Esto corrige la causa común demostrada por los registros; confirmar el resultado real, la sincronía visual y varios pagos seguidos requiere ejecutar TS3. No se declara una certificación universal de todos los clientes o de situaciones con rutas físicamente bloqueadas.

## Prueba en la partida

Tras instalar y reiniciar, prueba el pago de Esther y varios clientes consecutivos, incluyendo un cajero empleado de otra unidad doméstica. Los actores deben comenzar cada fase juntos, la compra debe cobrarse una sola vez y la bolsa debe desaparecer al completar el pago. Una cancelación seguida de reintento debe conservar las compras pendientes y completar la siguiente sesión. Esta revisión cambia el script; no requiere vender y colocar otra vez la caja.
