# Extras y bolsas: candidata 0.33.2

Se conserva la sesión original en `D:/TS3_Modding_Build/OFB/perks_bags_0_33_2/session/`, con hashes en `capture.json`. El export contiene 43 977 entradas. El informe de ErrorTrap es un registro de correcciones de objetos fuera del mundo; no demuestra por sí mismo una excepción gestionada de OFB.

## Lo observado

- Dos intentos de Manipular, de Pablo Martinez a Leighton y Liliana, terminan incompletos y con cancelación por script. El aviso anterior `sales-ready` se emitía aunque la sincronización nativa hubiese fallado: `BeginSocialInteraction` llama al hook de final de preparación también después de un fallo de ruta/sincronización.
- Una suma por debug de 60 puntos deja 61 puntos. Se registran dos aplicaciones de reputación. No hay evidencia de ejecución de los demás extras; el registro anterior no guardaba las adquisiciones ni el estado completo de sus niveles. No se consideran verificados por ausencia de errores.
- Ocho cobros registrados terminan `Commit / None: OK`.
- Cuatro clientes distintos abandonan después de más de una hora simulada esperando, sin que empiece su cobro. Sus estados muestran espera sin cajero/registradora asignados. Este abandono por impaciencia es legítimo y se conserva; no se eliminan sus consecuencias ni se fuerza una compra.
- La única entrada ERROR es `ShoppingBag.ExitCarry`, al retirar la bolsa durante una visita al probador: una petición de estado sobre el controlador de transporte produce `SacsErrorException`.

## Reparación

La actividad de examinar se cede antes de entrar en la sincronización social nativa. Se conserva la oferta y se espera, con límite de cinco minutos simulados y guardas de generación/cancelación, a que termine la limpieza de la actividad anterior. La creación del receptor nativo ya no cancela esa actividad mientras el juego bloquea ambos Sims. Solo se activa la atención cuando sigue presente el receptor correcto y ninguno de los Sims tiene un motivo de salida. Un fallo nativo nunca se convierte artificialmente en una venta aceptada. Si no termina la conversación, la oferta válida puede reanudarse.

Al retirar la bolsa se limpia únicamente su propio controlador, sin solicitar otro estado que pueda ceder ejecución sobre una capa ya desconectada. Se conservan la retirada de uso y la liberación de postura; no se destruye el controlador de otra actividad.

Se completa la conservación de bolsas durante la compra de mascotas, coches y tickets y durante los huecos de cola o idles nativos de una visita con compra pendiente. Otras actividades nativas conservan su comportamiento. Abandonar compra ahora comprueba también la identidad del recibo y vuelve a validar tras las operaciones que pueden ceder ejecución; una orden vieja no puede desechar una cesta renovada. Son protecciones adicionales: la traza no demuestra que cada bolsa vista por el usuario proceda de esos casos.

Se añaden trazas de adquisición de extras, puntos y niveles por Sim, influencia y duración de mejoras, resultado de ventas/sincronización, expiración de paciencia y retirada de bolsa. No hay mensajes nuevos para el jugador: se conservan las 23 tablas de idiomas completas.

## Validación y límites

`tools/verify_perks_bags_0332.py` ejecuta los métodos de producción de relevo social, postura y limpieza con límites nativos simulados, controles negativos que deben fallar y las pruebas existentes de efectos e influencia. Conserva la auditoría del export original. El gate general exige las 59 suites y la compilación contra las referencias reales del juego.

Se mantienen idénticos el modelo de extras, sus costes, probabilidades, influencia, reglas de paciencia, fidelidad, cobro e inventario. La candidata sustituye solo S3SA; los otros 5093 recursos, incluidas las 23 STBL y los grafos/animaciones, deben ser idénticos a 0.33.1. No modifica saves. Las pruebas gestionadas no ejecutan el motor de rutas, la sincronización ni el render de TS3; falta reproducir los casos en el juego con esta candidata.
