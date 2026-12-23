# Corrección 0.9.2 — paredes, bolsa durante el pago y atención al cliente

## Letreros murales

Se comparó el cuadro nativo `PaintingHomeSweetHome`, extraído de la instalación local de TS3. Las flags de pared por sí solas no describen toda la colocación: el letrero anterior todavía conservaba catálogo y proxy de un objeto de suelo, con la huella del pez mural sustituida manualmente.

Las dos variantes murales ahora clonan el catálogo y la clave de objeto del cuadro. Su VPXY conserva la huella `BCB855426D3CA668`, el rig y los slots `9F62100C49647016` y las referencias nativas de colocación. Los modelos y las texturas siguen siendo privados del mod. Se eliminan los presets del cuadro para conservar las texturas de TS2. Las mallas se alinean con el plano posterior del proxy nativo, Z = −0,4176, en ambos niveles de detalle. Se conserva la orientación ya corregida. Las variantes de suelo, estantería, techo y encimera conservan sus recursos.

**Al probar:** vende y vuelve a colocar el letrero Abierto/Cerrado para que TS3 cree sus componentes con la nueva base. Comprueba un nuevo cartel Agotado vendiendo otro objeto mural. Los carteles agotados existentes se pueden reponer antes; no hay que borrar los productos de la tienda ni la partida.

## Bolsa durante el pago

`Checkout.RunAuthorizedCheckout` retiraba expresamente la bolsa al empezar, antes de aproximarse a la caja. Se elimina esa retirada anticipada. La misma bolsa permanece durante la ruta, la sincronización y el tiempo de cobro; `Market.Sell` la retira cuando termina la liquidación. Una ruta, sincronización o liquidación fallida conserva la bolsa y la mercancía para reintentar.

## Atención del vendedor

La conversación nativa tiene dos interacciones: la del vendedor y la respuesta del cliente. El filtro del turno reconocía la primera como parte del negocio, pero la respuesta era un `SocialInteractionB` genérico y se cancelaba como una charla ajena. Ahora se crea una respuesta `BusinessSocialReceiver`, derivada del receptor nativo, dentro del espacio del mod. Ambas mitades sobreviven al filtro; las conversaciones ajenas siguen bloqueadas.

Al crear el receptor, Examinar y Esperar ayuda ceden su turno. Se conserva el producto y el interés del cliente para que continúe después. El temporizador de cinco minutos comienza después de la sincronización social, sin consumir el tiempo que el vendedor tarda en llegar. La aceptación, el descuento, el interés, la fidelidad y la experiencia conservan sus cálculos existentes y se aplican después de completar la conversación. El vendedor controlado recibe un mensaje de aceptación o rechazo; un fallo de conversación se informa y registra, en vez de aplicar una venta silenciosa.

Las animaciones siguen siendo las de la conversación nativa de TS3. No se han importado en esta corrección las animaciones específicas de cada técnica de TS2.

## Verificación y límites

Se ejecutan pruebas del método de pago, de los filtros de autonomía, de la postura y del receptor/sincronización social con dobles del simulador. Se comprueban los contratos reales de TS3 por reflexión y los recursos del paquete por lectura posterior. Se decodifican los vértices murales para contrastarlos con el cuadro nativo. Estas pruebas no ejecutan el motor de TS3: siguen pendientes la comprobación visual contra la pared y las animaciones en tu partida.
