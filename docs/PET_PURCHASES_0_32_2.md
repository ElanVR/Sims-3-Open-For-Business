# Compras de mascotas 0.32.2

La sesión guardada en `D:/TS3_Modding_Build/OFB/pet_trace_review_20261105_0523` muestra catorce finales de `Browse` para Perrerías tras pedir ayuda. El controlador genérico rechaza mercancía de mascotas. Otras once consideraciones especializadas terminan sin `PET_NPC_BASKET`; el usuario confirma que la barra llega a llenarse sin bolsa ni vaciado.

La fábrica de `TakeNpc` pedía `ElanvrOFBPetSaleToken` con `ProductVersion.EP5`. El `CreateProductKey` nativo forma una clave OBJD usando el grupo derivado de esa versión. El NGMP del paquete resuelve el nombre a un OBJD que existe solamente en grupo 0, mientras las vitrinas visibles sí usan el grupo EP5. Se corrige únicamente la solicitud del token a `BaseGame`; los animales siguen requiriendo ¡Vaya fauna!.

`RetailConsideration.CreateBrowse` selecciona mascota, ropa o producto normal en los tres puntos de entrada: selección automática, regreso de ayuda/venta y escaparate. La conversación de venta también cancela el `PetShopBrowse` anterior. Se conservan el interés y el bonus pendientes, ocultando la barra durante la aproximación y reiniciándola solo al llegar al destino.

`PetShopBrowse` conserva bolsa/caja y comprobaciones de fondos y capacidad. Respeta una recogida cancelada y registra un resultado terminal; `PET_TOKEN_FACTORY_FAILED` distingue un fallo técnico de un rechazo. El cierre de consideración también se ejecuta al fallar las precondiciones de una continuación. Solo quien adquirió una reserva puede liberarla.

Los animales técnicos tenían acciones autónomas `PetStartle` en cola. `PetDisplayWait` toma un contador nativo de autonomía y lo devuelve en `finally`, conservando otros propietarios del contador y el permiso meta anterior. La propiedad del bloqueo persiste con la interacción. Al entrar y durante la espera retira solo acciones autónomas ajenas del animal técnico perteneciente a esa vitrina. No suscribe callbacks ni toca mascotas adoptadas o separadas del expositor. El diagnóstico agrega `PET_DISPLAY` sin generar animales ni iniciar acciones.

Las pruebas específicas ejecutan los métodos de compra, retorno, reposición y transacción; el recorrido de barra llena hasta bolsa/vaciado; cancelaciones, capacidad, cambio de mundo; el bloqueo de exhibición y su limpieza; la consideración real con continuación de mascotas. Los controles negativos reintroducen el grupo erróneo y la continuación genérica y deben fallar. La clave de la ficha se comprueba contra NGMP/OBJD del paquete y `CreateProductKey` descompilado. Las rutas, render y serialización reales siguen pendientes de prueba en TS3.

La candidata conserva 4850 recursos: solo cambia S3SA; los otros 4849 recursos y las 23 STBL son idénticos a 0.32.1. No introduce textos visibles, cambios de precio, assets, catálogo ni modificaciones de la partida. La instalación exige TS3 cerrado y conserva el paquete anterior fuera de Mods.
