# Probadores — candidata 0.15.1

## Revisión y cambios

Se revisaron las interacciones implementadas de los dos probadores: probarse
ropa, terminar la prueba, cambiarse, planear atuendo, ñiqui ñiqui, ir a por un
bebé, ambas opciones de unirse y las reacciones públicas.

- **Reserva de pareja:** la cola nativa vuelve a comprobar cada acción antes
  de ejecutarla. La 0.15.0 reservaba la cabina y después rechazaba al segundo
  Sim porque su definición exigía una cabina libre. Ahora una autorización
  interna admite exclusivamente a los participantes de esa reserva y de ese
  mundo. Las opciones normales del menú siguen exigiendo una cabina libre.
- **Unirse desde dentro:** la acción siguiente se comprueba con esa misma
  reserva. Los dos gráficos de pareja permiten `Enter -> SecondIn`, evitando
  repetir la entrada del Sim que ya estaba dentro.
- **Entrada física:** los dos puntos originales de aproximación de TS2 son
  idénticos. La pareja espera a un lado y se aproxima al frente después de
  entrar el primer Sim. El ocupante oculto deja de bloquear la entrada con su
  huella dinámica; al salir o cancelar se restaura. Las salidas también se
  separan antes de hacer salir al segundo participante.
- **Finalización de fases:** las fases ordinarias esperan la confirmación
  nativa de SACS con un límite de tiempo, incluida la salida antes de eliminar
  el controlador. Ya no exigen recibir un evento de script por cada raíz de
  animación de Sim/objeto. Esa condición anterior podía interrumpir una escena
  cuyo movimiento sí había terminado. El cambio de ropa conserva su evento
  original 101 y se aplica fuera del callback síncrono.
- **Reacciones públicas:** su definición interna dejaba el test siempre en
  `false`. Ahora se comprueba la escena vigente y el testigo correspondiente.
- **Diagnóstico:** registra la etapa, Sim, cabina y razones de salida. Conserva
  las últimas 48 etapas y los últimos ocho fallos; los repite en el informe y
  en la última traza al salir para evitar que el pequeño anillo de logs nativo
  borre el fallo durante la limpieza.

Los logs de la prueba anterior solo retenían mensajes de cierre. El rechazo
de la reserva está demostrado por el código de TS3 y del mod; no se pudo
atribuir la cancelación concreta de probarse ropa a una etapa usando esos logs.

## Verificación local y límites

Compilación estricta con las bibliotecas reales del juego. La prueba nueva
ejecuta las clases de producción de interacción, reserva y animación, con
sustitutos en los límites de motor/CAS: 133 comprobaciones de flujo, ambas
cabinas, adulto/niño, cambio y planificación, cancelación, unión y romance
aceptado/rechazado. La prueba de sesiones también comprueba que una fase puede
terminar sin callbacks de todos los props y que un timeout no espera sin límite.

Estas pruebas **no ejecutan TS3**: no validan la colisión real, el simulador
concurrente, la apariencia o las reacciones del motor de animación dentro de
la partida. La candidata no se declara validada en juego ni un port completo
1:1. Los límites del port de ropa de 0.15.0 siguen documentados en
`ROPA_PROBADORES_0_15_0.md`.

Solo cambian el script y los dos gráficos de pareja. Los modelos, rig, texturas
y CLIPs permanecen idénticos; también se conserva el código aprobado de pago,
bolsas, reposición y restaurante.

## Prueba en TS3

Reinicia el juego para cargar 0.15.1. No hace falta volver a comprar las cabinas.

1. Prueba «Probarse ropa» desde el perchero y desde cada probador. Debe tomar
   prendas, entrar, mostrar la prueba y salir con el atuendo anterior, sin cobrar.
2. Prueba «Cambiarse de ropa» y «Planear atuendo» con un Sim seleccionable que
   tenga dos atuendos guardados en la categoría elegida. Planear cambia el
   predeterminado del armario; no crea ropa nueva gratuitamente.
3. Prueba «Terminar de probarse ropa» durante la espera dentro. Debe salir de
   la prueba y liberar la cabina y la mano.
4. Prueba las dos acciones románticas con una pareja elegible y luego las dos
   opciones de unirse mientras el otro Sim se prueba ropa. Deben entrar por
   turnos, terminar la escena y quedar ambos visibles y la cabina libre.
5. Cancela una acción en marcha y comprueba que puedes volver a usar la cabina.

Para guardar detalles: abre la consola con **Ctrl + Mayús + C**, escribe
`ofbcloth dump`, pulsa Enter, cierra la consola y deja correr unos segundos.
`ofbcloth status` muestra el recuento de percheros/probadores del solar del Sim.
Después usa `Recoger_diagnostico.cmd` de esta release y envía el ZIP resultante.
El diagnóstico es pasivo: no crea clientes ni modifica la partida.
