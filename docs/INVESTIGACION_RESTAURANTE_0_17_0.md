# Investigación y alcance del restaurante 0.17.0

## Evidencia original

Se consultaron los BHAV, BCON, STR#, ANIM, CRES, GMDC y TXMT locales de la instalación de TS2 Legacy. Las selecciones están en `research/restaurant`, `research/restaurant_completion/animations/sources.json` y `research/restaurant_completion/assets/assets.json`. Se extrajeron recursos selectivos; no se duplicó la instalación completa.

El servicio original mantiene una mesa/grupo, prepara una bandeja y resuelve la entrega antes de la comida conjunta. La campana y la bandeja pasan por referencias de cocina y mano distintas; cambiar sólo el mesh sin cambiar la referencia de animación produce desplazamientos. Los nombres de huesos externos del ANIM usan CRC32 no reflejado, polinomio 04C11DB7, semilla FFFFFFFF, sin XOR final, sobre ASCII en minúscula. TS3 utiliza otro hash.

Los objetivos IK de cocina se resuelven contra el CRES animado de la cocina; después de recoger la bandeja, contra el CRES de la bandeja y el hueso de la mano animada. Los eventos 161 y 171 que muestran el resultado están en el clip del objeto cocina. El servicio coloca comida en el evento 131, no por un temporizador ni por terminar cualquier animación.

La lectura sentada y el agua tienen variantes adulto/niño y mesa/barra. El agua es un pedido con identidad original 1000 y no una receta cocinada. Dar/recibir propina, caída de bandeja y reprimenda utilizan dos actores reales en la misma escena. Los billetes y props tienen sus tiempos de aparición y referencias propios.

La cuenta dirigida original transfiere el presupuesto; no tiene una animación separada de pagar en caja. No se reutilizó el protocolo de tienda para el restaurante. Las rondas adicionales deben preservar la deuda de las anteriores.

La práctica corporal del camarero por mesa usa la tabla 36, 28, 19, 13, 10, 6, 0, 0, 0, 0 centésimas del nivel actual (`7FE2EAAA:1000/101D`). La persecución mantiene la ventana de 45 minutos, proximidad de tres casillas y multa de 200 de las reglas originales. El adaptador emplea rutas y habilidades reales de TS3.

## Integración con TS3

Cada actor sincronizado ocupa la cabecera real de su cola. La pareja mantiene enlaces recíprocos, StartSync iniciador/receptor, espera Routed y finaliza mediante FinishLinkedInteraction/WaitForSyncComplete. Las operaciones que pueden ceder el simulador no se colocan en bloques finally. Un único JAZZ inicia los actores de cada escena sobre un reloj común.

Las bandejas transportadas usan un controlador privado que conserva máscaras, metadatos IK y controladores del carry nativo. Los objetos que caen tienen una referencia independiente al suelo. Los objetos de cocina/mesa se colocan en sus slots exactos. Los accesorios efímeros pertenecen a la visita, para retirarlos al recuperar un guardado interrumpido.

El pedido, plato, estado de entrega y recibo son persistentes; los drivers y acciones son temporales. Una cancelación después de colocar físicamente todos los platos puede recuperar esa entrega, pero un clip terminado sin platos no puede inventarla. Las decisiones de quemado, accidente y propina se conservan y no se vuelven a sortear por reintento.

## Comprobaciones locales

Se compila el código con las bibliotecas reales del juego. Las suites de bandeja, propina y varias rondas ejecutan métodos de producción y la transacción real con dobles en los límites del motor. Se comprueban interrupciones, platos desplazados, barrera grupal, pagos repetidos, falta de fondos, platos gratis y acompañantes que no repiten pedido.

La auditoría de recursos lee los CLIP/JAZZ/rig/mesh serializados: tiempos comunes, actores/flags, eventos originales, valores finitos, residuales de mano, paletas e inversas de skin, ranuras nuevas y ausencia de geometría de sombra heredada. La verificación de package compara cada recurso después de empaquetarlo. Se exige que todas las fuentes protegidas de la tienda sean idénticas a 0.16.0 y que sólo cambien el script y el rig/RSLT aditivos de cocina entre los recursos anteriores.

Estas comprobaciones no ejecutan el simulador TS3. No prueban por sí solas rutas, SACS, transición de posturas, efectos de terceros, carga de una partida real ni la apariencia visual. El manifiesto conserva `runtime_pass=false` y `complete_one_to_one=false`.

## Cobertura aún abierta

- Audio y morphs faciales originales sin convertir. Los eventos ANIM de sonido se han inventariado, pero no se entrega un banco de audio convertido.
- Deseos/miedos, recuerdos y puntuación de citas de TS2 no emulados íntegramente. Los eventos nativos de restaurante permiten que TS3 procese sus propios deseos/oportunidades.
- Comer y limpiar usan pipelines nativos. Las recetas, rasgos y habilidades son equivalentes de TS3; Comfort se adapta al ánimo. Falta validar visualmente todas las variantes.
- El niño que recibe la caída usa retarget de la reacción adulta sobre esqueleto infantil, no un clip original infantil distinto.
- Las visitas previas conservan su versión de servicio. Sólo nuevas visitas activan este servicio si sus recursos están disponibles.
