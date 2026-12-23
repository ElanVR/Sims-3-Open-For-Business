# Auditoría de extras de negocio contra TS2

Estado: investigación y comparación de 0.32.4. **No es una entrega ni certifica equivalencia 1:1.** Ninguna fuente de producción ni paquete instalado se modifica en esta fase.

## Evidencia primaria y alcance

`tools/research_perks_0325.py` extrae los BHAV/BCON de las instalaciones locales originales EP3 y EP9. Evidencia en `D:/TS3_Modding_Build/OFB/perk_audit_0_32_5/`: 109 recursos de EP3 y 113 de EP9, con hashes de los paquetes y de cada recurso. EP9 permite contrastar las reglas posteriores a OFB. Se conservan los operandos sin decodificar: su presencia no demuestra haber ejecutado ni interpretado el comportamiento completo.

Referencias principales:

- Global 7FD46CD0: BCON 0155 (identidades), 0156 (recompensas), 0159 (porcentajes), 0143 (influencia); BHAV 04D5 (relaciones), 04D6 (adquisición), 040F (capacidad de influencia), 0506 (reposición), 04FD (ascenso), 0217 (barra de compra).
- Controlador 7FFD6D58: cinco tablas de ramas y CT Set Reward.
- Persona 7F01EC29: evaluar ánimo/deseo, detectar comprador, discurso, animar, manipular y Rally Forth; incluye las pruebas y el cálculo de candidatos.
- Sociales 7F182A83 (Network), 7F182A34 (Boost Mood), 7FCECBBD (Motivational Speech), 7F9D77CB (Manipulation). La identificación de GUID se contrasta en el campo GUID del OBJD, no mediante coincidencias arbitrarias en otros campos.

El ReadMe original de EA confirma las cinco ramas y la obtención de puntos por rango: https://oldgamesdownload.com/wp-content/uploads/The_Sims-2_Open_for_Business_ReadMe_Win_EN.pdf . Los detalles numéricos se contrastan con los recursos locales, no se toman de resúmenes de terceros.

## Matriz de los 25 niveles

| Rama / nivel | Implementación 0.32.4 | Resultado de revisión |
|---|---|---|
| Dinero 1 | Pago único de 1000 | Importe coincide; revisar contabilidad auxiliar y adquisición transaccional. |
| Dinero 2 | Pago único de 2500 | Importe coincide; misma revisión. |
| Dinero 3 | Pago único de 10000 | Importe coincide; misma revisión. |
| Dinero 4 | Pago único de 20000 | Importe coincide; misma revisión. |
| Dinero 5 | Pago único de 50000 | Importe coincide; misma revisión. |
| Conexiones 1 | Suma 3 al entrar como primer cliente del negocio | Incorrecto: reputación debe intervenir en nuevas relaciones, también fuera de negocios. |
| Conexiones 2 | Fórmula genérica nivel × 3 | Incorrecto: no modela el segundo extra de reputación ni su alcance. |
| Conexiones 3 | Dos contactos, +3, solo clientes, enfriamiento de un día | Incorrecto: limita artificialmente la red del interlocutor. Revisar aceptación, relaciones preexistentes y ganancia original. |
| Conexiones 4 | Informe de presupuesto y fidelidad | Incorrecto: Head for Numbers corresponde al acceso telefónico a Sims desconocidos, con exclusiones nativas. |
| Conexiones 5 | Cinco contactos, +8 | Incorrecto: conserva un límite artificial; revisar cálculo original del bonus de Power Network. Su BCON Reward Tuning contiene 5/5 y 15/15, que deben interpretarse con Sub Add Relationships antes de trasladarlos. |
| Percepción 1 | Mensaje con hambre, energía y social | Parcial: no reproduce presentación, bandas ni pruebas originales de Assess Mood. BCON Assess contiene -50/-15/15/50. |
| Percepción 2 | Interés de compra y producto actual | Parcial: no equivale automáticamente a Assess Desire; contrastar selección del deseo y representación original. |
| Percepción 3 | Interlocución con cliente; selecciona mayor interés actual | Incorrecto/incompleto frente al cálculo y selección de Scope For Mark, que se inicia sobre el propio Sim. |
| Percepción 4 | +30 % a puntos de barra tras técnicas de venta | Efecto presente; falta demostrar equivalencia de orden, redondeo y efecto en resultados negativos con el BHAV 0217 y sus llamadas. |
| Percepción 5 | Venta persuasiva, decisión, pérdida de necesidades | Efecto presente; falta contrastar aceptación/costes/rechazo con la social original. No certificarlo por existir una rama Manipulate. |
| Motivación 1 | Descripción de ánimo/instrucción; sin capacidad de influencia | Incorrecto/ausente: Simply Influential afecta a la capacidad de influencia. |
| Motivación 2 | Satisfacción y social, restringido a empleados y negocio | Incorrecto: Boost Mood tiene efecto temporal. BCON original Mood Boost Tuning contiene 50 y 180 minutos, más costes independientes. |
| Motivación 3 | Satisfacción y social de empleados presentes | Incorrecto: debe producir aumento temporal de insignias. BCON Badge Boost Tuning contiene duración 180 minutos; no debe aumentar experiencia permanentemente. |
| Motivación 4 | Reduce enfriamiento de ánimos de 60 a 30 minutos | Incorrecto: Boundless Influence afecta a las ganancias de influencia. |
| Motivación 5 | Social sobre empleado, mejora fija de energía/hambre y -10 energía del dueño | Incorrecto: Rally Forth se inicia sobre el propio Sim, afecta a espectadores y tiene ciclos/costes/pruebas de riesgo propios. BCON original no equivale a esa suma fija. |
| Mayorista 1 | Descuento 12 % | Coincide con BCON 0159; falta comprobar todos los consumidores y quién aporta el nivel. |
| Mayorista 2 | Descuento 15 % | Misma conclusión. |
| Mayorista 3 | Descuento 19 % | Misma conclusión. |
| Mayorista 4 | Descuento 24 % | Misma conclusión. |
| Mayorista 5 | Descuento 30 % | Misma conclusión. |

La tabla original también contiene el descuento inicial de 10 %. `Market.WholesaleLevel` toma el máximo entre propietario, familiares/empleados presentes: el alcance debe contrastarse con el controlador original antes de considerarlo correcto. Retail, ropa, vehículos, mascotas, reposición y Comprar mayorista deben usar la misma regla validada.

## Fallos transversales identificados

`BusinessSocial.Test` exige que el actor sea propietario/empleado y que exista un negocio local incluso para funciones de los extras que deberían tener aplicación social fuera del comercio. Además exige una visita comercial válida para conexiones y percepción. La adquisición en UI corresponde a talentos del propietario mientras varios efectos leen talentos del actor. Hay que revisar sus identidades y la transmisión de conocimiento, no solo las cifras.

`BusinessSession.Admit` concede reputación por la primera visita a cada negocio; puede volver a modificar una relación antigua y omite relaciones nacidas fuera de ese flujo. Una corrección no debe conceder retroactivamente bonos a todos los conocidos ni crear conocidos al cargar una partida.

Las descripciones de Conexiones/Motivación reflejan varias adaptaciones incorrectas. Al corregirlas deben actualizarse las 23 tablas de idioma con las traducciones originales de TS2 cuando existan, además de revisar los árboles de interacción.

## Adaptaciones autorizadas por el usuario

1. Portear el sistema de influencia de TS2, con capacidad, puntos y órdenes; no sustituirlo por un bonus laboral.
2. Aplicar el bonus inicial de relaciones una sola vez a la relación nativa de TS3. No mantener dos medidores artificiales ni acumular bonus por visitas.
3. Usar deseos nativos cumplidos de TS3 para ganar puntos de influencia separados de felicidad de toda la vida. Boundless Influence duplica esa ganancia separada.

Todavía hay que fijar y comprobar la escala de ganancias, los eventos realmente completados, la capacidad original por amistades, los costes/aceptación de las órdenes y la UI. `kPromisedDreamCompleted` existe en la API nativa de TS3; `kDreamConditionsSatisfied` no debe asumirse equivalente a completar un deseo prometido ni utilizarse junto al anterior para duplicar créditos.

## Implementación y validación pendientes

Implementar el ciclo persistente de influencia, efectos temporales y los consumidores de cada extra; comprobar guardado/carga, cancelaciones, autonomía, otras unidades domésticas y localización. Se requieren pruebas contra las reglas originales antes de las 59 suites generales. Las suites anteriores de 0.32.4 no validan este sistema nuevo.

No hay candidata 0.32.5, cambios instalados ni pruebas de juego de estas correcciones. La versión instalada permanece en 0.32.4.
