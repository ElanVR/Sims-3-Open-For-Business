# Abren Negocios TS3 0.39.0 — nombre Elanvr

Pedido del usuario (14/12/2026): que el mod no mencione de ninguna manera su prefijo de nombres anterior.

El prefijo de nombres del mod pasa a ser **Elanvr** en todas partes. Un único `.package` completo,
`Elanvr_OpenForBusiness_TS3.package`, sustituye al anterior; ninguna DLL en Overrides.

## Qué cambia

- **Archivo del mod:** `Elanvr_OpenForBusiness_TS3.package` (el instalador retira el archivo anterior; nunca hay dos
  copias del mod a la vez).
- **Código:** espacio de nombres `Elanvr.OpenForBusiness`, ensamblado `Elanvr_OpenForBusiness.dll`, clases de objetos
  `ElanvrBusiness.*`, nombres de objetos `ElanvrOFB*`.
- **Dentro del paquete:** nombres de objetos, de clases de script, de animaciones (`a2o_elanvrOFB_…`), de máquinas de
  animación, de ranuras y de huesos, claves de texto y la tabla de nombres. TS3 encuentra muchos recursos por un hash de
  su nombre, así que cada hash derivado de un nombre renombrado se recalcula y se actualiza en todos los recursos que lo
  usan. Los recursos cuyo identificador no sale de un nombre conservan su número.
- **Textos:** el mensaje de retirada del mod nombra el archivo nuevo, en los 23 idiomas.
- **Fuentes y herramientas del repo:** renombradas igual (archivos de texto, nombres de archivo y animaciones de origen).

## Partidas

Las clases del mod cambian de nombre, y TS3 guarda ese nombre en las partidas. Las partidas guardadas con la 0.38.44 o
anteriores que tengan objetos o negocios del mod no se pueden continuar con la 0.39.0 (pedido aceptado por el usuario
al elegir renombrarlo todo).

## Validación

- **Repo:** estructura correcta (307 fuentes, 174 objetos/variantes, 6419 enlaces de assets); compila; puerta de
  regresiones PASS con las 59 suites; catálogo sin objetos faltantes.
- **Paquete:** 8093 recursos (4206 cambiados, 3592 con clave nueva). Revisión final: 0 claves, 0 hashes y 0 textos con
  el prefijo anterior. Las 2545 animaciones se leen sin avisos y sus claves siguen la regla nativa de TS3. Las
  referencias entre recursos son las mismas que en la 0.38.44.
- **Instalación (TS3 cerrado):** `Elanvr_OpenForBusiness_TS3.package` (SHA-256 `98167001…6aac86ea`); el paquete anterior
  se retiró de Mods/Packages y queda como vuelta atrás en la carpeta de la 0.38.44. Overrides sin DLL del mod.
- **Banco en el juego (15/12/2026), sobre el paquete instalado:**
  - restaurante: PASS (20261215_100442);
  - servo: PASS (20261215_103857);
  - banco de trabajo y tienda: PASS (20261215_101826);
  - catálogo: PASS, con 41/41 objetos en filtros, colección, botones de sala y de función e insignia;
  - ropa: PASS, con compra de NPC (20261215_104947).
  - Revisión de fotogramas: modelos, texturas, miniaturas del catálogo y animaciones correctos; sin errores visuales.
  - El mod encontró en el juego todos sus recursos por el nombre nuevo.
- **Sin cambios respecto a la 0.38.x:**
  - el recorrido de interfaz necesita el ratón real (no se usó) y su apertura del uniforme ya fallaba antes;
  - el aviso «No se pudo mostrar la ropa de prueba» del recorrido de ropa ya salía en la 0.38.12–0.38.37;
  - el botón nativo de mesitas de la sala de estar no existe en esta instalación de TS3.
- **Pendiente:** que el usuario lo vea en su partida, que debe ser una sin objetos de la 0.38.44 o anteriores.
