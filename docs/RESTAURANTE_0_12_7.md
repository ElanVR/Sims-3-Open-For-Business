# Restaurante 0.12.7 candidata — conservar postura sentada y comer

## Qué muestran las trazas

El ZIP `restaurant_0_12_5/20261012_104607_478.zip` contiene trazas de **0.12.6**; la etiqueta 0.12.5 de recopilacion.json corresponde al script antiguo de recogida. Dos clientes (136 y 197), grupos 1 y 3, reciben Seat y Eat simultáneamente en Eating. Después de DONE Seat aparece FAIL Eat y vuelve a empezar la secuencia. No hay EAT_GATE o NATIVE_EAT en esa versión para distinguir cada rechazo.

Fuente primaria TS3: InteractionInstance.Init sólo crea PosturePreconditions cuando existe tuning. Las acciones del mod llevan DoesntRequireTuning y no tenían condiciones propias. Posture.GetTransition no satisface una condición nula y termina buscando transición a estar de pie. Esa transición ocurre antes del Run del adaptador, que después exige estar sentado y rechaza la comida. El coordinador además podía encolar Eat mientras Seat seguía pendiente. El contrato defectuoso se reprodujo localmente con los algoritmos de transición/precondición originales y dobles de motor; eso no sustituye comprobar toda la partida en TS3.

## Cambios

- RestaurantDiningWait.Init declara Sitting y estar en su silla objetivo. La espera no solicita automáticamente levantarse.
- RestaurantNativeAction.Init para Eat y el hijo EatHeldFood declaran Sitting. El plato permanece en la mesa; el Run nativo sigue comprobando IsSimInFrontOfFood y ejecuta sus animaciones, utensilios y bocados reales.
- QueueEat y el coordinador exigen que esté sentado y no haya Seat pendiente. Mientras un Eat está pendiente/en ejecución no encolan otra reparación Seat, incluso si la postura atraviesa un estado transitorio.
- Un plato original servido y ya consumido físicamente puede reconocer el final tras un fallo de limpieza de la acción nativa. No se considera éxito un Run falso sin comida consumida ni una acción obsoleta. Las comidas legítimamente terminadas con sobras siguen el resultado del Run nativo.
- EAT_GATE registra seated/parent/slot/empty desde comprobaciones del propio adaptador. EAT_NATIVE_BEGIN y EAT_NATIVE_END incluyen resultado real y estado físico.
- El diagnóstico pasivo produce HEARTBEAT sin avisos cada cuatro minutos Sim. Usa snapshots de modelo/cache, sin consultas nuevas de muebles/Sims. Un buffer circular de 200 eventos conserva lo reciente para que el ZIP no tenga únicamente las primeras recepciones.

## Instalación y prueba

**Cierra TS3 normalmente para sustituir el script y reinicia después de instalar. Desde 0.12.6 no hace falta volver a colocar ningún objeto: los 524 recursos no-script son idénticos.** Si aún usabas la cocina anterior a 0.12.6, conserva la instrucción previa de volver a colocarla para el pase independiente.

Abre el restaurante y deja servir un plato a un cliente. Debe permanecer en su silla durante espera/comida, comer el plato original y completar la cuenta/limpieza. No hace falta `ofbdine start 3`: la primera visita activa el observador. Si se atasca, deja al menos cuatro minutos Sim para un HEARTBEAT y usa el nuevo Recoger_diagnostico.cmd. ZIP en D:\TS3_Modding_Diagnostics\restaurant_0_12_7. `ofbdine dump` sigue opcional; cierra consola y deja ejecutar mantenimiento.

48 suites locales PASS: 22 de postura/comida con Init y adaptador de producción más algoritmos nativos originales, coordinador 55, diagnóstico 28, pase 28 y puesto de chef 21. Compilación real y recursos del paquete comparados contra 0.12.6: sólo cambia el script. **No ejecutado en TS3; pendiente de confirmación del usuario.**

Los algoritmos nativos en las pruebas se compilaron adaptando sólo la sintaxis de propiedades a C# 3.5. La elección completa de rutas y transiciones/animaciones sigue siendo un doble de motor; no afirmar que esta prueba reprodujo todo el simulador.
