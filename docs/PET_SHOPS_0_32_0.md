# Tiendas de mascotas y catálogo — 0.32.0 candidata

Esta entrega combina las vitrinas de mascotas con la identidad de catálogo solicitada en el otro chat. Requiere Los Sims 3 ¡Vaya fauna! para crear, mostrar y comprar gatos y perros. La partida no se modifica durante la instalación.

## Vitrinas y comportamiento

Se incorporan los expositores originales «Gato loco» y «Perrerías» de Los Sims 2 Mascotas. Cada uno cuesta §222 en Comprar y tiene 16 presets. Mallas, rig, slots y sombras comparten el marco COORDINATES; el frente del objeto y la aproximación del comprador no reciben giros adicionales. Los paneles de vidrio conservan su material invariante y las variantes usan el compositor nativo.

La mascota expuesta es un Sim técnico real, separado de la mascota adquirida. Conserva su raza y sexo en la partida; no envejece ni se incorpora al hogar del cliente mientras permanece en la vitrina. Los Sims técnicos no cuentan como visitantes del negocio. Cancelar el selector retira exclusivamente los candidatos temporales.

- **Comprar, con un Sim seleccionable:** se aproxima al frente, abre el selector con vista 3D y permite escoger especie, raza, sexo y nombre. Tras aceptar, valida de nuevo hogar, dinero, propiedad, stock y capacidad; cobra directamente y entrega una mascota nueva al hogar. No añade esta compra a la cola de caja. La compra exitosa vacía la vitrina; cancelar mantiene lo expuesto.
- **Clientes autónomos:** primero llegan a la vitrina y entonces consideran la compra. Utilizan la animación original de adulto o niño, una ficha interna en la bolsa y el cobro existente en caja. No se llevan el mueble ni el animal técnico.
- **Hogares residentes inactivos:** una compra pagada queda pendiente hasta activar su hogar. Se confirma la incorporación sin un segundo cobro; rechazarla o quedarse sin capacidad devuelve el importe. El traspaso y sus reintentos se registran para evitar entregas dobles.
- **Clientes sin hogar jugable:** completan una venta comercial simulada; no generan nuevos animales residentes.
- **Reponer:** mantiene la vitrina original, utiliza la interacción y animación de reposición del mod, calcula el coste con el valor mayorista §200 y aplica los descuentos existentes. La vitrina inicial de un negocio propio vende por §230 al margen normal del 15%; el precio público de referencia es §399. Los negocios públicos sin dueño reponen automáticamente.
- **Gestión:** Examinar, Comprar, Ajustar precio, Ajustar precio para este tipo de artículo, Mostrar objeto, Reponer y Cambiar raza para vender usan sus condiciones correspondientes. El ajuste de precio reutiliza el indicador original porteado, con bandas y precio personalizado. El cambio de tipo se limita a las vitrinas del mismo modelo en ese negocio.

Las compras reservadas también cuentan al comprobar el límite del hogar. Una devolución restaura la vitrina vacía original; si ya se repuso o cambió de propietario, conserva su mascota y compensa el valor mayorista capturado sin duplicar dinero. Retirar una vitrina de la venta conserva el mueble y su animal, y no se vuelve a marcar automáticamente.

## Catálogo e idiomas

La colección conserva su identidad y migra al nuevo icono sin fondo negro. Se añade el filtro «Los Sims 3™ Abren Negocios» y distintivos propios en las casillas del catálogo. El filtro reconoce TGIs exactos, incluidas las vitrinas EP5 y recolores; conserva las selecciones de expansiones nativas y retira los distintivos cuando una casilla se reutiliza para otro producto. No registra una expansión ficticia.

Los textos cubren los 23 idiomas de TS3. Se reutilizan los nombres, descripciones e interacciones originales de TS2 cuando existen, con adaptación explícita del griego y de mensajes específicos de TS3. Se conserva el formateador numérico que resolvió los cierres al cargar partidas en la 0.30.3.

## Investigación y diferencias deliberadas

La evidencia procede de los paquetes originales instalados de TS2, incluidas las rutinas de compra, reposición y activación del token. El contrato y sus hashes están en `D:/TS3_Modding_Build/OFB/pet_shops_0_32_0/research/original/CONTRACT.md`.

El selector ofrece raza, sexo, especie y nombre; no reproduce un editor completo de pelaje, cuerpo y personalidad de Crear una mascota. Usa la vista 3D estable del mod y las razas nativas de TS3. No se afirma equivalencia completa de esos controles con CAP de TS2.

El token de TS2 realiza su débito al activar el hogar. Aquí la caja ya cobra fondos reales al hogar inactivo: la confirmación posterior conserva ese pago para evitar cobrar dos veces. Esta diferencia es intencionada para el sistema financiero existente del mundo abierto.

## Comprobación en el juego

Las pruebas locales ejercitan los controladores y los métodos reales con límites nativos simulados, recursos originales y compilación contra las DLL del juego. No prueban el render, las rutas ni el guardado/carga del motor. La candidata necesita esa comprobación por el usuario.

En una partida de prueba: colocar ambas vitrinas; comprar y cancelar; cambiar raza; ajustar precio para una y para su tipo; permitir una compra NPC con caja; reponer; guardar y volver a cargar. Revisar también el filtro del catálogo, su combinación con otras expansiones y el cambio de casillas. `ofbdebug on` conserva las trazas `PET_*` junto al resto de procesos del mod; `ofbdebug off` las cierra.

La instalación conserva un respaldo exacto de la 0.31.4 fuera de Mods, renueva únicamente scriptCache y no abre ni sobrescribe archivos de partidas. No retirar el paquete de una partida que contiene objetos del mod sin usar su procedimiento de desinstalación.
