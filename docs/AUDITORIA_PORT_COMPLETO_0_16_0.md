# Qué falta para completar Abren Negocios en TS3

> Revisión histórica. La auditoría funcional vigente de 0.17.5 está en
> `AUDITORIA_FUNCIONAL_0_17_5.md`. Los antiguos pendientes de bandeja/servicio
> grupal/agua/propinas/accidentes de restaurante ya tienen implementación.

**Auditoría del 14 de octubre de 2026 — paquete instalado 0.16.0 candidata.**

## Base de la revisión

Se comparó el código actual, los manifiestos del paquete y la investigación de la instalación original de TS2 Legacy Collection. El SHA-256 del paquete instalado coincide con la release 0.16.0: `267428d8a006c68948b39708fda487c5194d8a0e2810d173e41df8d593404004`. Los 104 archivos C# actuales coinciden con los hashes del manifiesto de compilación.

Además de los BHAV/BCON/Lua ya extraídos para clientes, restaurantes, ropa e insignias, esta revisión leyó directamente 341 recursos seleccionados de EP3 y 357 de EP9: máquina de entradas, ventajas, empleados, teléfono, escrituras, limonada, fabricación y crítico. Los identificadores y hashes están en [la evidencia de esta auditoría](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/research/reference/port_audit_0_16_0.json>).

Esto es una auditoría de implementación y recursos. No se ejecutó TS3 en este turno ni se descompiló íntegramente el ejecutable nativo de TS2. Una función presente en código puede necesitar una prueba dentro del juego; eso no equivale a una función ausente. Las notas de versiones antiguas contienen pendientes ya resueltos y no se tomaron como estado actual.

## Resumen

El núcleo de la tienda está implementado y su pago fue confirmado por el usuario en la 0.11.7. También existen restaurante, ropa/probadores, herramientas mayoristas, fidelidad y las siete insignias. **El paquete completo todavía no reproduce toda la expansión 1:1.** Los vacíos mayores están en negocios mixtos, entradas de pago, propiedad/traspasos, gestión remota original, ventajas y fabricación. Restaurante y estilismo conservan partes adaptadas al motor nativo de TS3.

Se respeta la elección previa de usar equivalentes nativos de TS3 para objetos y criaturas exclusivas. Usar un plumbot, por ejemplo, es una equivalencia autorizada; reproducir sus recetas y reglas comerciales sigue siendo un trabajo distinto.

## 1. Funciones que faltan

| Sistema | Qué falta | Evidencia actual |
|---|---|---|
| **Negocios mixtos sin elegir una clase** | Un controlador que permita vender productos, atender restaurante, ofrecer cambios de imagen y cobrar entrada en el mismo negocio según objetos/servicios disponibles. | `BusinessData.Kind` es una única clase; `ChooseKind` sigue siendo obligatorio. `BusinessSession.Tick`, restaurante y ropa condicionan sus flujos a esa clase. Cambiar de clase cierra el negocio y exige terminar visitas. |
| **Máquina de entradas Electrono/Bandatron** | Su objeto, controles, animaciones, evaluación de si merece la pena pagar, barra de consideración y admisión vinculada a la máquina. | El mod tiene `VenueEntry` sobre el solar y cobro proporcional en `ChargeAdmission`. No tiene controlador/objeto de máquina. El original tiene el grupo `7FFA8BDF`, timers de cobro, uso físico y Lua de clientes Bandatron. |
| **Escrituras y traspaso comercial** | Escritura física; transferencia a otro Sim/hogar; venta de la escritura/negocio y devolución al público, conservando o ajustando los datos correspondientes. Resolver también la sucesión al desaparecer el propietario. | TS3 compra el solar mediante `RealEstateManager`. `BusinessUI.Owner` sólo cambia el responsable dentro del mismo hogar. Si se pierde la propiedad, `Market.Tick` desregistra el negocio. Original: `7F7C9489` incluye Transfer Ownership, Sell Back To Public y Set Price. |
| **Seguimiento original al gerente** | Llamar para comprobar uno/todos los negocios, completar la llamada y aplicar la evolución/cálculo de ingresos remotos original. | Hay gerente y gestión a distancia con ventas físicas en el mundo abierto. No se implementa el protocolo Check In de `7F2272AA:1009–100E` ni los Lua Calculate Remote Payout / CalcRemoteCallComplete. Es una adaptación económica explícita. |
| **Transmitir ventajas comerciales** | Enseñar una ventaja de negocio a otro Sim con las condiciones y progreso originales. | Sólo existe enseñanza de insignias. Original: controlador de ventajas `7FFD6D58`, CT - Pass Knowledge Test Tree. |
| **Primer simoleón enmarcado** | Objeto de recompensa y su entrega original. | El primer cobro marca `FirstSaleAwarded` y publica una notificación; no crea el objeto. Original: global `04FE`, Business - Award First Simolean Reward. |
| **Puesto de limonada integrado** | Preparar, vender y comprar limonada, calidad mala/buena, operación infantil/empleados y efectos comerciales. | No hay controlador de limonada en el mod. Original: `7F9C13A1` y sus interacciones Make and sell / Buy / Sell / Employee. Un objeto equivalente de TS3, si se usa, necesita esta integración. |
| **Compras comunitarias de ropa sin negocio registrado** | Comprar en un perchero comunitario sin un registro comercial del mod, con las tarifas/rama correspondientes. | `ClothingActions.CanShop` requiere mercancía registrada, negocio abierto y `BusinessKind.Retail`. La limitación está también documentada en 0.15.0. |
| **Inventario de compras y devoluciones después de pagar** | La vista original de adquisiciones y el reembolso íntegro al rechazar/eliminar una compra conforme a sus reglas. | Se entregan objetos reales al inventario personal/familiar de TS3. Los retornos implementados pertenecen a cestas sin pagar o a compensación de una operación fallida; no son el sistema original de devolución de compras pagadas. |

## 2. Sistemas existentes que aún no son equivalentes completos

### Clientes y mercancía

Ya existen motivo de compras, interés por precio/fidelidad, varias compras por cesta, bolsas y pile, agotado inmediato, colas por caja, ayuda, abandono, fidelidad periódica, escaparates y crítico visitante. No corresponde volver a listarlos como ausentes.

Pendientes concretos:

- **Estado real de la mercancía:** `StockData.Crapness` entra en la fórmula original de interés, pero no encontré ninguna asignación que alimente ese campo con rotura, suciedad, deterioro o calidad del objeto. En las compras ordinarias queda a cero.
- **Conversaciones comunes:** existe `SocialFromRelationship` con la tabla original, pero no se llama desde una integración que traduzca las conversaciones ordinarias al interés de compra. Las técnicas comerciales explícitas sí cambian interés/fidelidad.
- **Protección de artículos a la venta:** el marcado no instala un bloqueo general de uso, desgaste o depreciación. Se añaden las interacciones del negocio mientras permanecen las interacciones nativas del objeto. El [readme de Maxis/EA](https://oldgamesdownload.com/manual/the-sims-2-open-for-business-windows-readme-english/) confirma el bloqueo de uso de mercancía marcada en el original.
- **Bolsas abandonadas:** hay recuperación de contenido y pile; faltan la caducidad y la animación exacta de arrojar la compra original.
- **Crítico y reseñas:** el visitante, observaciones, publicación y premio están implementados. La elegibilidad, frecuencia y vencimiento completos no lo están: se elige un cliente residente mediante una tirada, se limita a una reseña por apertura y el HUD oculta la reseña después de tres días, mientras `ReviewScore` sigue alimentando la población. La placa actual es un certificado mural equivalente de TS3.
- **Clasificación y personalidad:** las listas de productos se adaptan a categorías/precios de TS3; rasgos, LTR y estado de ánimo sustituyen personalidad, STR y motivos de TS2. No es la misma evaluación del motor original.

### Ventajas y empleados

Las cinco ramas y 25 niveles existen. Dinero y descuentos tienen implementación; proveedores también está conectado a Comprar y a reposición. Falta revisar/portear todos los efectos particulares, especialmente:

- Influencia sencilla/ilimitada: no existe un sistema de puntos de influencia equivalente. Los niveles se usan para mejoras de motivación/enfriamiento.
- Animar, discurso y Rally Forth: usan una conversación nativa, incrementos de satisfacción/necesidades y un coste fijo de energía. No reproducen íntegramente el efecto, alcance, duración, sonidos y secuencias originales.
- Conexiones/percepción: el networking, reputación y consultas existen, pero sus cantidades, selección de contactos y presentación son adaptaciones. Las consultas se muestran en diálogos de texto.
- Gerente: cumple puestos con prioridades nuevas, incluida preferencia por caja. No ejecuta toda la tabla original de decisiones de gerente (`0x0162`).
- Empleados: contratación, asignación, salarios, descanso, renuncia, uniforme y esfera sobre la cabeza existen. Satisfacción y urgencias usan condiciones y ritmos propios de TS3; falta equivalencia completa de los estados salariales/laborales del original.
- **Diseñar uniforme**: hoy sólo se elige uno de los atuendos existentes del empleado. No hay creación de uniforme comercial compartido con el flujo original.

### Insignias y fabricación

La 0.16.0 contiene las siete insignias, umbrales originales, tablas de progreso y símbolos +/++, además de los botones Habilidades/Insignias. Su presencia no completa fabricación:

- Las estaciones usan recetas y requisitos nativos: inventos, esculturas, nanites/chips/plumbots y flores. Faltan los árboles originales de fabricación por insignia, costes, producción en serie, productos defectuosos y resultados especiales de flores/juguetes/robots. No se ha reconstruido íntegramente el comportamiento de los productos originales.
- `Crafting.RequestCraft` selecciona la primera interacción nativa elegible; no guarda una orden de producción equivalente completa por empleado/estación.
- Reposición de un objeto fabricado busca una unidad por nombre de catálogo y accesibilidad; falta identificación exacta de variante/calidad y entrega segura de bots-personaje como mercancía.
- Enseñar insignias sigue siendo una conversación seguida de una concesión de práctica limitada. Falta el sistema original de instrucción.
- Faltan los tokens de bonificación, recuerdos/deseos y el secuenciador completo de efectos/sonidos de obtención. El aviso visual conserva el arte original, pero el fundido/proyección se adapta al HUD.
- La observación de actividades nativas usa intervalos de medio minuto Sim; las habilidades equivalentes de TS3 no son las mismas de TS2.

### Restaurante

Ya existen podio y cocina con modelos originales, recepción, carta física de pie, acompañamiento a mesa, pedidos, cocina, entrega del camarero, consumo sentado, cuenta, propinas, limpieza, consideración con simoleón y fidelidad.

Lo pendiente es:

1. **Cocinar y servir por grupo con bandeja/campana y props originales.** Ahora se cocina una porción y el camarero entrega cada plato por separado. Un comensal puede comenzar a comer antes de que se atienda a sus compañeros.
2. Escenas originales completas de bienvenida, preparación/pase de cocina, servicio de mesa, lectura/bebida sentada y agua, propina y pago. Comer y transportar/limpiar platos usan pipelines nativos de TS3.
3. Caída de bandeja, reacción conjunta y sus props: las probabilidades y consecuencias existen; la escena física se sustituye por colocar un plato en el suelo y resolver al grupo.
4. Salir sin pagar: hay regla y multa; faltan huida/captura y efectos originales en recuerdos, cita y salida en grupo.
5. Reglas sociales de grupo/cita y todos los canales faciales y audio originales.

Las recetas/comida equivalentes de TS3 están autorizadas. La factura nativa al no haber fondos y el uso de ánimo para sustituir Comfort son diferencias deliberadas del adaptador; no deben presentarse como reglas idénticas de TS2.

### Salón de belleza

Hay servicio pagado y resultado mediante `StylingStation.GetMakeover`, con cambios de fidelidad para éxito/fallo. Falta el flujo propio de Ug-No-More: resultados, animaciones, reacciones, probabilidades y efectos relacionados con la insignia del original. Actualmente el resultado lo determina el sistema de estilismo de TS3, no una reimplementación de cosmetología de TS2. El uso de una estación nativa es una equivalencia de objeto aceptada.

### Ropa, animaciones y UI

- Cuatro percheros, sus versiones vacías, dos probadores, prendas/paquetes y banquito infantil ya están porteados. Comprar, sugerir, probar, cambiar/planear ropa, ñiqui ñiqui, ir a por un bebé y unirse tienen código y escenas. Las últimas correcciones de orientación y selección requieren confirmación en TS3; **no se declara que esas interacciones falten**.
- Elegir ropa usa CAS/picker de TS3, no el diálogo original. Ropa interior se agrupa con pijama. Rostros, audio, normales animadas de morph y el pulso de la bombilla moderna siguen pendientes o aproximados.
- Caja/pago/reposición tienen animaciones y props originales convertidos; no se deben reemplazar por falta de paridad de otras áreas. Las conversaciones de venta/gestión siguen usando Chat y el cartel de apertura usa genericSwipe; faltan sus escenas específicas.
- El tracker, contratar, precios, ventajas, carta e insignias ya usan arte original en widgets de TS3. Falta equivalencia total de ventanas secundarias, popups, hover/atajos y del catálogo inferior. Parte de la configuración y consultas continúa en ObjectPicker/diálogo nativo. La validación visual debe hacerse en el juego.

## 3. Contenido del pack y equivalentes ya elegidos

No se ha recreado Bluewater Village con sus solares, familias ni el catálogo entero de muebles, decoración, arquitectura y CAS de EP3. Tampoco están convertidos todos sus sonidos o efectos.

Esto es contenido adicional al sistema comercial. Inventario personal, ascensores y otras funciones que ya existen en TS3 pueden conservar su equivalente nativo conforme a la elección del usuario. Lo mismo ocurre con Servo/robots y estaciones: no considero obligatorio importar cada malla de TS2, pero sus funciones comerciales y resultados específicos necesitan una equivalencia definida para cerrar el alcance.

## 4. Qué falta probar, aunque ya exista código

Las 68 suites de 0.16.0 validan reglas, contratos administrados y recursos. No ejecutan el renderizado, SACS, routing ni CAS reales de TS3. La última candidata sigue con `in_game_tested=false` y `complete_one_to_one=false` en su manifiesto.

Pruebas pendientes relevantes: panel/símbolos de insignias, probadores después de las últimas correcciones, varios negocios a la vez, gerente remoto, compras dirigidas, fabricación/estilismo, grupos de restaurante, guardado/carga en fases intermedias, viajes/cambio de hogar y retirada del mod. No se afirma que fallen por estar pendientes.

## 5. Orden propuesto para continuar

1. Negocios mixtos y protección/estado de mercancía: diferencias transversales que afectan lo que ya existe.
2. Bandejas y servicio grupal de restaurante; terminar y validar probadores actuales.
3. Máquina de entradas y salón de belleza.
4. Ventajas, transmisión de conocimiento y gerente con su flujo original.
5. Fabricación y enseñanza; escrituras/traspasos, primer simoleón, limonada y devoluciones.
6. Animaciones/sonidos/UI restantes y validación de persistencia/compatibilidad.

## Referencias locales del mod

Los hallazgos anteriores se apoyan en [BusinessSession.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/BusinessSession.cs>), [BusinessUI.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/BusinessUI.cs>), [BusinessSocial.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/BusinessSocial.cs>), [Market.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/Market.cs>), [Registry.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/Registry.cs>), [Crafting.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/Crafting.cs>), [EmployeeManagement.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/EmployeeManagement.cs>), [RestaurantNative.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/RestaurantNative.cs>), [RestaurantFlow.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/RestaurantFlow.cs>), [RestaurantAccounting.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/RestaurantAccounting.cs>), [ClothingInteractions.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ClothingInteractions.cs>), [ClothingOutfits.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ClothingOutfits.cs>), [CustomerReview.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/CustomerReview.cs>) y [las notas de insignias 0.16.0](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/docs/INSIGNIAS_0_16_0.md>).

**Esta auditoría no cambia el script, el paquete instalado ni las partidas.**
