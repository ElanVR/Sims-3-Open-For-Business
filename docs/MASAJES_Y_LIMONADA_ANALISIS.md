# Mesa de masajes y puesto de limonada: análisis inicial

Estado: análisis empezado. La extracción de TS2 (modelos, animaciones y el resto de BHAV/BCON) está bloqueada porque el disco D: (SSD Kingston por USB) se desconectó el 2026-12-04. En D: están la instalación de TS2, las etapas de compilación y el juego.

## Puesto de limonada (TS2 Abren Negocios, EP3)
**Grupo del objeto:** `7F9C13A1`. Relacionados:
- `7F3BAFBA`: versiones "Forward" para empleados y la tuning de limonada mala `1005`;
- `7F827001`: trabajos de empleado y "Sell Lemonade";
- `7F92C86E`: el paseante compra (`103C Walkby - Buy Lemonade`);
- `7F739728`: `1230 CT - Has Lemonade Stand`;
- `7F01EC29`: `23B1` asignar trabajo "Sell Lemonade".

**Comportamiento (BHAV):**
- `1006` Make, `1009` Make Events;
- `1008` Make and sell lemonade;
- `1014` Make Lemonade Sitting;
- `1015` y `1010` Sell Lemonade, `1024` Sell Loop, `102D` Sell Employee;
- `100D` Buy, `102A` Buy Autonomous;
- `101D`, `1027` y `101E` Change Price (de pie o sentado);
- tuning `1002`.

**Animaciones de TS2:** ya están en `research/animations/ts2_catalog.json`, en versiones de adulto y de niño:
- `getIn`/`getOut`;
- `makeLemonade` (y `rhPose`);
- `buyLemonade` seller/sellee en a2a, a2c, c2a y c2c;
- `cleanUp` sentado y de pie;
- `smash` (smasher/smashee y el puesto destrozado);
- `ickyLemonade`;
- `rhCup-pose`.

**Ya auditado** (docs/AUDITORIA_PORT_COMPLETO_0_16_0.md): falta el controlador de preparar, vender y comprar, la calidad buena/mala, que lo atienda un niño o un empleado y su integración con el negocio.

## Mesa de masajes (TS2, grupo `7F514EE5`, 49 recursos en EP9)
Viene de Bon Voyage e incluye la venta en negocios propios de Abren Negocios.

**Comportamiento (BHAV):**
- **Pedir, dar y comprar:** `2000` Ask for massage, `2003` Give Massage, `2006` Purchase Massage;
- **Aprender:** `2008` Learn Massage, con maestros `200A`/`201C`;
- **Tipos de masaje** (BCON `2000`): masaje de tejido profundo, acupresión y piedras calientes (DBG `2011`–`2013`);
- **Animación:** `200C`, `2019`, `201A` y `202B`, que envuelve al cliente en la toalla (BCON `2002` Outfit GUIDs);
- **Motivos:** `2015` Start Motive Increase; tuning BCON `2001`;
- **Negocio:**
  - `2021` Sell Massage;
  - `201F` Be Employee y `2029` Be Masseuse;
  - `2024` Set Price;
  - `2027` Assign Masseuse;
  - `2023` List Customers;
  - `2026` CT EP3 Do NPC Job;
- **Masajista NPC:** `2016`/`2017` Create Masseuse, `201B` en solares comunitarios;
- **Otros grupos:** `7FEEB375`, la decisión de compra de servicios (BCON `1003` = `[0,60,0,220]`); `7F739728` `12B1`/`12C2`/`12D0`.

**Animaciones:** las de la mesa no están en el catálogo (EP3); hay que extraerlas del pack que la incluye.

## Referencia de TS3
`local_refs/Sims3StoreObjects.dll` contiene clases nativas de la Store, `LemonadeStand` y `MassageTable` (`MassageInfo`/`MassageType`). Sirven como referencia de la API de TS3, no como sustituto del comportamiento de TS2.

## Siguiente paso (con D: conectado)
1. Desensamblar todos los BHAV/BCON de los grupos anteriores.
2. Extraer los OBJD/GMDC/texturas de los dos objetos y las animaciones de la mesa.
3. Diseñar el port con el mismo proceso que las mesas de trabajo de la 0.35: modelos de TS2 convertidos y animaciones de TS2 convertidas.
