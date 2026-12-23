# Recuperación de sesiones y empleados — 0.31.1

Candidata de corrección del registro prolongado de la 0.31.0. La validación local termina correctamente; la comprobación en TS3 queda pendiente del usuario. No se abren ni modifican partidas durante la entrega.

## Problemas observados y correcciones

- **Excepciones de cola tras cargar.** Ocho archivos ScriptError mostraron 24 apariciones de `BusinessUseRules.Enforce` invocado con un `Watch` nulo desde un delegado anónimo guardado. El nuevo delegado tiene un destino persistible y referencias de ejecución transitorias. Se comprueban generación, identidad y cola; al enlazar o cerrar se retiran solo los delegados propios restaurados. Se conserva en la DLL la identidad del método generado de 0.31.0 para permitir resolverlo en partidas antiguas, sin volver a suscribirlo. Las restricciones de autonomía y la protección del último propietario permanecen.
- **Uniformes públicos sin plantilla.** Hubo 8716 reintentos fallidos. Las filas originales de empleo parcial de supermercado y recepción de spa carecen de claves de uniforme: los dobles anteriores las inventaban. Ahora se usan alternativas nativas disponibles: ropa de mayordomo/Business2 para recepción y delantal Culinary3 para caja o reposición. Se conserva la prioridad de los uniformes que ya funcionaban. Los fallos reintentan a los 10, 30, 120 y 360 minutos simulados; cambiar de tarea permite un nuevo intento. No se compone ropa durante un servicio reservado. Las insignias y habilidades ganadas no se reinicializan.
- **Visitas abandonadas retenidas durante horas.** Se retiran viajes terminados o fallidos y enlaces de restaurante liberados o huérfanos, antes de que vuelvan a bloquear autonomía. Se conserva un viaje nativo todavía en cola al solar correcto, sin imponerle un tiempo máximo arbitrario. La retirada reutiliza la devolución y liquidación existentes y protege las acciones de otro negocio donde esté el Sim.
- **Empleados con una carrera nativa reasignada.** Un gerente/repositor aparecía trabajando en la carrera de restaurante. Se comprueban los contratos privados existentes, incluso fuera de turno, y se reutiliza la misma API virtual de renuncia que al contratar. Se respeta la salida diferida de la madriguera nativa. No se borran campos de carrera ni se teletransporta al empleado. Se excluyen propietarios, Sims seleccionables y personal público.
- **Descansos sin recuperación.** Un descanso seguía activo tras 19 h 46 min. Se observa el déficit con los mismos umbrales originales. Si no mejora durante 60 minutos simulados y no hay una acción de recuperación activa, el empleado vuelve a casa mediante el flujo existente de descanso. Se respetan el descanso mínimo manual, comer, dormir, necesidades atendidas y órdenes del jugador. No se rellenan motivos ni se adelanta la vuelta al trabajo de un empleado agotado. El observador es transitorio: cargar una partida inicia una nueva ventana de observación.
- **Excepción al instanciar un trabajador.** La excepción registrada procedía de una llamada de inicialización de NPC de otro mod. Ahora un fallo ordinario queda registrado por empleado y no aborta el mantenimiento de todos los negocios. `ResetException` conserva su propagación original. No se modifica el otro mod.

El resultado económico negativo del registro no demostraba un fallo contable. Esta entrega no cambia precios, salarios, cobros, tarifas aceptadas, reposición ni fórmulas de renuncia y descanso.

## Alcance conservado

Solo cambia S3SA, la DLL del mod: los otros **4734 recursos son idénticos** al paquete 0.31.0, sin recursos añadidos. Se conservan las 23 tablas de idioma, geometría, materiales, sombras, animaciones, rigs, controles y layouts. El código añade trazas técnicas a `ofbdebug`; no añade textos visibles que requieran traducción.

Hay 189 fuentes: siete archivos existentes modificados y tres controladores añadidos. Se preservan byte por byte los otros 179 archivos de producción. `Market` solo recibe dos llamadas de mantenimiento de empleo; sus métodos contables permanecen idénticos. Se comprueban también los cuerpos originales de las fórmulas de necesidades, revisión, pausa y reanudación.

## Verificación

- Compilación con las referencias reales de TS3: DLL **0.31.1.0**.
- **59 suites** completas de regresión con entradas congeladas y verificadas por hash.
- **226 comprobaciones dirigidas:** restricciones 38, restauración de callbacks 13, personal público 135, empleo/descansos 22 y visitas 18.
- **Seis controles negativos rechazados**, incluidos los callbacks y uniformes exactos de la 0.31.0 y cuatro regresiones inducidas de recuperación.
- Contraste con `Careers.xml` y `ServiceNPCSpecifications.xml` instalados. Se comprueban las claves de ambos sexos y edades adulta/anciana.
- Comparación del IL de las dos DLL para conservar `BusinessUseRules+<>c__DisplayClass2.<WatchSim>b__1`.

Las pruebas de comportamiento utilizan colas, rutas, motivos, carreras y serialización simulados en sus límites con el motor. No ejecutan el serializador, la autonomía, la ruta ni el render de TS3. Haber pasado estas pruebas no confirma todavía el comportamiento de la partida real.

## Entrega y comprobación nativa pendiente

Paquete: `D:/TS3_Modding_Build/OFB/stability_0_31_1/candidate/Elanvr_OpenForBusiness_TS3.package`.

SHA-256: `3dc557b0daa11004c45ba13871c6481d0ed3bf9781ff38b4dc5b6f573fff9d29`.

El instalador requiere TS3 cerrado, verifica el paquete 0.31.0 previo y conserva una copia fuera de Mods. Retira la caché de scripts a esa misma carpeta de respaldo, sin tocar partidas.

La prueba útil es cargar la partida existente, activar `ofbdebug on` y dejar funcionar los negocios. Conviene comprobar uniformes de recepción/caja, liberación de visitas abandonadas, regreso de empleados y recuperación de descansos; guardar, cerrar y cargar permite contrastar que ya no aparecen las excepciones de cola. El usuario realiza esa prueba personalmente.

Evidencia completa: `D:/TS3_Modding_Build/OFB/stability_0_31_1/tests/verification.json`. Registro de origen: `D:/TS3_Modding_Build/OFB/log_review_2026_11_01/INFORME.md`.
