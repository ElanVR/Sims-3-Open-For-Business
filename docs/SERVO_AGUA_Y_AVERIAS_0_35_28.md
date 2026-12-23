# Servo: agua, descontrol y reparación — 0.35.28

Candidata basada en 0.35.27. Conserva apariencia, rigs, escenas de encendido/apagado y todos los recursos existentes. Los robots de servicio conservan sus fuentes y sus recursos.

## Evidencia y reglas originales

Se siguieron los BHAV de EP3, grupo ServoController 7F79182B:1001/1003/1004/1007/1018/1019/1028, Servo Broken 7F5EB8AB y Social Servo Electrocute 7FC4C8E6. Los recursos originales seleccionados y la rutina global Electrocute Me 7FD46CD0:022B están guardados en D:/TS3_Modding_Build/OFB/servo_water_0_35_28.

El contacto físico con agua resta por minuto 30 de Energía y 15 de Diversión y Social. El controlador original comprueba el ánimo negativo cada minuto, con un sorteo 0..69. No garantiza una avería instantánea: puede intentar recargarse o apagarse. El descontrol tiene contador original 70 con predecremento, salida anticipada del 3% y rama de descarga del 10%. Corre entre destinos y usa los overlays originales. No se encontró una rama para destrozar mobiliario.

Al terminar, el solar comunitario constituye una excepción original: no deja al Servo averiado. En el residencial hace su animación Break, queda apagado y requiere reparación. Se conservan los cálculos originales de reparación y la adaptación ya autorizada a Destreza. La pose averiada permanece sostenida y la reparación usa las escenas originales de reparador, Servo y destornillador, con reactivación al terminar.

Se corrigió una conclusión preliminar comunicada al usuario: aunque la rutina general de electrocución permite muerte e incendio, Servo llama su variante 2, que evita ambas ramas directas. El usuario eligió expresamente conservar esta variante. No se añade Kill ni FireManager. Tres ciclos de descarga restan 12 unidades por ciclo a las necesidades equivalentes afectadas; se omite Comodidad, ausente en TS3. Social no forma parte de ese daño de descarga. Los estados de ánimo y efectos eléctricos utilizan equivalentes de TS3.

## Cambios

- Detección de ocupación nativa en piscina/mar, vadeo, jacuzzi, ducha y bañera; incluye servicio dentro de una cabina de ducha y juegos activos con agua. El campo protegido mSimInBath, sin accessor público, solo se lee en la bañera de la acción actual. Una acción en cola y la lluvia/estado Empapado aislado no dañan al Servo.
- La instancia privada de descontrol pasa las pruebas reales de inserción y de transición de la cola; su definición sigue oculta en el menú. Se pide finalizar la interacción nativa anterior y su transición a estar de pie; no se teletransporta fuera del agua.
- Se comprueba descontrol antes de que un apagado por energía baja pueda impedirlo. Un episodio pendiente persiste y se puede reanudar después de interrupción/recarga; las escenas y su propiedad nunca persisten.
- La víctima de una descarga posee una interacción privada con sus propias verificaciones de solar, piso, distancia, embarazo, cancelación y generación. Se liberan efectos, driver y reserva externa. No se aplica daño si se interrumpe la escena.
- Cuatro recursos privados nuevos: animación original a-servo-electrocute, reacción de víctima repetida tres ciclos, reacción de fin y JAZZ. No se reutiliza un clip del actor x como si fuera y; cada papel conserva su binding. Los clips previos del Centinela y las animaciones/modelos de Servo no se modifican.
- Se reutilizan nombres originales localizados Reparar y Descontrol; ninguna tabla de idiomas existente cambia.

## Validación y prueba nativa

Compilación con referencias reales de TS3, pruebas específicas de controladores GAME con fronteras nativas simuladas, contadores de necesidades, pose sostenida, mutaciones negativas y lector binario independiente de CLIP/JAZZ. Se ejecutan además las nueve puertas de regresión de robots/talleres y las 59 suites generales sobre fuentes congeladas.

Estas comprobaciones no ejecutan render, sincronización, navegación, serialización o servicios nativos en TS3. Queda por probar en juego: ducha/bañera/jacuzzi y piscina residencial; observar daño, posible recarga o descontrol, descarga, pose averiada, reparación interrumpida/reanudada y recarga de partida. El mar y otros solares comunitarios conservan la excepción original. El técnico automático, autorizado por el usuario con tarifas nativas de TS3, conserva la solicitud, viaje y cobro de EA; una visita privada temporal incorpora a Servo como destino reparable. No cobra por separado ni modifica los servicios globales. También requiere prueba nativa de llegada, reparación, cancelación, cobro y recarga.

## Instalación y reversión

Un solo Elanvr_OpenForBusiness_TS3.package completo sustituye al anterior, únicamente con TS3 cerrado. Se conserva 0.35.27 como respaldo. No se modifican saves. La verificación visual nativa queda pendiente.

La interacción privada del técnico dispone de una salida nativa de cuatro horas, una espera de reintento de treinta minutos ante fracaso y limpieza de alarmas/cola. El servicio calcula y cobra su propia tarifa una sola vez. Se revisan también los hijos de situación guardados antes de registrar nuevas reservas y al retirar el mod.

La prueba del despertar conserva la interacción actual dentro de InteractionList, como GetCurrentInteraction de TS3. La candidata inicial, nunca instalada, fue rechazada al reproducir ese caso; solo la espera de avería actual puede preceder al Boot de reparación, sin duplicar otras órdenes.

La descarga prepara las dos posturas nativas antes de liberar la capa corporal, siguiendo el relevo ya aceptado de escenas del mod, para evitar un fotograma de pose de enlace. No se espera una animación desde finally.

El acercamiento y giro de Servo se ejecutan desde su propia interacción; la víctima gira desde la suya. El receptor no inicia rutas en el otro Sim. La prueba integrada sigue la selección de víctima, acercamiento, cola receptora, descarga y avería final.
