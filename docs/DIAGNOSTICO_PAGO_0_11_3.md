# Pago: candidata 0.11.3 y diagnóstico

## Qué cambia

Las trazas reales de 0.11.2 contienen pagos correctos y pagos rechazados. En uno de los rechazados, la espera nativa de `Money` retornó tras recibir los eventos 301 y 201; faltaban 202 y 302. El código cerraba la escena en ese momento. La 0.11.3 mantiene esa misma escena hasta recibir los cuatro eventos reales. Espera como máximo 15 minutos del reloj del juego después del retorno nativo; si falta un evento, cancela el intento sin cobrar. También deja de esperar si se cancela la interacción, cambia la cesta o se descarga el mundo.

Se conservan el mesh, las texturas, los rigs, las animaciones, las interfaces y todos los otros 433 recursos del paquete 0.11.2. Los informes ahora tienen un búfer correctamente terminado para el escritor XML nativo.

Esta es una candidata compilada y comprobada fuera del juego. El motor nativo de TS3 aún debe validar el pago. Otros fallos documentados —SACS no logra cargar el controlador o una ruta es inaccesible— se registran por separado; no se consideran solucionados por esta espera.

El paquete normal no contiene el escenario automático de laboratorio ni cierra el juego automáticamente. Los comandos observan compras reales.

## Cómo probar

1. Reinicia TS3 después de instalar el paquete. Comprueba que la notificación diga **0.11.3**.
2. Carga tu partida de prueba y selecciona un Sim que esté **en el solar del negocio**. Abre el negocio, pon mercancía a la venta y asegúrate de que un propietario o empleado esté atendiendo la caja.
3. Abre la consola con **Ctrl + Mayús + C**. Escribe `ofbtest start 3` y pulsa Enter. Cierra la consola con Escape y deja correr el juego a velocidad normal.
4. Debe aparecer **«Diagnóstico de pago activo»**. Esto confirma que el comando inició la observación. Se guarda además un informe inicial `COMMAND_START_ACCEPTED`, aunque todavía no haya pagado nadie.
5. Deja que los clientes compren y paguen. La observación termina tras las compras requeridas, al detectar un fallo o después de 60 minutos del reloj del juego. El número del comando puede ser de 1 a 10.

## Comandos

| Código | Uso |
|---|---|
| `ofbtest start 3` | Inicia una observación nueva de tres pagos reales en ese solar. |
| `ofbtest start 1` | Observa un pago, útil para reproducir un cliente concreto. |
| `ofbtest status` | Muestra los contadores actuales o el resumen de la última prueba. |
| `ofbtest dump` | Escribe inmediatamente el estado del solar, las cajas, los Sims, las cestas y las etapas registradas, sin detener la observación. Úsalo cuando veas un atasco. |
| `ofbtest stop` | Termina la observación y escribe lo que haya ocurrido hasta entonces. La compra continúa según su lógica normal. |
| `ofbtest help` | Muestra la ayuda breve dentro del juego. |

No hace falta activar `testingcheatsenabled`. No encadenes los códigos en una misma línea. Si el juego dice «comando desconocido», comprueba primero la notificación de versión; si dice otra versión, todavía está cargado el script anterior. Si sí dice 0.11.3, espera unos minutos del juego y vuelve a probar; el registro de consola se reintenta durante el mantenimiento.

## Qué enviarme

Si el pago se atasca: ejecuta **`ofbtest dump`**, luego **`ofbtest stop`** y, **antes de cerrar el juego**, abre `Recoger_diagnostico.cmd`, incluido junto al paquete. Crea un ZIP en `D:\TS3_Modding_Diagnostics\manual_0_11_3` y muestra su ruta. Adjunta ese ZIP e indica el nombre del cliente y si el cajero era del hogar activo o un empleado.

La herramienta sólo copia informes recientes relacionados con el mod. No controla TS3 ni modifica partidas. Hay un límite de 16 MiB por recopilación. Conviene copiar los informes antes de salir porque en las pruebas anteriores algunos archivos temporales desaparecieron al cerrar el juego.

También puedes adjuntar los `ScriptError_*.xml` recientes de `D:\Sims 3 Saves\Los Sims 3`. Los informes propios contienen `OpenForBusinessRuntimeTest`, `OpenForBusinessTrace` u `OpenForBusiness`.

## Cómo leer el resultado

- **PASS:** las compras observadas cobraron una sola vez, transfirieron los objetos originales y liberaron las interacciones, sincronización y bolsa. Sólo acredita esas compras.
- **FAIL:** al menos un intento observado falló o dejó una limpieza o transacción incorrecta. Conserva el informe aunque después otro cliente consiga pagar.
- **INCONCLUSIVE:** faltaron compras o no pudo completarse la observación. No acredita que el pago funcione.

En los informes, `STEP` identifica sincronización y etapas; `SCENE` muestra los eventos nativos y los anclajes del billete; `COMMIT` registra los movimientos de dinero y mercancía; `ASSERT` comprueba el cobro y la limpieza. `cash wait timeout; missing=…` identifica los eventos que faltan, y un error al adquirir SACS se registra de forma independiente.
