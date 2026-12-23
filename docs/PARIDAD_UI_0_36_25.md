# Paridad de interfaces TS2 → TS3, 0.36.25

Sigue a `BANCO_EMPLEADOS_0_36_24.md`. En esta ronda se comparan las ventanas que el mod porta de Abren Negocios (TS2) con las originales, y se corrigen las diferencias de comportamiento.

**Fuentes de TS2 (Legacy Collection):**
- Ventanas: `EP3/TSData/Res/UI/ui.package`, grupo `A99D8A11`.
- Lógica: `objects.package` (BHAV y BCON).
- Textos: `EP9/TSData/Res/Text/Live.package`, STR# `FFFFFFFF:D8/DB/DC`.

## Diferencias encontradas y corregidas

### 1. Cambiar salario: el panel de TS2 sustituye al cuadro de texto
**TS2:**
- «Wage Panel» es el hijo `0x000B0000` de `ABBA3900`: el mismo panel de 373×332 que «Ajustar precio».
- Tiene 7 cuñas, 7 caras propias (`ABBA2595` muy triste … `ABBA2575` muy contenta), el nombre del nivel, «Salario:» con la cantidad y el retrato del Sim. No hay precio personalizado.
- `Change Wage` (`7FC66A2C:1004`) calcula `salario = salario justo × pct / 100` (división entera). `pct` sale de BCON `7FD46CD0:015F` = `[25, 50, 75, 100, 125, 150, 175]`.

**Antes, en el mod:** un cuadro de texto libre («Salario por hora en simoleones»).

**Ahora:**
- `WageDialog` (en `ui/pets/PetPriceDialog.cs`) con el layout nuevo `Elanvr.OpenForBusiness.WagePanel`. Lo genera `tools/build_wage_panel_ui_03625.py` a partir de la geometría de TS2.
- Reutiliza byte a byte el fondo, las cuñas y los botones que ya tenía el panel de precios. Solo añade las 7 caras de TS2 y el layout.
- Al abrirse marca el nivel actual del empleado. Al aceptar, aplica `salario justo × pct / 100`.
- La reacción (contento si sube, decepcionado si baja) y la liquidación del sueldo anterior no cambian.

### 2. Nivel de salario en el panel de empleados
**TS2:** `Update Wage Levels` (`7FC67B8C:1008`) elige el nivel más alto cuyo porcentaje cumple `salario × 100 / justo ≥ pct[nivel]`. Si no cumple ninguno, el nivel es 0. Muestra uno de 7 nombres (STR# `0xDC[8..14]`).

**Antes:** solo «Mal pagado» o «Pago justo».

**Ahora:** los 7 nombres de TS2: Absurdamente mal pagado, Muy mal pagado, Mal pagado, Salario justo, Salario excesivo, Salario muy excesivo y Salario absurdamente excesivo.

**Consecuencia del cálculo entero de TS2:** con salarios justos bajos, un nivel elegido puede mostrarse como el inferior. Ejemplo: 50 % de §15 = §7, y 7 × 100 / 15 = 46 < 50. TS2 se comporta igual y se mantiene.

### 3. Confirmación al contratar Sims que ya tienen trabajo
**TS2:**
- STR# `0xD8[43]`: «Algunos de los Sims que quieres contratar ya tienen trabajo. ¿Seguro que quieres darles uno nuevo?»
- STR# `0xD8[44]`: «%s ya tiene un trabajo. ¿Seguro que quieres darle uno nuevo a este Sim?»

**Antes:**
- Solo «Ofrecer empleo» preguntaba, y con un texto propio.
- La contratación desde el teléfono o el panel no preguntaba.

**Ahora:**
- La contratación múltiple pregunta con `[43]`, o con `[44]` si solo hay un candidato con empleo. Si se cancela, no se contrata a nadie de esa tanda.
- «Ofrecer empleo» usa el texto original `[44]`.

### 4. «Puck» contraído del rastreador del negocio
**TS2:** en `ABBA8000` hay tres botones superpuestos, `0x0000A002` «Rank: %s», `A003` «Value: %s» y `A004` «Profit: %s». Al pulsar se pasa al siguiente. Los textos son STR# `0xDB[0..2]`.

**Antes:** el puck siempre mostraba «Nivel: N».

**Ahora:** al hacer clic se alterna entre Nivel (rango), Valor (valor del negocio, compacto) y Ganancia (beneficio acumulado, compacto).

## Localización
- 14 mensajes en los 23 idiomas. Se añaden 12 claves nuevas a cada tabla. «Mal pagado» y «Nivel: {0}» ya existían y conservan su traducción publicada.
- Todos los textos se leen del paquete de TS2. Las excepciones son estas:
  - El griego está redactado a mano, porque TS2 no tiene griego.
  - «Profit: %s» viene vacío en danés y húngaro en todos los packs de TS2. Se redactaron «Fortjeneste: {0}» y «Nyereség: {0}».
- Herramienta: `tools/localize_wage_panel_03625.py`. Respeta el espacio de no separación del francés.

## Revisado sin cambios (paridad suficiente o adaptación ya aprobada)
- **Precio por objeto y precio personalizado** (`ABBA3900`, panel de precio): presente en `PetPriceDialog.ShowStock` y `TicketPriceDialog`.
- **Lista de contratación** (`ABBA4000`): presente. Muestra salario pedido, empleo actual, habilidades, insignias y «Sims restantes que puedes contratar».
- **Ficha de candidato individual** (`ABBA9500`): el mod reutiliza la ventana de contratación con un único candidato. Muestra los mismos datos (salario, empleo, habilidades, insignias).
- **Extras del negocio** (`ABBA4020`/`4022`/`4023`): presente.
- **Rastreador** (`ABBA8000`): presentes las vistas de información, caja, empleados (con pestañas de habilidades e insignias), clientes y herramientas (precio mayorista, etiqueta de venta).
- **Compra de solar / transferencia de propiedad** (`ABBA4500`): no se porta. El mod abre negocios en solares comunitarios que la unidad doméstica ya posee en TS3.
- **«Buy Food – Owned Lot»** (`ABBA9000`/`9100`): TS3 no tiene unidades de comida en las neveras. La reposición de comida preparada va por `FoodRestock`.
- **Ropa y peluquería** (`ABBA6500`, cirugía/peluquería): usan el CAS nativo de TS3 (adaptación ya aprobada).

## Decidido por el usuario (no se porta)
- **Atajos de teclado de TS2** (F6 información, F7 caja, F8 empleados, F9 clientes, F herramienta de venta, Shift+F1 contraer/expandir): el usuario decidió dejarlos fuera (4 de diciembre de 2026). El rastreador se usa con el ratón.

## Diferencia conocida, aceptada por ahora: negocios de un hogar no activo
Decisión del usuario (4 de diciembre de 2026): solo documentarla, sin cambiar el código.

**Qué hace el mod** (`Market.Tick` recorre todos los negocios del mundo, también los de hogares no activos):
- El negocio sigue registrado mientras el hogar dueño posea el solar, sea su casa o un solar comprado (`Market.OwnsBusinessProperty`).
- Funciona solo en uno de dos casos:
  - hay en el solar un Sim adolescente o mayor del hogar dueño (`BusinessManagers.OwnerPresent`);
  - hay un gerente contratado (`BusinessManagers.HasAssignedManager`).
- Si no, se cierra y se manda a casa al personal (`SetOpen(false)` y `DismissStaff`). El aviso solo aparece si el dueño es seleccionable (`Bootstrap.Notify`).
- Un Sim del hogar activo que visita el negocio no cuenta como dueño. Con el negocio cerrado:
  - no tiene «Comprar»: la interacción exige `b.Open` y no ser el dueño;
  - no llegan clientes NPC;
  - no puede usar letrero, precios, personal ni panel: todo exige `Registry.Owns`;
  - los objetos se usan con normalidad, porque las restricciones de `BusinessUseRules.Prohibited` solo valen con el negocio abierto.
- Con gerente, el negocio sigue funcionando sin el dueño:
  - con horario automático abre y cierra solo y llama al personal;
  - con horario manual se queda como estaba;
  - el visitante puede comprar como cliente;
  - los sueldos salen de los fondos del hogar dueño y los ingresos van a ese hogar.

**Diferencia con TS2:**
- TS2 condiciona el negocio a «Business - Is Selectable Nonchild Owner Family Member on Lot?» (`7FD46CD0:0517`). La usan, entre otros, Pay Employees (`7FC67B8C:1002`), Employee Quit? (`1009`), Greet Employees (`100B`), Adjust Customer Loyalty (`7FD46CD0:04CF`), Populate Employees (`7F028F29:104A`) y Process Employees (`7F01EC29:2397`).
- Esa comprobación exige un miembro **seleccionable**. `OwnerPresent` no lo exige.
- Consecuencia: en un negocio situado en la casa del dueño, al visitarla TS3 carga a sus habitantes como NPC. El mod los cuenta como presentes y el negocio puede abrir. En TS2 no ocurriría.
- Sin verificar en los BHAV: qué hace TS2 con un gerente cuando la familia dueña no es la activa.
- Corrección posible (no aplicada): añadir `d.CreatedSim.IsSelectable` en `OwnerPresent`.

## Pruebas
- `tools/verify_wage_panel_03625.py` compila el código real de `BusinessPresentation` y lo compara con los datos de TS2:
  - BCON `015F` y los 7 nombres de STR# `0xDC`;
  - `WageFor` contra `Change Wage` para salarios justos de 0 a 300;
  - `WageLevel` contra `Update Wage Levels` para salarios de 0 a 600 con esos mismos salarios justos.
  - Resultado: 10/10 PASS.
- Gate: compilación con los ensamblados reales de TS3 y 59 suites. La suite `BusinessLotScopeTests` extrae `Refresh` del rastreador, así que su doble recibe un `PuckText` neutro.

## Release 0.36.25 (instalada)
- Paquete: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.25/Elanvr_OpenForBusiness_TS3.package`, SHA `4f49f721a93aa7521001c54756b7ae86f1d78ef85b3181317d0fcfd32954677c`.
- Contenido: 8183 recursos.
  - Reemplazados: la DLL y las 23 tablas STBL principales.
  - Añadidos (8): el layout `WagePanel` y las 7 caras de TS2.
  - El resto es idéntico byte a byte a 0.36.24.
- No hay DLL en Overrides.
- Respaldo: 0.36.24. Instalada con TS3 cerrado. Partidas sin tocar; el `scriptCache` se apartó y no se borró.
- 8 fuentes cambiadas: `Bootstrap`, `BusinessDialog`, `BusinessHud`, `BusinessPresentation`, `OFBLocalization`, `PetPriceDialog`, `EmployeeHire` y `EmployeeOrder`. Los hardlinks están intactos.
- Scripts: `tools/package_wage_panel_03625.py` y `tools/install_wage_panel_03625.py`.

## Validación nativa pendiente (jugando)
- Abrir «Cambiar salario» en un empleado. Hay que ver el panel con el retrato, las cuñas, las caras y el nombre del nivel, y comprobar que el salario aplicado coincide con el mostrado.
- Contratar desde el teléfono o el panel a un Sim que ya tiene empleo. Debe aparecer la pregunta antes de contratarlo.
- Con el rastreador contraído, hacer clic en el texto del puck. Debe pasar por Nivel → Valor → Ganancia.
- El nombre del nivel de salario en la pestaña de empleados.
