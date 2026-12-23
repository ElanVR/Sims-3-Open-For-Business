# Candidata 0.19.6 — instalada, pendiente de prueba en TS3

## Solicitud activa

El usuario reportó problemas de compras de ropa en solares comunitarios ajenos al hogar activo: algunos NPC compran el mueble; comprar para sí se cancela antes del selector; comprar para otro deja bolsa pero no pasa a caja. Pidió conservar negocios privados. Añadió el ZIP D:/TS3_Modding_Diagnostics/clothing_0_19_5/20261019_125836_155.zip durante la revisión.

El ZIP tiene 12 archivos: recopilacion.json y 11 XML. Registra un checkout exitoso de Tamara Donner (198), paid=True/failures=0, y un UI accepted kind=Style actor=29207. No contiene el intento fallido de compra del hogar activo. Auditoría guardada en research/clothing/diagnostic_20261019_125836_155.json. No afirmar que demuestra el motivo exacto de esa cancelación.

## Cambios productivos

- Interactions.Browse Test/Run rechazan stock.Clothing e instalaciones de ropa como objetivo. Market.TakeForBasket rechaza además ClothingRetail.IsFixture(stock.Display) antes de cualquier cambio. Así una interacción vieja/genérica no mete el perchero en la cesta.
- BusinessSession.IsReserved: solo los catálogos PublicClothing+stock.Clothing ilimitados omiten la reserva lógica de todo el stock por otro visit.Stock. La reserva física ClothingRackUse sigue exclusiva. Reservas finitas/privadas conservadas.
- ClothingCommunity.Refresh repara un registro genérico existente de un perchero libre y visible de tienda pública sin propietario: flag Clothing, unidad base/nombre/precio y RecoverStock. No recupera muebles vendidos en transacciones ya finalizadas.
- ClothingCommunity.QueuePlayerCheckout nuevo: solo comprador seleccionable con cesta, visita vigente y solar comunitario (no residencial/world), negocio abierto y familia no propietaria; inicia BeginCheckout existente. Incluye tiendas sin propietario y visitas a negocios comunitarios de otra familia. Es idempotente y excluye NPC.
- ClothingBuy/ClothingBrowse tras compra del jugador: mantener carry, liberar lease del perchero y llamar al handoff. Privado sigue en Browsing con su flujo anterior. No se cambió código de checkout, animación ni transacción.
- ClothingActions.Affordable comprueba el precio real del parcel público por categoría o total unitario*quantity privado. Browse público deja que selector y Take validen ese presupuesto real.
- Trazas buy: begin, route, admisión/reserva, categoría/destinatario, selección inválida y public purchase begin checkout. Versiones Bootstrap/ClothingDiagnostics/ModRemoval 0.19.6.

## Verificación

- Assembly 0.19.6.0 compilada contra local_refs.
- 48 suites PASS; gate build/clothing_0_19_6_tests.json + stamp.
- Nueva suite ClothingPublicPlayerShopping: 53 comprobaciones. Ejecuta métodos productivos extraídos sin cambios: ClothingBuy.Run, ClothingActions CanShop/Affordable/selector/GetAndTake, ClothingRetail.Take, BusinessSession AdmitPlayer/Find/IsReserved/BeginCheckout y helper QueuePlayerCheckout. UI/animación/world/dispatch final son límites simulados. Pago nativo conserva sus regresiones anteriores.
- Casos: sí/otro en tienda pública y privada, tienda comunitaria de otra familia, propietario no compra propio stock, reserva lógica NPC pública/física, presupuesto total, categoría barata, cancelación, cierre/cambio de mundo, stock finito y queue idempotente tras liberar perchero.
- BrowseFlow/RetailFlow regresiones nuevas impiden compra genérica de stock de ropa o mueble, incluso con clasificación antigua. UI 114 y layout 2132 comprobaciones de 0.19.5 conservadas. Resto de caja/restaurante/ropa/retirada PASS.

## Entrega

- Release D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.6
- SHA256 c6d3d15546fc05af267ac8f979baf08cf59f858a02032bce420dcbdfa2c65873
- 1724 recursos; solo script cambia. Los 1723 demás byte-idénticos a 0.19.5, incluyendo UI, imágenes, mesh, rig, CLIP, JAZZ.
- Fuentes cambiadas: Bootstrap, BusinessSession, Market (solo guard de recogida), Interactions (Browse), ClothingCommunity, ClothingInteractions, ClothingDiagnostics y ModRemoval. No fuentes nuevas.
- INSTALADA, ausencia de TS3/TS3W comprobada. Copia y hash verificados en D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package. Hash anterior 0.19.5 7adf97f82591d26c219f646013dbf0b6ad790176613176caabd15956ba22e4f3. Registro installation.json en el release.
- Sin control de Windows/TS3, sin matar procesos, sin tocar partidas/cachés y sin ejecutar el juego.

## Siguiente paso

El usuario debe contrastar en TS3 comprar para sí y para otro en una tienda comunitaria, paso a caja/pago, percheros permanentes y una compra privada habitual. Si falla, ofbcloth dump y colector del release clothing_0_19_6. No presentar pruebas locales como validación visual de TS3.

Docs: docs/ROPA_COMUNITARIA_0_19_6.md (LEEME). Tools verify_clothing_0_19_6.py/build_clothing_0_19_6.py. No usar subagentes ni control de Windows: el usuario realiza pruebas del juego.
