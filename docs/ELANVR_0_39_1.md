# Abren Negocios TS3 0.39.1 — iconos tras el cambio de nombre

Informe del usuario (15/12/2026), jugando con la 0.39.0: faltaban los iconos de Abren Negocios en la colección del
catálogo y en los botones de los objetos, y los iconos de la herramienta de toldos.

## Causa

- **Paquete:** 11 diseños de interfaz guardan la clave de sus iconos como texto hexadecimal. El cambio de nombre de la
  0.39.0 tradujo las claves guardadas como número, pero no estas: seguían apuntando a las claves de los iconos de antes
  del cambio, que ya no existen. Afectaba a 14 referencias: botón e iconos de la herramienta de toldos, insignia de
  Abren Negocios en los botones del catálogo (`Icon24`) y otros iconos de paneles.
- **Colección del catálogo:** la colección que el mod creó en tu juego antes de la 0.39.0 guarda la clave antigua del
  icono en tus datos de usuario (`Collections/User`). La 0.39.0 no la reconocía como suya y no la actualizaba.

## Qué cambia

- Los 11 diseños apuntan a las claves nuevas de sus iconos. El resto del paquete es idéntico byte a byte a la 0.39.0,
  salvo la DLL.
- La DLL reconoce la colección guardada con el icono anterior y la pasa al icono actual al entrar en Comprar/Construir.
- Versión 0.39.1.

## Revisión completa del cambio de nombre

Se compararon todas las referencias internas de la 0.38.44 con la 0.39.0 (claves binarias, hexadecimales y decimales en
los 8091 recursos): las únicas rotas eran estas 14. La DLL no contiene ninguna clave anterior. En los datos de usuario,
solo la colección guardaba una clave anterior.

## Validación

- **Repo:** estructura correcta; compila; puerta de regresiones PASS con las 59 suites (prueba nueva: una colección con
  el icono anterior pasa al icono actual).
- **Paquete:** 8093 recursos; 11 diseños corregidos (18 claves). La auditoría de referencias 0.38.44 → 0.39.1 no
  encuentra ninguna rota.
- **Instalación (TS3 cerrado):** sustituye a la 0.39.0 en Mods/Packages (SHA-256 `5e0408e1…04ef53e3`). La 0.39.0 queda
  como vuelta atrás en su carpeta. scriptCache apartado.
- **Banco en el juego, sobre el paquete instalado:**
  - herramienta de toldos (escenario nuevo `awning_icons`): PASS (20261215_130110); el botón se coloca y el catálogo
    abre los 13 estilos;
  - catálogo: PASS (20261215_124917), con 41/41 objetos;
  - revisión de fotogramas: se ven el icono del botón de toldos en Construir, el icono de cabecera del catálogo de toldos
    y la insignia de Abren Negocios en el botón del objeto del mod.
- **Tu colección real** (`Collections/User`) ya guarda el icono actual: el mod la actualizó al entrar en Comprar durante
  el banco.
- **Pendiente:** que el usuario lo confirme en su partida.
