# Abren Negocios 0.13.1 candidata — negocios por solar

## Causa encontrada

BusinessData ya conserva World/LotId y cada negocio tiene empleados, precios, clientes, fidelidad, carta, movimientos y situación propios. Market.Create ya permite varios solares del mismo hogar y Registry.At busca por solar/mundo. No había una limitación de un único negocio por dueño.

El fallo confirmado en el código estaba en BusinessHud.Refresh: mientras el Sim conservara la propiedad del negocio anterior, la validación seguía dando verdadero y no consultaba el solar actual. Cambiar de solar con el mismo Sim no invalidaba el panel. Sus controles podían seguir operando sobre el negocio de casa. Además, Market.Visit devolvía la primera visita encontrada globalmente, incluso si el jugador tenía una visita pendiente en otro local.

## Corrección

- El panel siempre resuelve el negocio propietario del solar físico del Sim seleccionado. Se actualiza al cambiar de solar, aunque sea el mismo Sim y ambos negocios sean del mismo hogar.
- Al entrar en un solar sin negocio propio, se oculta. Reinicia paginación, selección de cliente/empleado e insignias; detiene la herramienta de venta anterior. Los datos guardados de los negocios se conservan.
- Los botones y tareas diferidas validan de nuevo el solar al ejecutarse. Un clic pendiente anterior al traslado no modifica el negocio de origen ni el nuevo.
- La lista de negocios identifica cada local por su solar. Elegir explícitamente uno remoto abre su gestión en un diálogo nativo con ese nombre/solar; no fija el panel flotante a ese local.
- La búsqueda de visita prefiere el solar actual y conserva la reserva global para clientes en viaje o con cesta pendiente. Pagar en caja, ventas sociales y fidelidad buscan explícitamente la sesión del negocio indicado.
- Las trazas de restaurante incluyen businessWorld y businessLot para distinguir grupos que tengan el mismo número en restaurantes diferentes.

No se migran registros, no se cambia el propietario ni se fusionan fondos/cuentas. Los fondos del hogar y las ventajas personales del Sim siguen siendo compartidos, conforme al modelo existente; los libros, stock, clientes y empleados son propios de cada negocio. Un empleado contratado no se duplica en dos negocios.

## Comprobaciones

Compilación real y 52 suites locales PASS. 54 pruebas nuevas ejecutan Registry y métodos reales de Market, BusinessUI, BusinessHud.Refresh/Hook/Run y SaleTool.Pick con dobles del motor nativo. Comprueban dos y tres negocios del mismo hogar, identificadores de otro mundo, stock/caja/sesiones/fidelidad separados, traslado del mismo Sim, ocultación/retorno, cierre independiente, gestión remota y órdenes pendientes invalidadas por viaje, otro Sim o cambio de generación. Las regresiones existentes de pago, bolsa, restaurante y reposición pasan. El diagnóstico tiene 31 comprobaciones, incluidas identidades sin nuevos escaneos nativos.

Paquete de 540 recursos: sólo cambia script frente a 0.13.0; los 539 recursos gráficos, UI y animaciones permanecen byte por byte idénticos. Pago/bolsa/reposición protegidos de 0.11.7 conservan sus fuentes y assets.

No ejecutado en TS3: estas pruebas no simulan su renderizado ni las rutas reales. La candidata requiere confirmar viajes y guardado/carga dentro del juego.

## Uso y prueba

Reiniciar TS3. No vender muebles ni volver a registrar los negocios existentes.

1. En casa, abrir Información del negocio y comprobar nombre, clientes o cuentas.
2. Viajar con el MISMO Sim al segundo negocio del hogar: el panel debe identificar ese local y sus propios datos.
3. Viajar a un solar sin negocio propio: el panel debe desaparecer. Volver a cada local y comprobar que vuelve el correspondiente.
4. Cambiar precios o cerrar uno; comprobar que el otro conserva su tarifa y su estado. Los salarios y la fidelidad de cada negocio se revisan en su panel.
5. Para registrar otro local: solar propiedad del hogar → Administrar negocios → Registrar negocio en ese solar. Si aún no es del hogar, usar Comprar un local comunitario. Un negocio en casa no bloquea registrar otro local.
6. Guardar/cargar y repetir un traslado. No se cambian los identificadores persistidos.

La regla de funcionamiento existente requiere un miembro del hogar en el local, o un gerente autorizado y gestión remota para un local comunitario. El negocio en casa requiere presencia del hogar; que cierre cuando todo el hogar se va no significa que las cuentas o negocios estén mezclados.

Si falla, recoger diagnóstico con Recoger_diagnostico.cmd de ESTA release: D:\TS3_Modding_Diagnostics\restaurant_0_13_1. Para observar específicamente otro restaurante con `ofbdine`, seleccionar allí un Sim y ejecutar `ofbdine start 3`; el observador conserva el local cuya prueba se inició hasta reiniciarlo. Las trazas generales distinguen todos los locales por businessWorld/businessLot.
