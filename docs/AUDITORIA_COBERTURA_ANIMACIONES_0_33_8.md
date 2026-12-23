# Cobertura de animaciones — auditoría de 0.33.8

Auditoría del código y los recursos originales, 9 de noviembre de 2026. No modifica la DLL, el paquete instalado ni las partidas. Compara las 210 fuentes del manifiesto compilado con sus hashes y lee los BHAV, OBJD, STR# y el catálogo de ANIM de la instalación original de TS2. Los resultados describen qué escenas solicita el código; no certifican su calidad visual en TS3.

Evidencia reproducible: `tools/audit_animation_coverage_0338.py`. Informe, hashes, llamadas Animate Sim/Overlay y tablas originales en `D:/TS3_Modding_Build/OFB/animation_coverage_audit_0_33_8/audit.json`.

## Órdenes de empleado que no tienen escena social

Las doce órdenes siguientes usan `EmployeeManagement : ImmediateInteraction<Sim,Sim>`. Su `Run` cambia datos, abre un diálogo o envía al empleado a casa, sin ruta/sincronización ni escena animada entre quien ordena y quien recibe. Caminar posteriormente al puesto o a casa no sustituye esa escena. Fuente: `modules/shared/employees/EmployeeManagement.cs:16`, ejecución desde la línea 59; `BusinessManagers.Promote/Demote/SetMindStore` tampoco añaden una escena.

En los doce casos la interacción correspondiente de TS2 crea el objeto social, lo lanza y sus rutinas Person A/B contienen llamadas Animate Sim. Algunas reutilizan animaciones compartidas: no son doce juegos de clips exclusivos.

| Interacción del mod | Entrada original de persona 7F01EC29 | Escena/reacción original |
|---|---|---|
| Asignar tareas: ventas, caja, reposición, limpieza, cocina, comedor, estilismo y fabricación | 236B Assign Job | Pareja social basada en gestos de admiración/aceptación/rechazo. |
| Cancelar la asignación | 23EB Unassign | Respuesta apreciativa de ambos participantes. |
| Cambiar salario | 2368 Change Wage | Variantes positivas y negativas; empleado apreciativo, eufórico, decepcionado o enfadado. |
| Tomarse un descanso | 23D8 Take A Break | Gestos apreciativos de propietario y empleado. |
| Volver al trabajo | 2356 Get Back To Work | `soc-sell-getBackToWork-*`, con aceptación y rechazo. |
| Enviar a casa el resto de la jornada | 23A8 Send Home | Saludo/despedida `soc-wave-waver/wavee`. |
| Ascender a dirección | 23D2 Promote To Manager | Escena apreciativa de ascenso. |
| Degradar dirección | 23D5 Demote Manager | Escena de decepción por la degradación. |
| ¡A la calle! | 2365 You're Fired | `soc-getFired-*`, con enfado o llanto. |
| Elegir uniforme | 23A1 Set Outfit | Escena social de presentación/aceptación del uniforme; el selector por sí solo no la sustituye. |
| Llevar ropa informal | 23A3 Change Into Outfit | Escena social de cambio de vestimenta; actualmente se restaura el atuendo sin esa escena. |
| Atención, tienda | 23DF Mind The Store | Confirmación apreciativa del gerente. |

La opción inversa añadida por el mod, «Dejar de encargarse del negocio», también es inmediata. No se cuenta como una decimotercera escena original independiente: requiere precisar su correspondencia con los estados del mismo flujo Mind The Store.

La renuncia automática por condiciones laborales es otro hueco, fuera de los menús: `BusinessSession.cs:175/183` envía al Sim a casa, marca `Quit` y notifica. TS2 tiene el social `7FBBD0FD`, «Social - Business - Employee - I Quit», y las variantes `soc-quitJob-dismissive/plead-*`. Falta la escena en la que el empleado comunica la renuncia al propietario.

## Otras fases ausentes o incompletas

| Flujo | Implementación actual | Evidencia y alcance |
|---|---|---|
| Abrir negocio en casa desde el teléfono | `BusinessPhone.Run → BusinessUI.PhoneAction → StartBusiness`; diálogo/registro inmediato. | TS2 tiene el objeto «Phone Call - Business - Start Business», grupo 7FB06133. Falta usar el teléfono con la secuencia de llamada. |
| Contratar empleados desde teléfono o computadora | `BusinessPhone` abre el selector y ejecuta la contratación administrativa. | Objetos originales Phone Call - Business - Hire Employees, grupo 7FA27AF4; computadora 7F441294:2073/207C/2084. Falta la llamada o el uso del ordenador, respectivamente. No confundir con Contratar directamente sobre un Sim, que sí tiene escena. |
| Abrir negocio en solar comunitario propio desde computadora | `OpenOwnedBusiness.Run` abre inmediatamente `BusinessUI.OpenOwnedCommunity`. | Es la adaptación autorizada del flujo de compra/apertura de TS2. El original 7F441294:207F contiene tres llamadas Animate Sim de uso del ordenador; la adaptación no solicita una animación de computadora. |
| Ajustar precio a todo desde la caja | `RegisterPrice.Run` abre inmediatamente el panel de precios. | El flujo original 7F4A60B2:102E contiene Animate Sim, nodo 6, referencia 56 de STR#81: `a-attraction-scopeRoom`. Falta ese gesto; no se atribuye erróneamente una animación de portapapeles a este caso. |
| Recoger una compra de mercancía común | `FixtureMotion.Pick` retorna sin escena cuando el expositor no es uno de sus tipos compatibles. `Market.TakeForBasket` retira el artículo y `CustomerBasket.EnsureCarry` coloca la bolsa y activa su transporte. | Falta una recogida del producto según altura, equivalente a `a-buyObject-high/med/low`. Sí hay recogidas especiales para las vitrinas y frigoríficos alimentarios compatibles, percheros y vitrinas de mascotas. La bolsa tiene animación/postura de transporte: no es ausencia total de animación del comprador. |

No se incluye «Cerrar definitivamente negocio» entre los casos originales confirmados solo porque el código sea inmediato: falta resolver por separado su equivalencia exacta con el cierre definitivo del original. Tampoco se presume que poner/quitar etiquetas de venta o abrir cualquier panel necesite una animación.

## Sociales animadas mediante sustituciones genéricas

Estas interacciones **sí tienen animación**, porque se ejecutan mediante `SocialInteractionA` con la clave `Chat`. El hueco es la escena original de OFB, no una ausencia total de movimiento.

| Interacciones | Qué ejecuta el mod | Escena original disponible |
|---|---|---|
| Venta básica | Charlar de TS3 | Social 7F862133; `soc-sell-basic-*`, ambos participantes y resultados. |
| Venta agresiva | Charlar de TS3 | 7FAFBCC0; `soc-sell-hardSell-*`. |
| Ofrecer descuento | Charlar de TS3 | 7F582072; `soc-sell-discount-*`. |
| Deslumbrar | Charlar de TS3 | 7FC25194; `soc-sell-infatuate-*`. |
| Manipular | Charlar de TS3 | 7F9D77CB; `sales-manipulate-*`. |
| ¿Puedo ayudarle? | Charlar de TS3 | 7FF1DF47; `soc-sell-mayIHelpYou-*`. |
| Mostrar este producto | Charlar de TS3 y selección lógica del producto | 7F53EAC7; fases de propuesta/mostrar, con `soc-sell-AskShowObject-*` y `soc-sell-showObject-*`. Sugerir ropa reutiliza esta sustitución mediante `ClothingSuggestionSocial`. |
| Animar | Charlar de TS3 y aplicación del efecto temporal | 7F182A34 Boost Mood; `soc-cheerUp-*`, aceptación/rechazo de ambos Sims. |
| Discurso motivacional | Charlar de TS3 y bonificación temporal de insignias | 7FCECBBD; `soc-motivateSpeech-*`. |
| Red / Red de poder | Charlar de TS3 y creación de contactos | 7F182A83 Network, con sus gestos y respuestas. |
| Transmitir conocimientos: cuatro ramas | Conversaciones Chat de TS3 con progreso por intercambio | 7F629EAA Pass Along Reward Knowledge; el original también es conversacional. Falta portar su repertorio/coreografía, no existe un vacío completo de animación ni debe inventarse una escena exclusiva distinta del diálogo original. |
| Peticiones de influencia | Charlar de TS3 al pedirlo; después encola una tarea nativa animada | 7FD1A4B4 Social - Influence Sim. El hueco está en la petición/reacción original; limpiar, reparar, cocinar y las otras tareas nativas sí están animadas. |

Fuentes actuales: `BusinessSocial.cs:36/121`, `BusinessPerkRuntime.cs:111`, `BusinessPerkLesson.cs:22/43`, `BusinessInfluence.cs:20`. Los resultados jugables de las ventas y extras pueden funcionar aunque su presentación use Chat.

## Otras observaciones y exclusiones

- El examen de mercancía genérica usa `ViewObjects` de TS3 en ciertas condiciones y un bucle temporizado; no reproduce los ciclos originales `a-browse-high/med/low-*`. La espera de ayuda usa desplazamientos y una reacción Shrug de TS3, en vez de los ciclos `a-needHelp-*` del original. Son coberturas visuales parciales.
- `WindowShop`, la consideración de entradas y el examen de mascotas contienen esperas `LoopIdle`/temporizadas. No se declaran aquí faltas de una escena exclusiva sin resolver antes el flujo original de cada objeto. La impresión del ticket y la compra de la mascota sí llaman a sus grafos porteados.
- `SalonOfferSocial` usa Chat para ofrecer el servicio. La escena principal de peluquería sí está porteada; queda por contrastar la separación exacta de propuesta/inicio para no contar dos veces fases que ya contiene.
- «Enseñar insignia» usa Chat. No se confunde con «Transmitir conocimientos»: su equivalencia como interacción propia de OFB requiere otra comprobación antes de atribuirle clips originales concretos.
- «Consultar negocio con el gerente» utiliza `Phone.Call` y «Memoria numérica» encola `PushCallChat`: **sí están animadas**. Que su menú inicial sea inmediato no las convierte en ausencias.
- Contratar directamente sobre un Sim, ¡Somos una piña!, Evaluar humor/deseo y Buscar objetivo tienen grafos originales conectados. Se excluyen de la lista de ausencias; sus últimas correcciones visuales siguen pendientes de validación en el juego.
- Caja, reposición, los flujos principales de restaurante, percheros/probadores/espejo y el servicio principal de peluquería tienen escenas conectadas. Recoger compras abandonadas llama al PickUp nativo; fabricar en estaciones de TS3 encola sus interacciones nativas. No son funciones carentes de animación.

Prioridad por impacto visible: escenas de empleados y renuncia; técnicas de venta y los tres extras con escena social definida; recogida/examen genérico; trámites de teléfono/computadora y variantes de conversación. No se han implementado cambios durante esta auditoría.
