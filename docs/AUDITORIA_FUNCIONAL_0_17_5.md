# Paridad funcional con Abren Negocios: revisión 0.17.5

16 de octubre de 2026. Alcance: funciones y reglas de juego. Las mallas,
texturas, audio y parecido visual de ventanas no se contabilizan como funciones
ausentes, salvo que falte una operación que necesita esa interfaz.

## Base comprobada

- Paquete instalado 0.17.5, SHA
  `7dae4c8aa5b2269d246682b42b404bb3510c6351c7ec9e80ee4f71abeb5f2ee1`.
- Todos los C# locales coinciden con el manifiesto de compilación instalado.
- Se releyeron y verificaron contra la instalación original los 698 recursos
  seleccionados en la auditoría de 0.16.0: 341 de EP3 y 357 de EP9, cero
  discrepancias. EP9 sirve de contraste con las revisiones posteriores del juego.
  Evidencia: `research/reference/port_audit_0_17_5_original_verification.json`.
- La auditoría de 0.16.0 se contrastó con los cambios de restaurante 0.17.x.
  Sus antiguos pendientes de bandeja, servicio grupal, propinas y accidentes
  ya tienen implementación; no se vuelven a enumerar como funciones ausentes.
- Se contrastó el [readme original de Maxis/EA conservado en este archivo](https://oldgamesdownload.com/manual/the-sims-2-open-for-business-windows-readme-english/),
  especialmente la protección de mercancía marcada y el inventario de compras
  autónomas con reembolso íntegro al rechazar una adquisición.

Esta es una auditoría de código y recursos seleccionados. No equivale a probar
toda la expansión ni los ejecutables nativos completos de TS2/TS3. No se calculó
un porcentaje de paridad. No se cambió la implementación ni el package.

## 1. Funciones que todavía faltan

| Función | Diferencia comprobada en el mod actual |
|---|---|
| **Negocio mixto** | `BusinessData.Kind` sigue siendo una sola categoría. El registro pide elegirla y `BusinessSession.Tick` ramifica entre tienda, restaurante, salón y local de entrada. Falta permitir todos esos servicios simultáneamente según los objetos y puestos disponibles. Tener varios negocios independientes por solar sí está implementado. |
| **Máquina Electrono/Bandatron** | `ChargeAdmission` cobra por permanencia en el solar. Falta la máquina con aceptación/rechazo del precio, consideración, uso físico y admisión vinculada a ese objeto. Original: grupo `7FFA8BDF`, entre otros `1014–1017`. |
| **Escrituras y traspaso** | La propiedad usa `RealEstateManager` de TS3. Cambiar responsable sólo permite otro miembro del mismo hogar. Faltan las operaciones comerciales de escritura, transferencia entre hogares, venta al público y sucesión completa de propietario. Original: `7F7C9489:1007/1008/100C/100D`. |
| **Llamar para comprobar negocios** | Hay gerente y simulación remota en el mundo abierto. Falta la llamada Check In de uno/todos los negocios y el cálculo/ciclo original de rendimiento remoto; no es suficiente activar `RemoteManagement`. Original: `7F2272AA:1009–100E`. |
| **Transmitir ventajas comerciales** | Existe enseñar insignias, pero no transferir conocimientos de ventajas a otro Sim con sus requisitos/progreso originales. Original: `7FFD6D58:1002`. |
| **Puesto de limonada comercial** | No hay controlador de preparar, vender, comprar, calidad y servicio por niño/empleado conectado al negocio. Original: grupo `7F9C13A1`, incluyendo `1008`. |
| **Recompensa del primer simoleón** | `Market.Sell` registra `FirstSaleAwarded` y una notificación; no entrega el objeto de recompensa. Original: global `7FD46CD0:04FE`. |
| **Comprar ropa sin negocio registrado** | `ClothingActions.CanShop` exige mercancía registrada, negocio abierto y `BusinessKind.Retail`. Falta la rama de compra de percheros comunitarios sin empresa del mod. Comprar/probar ropa en el negocio y los probadores ya tienen código. |
| **Revisar y rechazar compras autónomas pagadas** | Se entregan objetos a los inventarios nativos. Falta el inventario comercial de adquisiciones donde el jugador conserva/rechaza las compras autónomas y recibe el importe íntegro de la compra rechazada. `ReturnBasket` sólo resuelve compras sin pagar o compensaciones de operaciones fallidas. No es una devolución comercial libre de cualquier objeto usado. |

## 2. Funciones presentes que siguen siendo parciales o adaptadas

### Mercancía y clientes

- **Protección de mercancía:** Mark registra el artículo y añade interacciones
  comerciales. No instala una protección general contra las interacciones
  nativas de uso. Falta reproducir el bloqueo del original y cerrar la paridad
  de desgaste/depreciación de mercancía marcada.
- **Estado del producto:** `StockData.Crapness` entra en la fórmula de interés,
  pero no tiene asignaciones de deterioro/suciedad/rotura/calidad desde el objeto.
  En mercancía ordinaria queda en cero.
- **Conversaciones ordinarias:** `SocialFromRelationship` contiene la tabla,
  pero no hay una integración que la llame al cambiar la relación por una
  conversación normal. Las técnicas comerciales explícitas sí se aplican.
- **Crítico:** hay visita, observación, reseña y premio. La elección de un
  residente mediante una tirada del 18%, una reseña por apertura y la vigencia
  de su efecto no reproducen el ciclo completo original. El HUD oculta la
  reseña tras tres días, mientras ReviewScore sigue influyendo en población.
- **Bolsas abandonadas:** pile, contenido recuperable y recogida existen. No
  encontré temporizador de caducidad equivalente al ciclo original.

### Fabricación, insignias y reposición

- Las siete insignias y sus tablas están presentes; no son un sistema ausente.
- Falta la fabricación completa de flores, juguetes y robots por insignia:
  selección/recetas, materiales y costes, lotes de producción, resultados
  defectuosos/especiales y comportamiento comercial de sus productos.
- `RequestCraft` elige la primera interacción nativa válida de las estaciones
  soportadas; no conserva un encargo completo de producción por empleado.
- Las equivalencias de estación/robot de TS3 pueden conservarse, pero todavía
  necesitan reproducir las reglas comerciales que faltan. No se exige aquí
  importar una malla concreta para considerar implementada una función.
- La enseñanza de insignias consiste en conversación y concesión de práctica
  limitada; falta el proceso original de instrucción con sus condiciones y
  progreso continuo.
- Reponer mercancía fabricada busca una unidad por nombre de catálogo y
  accesibilidad; falta equivalencia exacta de variante/calidad y tratamiento
  seguro de mercancías que son personajes, como robots.

### Ventajas, empleados y gerente

- Las cinco ramas y sus 25 niveles existen. Dinero/proveedores y partes de las
  otras ramas están conectados. Faltan los efectos exactos de influencia,
  motivación, discurso, Rally Forth y networking/percepción donde hoy se usan
  incrementos directos, enfriamientos y diálogos adaptados.
- El mod no implementa el sistema de puntos de influencia de TS2.
- Contratar, asignar, salarios, descansos, renuncia, indicador y uniforme están
  presentes. La satisfacción y la urgencia de necesidades usan condiciones y
  ritmos propios del adaptador; faltan todos los estados laborales originales.
- El gerente tiene prioridades propias, incluida la caja; no reproduce toda
  la tabla de decisiones de gerente `7FD46CD0:0162`.
- Diseñar un uniforme comercial compartido no está implementado: actualmente
  se selecciona un atuendo ya existente de cada empleado.

### Salón de belleza y ropa

- El salón cobra un servicio y utiliza `StylingStation.GetMakeover` de TS3.
  Faltan el ciclo de cosmetología, resultados/fallos y reacciones del original,
  ligados a su insignia. El resultado lo determina el sistema de TS3.
- Los percheros y probadores tienen comprar, probar, sugerir, cambiar/planear
  ropa e interacciones de pareja. No se consideran ausentes.
- Su selección de atuendo y categorías utiliza TS3; ropa interior se agrupa con
  pijama. STR/personalidad y consecuencias sociales se adaptan a relaciones,
  rasgos, embarazo y celos de TS3.

### Restaurante

Ya existe código para recepción, carta/decisión y fidelidad, acompañamiento,
mesas/grupos, pedidos, cocina con bandeja/campana, recogida/servicio por camarero,
agua/carta sentado, barrera grupal antes de comer, propina, caída de bandeja,
huida/persecución/reprimenda, rondas adicionales, cuenta y limpieza.

Lo que falta para identidad funcional exacta:

- Reproducir todo el contexto de citas/grupos, deseos/miedos y recuerdos de TS2.
  Se emiten eventos de restaurante de TS3; no es la emulación de esos sistemas.
- Completar equivalencia de entradas del motor: Comfort usa ánimo y la falta
  de fondos se integra mediante factura nativa de TS3. Recetas, consumo y
  limpieza tienen pipelines nativos; sus resultados no son automáticamente
  idénticos por compartir el flujo comercial.
- Validar los casos reales completos del servicio nuevo. No afirmar que falta
  una bandeja o una interacción sólo porque todavía necesite una corrección.

La investigación original no exige una animación independiente de pagar en
caja para restaurante: su cuenta dirigida transfiere presupuesto. No se debe
añadir una caja como requisito de restaurante por confundirlo con tienda.

## 3. Qué requiere pruebas reales, aunque tenga implementación

La candidata 0.17.5 pasó 21 suites específicas; no ejecutaron el renderizado,
SACS, rutas ni CAS reales. Siguen pendientes la T pose intermitente y las
transiciones nuevas. Eso es validación de implementación, no una función
comercial adicional que falte portear.

También deben comprobarse: restaurante grupal completo y varias rondas,
accidentes/huida, probadores, empleados de otros hogares, compras dirigidas,
guardado/carga con transacciones pendientes, varios solares a la vez, cambios
de hogar y propiedad, viajes y retirada del mod. Una prueba pendiente no se
declara un fallo confirmado.

## 4. Prioridad propuesta

1. Negocios mixtos y protección/estado de mercancía; afectan al núcleo actual.
2. Máquina de entradas y ciclo propio del salón de belleza.
3. Ventajas, instrucción, reglas de empleados y gerente/Check In.
4. Fabricación, reposición exacta de fabricados y puesto de limonada.
5. Escrituras/traspasos, inventario de compras autónomas, ropa comunitaria y
   recompensa del primer simoleón.
6. Cerrar las adaptaciones del restaurante y sus sistemas sociales, junto con
   validación real de persistencia y de los flujos ya implementados.

## Referencias del código actual

`BusinessModel`, `BusinessUI`, `BusinessSession`, `Market`, `Registry`,
`BusinessSocial`, `EmployeeManagement`, `Crafting`, `TalentBadges`,
`CustomerBehaviour`, `CustomerRules`, `CustomerReview`, `CustomerBasket`,
`ClothingInteractions`, `ClothingRetail`, `ClothingOutfits`,
`RestaurantService`, `RestaurantPeers`, `RestaurantCourses`,
`RestaurantSocialEvents`, `RestaurantAccounting`, `RestaurantInvoices`.

La evidencia de recursos originales sigue en
`research/reference/port_audit_0_16_0.json`; sus pendientes de restaurante se
actualizan expresamente en este documento.
