# Extras e interacciones — candidata 0.33.4

Base: 0.33.3, confirmada por el usuario para Manipular y Venta básica. Esta entrega conserva el permiso de la oferta durante el Test del receptor social nativo. No cambia sus probabilidades, interés, paciencia, bolsas, precios ni transacciones.

## Árboles y desbloqueos

| Rama/nivel | Función o interacción |
|---|---|
| Dinero 1–5 | Cinco premios monetarios originales; no se transmiten. Sin nueva interacción social. |
| Conexiones 1–2 | Reputación inicial en nuevas relaciones; conserva la aplicación única aprobada sobre la relación de TS3. |
| Conexiones 3 | Hablar… / Red. Importa los conocidos elegibles del destinatario con la bonificación original. |
| Conexiones 4 | Memoria numérica: acceso a residentes desconocidos mediante el selector del mod y llamada nativa. No modifica globalmente la agenda de las demás llamadas de TS3. |
| Conexiones 5 | Hablar… / Red de poder sustituye a Red; bonificación 15 en vez de 5. |
| Percepción 1 | Evaluar… / Humor; bandas originales −50/−15/15/50. Observación del actor, sin conversación que interrumpa al cliente. |
| Percepción 2 | Evaluar… / Deseo; obtiene o consulta el token de producto deseado, compartido con ¿Puedo ayudarle?. No estima el deseo a partir del precio más conveniente. |
| Percepción 3 | Buscar objetivo, sobre el propio Sim. Selección por −Shopping + fidelidad + ánimo, misma habitación, excluyendo clientes ya examinando un producto; resaltado nativo de TS3 aprobado. |
| Percepción 4 | Mejora pasiva de las ventas; conserva los valores anteriores. |
| Percepción 5 | Ventas… / Manipular; conserva la reparación 0.33.3. |
| Motivación 1 | Capacidad de influencia con tres amigos virtuales adicionales; no crea amistades. |
| Motivación 2 | Hablar… / Animar; +50 de ánimo durante 180 minutos. |
| Motivación 3 | Hablar… / Discurso motivacional; un nivel temporal de insignia durante 180 minutos, sin escribir experiencia. |
| Motivación 4 | Duplica la influencia obtenida por deseos nativos cumplidos, en moneda separada. |
| Motivación 5 | ¡Somos una piña!, sobre el propio Sim; escena y megáfono originales, tres ciclos, beneficio único cercano y coste del ejecutante. |
| Venta al por mayor 1–5 | Descuentos originales de la rama; sin nuevas sociales. |

Transmitir… aparece como árbol propio al existir una rama enseñable. Permite Conexiones, Percepción, Motivación y Venta al por mayor. No debe confundirse con Enseñar insignia ni aparecer en Ventas… o en un menú genérico de negocio. Los nombres nuevos se toman de EP3 en los 22 idiomas equivalentes; griego está redactado expresamente. Las 23 tablas conservan el resto de sus entradas y el localizador numérico seguro de 0.30.3.

## Transmitir

Ambos Sims deben ser adultos humanos y estar en el mismo solar. Se permite a miembros de la misma unidad doméstica, o al propietario enseñar a su gerente presente. El profesor conserva sus extras y ninguno gasta puntos. Se enseña el siguiente nivel que le falta al alumno y que el profesor posee.

El usuario aprobó usar relación de TS3 >25 y contar intercambios de conversación completados. El contador de 100 unidades procede del bucle original, pero una unidad del motor de TS2 y un intercambio de TS3 no tienen la misma duración real. Cada intercambio de TS3 está acotado a cinco minutos simulados tras sincronizar a ambos participantes. El progreso se guarda en TalentData.PerkStudies, separado por alumno, profesor, rama y nivel. Una interrupción conserva el avance; fallo de ruta, rechazo, cambio de mundo o cancelación no lo incrementan. Un nivel aprendido termina la secuencia. Se muestran medidores nativos propios sobre ambos participantes sin retirar medidores ajenos.

La aceptación se toma antes de conversar: el aumento de relación de la charla no convierte en aceptada una lección inicialmente rechazada. La relación y las necesidades sociales que produce la conversación son las del motor de TS3; no se han añadido medidores de relación diaria/de por vida.

## Aceptación de sociales aprobada

| Acción | Condiciones de aceptación |
|---|---|
| Transmitir y Animar | Relación >25. |
| Red / Red de poder | Relación >25 y ánimo del destinatario >−20. |
| Discurso motivacional | Relación >0 y ánimo >−20. |

Los umbrales son estrictos. La disponibilidad de una interacción y su aceptación son pasos diferentes: una social puede ofrecerse y ser rechazada. Solo una conversación terminada y aceptada aplica el extra y sus costes. Los costes conservan las seis necesidades equivalentes autorizadas; TS3 no tiene Comodidad.

## Escena original del megáfono

Se convierten CRES/GMDC, dos materiales y textura originales. El prop privado usa una fábrica BaseGame, rig ponderado y ambas mallas de detalle; no incluye la sombra plana del objeto donante. Se portan Start, tres Loop y Stop del Sim, la pose original del megáfono y sus aliases de edad. Los eventos originales 100/101/102 ocultan, sujetan en la mano derecha y retiran el accesorio en sus fotogramas originales.

Persona 7F01EC29, BHAV 23BE, nodo 23 incrementa local1 y lo compara con 3. El mod anterior repetía los ciclos indefinidamente y recompensaba en cada uno. Ahora ejecuta tres clips elegidos al azar; aliases de estado distintos permiten repetir el mismo clip sin redundancia SACS. El beneficio se aplica una vez al terminar, en la misma habitación y dentro del alcance 5 de BCON 2045. El ejecutante pierde necesidades a razón de 180/hora durante la escena. Se mantiene la comprobación original de riesgo con cuatro necesidades críticas por debajo de −75, dentro de las seis equivalentes disponibles.

Los grafos son finitos, HoldAllPoses=9, con salida explícita y sin fundido del prop a su pose de identidad. Cancelar o descargar el mundo resetea y libera únicamente el controlador y accesorio propios. La adquisición que cede ejecución también está protegida contra una descarga concurrente. No se roba un objeto que el Sim ya sostenga.

También se convierten a-assess y a-attraction-scopeRoom para las dos observaciones. Las voces y pisadas originales no están convertidas; la candidata porta cuerpo, accesorio y eventos. El resaltado nativo aprobado dura cinco minutos simulados y se retira al cambiar de objetivo o descargar el mundo.

## Evidencia y límites

Originales y resultados aislados: D:/TS3_Modding_Build/OFB/perk_interactions_0_33_4. Los originales provienen de la instalación local de TS2 Legacy, EP3/EP9, con TGI y SHA-256 conservados en research. Pass Along: Persona 23CD/23CE, objeto social GUID F08B2DB5/grupo 7F629EAA y controlador de recompensas 7FFD6D58. El avance original no se deduce de un mod que acelere la enseñanza.

verify_perk_interactions_0334.py ejecuta métodos reales de producción con fronteras nativas controladas, controles negativos, lectura independiente de CLIP/JAZZ y validación de ambos LOD. Reejecuta las pruebas de ventas 0.33.3, bolsas e influencia. El gate general conserva 59 suites. Los informes distinguen estos resultados de una prueba del juego real.

No se presenta como igualdad audiovisual o de motor literal: quedan las adaptaciones expresamente aprobadas, la agenda ampliada mediante selector propio, sonidos originales pendientes y diferencias de duración/efectos de conversación de TS3. Hace falta observar en TS3 el ciclo de los medidores, el agarre del megáfono, los tres ciclos y la cancelación. La persistencia se verifica aquí por valores serializados y atributos del modelo, no mediante una partida binaria nueva cargada en TS3.

## Comprobación en juego

Con ofbdebug on, usar el buzón para obtener puntos y desbloquear los niveles necesarios. Revisar Hablar…, Evaluar…, Buscar objetivo y Transmitir…; cancelar una lección y reanudarla. Probar ¡Somos una piña! con un Sim de manos libres y espectadores cerca/lejos. El registro conserva PERK_LESSON, PERK_STUDY, PERK_SOCIAL_REJECTED, PERK_SCOPE_MARK, PERK_RALLY_PHASE, PERK_MEGAPHONE_ATTACHED/HIDDEN y PERK_RALLY_COMPLETE.
