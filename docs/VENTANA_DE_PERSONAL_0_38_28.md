# Abren Negocios TS3 0.38.28 — Ventana de asignación de personal (lista + ficha)

Pedido (10/12/2026): «Creo que podrías mejorar mucho el diseño del selector» → diseño A (lista + ficha),
«en la ficha en vez de poner las insignias en texto, pon los iconos y coloca un resumen de las habilidades del empleado también».

## Qué cambia
Todas las asignaciones (caja, restaurante, salón, masaje, limonada y mesa de trabajo) abren la misma ventana nativa de TS3:
- Izquierda: lista de hasta 6 empleados por página con foto, nombre y asignación actual («Asignado aquí» si ya trabaja en ese objeto); paginador si hay más.
- Derecha (ficha del seleccionado): foto grande, nombre, asignación, «En el solar» / «Fuera del solar», iconos de insignias
  (el mismo arte de la pestaña de insignias del panel de habilidades; tooltip con nombre y grado) y las 7 habilidades del negocio
  con el icono y el medidor de burbujas del panel de habilidades de TS3 (tooltip «Cocina · nivel 7»).
- «Quitar asignación»: icono redondo de papelera (el botón Borrar nativo del panel de ropa de CAS, como en la ventana de uniformes)
  en la esquina superior derecha de la ficha, con tooltip «Quitar asignación»; solo aparece cuando el objeto admite puesto fijo.
  Aceptar / cancelar en el borde del marco. (Petición: cambiar el botón de texto por un icono que se integre mejor.)
- Solo arte instalado de TS3 (sin marcos de CAS) y fuente nativa. Si la ventana no pudiera abrirse, aparece el selector de 0.38.27.

## Nombres de puestos (petición del 10/12/2026)
- Puesto de limonada: interacción «Asignar vendedor de limonada»; puesto «Vendedor de limonada».
- Mesas de trabajo: «Asignar fabricante de robótica» / «Asignar fabricante de juguetes» / «Asignar florista»;
  puestos «Fabricante de robots» / «Fabricante de juguetes» / «Florista».
- El puesto aparece en la columna de asignación de la ventana y como «Tarea actual» en el panel del negocio
  (BusinessUI.StaffPost). 8 textos nuevos en 23 idiomas.

## Masaje «robado» por Paula Staff (investigado)
No era un fallo del mod: Paula es vecina del hogar del personal (no contratada en ese escenario) y, como cualquier visitante,
puede comprar un masaje. Fallaba la comprobación del banco: exigía ingresos de exactamente 50 (se sumaban ventas de limonada
simultáneas: 63, 76) y no esperaba al siguiente cliente cuando una sesión fallaba antes de empezar (ruta rechazada: no se cobra
nada y el mod atiende enseguida al siguiente cliente). El banco ahora acepta ingresos >= 50 y espera al siguiente comprador.

## Archivos
- `ui/business_hud/scripts/StaffPickerDialog.cs` (nuevo), `BusinessUI.cs` (AssignStaff), `OFBLocalization.cs` (+3 textos), `Bootstrap.cs`.
- Diseño: `tools/build_staff_picker_ui_03828.py` → `Elanvr.OpenForBusiness.StaffPicker` (64 controles, base 0xD0FDB000).
- Textos: «En el solar», «Fuera del solar», «{0} · nivel {1}» en 23 idiomas.
- Paquete: DLL + 23 STBL sustituidos, 1 diseño añadido; el resto de 0.38.27 idéntico byte a byte.
  SHA256 1cd115f7be49c1253d383d6d4eeb10782ce16e590ecb6128e0e9366f474e8246.

## Validación
- Banco 20261210_110128 PASS (paquete final): Paula se echó atrás, Clara compró (ingresos +76 con la limonada);
  log: post=Vendedor de limonada; entry=Asignar vendedor de limonada; título «Asignar fabricante de juguetes» en la mesa.
- Tercer paquete 0.38.28 (icono sin los nombres nuevos) apartado en D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.28_tercera_icono_sin_nombres.
- 59 baterías de regresión PASS; contrato masaje/limonada PASS; probador de ropa PASS.
- Banco en el juego 20261210_100503 PASS (escenario spa completo): ventana nativa en asignar masajista, asignar limonada
  (Diego la atiende), quitar limonada, quitar masajista y mesa de trabajo; medidores con Cocina 7 / Carisma 4 / Destreza 2.
- Banco 20261210_095222 PASS (primer diseño); 20261210_094158 falló en el paso del cliente del spa (comprador al azar,
  fallo intermitente conocido, ajeno a la ventana).
- Banco 20261210_102609 (icono de papelera): pasos del selector correctos; falló el mismo paso intermitente del cliente del spa.
- Segundo paquete 0.38.28 (botón con texto) apartado en D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.28_segunda_boton_texto.
- Primer paquete 0.38.28 (botón saliendo del marco y hueco bajo el título) apartado en
  D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.28_primera_layout.

## Pendiente de validar por ti en el juego
Caja, restaurante y salón con la ventana nueva; varios empleados (paginador con más de 6); empleado ausente que llega a un puesto fijo.
