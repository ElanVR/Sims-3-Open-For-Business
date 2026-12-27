# Abren Negocios completo: expansión original frente al mod 0.40.9

Fecha: 25/12/2026. **Solo análisis: no se ha cambiado nada del mod.**

**Método.** Se tomó como contenido de la expansión todo objeto de su paquete que no existe en el juego base, Universitarios ni Noctámbulos: 630 definiciones nuevas (incluyen piezas internas, no solo artículos de catálogo). Se compararon con los fuentes del mod. Es una lectura estática: nada se ha medido jugando. Los identificadores `grupo:rutina` son de Los Sims 2.

Las 9 diferencias del **sistema de negocios** están en `COMPARACION_NEGOCIOS_TS2_0_40_9.md`. Aquí la numeración sigue desde el 10.

## 1. Resumen por área

| Área | Estado en el mod |
|---|---|
| Negocio, clientes, empleados, encargados, rangos | Portado, con las diferencias 1–9 del otro informe |
| Expositores, caja, máquina de boletos, carteles, coche | Portado (falta la caja antigua) |
| Toldos | Portado: los 14 tipos originales, con herramienta propia |
| Ropa, salón, podio y restaurante | Portado, con las adaptaciones aprobadas |
| Puesto de limonada | Portado |
| Fabricación: 3 mesas y 18 productos | Portado; falta «Practicar» (10) |
| Juguetes y flores | Portado; falta el miedo al payaso (13) |
| Robots y Servo | Portado; falta «Poner a punto» (12) |
| 7 insignias de talento | Portado |
| Ventajas de negocio | Portado: 25 ventajas |
| Premios Primer Simoleón y Lo mejor de lo mejor | Portado |
| Deseos, miedos y recuerdos | **No está** (14 y 15) |
| Interacciones sociales nuevas fuera del negocio | Falta la mayoría (11, 12, 16, 17) |
| Ascensores | Equivalente propio de Los Sims 3 (aprobado) |
| Muebles, decoración, puertas, ventanas, escaleras | **No está** |
| Ropa y peinados de Crear un Sim | **No está** |
| Villa Aguazul (*Bluewater Village*), sus solares y familias | **No está** |
| Emisoras de música de tienda | **No está** |

## 2. Lo que se comprobó igual

- **Las 18 recetas:** el porcentaje de fallo y la duración por nivel de insignia coinciden con las tablas originales en todos los productos.
- **Insignias iniciales de los candidatos:** mismo reparto de 0 a 5 puntos y mismos topes (5 de bronce, 2 de plata, 1 de oro; `7F544EEA:1003`/`1004`).
- **Boca de dragón:** mismo ciclo, 25 % de probabilidad, radio de 3 casillas y efecto en necesidades (`7F0A24FD:1001`).
- **Presentes en el código, sin comparar cifra a cifra:** versiones defectuosas del payaso, la cometa y el aspersor; trucos del ladrillo; Servo descontrolado, descargas, rescate, reparación, recarga, apagado y tareas; arenga con megáfono.

## 3. Mecánicas que faltan

### 10. «Practicar» en las mesas de trabajo
- **Los Sims 2:** la entrada existe en las tres mesas, pero lleva la marca de depuración (`0x80`): el jugador nunca la ve.
- **Mod:** no la tiene.
- **Corrección:** no es una diferencia real para quien juega. **Recomendación:** dejarlo como está.

### 11. Pedir a alguien que atienda la tienda
- **Los Sims 2:** existe como interacción social, con su opción de pedirle que pare.
- **Mod:** solo como ajuste del encargado (`ManagerMindStore`, `src/BusinessManagers.cs:55`).
- **Recomendación:** opcional; la función ya se puede usar por otra vía.

### 12. «Poner a punto» al Servo
- **Los Sims 2:** interacción de coqueteo con destornillador, aceptación, rechazo y cambio de relación (`7FA3EF61`).
- **Mod:** no está. Las reparaciones sí.
- **Recomendación:** portar.

### 13. Miedo al payaso de la caja
- **Los Sims 2:** el payaso defectuoso puede dejar un recuerdo de miedo (`7FF15457:1005`).
- **Detalle leído después:** el susto (`1005`) solo afecta a Sims amables (valor de personalidad de 350 o más, BCON `1001:7`). Baja 25 la motivación 15 y 75 la motivación 9 (constantes 11 y 12) y guarda el recuerdo. Lo sufren quien juega y todos los que miran (`1002`), si son amables. El mod no tiene todavía la opción «Mirar» del payaso.
- **Mod:** el juguete defectuoso existe, pero no deja ningún estado (`src/WorkbenchPlay.cs`).
- **Recomendación:** portar como estado de ánimo de Los Sims 3.

### 14. Deseos y miedos de negocios
- **Los Sims 2:** unos 49 textos nuevos: abrir un negocio, alcanzar un rango, vender cierta cantidad, contratar, despedir, ganar una insignia, recibir una buena reseña, vender limonada, cambio de imagen, etc. Uno es de toda la vida: tener varios negocios de máximo rango.
- **Viabilidad en Los Sims 3:** el gestor de deseos del juego tiene funciones para leer deseos y árboles adicionales (`ParseNodePrimitivesFromXmlDbData`, `ParseDreamTreeByKey`). Falta una prueba dentro del juego.
- **Mod:** ninguno. Los deseos cumplidos solo dan influencia.
- **Recomendación:** es la ausencia más visible para quien juega. Es también el trabajo mayor de esta lista: hay que estudiar antes si Los Sims 3 admite deseos añadidos sin sustituir archivos del juego.

### 15. Recuerdos de negocios
- **Los Sims 2:** primer negocio, negocio de máximo rango, premio Lo mejor de lo mejor, las 7 insignias de oro, primer ÑiquiÑiqui con un robot, robot descontrolado y caída en ascensor.
- **Mod:** ninguno; esos momentos solo dejan avisos o registro propio cuando los hay.
- **Recomendación:** portar los de negocio e insignias.

### 16. Reportero
- **Los Sims 2:** es un personaje propio que visita el negocio. Comunica su reseña con un aviso en pantalla (`7F028F29:1055`), igual que el mod.
- **Corrección:** «Felicitar» (`7FCB9CB0`) no es del reportero: es una charla general que cualquier Sim usa sobre un buen recuerdo de otro (`7F01EC29:2177`).
- **Mod:** un cliente residente hace de crítico y la reseña llega como aviso.
- **Recomendación:** dejarlo como está.

### 17. Otras interacciones sociales nuevas
- Fanfarronear, Burlarse y Hacer cosquillas: Los Sims 3 tiene recursos con esos nombres; no se ha comparado su comportamiento.
- Piedra, papel o tijera y Bailar sobre los pies: el mod no las tiene y no se localizó un equivalente en el juego.
- **Recomendación:** dejarlas fuera; no pertenecen al negocio.

### 18. Mal peinado y descontento
- **Los Sims 2:** un cambio de imagen fallido deja un «mal día de pelo» que dura un tiempo.
- **Mod:** el corte fallido cambia el aspecto y baja la relación 2 puntos (`src/SalonService.cs:202`), sin estado de ánimo.
- **Recomendación:** portar como estado de ánimo.

### 19. Adolescentes propietarios
- **Los Sims 2:** para abrir un negocio por teléfono basta con ser adolescente (`7FB06133:1003`, edad mínima 16 en la tabla `0110`).
- **Mod:** exige joven adulto o mayor (`src/BusinessUI.cs`, `CanCreate`).
- **Recomendación:** portar para el negocio en casa. No se ha comprobado si el original también les deja comprar solares comunitarios.

### 20. Traspasar o vender el negocio
- **Los Sims 2:** la escritura permite transferir la propiedad a otro Sim (`7F2E6559`) o devolver el solar a la comunidad por dinero.
- **Mod:** se puede retirar el negocio conservando el solar, y hay sucesión al morir el dueño. No hay traspaso en vida ni venta a otro Sim.
- **Recomendación:** portar el traspaso; la venta del solar puede quedar en el sistema de Los Sims 3.

## 4. Contenido que falta

Son artículos sin reglas de negocio, salvo donde se indica.

- **Útiles para un negocio (21):** caja registradora antigua, 4 carteles de tienda (de techo, de poste, de pie y de pared), 2 mostradores comerciales, espejos de salón, 2 altavoces de tienda con sus emisoras y 3 libros vendibles.
- **Comidas (22):** tarta de queso y pastel de bayas. No se ha comprobado si Los Sims 3 ya las tiene.
- **Muebles y decoración (23):** unas 17 esculturas (gigantes, osos, esferas), 13 lámparas, el conjunto Misión, 5 armarios, 4 cómodas, 3 cuadros, plantas, alfombras, fuente y 4 manzanos.
- **Construcción (24):** 8 diseños de puerta, 11 de ventana, 3 columnas y sus uniones, y 6 piezas de escalera modular.
- **Crear un Sim (25):** el paquete contiene unos 2300 registros de apariencia, pero mezcla ropa, pelo y pieles internas. No se ha separado cuántas prendas son realmente nuevas.
- **Villa Aguazul (26):** unos 40 solares y las familias Delarosa, Jacquet, Tinker, Ramírez, Larson, Landgraab y Gieke. No se puede trasladar tal cual: habría que reconstruirla en un mundo de Los Sims 3.

## 5. Adaptaciones ya aprobadas, que no se cuentan como diferencias

Interfaz y tipografía propias de Los Sims 3, ropa y peinados mediante su Crear un Sim, ascensores e inventario del juego, masajes, contratación con ocupación formal, horario semanal, solares comunitarios de 24 horas, sucesión, sin atajos de teclado y demás acuerdos anteriores.

## 6. Prioridad recomendada

1. **Primero, corregir el negocio:** diferencias 1–7 del otro informe, más el reportero (16).
2. **Después, mecánicas pequeñas:** 10, 12, 13, 18, 19 y 20.
3. **Luego, recuerdos (15) y deseos (14)**, con un estudio técnico previo.
4. **Contenido útil para tiendas (21).**
5. **Dejar fuera** salvo petición: 11, 17 y 22–26.

## 7. Límites

- No se han contado los suelos, paredes, tejados ni vallas nuevos.
- No se han comparado voces ni efectos de sonido. La documentación de la versión 0.33.4 daba por no convertidas las voces y pisadas originales, y no se ha vuelto a revisar.
- No se ha jugado ni compilado nada para este informe.
