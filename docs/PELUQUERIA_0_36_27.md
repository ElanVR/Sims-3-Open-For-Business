# Peluquería: resultado malo, 0.36.27

Viene de `TEXTOS_0_36_26.md`. Corrige el error de la peluquería que salió en la revisión general del mod.

## Qué pasaba
Cuando el cambio de imagen salía mal, el servicio se abortaba al llegar a la reacción final.

**Lo que se veía en el juego:**
- la animación «Bad» se cortaba;
- no se cobraba;
- no cambiaba la lealtad ni la relación;
- el aspecto no se aplicaba.

**Diferencia con TS2:** en TS2, un cambio de imagen fallido termina con normalidad. La clienta reacciona mal entera, paga y el resultado afecta a la lealtad y a la relación.

**Pruebas en los registros reales:**
- `OFBDebug_Export_43326C5D.xml` y `OFBDebug_Export_B0129388.xml` tienen 6 `SacsTimeoutException: Request timed out. (actor = 'x', state = 'Bad')`.
- El estado «Bad» sí llega a entrar (`SALON_STATE_ENTER … entered=Bad`).
- La petición caduca a los ~10,1 minutos de juego.
- No hay ningún otro `SacsTimeoutException` en ningún registro, ni de la peluquería ni de otras escenas.

## Causa
- `SalonAnimation` pedía cada fase con `RequestState(…, 10)`.
- Leído del IL de `SimIFace.dll`:
  - ese parámetro es `timeoutInSimMinutes` (ticks = 60 × minutos / 1,6);
  - el valor nativo por defecto es `StateMachineClient.DefaultTimeout = 60` (en su `.cctor`).
- Duraciones de los clips de TS2 (`salon_0_28_0/assets_verification.json`):
  - «stop-bad»: 12,6 s;
  - «stop-good»: 10,6 s en adultos y 9,9 s en niños.
- Según los registros, 12,6 s equivalen a ~10,1 minutos de juego. Ese tiempo ya supera el límite de 10:
  - «Bad» caducaba casi siempre;
  - «Good» se quedaba en el límite (8,6 minutos medidos).

## Corrección
- `SalonAnimation.PhaseTimeout = 60`, el valor nativo de TS3, para todas las fases y para «Exit».
- No cambia nada más:
  - las reglas de TS2 (probabilidad de fallo por insignia, cobro, lealtad, relación y aspecto) ya estaban en `SalonRules`/`SalonService.Settle`;
  - el servicio no llegaba a aplicarlas porque la animación se cortaba antes.

## Comprobación nueva: `tools/verify_salon_timeout_03627.py`
- Comprueba que:
  - `PhaseTimeout` vale 60;
  - todas las llamadas `RequestState` de `SalonAnimation` lo usan;
  - cada fase, en minutos de juego, dura menos de la mitad del límite.
- Control: el límite antiguo (10) no cumple esa regla con «Bad».
- El empaquetador de 0.36.27 ejecuta esta comprobación antes de empaquetar.

## Release 0.36.27 (instalada)
- Paquete: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.27/Elanvr_OpenForBusiness_TS3.package`, SHA `751e85cfc464d0dc2e8beaa160c70a356c8457780336ae3b90162e6b554054f3`.
- Contenido: 8183 recursos.
  - Reemplazada: solo la DLL.
  - El resto es idéntico byte a byte a 0.36.26.
- No hay DLL en Overrides.
- Respaldo: 0.36.26. Instalada con TS3 cerrado. Partidas sin tocar; el `scriptCache` se apartó y no se borró.
- Gate: compilación + 59 suites PASS.
- Comprobaciones del empaquetador:
  - catálogo de textos: 947 literales, 0 fuera;
  - límite de la peluquería: PASS.
- Fuentes cambiadas: `Bootstrap` y `SalonAnimation`. Los hardlinks están intactos.
- Scripts: `tools/package_salon_timeout_03627.py` y `tools/install_salon_timeout_03627.py`.

## Pendiente (jugando)
- Un cambio de imagen fallido (insignia baja) debe:
  - mostrar la reacción mala completa;
  - cobrar;
  - dejar el nuevo aspecto.
- En el registro no debe aparecer `SacsTimeoutException`.
