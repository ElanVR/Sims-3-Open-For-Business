# Extras e influencia — candidata 0.33.0

Esta entrega sustituye las aproximaciones de Conexiones/Motivación de 0.32.4 por efectos personales y persistentes. La auditoría `AUDITORIA_EXTRAS_0_32_5.md` describe el estado anterior. La comprobación local no equivale a haber probado las escenas en TS3.

## Comportamiento

| Rama | Niveles 1–5 |
|---|---|
| Dinero | Ingresos únicos de 1.000, 2.500, 10.000, 20.000 y 50.000. No se registran como ventas o beneficios operativos. |
| Conexiones | +5 y después +10 al conocer a alguien; Red social presenta los conocidos del interlocutor con +5; Memoria numérica permite seleccionar residentes desconocidos desde un teléfono; Red supersocial eleva el bonus de presentación a +15. |
| Percepción | Evaluación por cinco bandas de ánimo; informe del producto deseado; Buscar objetivo se inicia en el propio Sim y compara disposición de compra, fidelidad y ánimo; se conserva el modificador de ventas del 30 % y Manipulación con sus costes y penalizaciones. |
| Motivación | Capacidad de influencia calculada con tres amigos virtuales adicionales; Animar produce +50 de ánimo durante 180 minutos; Discurso motivacional eleva temporalmente un nivel las siete insignias durante 180 minutos; Influencia ilimitada duplica puntos ganados por deseos; ¡Somos una piña! eleva necesidades del público de la misma habitación a costa de las propias. |
| Mayorista | Se conservan los descuentos inicial de 10 % y por niveles de 12/15/19/24/30 %, compartidos por compra mayorista y reposición. |

Las relaciones existentes se registran antes de adquirir extras: no se conceden bonos retroactivos. Las visitas comerciales dejan de otorgar reputación por negocio. Dos interlocutores con extras no suman dos veces el mismo bonus. Red social no tiene el anterior límite de dos/cinco conocidos ni el enfriamiento inventado de un día.

El discurso no añade experiencia de insignia, no cambia sus umbrales y no acelera permanentemente su aprendizaje. Su plazo absoluto se guarda y expira sin tener que completar otra interacción. Animar conserva también su plazo para recuperar solamente el tiempo restante al cargar si TS3 ha descartado el moodlet personalizado.

## Influencia

Se guarda en `TalentData.InfluencePoints`, separada de la felicidad de toda la vida. Los deseos prometidos realmente completados generan `floor(recompensa / 5)` puntos, con mínimo 1 para una recompensa positiva; Influencia ilimitada duplica esa cantidad. Esta escala es una adaptación a las recompensas de deseos de TS3 autorizada por el usuario. No se escuchan simultáneamente los eventos de condiciones cumplidas y deseo completado. Las notificaciones repetidas del mismo nodo no duplican el crédito.

La capacidad asciende de 2.000 a 10.000 con 0/1/3/6/12 amistades vivas humanas. Simplemente influyente suma tres amistades exclusivamente a ese cálculo. No crea Sims ni relaciones. La opción personal Influencia muestra puntos y capacidad.

El menú sobre otro Sim contiene las órdenes siguientes, ejecutadas mediante tareas e interacciones nativas válidas:

| Orden | Coste |
|---|---:|
| Limpiar | 2.500 |
| Reparar | 2.000 |
| Cuidar el jardín | 2.000 |
| Servir una comida | 2.500 |
| Hacer mis deberes | 2.000 |
| Hablar, apreciar, entretener | 500 cada una |
| Gastar una broma, coquetear, jugar | 1.000 cada una |
| Abrazar, besar, pelear | 1.500 cada una |

Las órdenes sociales permiten elegir un tercer Sim. Los deberes pertenecen al Sim que da la orden. Se comprueban las restricciones nativas y las guardas de mercancía antes de cobrar. Si la cola rechaza la acción inicial, se devuelve el importe. Limpiar, reparar y jardinería buscan la siguiente tarea hasta agotarla; las demás órdenes ejecutan una tarea. Un fallo nativo termina el encargo, sin reintentos ilimitados ni un plazo artificial de tres horas. La retirada del mod cancela sus encargos y retira sus efectos temporales.

## Necesidades y presentación en TS3

Adaptaciones expresamente autorizadas: una sola relación de TS3 en lugar de relación diaria/de por vida; deseos de TS3 y moneda separada; omisión de Comodidad, inexistente en TS3; estado de ánimo nativo de +50 durante tres horas para Animar.

Animar cuesta 25 de Energía y 25 de Social; Discurso cuesta 35 de Energía y 20 de Social; Manipulación mantiene 35 en las seis necesidades equivalentes. ¡Somos una piña! añade 20 a las necesidades equivalentes de los espectadores y aplica un coste de 180/hora a las propias mientras funciona. Cuatro necesidades por debajo de −75 activan la comprobación nativa de muerte; el último 5 de la tabla original no se interpreta como una probabilidad de muerte del 5 %.

La representación utiliza sociales, teléfono y animaciones nativas de TS3. Rally usa una reacción de ánimo de TS3: no se ha porteado en esta entrega la escena visual de megáfono de TS2 ni su barra personal de influencia. Tampoco se añaden órdenes de expansiones de TS2 que no tienen tarea equivalente, como escribir un trabajo de fin de curso. Estas diferencias de presentación/alcance no se presentan como un port visual 1:1.

## Localización y evidencia

Se importan los 25 nombres y 25 descripciones originales de TS2, además de las etiquetas originales de influencia. Griego usa traducción propia; cuatro descripciones que el original dejó vacías en chino tradicional se traducen expresamente. Las otras cadenas nuevas se traducen a los 23 idiomas. La ruta numérica de localización que corrigió el crash de 0.30.0 se conserva intacta.

`tools/verify_perks_0330.py` contrasta las cifras directamente con los paquetes originales EP3/EP9, incluyendo costes de influencia identificados en los BHAV de prueba de cada orden. Las pruebas ejecutan los controladores de producción con un límite de motor controlable, separado en otra DLL, y rechazan cuatro mutaciones deliberadas: bonus de red incorrecto, experiencia permanente de discurso, doble ganancia de deseo y coste de orden incorrecto. Esto no ejecuta el motor de rutas, el render ni la persistencia binaria real de TS3.

La candidata modifica S3SA y las 23 STBL. Los otros 5.070 recursos de 0.32.4 deben permanecer idénticos; no se sustituyen mallas, animaciones de ropa, UI de mascotas, catálogo ni fuentes globales. Faltan pruebas de juego de guardado/carga, aceptación y salida de cada social, llamadas a desconocidos y órdenes con rutas reales. No se modifica ninguna partida durante la instalación.
