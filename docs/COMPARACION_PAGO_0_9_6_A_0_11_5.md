# Comparación del pago: 0.9.6 → 0.11.5

Fecha: 11 de octubre de 2026. Investigación de paquetes existentes; no modifica ni instala el mod.

## Conclusión

El primer cambio importante del flujo aparece en **0.10.0**, inmediatamente después de 0.9.6: se retiraron los gestos nativos de TS3 y se condicionó el cobro a una escena de animaciones porteadas y sus cuatro eventos del dinero. La clase `Market`, que valida y ejecuta la transferencia de mercancía y fondos, se decompila idénticamente en esos dos paquetes.

La escena introducida en 0.10.0 tiene problemas concretos de configuración y de solicitudes de actores. Esto respalda el punto de regresión indicado por el usuario. No demuestra que todos los fallos posteriores tengan una única causa, ni identifica el método que ocasionó el crash de 0.11.4. La candidata 0.11.5 no tiene aún un pago exitoso confirmado dentro de TS3.

## Método y archivos comparados

Se leyeron los índices DBPF y recursos descomprimidos de los paquetes reales, se extrajeron sus ensamblados S3SA y se decompilaron con ILSpy, C# 3, usando las referencias locales del juego. Se compararon las clases `Checkout`, `Market`, `CustomerBasket`, `WorkRegister` y, desde 0.10.0, `TradeAnimationSession`. También se inspeccionó el grafo JAZZ de pago `ElanvrOFBCheckoutLow` extraído de cada versión.

| Versión | Paquete real | SHA256 |
| --- | --- | --- |
| 0.9.6 | `D:\TS3_Modding_Backups\OFB_0.9.6_a_0.10.0_20261009_110711\Elanvr_OpenForBusiness_TS3_0.9.6.package` | `ec943a709a8ab1acab2bb0eddef2a2983c20248374fe388d3c115b2c52d105ca` |
| 0.10.0 | `D:\TS3_Modding_Backups\OFB_0.10.0_a_0.10.1_20261009_120544\Elanvr_OpenForBusiness_TS3_0.10.0.package` | `586a49529e24818a27d4d1a87465d24e839abbee68772eff60e0d633236d3f92` |
| 0.10.6 | `D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.10.6\Elanvr_OpenForBusiness_TS3.package` | `b2c80ac721056f77ef77ab4a5a20b925f8616dc7de876ea96ab8d5e276240d62` |
| 0.11.5 | `D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.11.5\Elanvr_OpenForBusiness_TS3.package` | `ba2f6d89964165c1d46732721ed2d3bed862a0405eeb7bc28581c17b4b92015d` |

Los ensamblados extraídos, clases, diferencias y resultados están en `D:\TS3_Modding_Diagnostics\comparison_0_9_6_to_0_11_5`. `package_delta.json` contiene el inventario completo de recursos y `jazz_comparison.json` los flags de los estados y sus actores.

## Qué cambió

| Área | 0.9.6 | Primera diferencia en 0.10.0 | Última candidata, 0.11.5 |
| --- | --- | --- | --- |
| Interacción de cliente/cajero | `Checkout : ShoppingRegister.BuyWithRegister`; pareja maestro/receptor y sincronización nativa adaptada al negocio. | Conserva esa misma clase y la mayor parte de sus rutas y sincronización; reemplaza el tramo de animación. | Desde 0.11.0 utiliza dos clases `SocialInteraction`, `Checkout` y `CheckoutClerk`, con intento reservado mediante `CheckoutCycle`. |
| Animación de pago | Grafo nativo `social_askFor`; solicita `x` sin espera y `y` con espera para AskFor y Neutral. | Nuevo `TradeAnimationSession.Checkout`: vincula cinco actores, pero entra y solicita estados solamente para `x`. | Escena `CheckoutScene`: entrada de ambos Sims, solicitudes explícitas `x`/`y`, recursos de objetos vinculados y trazas de cada etapa. |
| Condición para cobrar | Al completar `DoTimedLoop` llama `Market.Sell`, que valida y ejecuta la transacción. | Exige Start, bucles por artículo, Money y eventos reales 201, 202, 301, 302 antes de llamar `Market.Sell`. | Sigue exigiendo completar Money y los cuatro eventos; después detiene/libera la escena y llama `Market.SettleCheckout`. |
| Transacción | Validación de visita, fondos, propiedad, mercancía e inventarios; recibo y transferencia real. | **La clase Market no cambia:** diferencia de texto decompilado de cero líneas. | Añade comprobación previa, resultados con motivo, diagnóstico de inventarios y recuperación de configuración del inventario familiar. |
| Cajero mientras atiende | Grafo nativo `tendregister`, TendLoop y Exit. | Sustituye ese grafo por `TradeAnimationSession.CashierIdle`, con controlador propio. | Mantiene la espera porteada. La diferencia de WorkRegister frente a 0.9.6 sigue siendo ese cambio. |
| Bolsa al finalizar | Salida mediante CarrySystem y liberación de postura. | Guarda controlador/propietario de la bolsa y añade Exit, Reset, Dispose y limpieza protegida con finally. | Conserva esa gestión y guardas adicionales de cierre. Es una diferencia real, pero no se ha demostrado como causa inicial del impago. |

## Cambio exacto que puede impedir alcanzar el cobro

En 0.9.6, después de los gestos nativos:

```csharp
if (DoTimedLoop(RegisterRules.CheckoutMinutes(badge, visit.BasketCount), ExitReason.Default))
    Market.Sell(visit, Target);
```

En 0.10.0, el nuevo tramo termina anticipadamente si la animación o sus eventos no cumplen:

```csharp
if (!session.Phase("Money", true) || !session.CheckoutEventsComplete)
    return; // conserva cesta; no llama al cobro
```

El `Phase` real de 0.10.0 solicita solamente:

```csharp
mDriver.RequestState(wait, "x", state);
```

Por tanto, el cambio funcional demostrado es que el éxito de la transacción pasa a depender de un contrato nuevo de animación y eventos. Una escena incompleta puede bloquear una venta cuya lógica de fondos y mercancía funcionaba antes. Este razonamiento es una inferencia del código; no se ha ejecutado una prueba A/B de los dos paquetes en el simulador durante esta revisión.

## Configuración del JAZZ empaquetado

Los nombres de flags se contrastaron con `research/customer_audit/JazzResource.cs`.

| Configuración de ElanvrOFBCheckoutLow | 0.10.0 | 0.10.6 | 0.11.5 |
| --- | --- | --- | --- |
| Start/Money, flags de estado | `0x101`: falta Synchronized (`0x40`). | `0x141`: sincronizado. | `0x141`: sincronizado. |
| Loop1/Loop2, flags de estado | `0x101`. | `0x149`: sincronizado y estado con bucle. | `0x141`: fase finita sincronizada. |
| Play de Start/Money de Sims | `0x85`: incluye Interruptible (`0x80`). | `0x05`. | `0x05`. |
| Play de caja/billetes en Money | `0x85`: falta BaseClipIsObjectOnly (`0x2000`). | `0x2005`. | `0x2005`. |
| Play de bucles de Sims | `0x87`: LoopAsNeeded (`0x02`) e Interruptible. | `0x87`. | `0x05`: fase finita. |

La primera implementación vinculaba los cinco actores a un grafo que no tenía la configuración bilateral/sincronizada utilizada después. Las correcciones posteriores cambian esa configuración, pero no restauran el recorrido de cobro de 0.9.6.

## Cambios posteriores y evidencia de fallos diferentes

- 0.10.1–0.10.6 introdujeron solicitudes de otros actores, correcciones de objetos/CLIP, estados sincronizados y distintas barreras de finalización. 0.10.6 decompilado solicita fases compartidas con actor `null` cuando existe cajero y espera los eventos del dinero.
- Los informes y registros revisados para 0.11.0 documentan una compra de Emma Hatch cobrada con desincronización, y dos intentos de Jared French-Frío con los cuatro eventos recibidos pero `Market.Sell == false`. Por eso, sería incorrecto atribuir todos los rechazos solamente a eventos ausentes.
- Desde 0.11.0 se sustituyó la pareja original de BuyWithRegister por Checkout/CheckoutClerk y se añadieron comprobaciones previas, motivos explícitos y límite de reintentos. Esto es una segunda modificación estructural, posterior al comienzo de la regresión.
- En 0.11.4, el ZIP del usuario demuestra un rechazo InventoryUnavailable de Connor Mae-Frío y otro cliente que llega a Animate antes de un crash nativo. El dump no identifica el método gestionado exacto. Las condiciones de aceptación por inventario ya existían en Market de 0.9.6; el nuevo diagnóstico no prueba por sí mismo una restricción nueva como origen del primer impago.
- 0.11.5 añade inicialización separada y diagnóstico de la escena, configuración nativa del inventario familiar y correcciones del observador/XML. Sigue pendiente la prueba en el motor.

## Interacción de precio de toda la mercancía

Se decompiló `RegisterPrice` de los ensamblados reales 0.9.6 y 0.11.5: es idéntica. Su nombre visible es **«Ajustar el precio a todo»** y ejecuta `BusinessUI.Prices(..., true)`. Tanto `BusinessRegister.OnStartup` como `Bootstrap.Bind` la agregan a la caja exclusiva del mod. Su condición requiere un Sim del hogar propietario y la caja situada en el solar registrado del negocio. No depende de que la tienda esté abierta ni de que haya un cajero trabajando.

El selector del HUD usa `SetPriceBand(..., false)`: modifica la banda usada al marcar productos nuevos. La opción de la caja usa `true`, actualiza todos los puestos de mercancía del mismo negocio, incluidos los agotados, y elimina sus precios fijos individuales. Las unidades ya en una cesta conservan su precio de compra capturado.

No hay evidencia de que esta interacción se eliminara después de 0.9.6. Si no se muestra en la partida bajo esas condiciones, será necesario contrastar la caja y el negocio guardados; esta comprobación de paquetes no acredita visibilidad dentro del simulador. La ubicación en la caja coincide con la referencia del usuario en `research/user_reference/document_text.txt`.

## Recursos: alcance del cambio

| Comparación | Añadidos | Eliminados | Modificados | Idénticos |
| --- | ---: | ---: | ---: | ---: |
| 0.9.6 → 0.10.0 | 109 | 0 | 4 | 321 |
| 0.10.0 → 0.10.6 | 0 | 0 | 64 | 370 |
| 0.10.6 → 0.11.5 | 0 | 0 | 5 | 429 |
| 0.9.6 → 0.11.5 | 109 | 0 | 4 | 321 |

Los 109 recursos nuevos de 0.10.0 incluyen 76 CLIP, seis JAZZ y recursos de caja/accesorios. Los cuatro recursos comunes modificados son el script, OBJD/OBJK de la caja y un recurso de tipo `0166038C`. Los otros 321 recursos originales permanecen idénticos, incluidos los recursos originales de bolsa, interfaz y carteles. El port de assets y el flujo de pago pueden tratarse como cambios separados.

## Siguiente corrección aconsejada

Recuperar como referencia el recorrido probado por el usuario en 0.9.6: pareja nativa BuyWithRegister, sincronización, salida y transacción. Preservar los assets aprobados y comprobar primero varios pagos completos con ese recorrido. Reintroducir la escena porteada de forma incremental, verificando en TS3 el inicio conjunto, eventos, transacción y liberación después de cada cambio. Mantener las validaciones de mercancía/fondos y el cobro único.

Una compilación o prueba con dobles del motor no certifica ese resultado. La comparación concluye dónde se introdujo la dependencia que pudo romper el pago; no declara corregida ni instalada una solución.
