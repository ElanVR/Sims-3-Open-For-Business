# Menús, reposición y diagnóstico de bolsas — 0.34.4

La traza 38209D49 quedó congelada en `D:/TS3_Modding_Build/OFB/retail_recovery_0_34_4/logs/`, junto al informe ErrorTrap de correcciones de objetos. El juego ejecutaba 0.34.3.

## Menú duplicado

El método nativo `GameObject.RemoveInteractionByType` elimina la primera coincidencia y termina. StockControl.Bind eliminaba una y añadía dos, por lo que cada actualización de hábitats acumulaba otra entrada. Ahora recorre una copia del listado y retira todas sus definiciones anteriores antes de registrar exactamente Poner/Retirar de la venta y Cambiar precio. La limpieza nativa retira también su entrada del mapa de autonomía. Las definiciones ajenas se conservan.

Se revisaron los otros usos de eliminación durante registro: los menús que ya publicaban varias opciones vaciaban sus familias mediante bucles. La retirada de Reponer en hábitats se refuerza del mismo modo, para limpiar duplicados guardados. No se deduplican nombres traducidos ni se fusionan opciones con destinos distintos.

La prueba ejecuta el Bind real y ambos métodos de eliminación originales de EA, extraídos de la DLL: elimina 100 duplicados preexistentes, repite 250 registros, comprueba el mapa y la identidad de una interacción ajena. Son 256 comprobaciones; la variante antigua vuelve a fallar.

## Reponer mascotas

0.34.3 rechazaba la reposición mientras había una compra pendiente. Se separa ahora SmallPetLife por unidad: el hábitat conserva la vida protegida de su animal actual y BasketItem la de la mascota en custodia. Esto permite reponer antes del cobro sin sobrescribir la vida del animal anterior. El cobro restaura exclusivamente la mascota entregada. Una devolución usa el hábitat libre o el inventario del propietario; si no puede recuperarse, conserva la devolución pendiente sin destruir ni duplicar al animal.

Los pendientes de 0.34.3 migran su instantánea únicamente si coincide la referencia de la mascota real. Se consultan clientes de las sesiones, devoluciones pendientes y bolsas abandonadas. Una instantánea que no pueda atribuirse bloquea la reposición y deja una causa explícita en el diagnóstico.

El flujo nativo Stock.ParentPet también llama a SetBehaviorSMCStateActive y hace visible al animal; adquirir su controlador no sustituye esa activación. La reposición, devolución y entrega ahora establecen visibilidad y estado activo antes de iniciar el controlador. Las pruebas simulan esa frontera por separado para detectar la omisión anterior.

225 comprobaciones del adaptador real cubren los seis hábitats y derivados, compras simultáneas con reposición, migración antigua, instantáneas independientes, devoluciones con el hábitat ocupado, entrega y activación. Se rechazan variantes con el bloqueo antiguo, sin activación y sin la instantánea por unidad. El hormiguero y el resto de mercancías conservan su funcionamiento.

## Bolsas de la sesión

Los dos BAG_ABANDON de la traza tienen paciencia 0. Los BAG_QUEUE_EXPIRED correspondientes registran 61,0137 y 85,7344 minutos de cola; el segundo cliente tenía un intento de cobro interrumpido por BuffFailureState/BladderFailure del cajero. Los cobros terminados validaron inventario y pago. El desplazamiento al trabajo de otro cliente se aplazó, cobró correctamente y luego se reanudó. No se detecta en esos dos casos un abandono por una falsa compra completada o por rechazo de inventario.

Se conserva la paciencia original, incluido que se pausa durante el servicio. No se eliminan los abandonos legítimos ni se bloquean necesidades de emergencia para encubrir el diagnóstico.

## Alcance de validación

La DLL compila con las referencias reales. El gate completo tiene 59 suites; las nuevas fronteras simuladas no prueban render, rutas o guardado binario reales. El paquete sustituye solo S3SA y conserva los otros 5574 recursos, las animaciones y las 23 STBL. No añade texto visible sin localizar. La prueba dentro de TS3 queda pendiente.
