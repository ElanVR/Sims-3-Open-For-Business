# Miniaturas de peluquería y uniformes con la variante correcta — 0.38.10

Base: el paquete exacto de la 0.38.9. Petición del usuario (8/12/2026): «Sí, corrígelas», sobre las ventanas de peluquería y de uniformes de empleados, que tenían el mismo fallo de miniaturas que las de ropa.

![Antes (0.38.8) y ahora](miniaturas_peluqueria_0_38_10.jpg)

## Qué cambia

La miniatura de una prenda o peinado de CAS se pide con el **ID** de su variante (`CASUtils.PartDataGetPresetId`), no con su posición en la lista. La 0.38.9 lo corrigió en las tres ventanas de ropa; ahora también en:

- **Peluquería** (`SalonAppearanceDialog.cs`): peinados, sombreros, maquillaje y demás zonas.
- **Uniformes de empleados** (`BusinessUniformDialog.cs`): prendas del catálogo.

Las dos ventanas solo muestran el catálogo, así que basta con convertir la posición de cada variante en su ID (−1 si la pieza no tiene variantes).

En la peluquería, el peinado elegido (incluidos los sombreros con pelo) se tiñe con el color de pelo del cliente (`OutfitUtils.AdjustPresetForHairColor`), igual que en TS3. Por eso un sombrero puede salir con otro tono que su miniatura.

## Recursos

Solo se sustituye la DLL (versión 0.38.10). El resto de recursos de la 0.38.9 se conserva byte a byte. El paquete es único y completo, sin DLL en Overrides.

## Validación

- **Banco `salon_native`**, ejecución `20261208_144403`, ratón real. Pasaron 19 comprobaciones de controles. Las miniaturas de peinados muestran variantes coherentes; en la 0.38.8 (ejecución `20261208_110814`) salían variantes al azar (pelo rosa, rubio…).
  - Un clic de «zona siguiente» no tuvo efecto; el mismo botón funcionó un clic antes y en el banco de la 0.38.8, y su código no cambia.
- **Puerta de regresión.** 59 suites.
- **Pendiente:**
  - la ventana de uniformes no tiene escenario de banco: falta verla en partida;
  - validación del usuario en partida.

## Conocido

- Las pruebas antiguas de peluquería y empleados (fuera de la puerta) no compilan por motivos anteriores (`OFBUIScale`, `Bootstrap.Trace`); no se han tocado.
