# Resultado real de pago — 0.11.7

La prueba del usuario pasó: **3 intentos, 3 cobros, 3 limpiezas, 0 fallos y 0 errores del observador**. Se revisaron las transferencias y finalizaciones del informe completo, además de su resumen PASS.

| Cliente | Importe | Objetos originales | Cobros |
|---|---:|---:|---:|
| Beau Andrews (152) | §81 | 1 | 1 |
| Arlo Bunch (171) | §81 | 1 | 1 |
| Justine Keaton (28988) | §162 | 2 | 1 |
| Total | §324 | 4 | 3 |

Los cuatro objetos llegaron al inventario familiar del comprador correspondiente: referencias originales distintas, `destroyed=False`, `familyContains=True` y `familyOwner=True`. Débito y crédito coinciden exactamente con cada importe; todos los recibos se completaron una sola vez.

En los tres casos los eventos 201, 202, 301 y 302 llegaron antes del retorno de Money, antes de Exit y antes del cobro. La fase Money duró 8,053 / 7,92 / 7,892 minutos de simulación. No se observó el retorno prematuro seguido de eventos tardíos de 0.11.6.

Maestro y receptor completaron FinishLinked/WaitForSyncComplete. Después del cobro ambos quedaron sin la interacción de pago ni objetivo de sincronización; el comprador quedó sin controlador de transporte de bolsa. La condición `clean=True` también comprobó que la visita ya no tuviera bolsa ni ShoppingBagPosture.

Caja: `0xf1b500f432a03820`; cajero Pablo Martinez (29207). Los tres ciclos usaron `ElanvrOFBCheckoutLow`. El informe no identifica suficientemente el hogar del cajero para certificar aquí el caso de empleado de otro hogar, ni demuestra variantes High/Child, reintentos tras cancelación, guardar/cargar con cesta pendiente, sesiones largas o cierre normal del juego.

La recopilación contiene 0 archivos de crash. Eso no demuestra ausencia universal de crashes; sí deja esta prueba sin un fallo de pago registrado. Los logs no muestran el render: la posición visual de los actores/objetos y la apariencia de la pose deben evaluarse dentro de TS3.

Fuente: `D:/TS3_Modding_Diagnostics/manual_0_11_7/20261011_155358_924.zip`; informe `ScriptError_DESKTOP-IS2B3T7__10-11-2026__15-53-35__18F217D8.xml`. El paquete instalado coincide con SHA256 `bdbf56e00faf4602e1442a0ca6667cf1d0b5c2e116a4aeed72f9a3c4945615ad`.

Se conserva esta implementación de pago como base validada por los tres ciclos observados. Esta revisión sólo añade registros de validación; no cambia la DLL ni los recursos del paquete.

## Confirmación visual del usuario

Después de enviar el diagnóstico, el usuario confirmó: «la animación se ve muy bien! todo funciona genial!». Se registra esta confirmación junto con el PASS de los tres pagos. No se alteró el paquete.
