# Contratación directa, mercancía e indicadores — 0.33.7

## Contratar sobre un Sim

`Negocio… → Contratar` aparece en candidatos humanos con residencia válida, desde adolescente, ajenos a la unidad propietaria y sin otro contrato OFB o rol reservado. Conserva las restricciones del proyecto sobre hogares ocultos, turistas, servicios y solares residenciales. Requiere que ambos estén en el solar del negocio y que el actor sea propietario autorizado. El límite sigue siendo ocho empleados.

La referencia primaria es EP3/EP9 `7F01EC29:2372/2373`, el objeto social `7F710547`, sus BHAV, BCON y STR#, conservados con hashes en la etapa de investigación. `1002 Set Result` compara la relación diaria con BCON1002:0=10. Adaptaciones autorizadas: relación nativa TS3 ≥10; una sola modificación +10 al aceptar o −4 al rechazar. La necesidad Social cambia por separado: propietario +10/candidato +5 al aceptar, −4/−8 al rechazar.

La ruta y sincronización utilizan `SocialInteraction.BeginSocialInteraction` con receptor propio, no una conversación Chat seguida de otra animación. Hay cuatro clips originales OfferJob (dos participantes y dos resultados), dos grafos finitos y una sola secuencia por intento. La aceptación muestra el perfil de contratación existente con ese único candidato preseleccionado, sus insignias, habilidades y salario. No vuelve a sortear todo el barrio ni contrata al cerrar el perfil. Si tenía ocupación, se muestra la confirmación original antes de perderla.

El contrato se crea después de completar y liberar la escena nativa mediante `Market.Hire`, conservando reserva de plaza, salario, insignias y renuncia nativa a carrera/profesión. El nuevo empleado queda presente y sin tarea asignada. La retirada de su antiguo rol de cliente, devolución de compras pendientes y activación laboral se difieren hasta finalizar las colas; cancelar o rechazar conserva el empleo y restaura la bolsa del cliente. Se revalidan generación, negocio, capacidad y candidato después de las esperas y modales.

## Acciones directas sobre mercancía

Se elimina el menú adicional de «Gestionar mercancía». Los objetos presentan directamente «Poner a la venta»/«Retirar de la venta» y «Cambiar precio». Marcar no abre otro diálogo. Cambiar precio abre el panel visual de franjas y precio personalizado existente. Los importes mostrados y aplicados respetan el descuento mayorista y el redondeo del negocio; cancelar no cambia el precio.

Las vitrinas de mascotas conservan su ajuste especializado y no reciben una segunda definición de precio. Las acciones de reposición existentes permanecen en sus objetos/carteles/percheros. Los artículos en cestas sin pagar, devoluciones pendientes y vitrinas reservadas no pueden perder su fuente de reposición al retirar la venta. Las entradas antiguas guardadas se retiran por tipo y se agregan de manera idempotente.

## Esfera de empleados

Se conservan mallas, ocho LOD, cuatro estados de ánimo y visibilidad de la 0.31.0. La esfera utiliza el mismo slot humano y desplazamiento que `PlumbBob.ParentTo`: `Sim.ContainmentSlots.RightCarry`, `(0.097,1.58,-0.113)`. En humanos el plumbob nativo utiliza este anclaje, distinto del PlumbBobSlot de mascotas. Ya no depende de b__Head__. La llamada nativa no ocupa el slot ni fuerza bind pose; el controlador permanece exclusivamente en la esfera. No modifica el plumbob seleccionado ni muestra indicadores a NPC públicos sin dueño.

## Localización y comprobación

Seis etiquetas/diálogos se incorporan o actualizan en las 23 STBL. Contratar, advertencia de empleo, incorporación y límite proceden de las tablas originales en 22 idiomas; griego es explícito. «Cambiar precio» conserva el rótulo español solicitado y utiliza el original en los demás idiomas. El ejecutable numérico del localizador 0.30.3 queda idéntico.

La verificación ejecuta los controladores de contratación y mercancía, el compromiso compartido de precios, el ciclo de vida de indicadores y el perfil de un solo candidato. Incluye cancelación, rechazo, cambio de mundo/negocio, capacidad, cestas, callbacks y controles negativos. Relee cuatro clips, dos grafos y 688 fotogramas a 30Hz; los contactos propios y del otro Sim se resuelven en la escena fuente y se conservan pies físicos. La reconstrucción del ANIM mantiene limitaciones de muestreo y objetivos fuente que no siempre son alcanzables por completo; las métricas se guardan, no se presentan como render confirmado. Audio, mezcla nativa, contacto visual y variaciones de altura/morfología siguen pendientes de comprobación en TS3.

La entrega contiene 5128 recursos y 210 fuentes: S3SA y 23 STBL reemplazados, cuatro CLIP/dos JAZZ añadidos y 5098 recursos anteriores idénticos. Conserva las correcciones de caja, bolsas, salidas y Rally de 0.33.6. No modifica partidas.
