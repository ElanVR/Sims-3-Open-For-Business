# Mesa de masajes y puesto de limonada, 0.37.0 – 0.37.2

Port a TS3 de dos objetos de TS2 Abren Negocios: la mesa de masajes «Suavidad y ternura» y el puesto de limonada «Exprimi-2». Se usan los originales de TS2 en todo: modelos, animaciones (7 grafos), textos en los 23 idiomas y reglas sacadas de su lógica (BHAV/BCON).

Se instala como un único `.package` que reemplaza al anterior (0.37.1). No se pone ninguna DLL en Overrides. **Instálalo únicamente con TS3 cerrado.**

## Dónde encontrarlos
- **Puesto de limonada:** catálogo de compra, 120 §.
- **Mesa de masajes:** catálogo de compra, 750 §.

## Puesto de limonada (como en TS2)

**Quién puede usarlo:**
- **Atender el puesto («Preparar y vender limonada»):**
  - en un solar sin negocio, cualquiera;
  - en un negocio, los niños de la familia propietaria o los visitantes que no sean empleados;
  - también un empleado asignado («Asignar venta de limonada…»).
- **Cambiar el precio:** en un solar residencial, cualquiera; en un negocio, la familia propietaria o el encargado.

**Precio y existencias:**
- El precio por defecto es 13 § y se puede cambiar.
- Cada tanda cuesta 5 § de ingredientes y da 8 vasos.
- Los vasos aparecen en el mostrador al terminar de prepararla, como en TS2.

**Limonada fresca:**
- Gasta 2 limas del inventario y no cuesta ingredientes.
- TS3 no tiene limones como ingrediente; un ingrediente «Lemon» añadido por otro contenido también vale.
- Llena más el hambre: 50/h, frente a 30/h de la normal.

**Mientras prepara, el Sim aprende Cocina** (30 puntos/h, de adolescente en adelante).

**Cuando la limonada se estropea:**
- Se estropea a las 8 horas (480 minutos).
- Quien la bebe hace el gesto de asco, recibe el estado «con náuseas» y su relación con quien la vendió baja 12.

**Clientes:**
- Los Sims que pasan a menos de 5 m pueden acercarse a comprar.
- La probabilidad depende del margen sobre el coste, con la misma tabla que TS2.
- El cliente bebe en 4 sorbos.

**Destrozar («¡Rómpelo!»):**
- El puesto queda destrozado y se pierden los vasos.
- El que lo atiende reacciona.
- La relación entre ambos baja 22.
- El puesto destrozado se puede «Tirar».

**El que atiende se va** cuando el hambre, la vejiga, la energía o la higiene bajan de 0.

**Dinero:**
- Va a la familia del negocio; si no hay negocio, a la del solar; y si tampoco, al propio Sim.
- En el libro de cuentas se apunta como «Cuenta» e «Ingredientes».

## Mesa de masajes (como en TS2)

**Tipos de masaje:**

| Masaje | Cómo se consigue |
|---|---|
| Sueco | Lo sabe todo el mundo. |
| Acupresión, Tejido profundo, Piedras calientes | Hay que aprenderlos. |

**Opciones de la mesa:**
- «Comprar masaje…»;
- «Aprender masaje…» del masajista de la mesa (500 §, de los que 250 § van al hogar del maestro);
- «Pedir masaje a…»;
- «Aprender masaje de…» otro Sim que ya lo sabe (gratis);
- «Dar masaje a…»;
- «Vender masaje a…»;
- «Fijar precio» (100 § por defecto);
- «Asignar masajista…».

**Cómo transcurre un masaje:**
- 12 bucles aleatorios, sin repetir el mismo dos veces seguidas.
- Por hora suben la energía y la diversión, según el tipo, y la vida social +50 para los dos.
- Quien lo recibe se pone el bañador y vuelve a su ropa al terminar.
- Al final se estira.

**El cliente decide si compra según el precio:**
- hasta 60 §, compra siempre;
- por encima de 220 §, nunca («Es demasiado caro»);
- entre medias, al azar («No me compensa»).

**Relación:**
- Si acepta el masaje, +6.
- Si lo rechaza, −4.

**Quién paga:**
- Solo se paga cuando el masajista es el que trabaja en la mesa (el masajista NPC o el empleado asignado).
- Dar, pedir y aprender de otro Sim es gratis.

**Quién puede recibirlo:** jóvenes adultos en adelante, y no si el embarazo ya se nota.

**Piedras calientes:** usa las animaciones de hombre o de mujer según quien lo recibe.

**Masajista NPC:**
- En un solar comunitario, si la mesa no tiene empleado asignado, aparece un masajista NPC con uniforme.
- Se va a las 2 horas si no hay ningún Sim controlable en el solar.

## Adaptaciones aprobadas
- **Masajista NPC con uniforme en solares comunitarios**, como en TS2.
- **La toalla de TS2 se sustituye por el bañador de TS3.**
- **La limonada fresca gasta 2 limas de TS3** del inventario (0.37.2), porque TS3 no tiene limones como ingrediente. Se mantiene el texto original de TS2 «no hay suficientes limones».

## Adaptaciones decididas el 5/12/2026
1. **Dónde se aprenden Acupresión, Tejido profundo y Piedras calientes.**
   - En TS2 se aprendían en los barrios de vacaciones (5/6/7).
   - En TS3 el masajista NPC enseña Acupresión en China, Tejido profundo en Francia y Piedras calientes en Egipto (Trotamundos), por 500 §.
   - En los demás sitios solo da el sueco.
   - Un Sim que ya sabe una técnica puede enseñarla gratis en cualquier mesa.
2. **Destrozo autónomo del puesto (0.37.1).**
   - En TS2 lo hacían solos los Sims con «Inmadurez».
   - En TS3 lo hacen los Sims con el rasgo **Malo**, con las mismas condiciones que TS2:
     - el puesto no está ya destrozado;
     - nunca lo destroza quien lo atiende;
     - si nadie lo atiende, solo cuando no se está preparando limonada.
   - **Frecuencia:** TS2 no tiene un equivalente en TS3, así que se ha fijado en un 2 % cada 10 minutos por cada Sim Malo a menos de 5 m del puesto.
   - Tú puedes ordenarlo con cualquier Sim, como antes.
3. **Limas en lugar de limones (0.37.2).** TS3 solo tiene el limón como adorno de comida, no como ingrediente.
4. **Vasos al terminar de preparar (0.37.2).** Como en TS2, los 8 vasos se crean después de la animación de preparar; mientras vierte no hay vasos en la mesa.

## Equivalencias forzadas
| TS2 | En TS3 |
|---|---|
| Motivo «Comodidad» | No existe; ese efecto del masaje no se aplica. Energía, diversión y vida social sí. |
| Habilidad de cocina de los niños | Los niños no tienen Cocina, así que no la aprenden en el puesto. |
| Limonada estropeada | Estado «con náuseas». |
| Relación diaria y de por vida | TS3 tiene una sola relación; se suman los dos cambios de TS2. |
| Puesto destrozado | El objeto se sustituye por el puesto destrozado original de TS2. |
| «Inmadurez» (destrozo autónomo) | Rasgo Malo. |
| Uniforme del masajista | Ropa de trabajo del balneario/estilista de TS3. |

**Partes de TS2 no portadas:**
- **Animaciones de las interacciones sociales:** las de pedir y aceptar el masaje.
- **Efectos (EP3/EP6) y sonido:** el exprimido del limón, el polvo y el audio.
- **Inicio del masaje sueco al enseñar:** TS2 no lo tiene, así que se usa el inicio normal.

## Correcciones de la 0.37.2 (vistas en el juego)
1. **Piedras de la mesa de masajes flotando.**
   - Antes: las cuatro piedras se veían en el aire, 20 cm sobre la tabla, siempre que la mesa no tenía animación.
   - Ahora: están escondidas dentro de la tabla, como en TS2, y solo suben a la espalda durante el masaje de piedras calientes.
2. **El Sim del puesto se sentaba de lado.** Ahora mira al frente. El asiento de TS2 está girado 90°.
3. **Las manos no seguían los ingredientes.**
   - Ahora sujeta el limón sobre la jarra, coge el azúcar y la cuchara, y agarra la jarra al verter.
   - Las animaciones de TS2 tienen varios objetivos por brazo, y antes solo se usaba el último.
4. **Entre una fase y otra se levantaba al lado del puesto y volvía de golpe a sentarse.** Ahora se queda sentado en la postura neutra de TS2 mientras espera.
5. **El vaso del cliente estaba mal agarrado.** Ahora lo sujeta en la mano derecha con el agarre de TS2, al recibirlo y al beber.
6. **La limonada fresca no se podía hacer** porque TS3 no tiene limones. Ahora usa limas.

## Probado en el juego (OFB Test Bench, 5/12/2026)
- **Mesa de masajes (partida 20261205_062149):** todo pasa.
  - Dar y pedir masaje de piedras calientes.
  - Compra al masajista NPC.
  - Dar masaje sueco.
  - Las piedras quedan ocultas en reposo y solo se ven durante el de piedras calientes.
- **Puesto de limonada (partidas 20261205_075153 y 20261205_084038):** todo pasa.
  - Preparar, vender, beber, limpiar.
  - Limonada fresca con 2 limas, sin coste de ingredientes.
  - Destrozo autónomo de un Sim Malo y destrozo ordenado, con la reacción del que atiende.
  - Tirar el puesto destrozado.
- **Vídeo revisado fotograma a fotograma:**
  - postura sentada de frente;
  - manos sobre limón, azúcar, cuchara y jarra;
  - sigue sentado entre fases;
  - vasos tras preparar;
  - vaso en la mano del cliente y a la boca al beber.

## Comprobado sin el juego
- **Compilación y pruebas:** compila y pasa las 59 suites de regresión, además de los contratos de versiones anteriores.
- **`tools/verify_massage_lemonade_0370.py`:**
  - recursos con su huella;
  - claves únicas que no existían en la 0.36.32;
  - estados de los grafos que usa el código, con su marcador de fin;
  - textos en las 23 tablas;
  - valores de TS2.
- **`tools/verify_massage_fixes_0372.py` (0.37.2):**
  - recursos sustituidos y añadidos, con su huella;
  - el asiento sigue al final de la animación de sentarse (< 3 cm);
  - las manos alcanzan limón, azúcar y jarra (< 12 cm);
  - estados «Seated» y vaso en los grafos;
  - código de limas, espera sentado y vaso.
- **Resto del paquete:** todos los demás recursos de la 0.36.32 quedan idénticos byte a byte.

## Pendiente de comprobar en el juego
El banco de pruebas no cubre estas partes:
- **Puesto con niños:** un niño atendiendo y un niño comprando. Tienen sus propias animaciones, con las mismas correcciones.
- **Aprender masajes en Trotamundos:** Acupresión en China, Tejido profundo en Francia y Piedras calientes en Egipto.
- **Masajes de Acupresión y Tejido profundo** completos.
- **Frecuencia del destrozo autónomo:** el banco lo fuerza, así que falta ver si el 2 % cada 10 minutos te parece bien en una partida normal.
- **Uniforme del masajista NPC:** con Cuatro Estaciones, en exteriores y con frío TS3 le pone su ropa de abrigo en lugar del uniforme. Es el comportamiento normal del juego.
