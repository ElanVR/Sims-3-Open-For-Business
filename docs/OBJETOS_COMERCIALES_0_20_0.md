# Abren Negocios TS3 · 0.20.0 candidata

## Objetos incorporados

Todos aparecen en **Comprar → Decoración → Varios**, con nombre y descripción. Los tres letreros también aparecen en decoración de pared.

- **Electrón-Ticket**, §499: modelo, texturas, esqueleto, pantalla y boleto de TS2. Animación original adaptada para adulto y niño. Colócala en un negocio registrado, establece la tarifa y abre el negocio. También puedes registrar un negocio de entrada desde la máquina si posees el solar. No requiere una caja para cobrar la entrada. En negocios mixtos, las compras y las comidas se pagan aparte con sus flujos existentes.
- **Podio giratorio de concesionario**, §500: modelo y animación de giro originales. En Comprar coloca un coche nativo de TS3 en su ranura central. Desde el podio selecciona **Poner coche a la venta** y establece su precio. Los clientes usan la caja existente para pagarlo; se entrega el coche original, se actualiza su solar propietario y puede reponerse en la misma plataforma. El podio no se vende junto al coche. Puedes detener o reactivar el giro.
- **Toldos comerciales**: 13 estilos originales y 91 módulos en total: tramos, remates, esquinas, paneles y postes. Cada módulo cuesta §50. Combínalos y gíralos con Comprar/Construir para ajustar la fachada.
- **Produce Market Shingle**, **SimCity SynapseSnapper** y **Wear's the Sale?**, §99 cada uno: modelos y texturas originales, anclaje a la pared y estados encendido/apagado con sus materiales de TS2.

## Cobro por hora

La primera hora se cobra cuando termina correctamente la compra del boleto. Cada suscripción conserva su próxima hora pagada al guardar/cargar. La renovación usa periodos de 60 minutos simulados, sin aplicar además el antiguo cobro fraccionado.

Cada máquina se reserva desde que se encola su uso. Dos clientes no pueden ejecutar la compra en ella simultáneamente; cancelar la acción libera esa reserva.

El propietario, los empleados, los NPC con rol y los Sims autorizados en **Lista de acceso gratuito** están exentos. **Cancelar suscripción de entrada** evita nuevos cobros; no devuelve una hora ya comprada. Desactivar el cobro o retirar todas las máquinas detiene la facturación.

Los clientes NPC consideran el precio y renuevan según la mejora de sus motivos. Se portearon las ponderaciones y umbrales de `Shop2Tuning` y del Lua de Bandatron original. Si rechazan renovar mientras tienen una compra o comida pendiente, pueden liquidarla antes de salir. Los Sims jugables renuevan mientras mantengan la suscripción.

## Diferencias que permanecen

- Los toldos usan **módulos colocables**. La herramienta específica de TS2 de arrastrar para dibujar el toldo no está implementada.
- Los sonidos y las expresiones faciales de TS2 no están convertidos. Los movimientos corporales y de objetos usan los recursos originales retargeteados a TS3.
- TS3 no tiene el motivo Comodidad de TS2: se usa el estado de ánimo para esa dimensión de la renovación. La valoración inicial del precio de entrada utiliza el sistema existente de interés del cliente del mod y una tarifa base; no reproduce el cálculo original completo de valor del recinto.
- La iluminación adapta los materiales originales al renderizador de TS3; no se importó el sistema completo de luces de TS2.
- Los automóviles son los instalados en TS3; este paquete incorpora la plataforma comercial, no los modelos de coches de TS2.

## Validación y prueba en TS3

La candidata se compila con las bibliotecas reales del juego. La verificación comprueba el código de cobro y sus recibos, las exenciones, las renovaciones, la carga de partidas, la protección de autonomía, y la selección/reposición/venta del coche con las fronteras del motor simuladas. También lee los recursos serializados para comprobar geometría, UV, esqueletos, ranuras, materiales, catálogo y relojes de animación.

Estas pruebas no ejecutan TS3 ni certifican su renderizado, rutas o reproducción nativa. Los recursos existentes de la 0.19.8 se conservan byte por byte salvo la DLL del mod.

En una copia de la partida:

1. Prueba un negocio que cobre solamente entrada, con tarifa baja. Comprueba el primer cobro y el siguiente al completar una hora. Prueba apagar la máquina, cancelar la suscripción y guardar/cargar a mitad de hora.
2. En una tienda con caja, coloca un coche en el podio, márcalo para vender y prueba compra y reposición. El comprador debe recibir el coche, no la plataforma.
3. Comprueba los tres letreros en paredes interiores/exteriores, sus estados de luz y la combinación de módulos de toldo.

Para observar pagos en caja: abre la consola con **Ctrl+Mayús+C**, escribe `ofbtest start 3`, pulsa Enter, cierra la consola y deja correr el juego. `ofbcloth dump` guarda el diagnóstico pasivo; los eventos de la máquina se registran en los archivos **OpenForBusinessTrace**, con prefijo `TICKET_`. Ejecuta **Recoger_diagnostico.cmd** después de la prueba y adjunta el ZIP que genera en `D:\TS3_Modding_Diagnostics\commercial_0_20_0`.

No se lanzaron pruebas automatizadas dentro del juego, no se modificaron partidas y no se eliminaron cachés.
