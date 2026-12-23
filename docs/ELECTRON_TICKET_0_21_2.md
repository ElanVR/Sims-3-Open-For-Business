# Electrón-Ticket y colores — candidata 0.21.2

## Electrón-Ticket

Se compararon los objetos y controladores originales de TS2 EP3/EP9:
grupos 7FE4C91E y 7FFA8BDF, sus BCON/STR y el bytecode Lua original.
La investigación reproducible está en tools/research_ticket_flow.py y
research/ticket_0_21_2. No se modificaron archivos de TS2.

- Compra inicial después de completar la animación: se paga una hora completa.
- Renovación cada 60 minutos del reloj del juego, conservando la tarifa aceptada por ese cliente. Un cambio del propietario afecta a las suscripciones nuevas.
- Evaluación del NPC mediante las diferencias de motivos y las bonificaciones por motivos altos de TS2; fidelidad +20 al suscribirse, +10 al renovar y -50 al rechazar la renovación.
- La compra también modifica el motivo de compras según las tablas originales.
- Los clientes jugables mantienen el control de la suscripción. No aparece una segunda confirmación al pulsar «Comprar boleto».
- La suscripción pertenece al negocio del solar: eliminar una máquina no anula una entrada si queda otra. Eliminar la última detiene los cobros.
- Apagar aplica a todas las máquinas y permite terminar el periodo ya pagado; al vencer no se cobra otra hora. Cancelar no devuelve la entrada.
- Familia propietaria, empleados, roles de servicio y lista gratuita están exentos. La autorización gratuita se concede a un Sim presente y termina al abandonar el solar, como la lista del controlador original. Los empleados pueden encender/apagar; precio y lista pertenecen al propietario.
- Las máquinas nuevas empiezan apagadas. Se conserva el estado guardado de las máquinas existentes. Colocar otra máquina no vuelve a encender un negocio apagado.
- Los clientes que todavía deciden no reservan la máquina. Solo una interacción puede imprimir; una limpieza tardía no libera la reserva del siguiente usuario.
- Una ruta fallida, cancelación o rechazo de la cola no cobra ni deja una suscripción pendiente.
- Los eventos originales 120/121/131 controlan la pantalla; 110/111 controlan el boleto en la mano. El boleto impreso aparece en su evento.
- El interés se oculta antes de imprimir. Una entrada pagada permite disfrutar del local después de comprar; no se impone el antiguo límite arbitrario de tres horas. Las necesidades críticas siguen permitiendo marcharse.
- La tarifa de referencia considera las comodidades del local. Regresar a Vivir desde Construir/Comprar invalida el cálculo; se limita la frecuencia de los demás recálculos.

### Adaptaciones y límites de fidelidad

No es correcto afirmar que los dos motores son idénticos. TS3 no tiene los
motivos Comfort y Environment ni los mismos bytes de valoración de objetos.
Se utiliza el ánimo como entrada de Comfort, la puntuación nativa de la habitación
para Environment y los anuncios nativos de motivos/comodidad/decoración para
traducir las comodidades del local a las curvas originales. Por eso la valoración
de un solar de TS3 no puede compararse numéricamente con la de uno de TS2.

La rutina especial de compra de entrada para la pareja de una cita y el gesto
del propietario con el mando de TS2 no tienen todavía una equivalencia completa.
Los controles de propietario existentes siguen usando las interacciones del mod.
No se anuncia esta candidata como un port literal 1:1 de todos esos detalles.

## Swatches

La versión anterior tenía 81 catálogos con varios colores y el mismo ID de
preset en todas las variantes. El selector nativo de TS3 utiliza ese ID, no
el índice visual del botón: varias opciones terminaban seleccionando lo mismo.

Se revisan los 162 recursos OBJD del paquete. Se asignan IDs únicos a los
418 presets de 126 catálogos, incluidos los modelos auxiliares. No se alteran
sus texturas, compositores, geometría, rig, ranuras ni animaciones. La colección
Open For Business migra sus referencias antiguas una vez y conserva las
selecciones de color posteriores.

Los objetos anteriores que aún no tienen presets no reciben recolores inventados.

## Prueba manual

Después de reiniciar TS3:

1. En un negocio con una o varias máquinas, activa el cobro con el propietario y compra un boleto con un Sim ajeno a la familia propietaria. Debe imprimir y cobrar una sola entrada.
2. Cambia la tarifa con la familia propietaria. Al pasar una hora, el suscriptor anterior conserva su tarifa y un cliente nuevo acepta la nueva.
3. Prueba cancelar, apagar y eliminar una de varias máquinas. Comprueba también una ruta obstruida y dos clientes intentando imprimir.
4. Guarda/carga durante un periodo pagado; verifica el importe y la hora siguiente.
5. En Comprar, pulsa colores distintos en un estante, toldo y mostrador. Comprueba sus secciones y los letreros encendidos/apagados.

Para obtener el detalle de entradas, abre Ctrl+Mayús+C y ejecuta
`ofbcloth dump`. Cierra la consola y deja avanzar el juego unos segundos.
Las líneas TICKET_MEMBER incluyen tarifa aceptada/actual, hora pagada,
máquina, decisión y estado pendiente; las trazas TICKET_* describen el cobro
y las etapas de la interacción. El recopilador de diagnóstico acompaña la candidata.

## Verificación

Se ejecutan las 57 suites anteriores y pruebas adicionales del bytecode Lua
original y del adaptador de TS3. Se inspeccionan los recursos reales del paquete:
IDs únicos, correspondencia con DDS distintos y conservación de los demás bytes.

Estas comprobaciones no ejecutan TS3 y no certifican por sí solas el resultado
visual, las rutas o el comportamiento en una partida real. No se cambian partidas
ni cachés y no se controla el juego.
