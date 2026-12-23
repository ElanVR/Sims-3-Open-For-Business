# Restaurante 0.12.6 candidata — entrega del chef y puesto de cocina

## Evidencia

El ZIP 20261012_094535_683 de 0.12.5 confirma BEGIN/ASSIGNED Pass → PASS_REFUSED → FAIL Pass repetidos para party=3, diner=8318, chef=17416828182320412240, plato=0xf1b500f448afc460. No prueba qué condición física exacta rechazó la colocación: 0.12.5 omitía padre/slot/mano del informe por seguridad. El crash incluido es el antiguo de 08:14:34, no evidencia de un crash nuevo a las 09:45.

El adaptador intentaba usar ContainmentSlot_3, el slot de fogón para el pot de cocción, también como pase de platos. Su máscara RSLT nativa es 0x1. Se creó un slot independiente en la encimera derecha con máscara 0x40018, igual que ContainmentSlotFoodPrepBase de un counter instalado, sin alterar el fogón ni sus rutas. Es una corrección candidata de ese contrato, no un resultado de ejecución en TS3.

## Cambios

- Plato del chef: nuevo ElanvrOFBRestaurantPass, posición local [1, .96, .04]. Ruta de acceso del camarero [1, 0, .75]. RSLT privado: conserva las siete entradas originales y añade dos; RIG conserva los 93 huesos previos y añade dos. VPXY remite al nuevo RSLT. Mallas, texturas, animaciones, footprint y todos los demás recursos intactos.
- Cocinar y reintentar usan el pase nuevo, con ruta real. El éxito exige que el plato original esté en el slot correcto y fuera de la mano del chef. Se valida la colocación física aunque el bool nativo sea ambiguo. Si ya está en pase, en mano del camarero o servido, el chef no lo vuelve a recoger. El controlador tampoco encola pase simultáneamente al servicio de ese plato.
- El camarero sigue siendo el único que recoge y sirve el plato. Se mantiene el reconocimiento del antiguo fogón sólo para recoger platos de partidas previas, no para nuevas entregas.
- El chef espera físicamente en RoutingSlot_1 de la cocina, con interacción «Atender la cocina del restaurante». Cede normalmente antes de cocinar/pasar, evita conversaciones ajenas y sale por necesidad urgente, cambio de puesto, cierre o nueva carga de mundo. Tras quedar libre vuelve a su puesto. La espera no reserva la cocina completa en la lista de uso: así no bloquea la recogida del camarero.
- PASS_CHECK y COOK_PASS_CHECK muestran bool nativo, reconocimiento físico y si el actor conserva el plato en mano; estos datos se recogen desde el propio adaptador, no desde consultas extra del observador.

## Instalar y probar

Reinicia TS3. **Con el restaurante cerrado y sin servicio en curso, vende y vuelve a colocar la cocina comercial** para asegurar que se crea con el nuevo RSLT/rig de pase. Conserva libre todo el frente de sus dos casillas, especialmente el lado derecho para el camarero. No hace falta recolocar podio, mesas o caja.

Asigna y convoca un chef, un camarero y un recepcionista distintos. Abre al público. Comprueba que:

1. El chef espera frente a la cocina cuando no hay pedidos.
2. Prepara el plato y lo deja una sola vez en la encimera derecha.
3. El camarero lo recoge y sirve; el chef vuelve al puesto y puede cocinar el siguiente.
4. Cliente come, paga y se libera el grupo.

El diagnóstico sigue automático. Si se atasca, usa opcionalmente `ofbdine dump`, cierra consola y deja pasar el mantenimiento (hasta dos minutos Sim), luego ejecuta Recoger_diagnostico.cmd antes de cerrar. ZIP en D:\TS3_Modding_Diagnostics\restaurant_0_12_6.

## Verificación y límites

47 suites locales: adaptador de entrega 28 casos, coordinador 52, interacción de puesto del chef y auditoría de pase 121 controles. Compilación real con referencias TS3. Se mantienen protegidas las clases de caja/pago/bolsa aprobadas y 521 recursos anteriores no-script; sólo se reemplazan RIG/VPXY de cocina y se agrega un RSLT privado.

No ejecutado en TS3: requiere validación del pase/rutas con la cocina nueva. Sigue pendiente el port de bandejas, servicio por grupo y animaciones originales de cocina/espera del chef. No afirma restaurante 1:1 terminado ni una solución certificada del crash anterior.
