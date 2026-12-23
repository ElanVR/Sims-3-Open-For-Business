# Investigación de insignias comerciales

Fuente principal: archivos locales de la instalación indicada por el usuario, **EP3/TSData/Res/Objects/objects.package**, scripts Lua de EP3 y texturas de EP3/TSData/Res/3D. La extracción conserva los TGI y SHA256 en `research/badges/original_rules.json` y `headline_sources.json`. No se modificó la instalación de TS2.

## Control y puntos

| Recurso original | Resultado utilizado |
|---|---|
| Global 7FD46CD0:04CC | Nivel entero = puntos / 333, limitado a 3; contempla tokens de bonificación propios de TS2 |
| Global 7FD46CD0:04CB / 04CA | Inicio/fin del controlador; máximo de 1000 puntos; edad y objeto de práctica |
| Global 7FD46CD0:04CD y Lua `Badges - Calc Skill Mod` | Bonificación de habilidad de 0 a 100 a partir del nivel de 0 a 10 |
| Global 7FD46CD0:04CE | Cálculo entero de la velocidad; piso de 32 cuando el resultado es menor o igual a 31 |
| Tracker 7F8C9C15:1004, BCON 1001 | Intervalos base 64/128/256/0 ticks según el nivel, escalados conservando las divisiones y restos enteros |
| Tracker 7F8C9C15:100D/100E/1010 | Bucle de ganancia, incremento y prevención de exceso sobre 1000 |
| Tracker 7F8C9C15:1017 | Avisos de progreso, con cadencia de 10/5/2 puntos |
| Tracker 7F8C9C15:100B/100F | Avisos de bronce/plata/oro; mensajes, recuerdos y deseos originales |
| Caja 7FDE81DC:202B, BCON 2006 | Recompensa adicional por transacción: 20, 10 o 5 puntos |
| SocialGlobals 7FD90EDB:2098 | Suma puntos base de la técnica y una tabla de Carisma; corta al alcanzar oro |
| Grupos 7F862133/7FAFBCC0/7FF1DF47/7FC25194/7F582072/7F9D77CB/7F53EAC7 | Ventas básica/insistente/ayuda/deslumbrar/descuento/manipulación/mostrar producto; tablas específicas para aceptación, rechazo y Carisma |
| Cartel 7F905E60:1002 → Global 0515 | Recompensa de reposición de 12/6/3; no usa el reloj continuo del perchero |
| Global de objeto 7FE10572:2052 | Reposición continua con tasa literal 640; no llama a GetSkillBonus |
| Recepcionista 7F57A034:1006 | Inicia la práctica de ventas y la termina al abandonar el trabajo |

Los controladores contienen también funciones heredadas de práctica de habilidades, modificaciones de personalidad y llamadas a sistemas de TS2. Su mera presencia no demuestra que se ejecuten en todos los flujos. Se distinguieron los llamados reales de los auxiliares disponibles.

La interpretación de bancos de constantes se verificó con el código del propio editor [PJSE, ExpandBCON](https://github.com/frankwilco/PJSE/blob/master/pjseCoderPlugin/SimPe%20BHAV/BhavWiz.cs). Los argumentos de `Constants [temp]` tienen una disposición diferente de los constantes directos. Esto evita confundir una tabla o su índice al reconstruir los intervalos.

## Arte y presentación

Los iconos de nivel del panel provienen de los grupos de tokens 7F00FACB, 7FAD17E1, 7FBF272F, 7FAA8142, 7F1CA6F1, 7F2EBA31 y 7F75EE7F, instancias 1/2/3.

Las imágenes sobre los Sims son TXTR/LIFO con nombres `uiEffects-headlines-billboardtextures-Badge…SinglePlus/DoublePlus` y `…Bronze/Silver/Gold…Badge`. Los símbolos verdes forman parte de esas texturas. Se conservó su transparencia y se convirtieron los mips DXT originales a PNG para el HUD de TS3.

El [Readme de EA de Abren Negocios, conservado en este archivo](https://oldgamesdownload.com/manual/the-sims-2-open-for-business-windows-readme-english/) describe la vista de talentos dentro del panel de habilidades, tres niveles de insignia y mejoras en las actividades relacionadas. El diseño solicitado conserva esa separación usando controles y estilos del HUD de TS3.

## Integración y prueba

Se decompilaron `Sims3.UI.Hud.SkillsPanel`, `Sims3.UI.ScrollWindow`, `IHudModel` y `ISimDescription` de las DLL instaladas. `ScrollWindow` es una clase interna: se accede a sus miembros nativos `VerticalScrollBar` y `Update` mediante reflexión. Las vistas nuevas se cargan bajo el contenedor del panel existente y consultan `IHudModel.GetSimDescription()`.

`tools/badge_oracle.py` ejecuta las expresiones BHAV y el Lua original para producir 976 entradas de comparación. Los accesos de inventario, nivel y personalidad del motor son entradas explícitas de las pruebas. Esas comprobaciones verifican cálculos; no simulan TS2 ni TS3.

La fidelidad de la candidata y sus adaptaciones restantes están enumeradas en `INSIGNIAS_0_16_0.md`. No se considera completa ni validada en juego.
