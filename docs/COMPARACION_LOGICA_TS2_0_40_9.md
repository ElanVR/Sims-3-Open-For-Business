# Lógica de Abren Negocios: original frente al mod 0.40.9

Fecha: 25/12/2026. **Solo análisis: no se ha cambiado nada del mod.**

**Método.** Se leyeron las rutinas y tablas originales de Los Sims 2 (versión final del juego) y se contrastaron con los fuentes del mod. Es una lectura estática: nada se ha medido jugando. Los identificadores `grupo:rutina` son de Los Sims 2. La numeración sigue la de los dos informes anteriores (1–9 en `COMPARACION_NEGOCIOS_TS2_0_40_9.md`, 10–26 en `COMPARACION_EXPANSION_TS2_0_40_9.md`).

## 1. Diferencias nuevas

### 27. El Servo se descontrola demasiado a menudo (importante)
- **Los Sims 2:** con mal humor, se tira el dado **una vez por hora**, solo en el minuto 0 (`7F79182B:1019`).
- **Mod:** hace la misma tirada **cada minuto** (`src/WorkbenchServoFault.cs:77`). El comentario del código afirma lo contrario del original.
- **Efecto:** hasta 60 veces más tiradas. Un Servo de mal humor se avería casi enseguida.
- **Recomendación:** corregir; es un error.

### 28. La cometa defectuosa no hace nada
- **Los Sims 2:** en cada ciclo de vuelo hay un 20 % de probabilidad de que un rayo electrocute a quien la vuela, de adolescente en adelante (`7FEF86EB:200A`, `7FB1A3CB:1000`).
- **Mod:** solo cambia el aspecto (`src/WorkbenchPlay.cs`).
- **Recomendación:** portar. El mod ya tiene la electrocución del Servo y del centinela.
- **Nota:** con la expansión Las Cuatro Estaciones, la cometa normal también atrae rayos si llueve (30, 50 o 70 %). No es de Abren Negocios.

### 29. El payaso defectuoso castiga a quien no debe
- **Los Sims 2:** asusta a quien da a la manivela y a los que miran, solo si su amabilidad es de 350 o más (dato de persona 2, BCON `1001:7`). Pierden 25 de diversión y 75 de vejiga, y les queda el recuerdo de miedo (`7FF15457:1001`, `1002` y `1005`).
- **Corrección:** la primera versión de este informe decía que solo afectaba a los que miran y a los de rasgo bajo; era un error de lectura.
- **Mod:** resuelto junto con la 13, para quien juega y para quien mira (opción «Mirar» añadida).

### 30. Charcos del aspersor
- **Los Sims 2:** solo el aspersor defectuoso deja charcos (`7F05E901:200C`).
- **Mod:** los dejan los dos, en cada ciclo, y además se añade el estado «empapado». El defectuoso resta 5 de higiene, algo que no encontré en el original.
- **Recomendación:** charcos solo con el defectuoso.

### 31. Diversión de los juguetes
En Los Sims 2 cada juguete tiene su ritmo y su tope. El mod usa el mismo para todos salvo el tiovivo, que coincide.

| Juguete | Los Sims 2: por hora (tope) | Mod |
|---|---|---|
| Ladrillo | 50 (100) | 45 (100) |
| Payaso de la caja | 100 (100) | 45 (100) |
| Cometa | 50 (75) | 45 (100) |
| Aspersor | 100 (100) | 45 (100) |
| Robot de juguete | 55 (90) | 45 (100) |
| Coche de bomberos | 40 (85) | 45 (100) |

- **Mirar:** en el original da diversión continua; en el mod, 4 puntos al terminar.
- **Recomendación:** portar la tabla. Es un cambio sencillo.

### 32. El robot de juguete no se rompe al usarlo
- **Los Sims 2:** puede averiarse mientras se juega, y averiado resta 25 de diversión (`7F15FF26:1002` y `1003`).
- **Mod:** solo está averiado si salió mal de la mesa. Averiado, falla el 35 % de los ciclos.
- **Recomendación:** portar el desgaste.

### 33. Niños pequeños y payaso de la caja
- **Los Sims 2:** al girar la manivela se atrae a los niños pequeños cercanos, y también pueden usarlo (`7FE1FE8A:2002` y `2007`).
- **Mod:** no pueden (`src/WorkbenchPlay.cs:106`).
- **Recomendación:** opcional; necesita animaciones propias.

### 34. Vender desde la mesa un producto defectuoso
- **Los Sims 2:** «Vender» paga **la mitad** si el producto está averiado (`7F067AA0:2020`).
- **Mod:** paga el valor completo (`src/WorkbenchInteraction.cs:82`).
- **Recomendación:** corregir; hoy fallar no tiene coste.

### 35. El mismo cliente repite limonada
- **Los Sims 2:** quien compra por su cuenta espera **3 horas** antes de volver a comprar (`7F9C13A1:1029`).
- **Mod:** solo recuerda al último transeúnte que compró; los demás pueden repetir a los 10 minutos (`src/LemonadeService.cs:244`).
- **Efecto:** más ingresos que en el original.
- **Recomendación:** corregir.

### Detalles mínimos
- **Mal comportamiento de los robots de suelo:** 36 % en el original, 35 % en el mod.
- **Truco del ladrillo:** reúne público a 6 casillas; en el mod, a 4 y en la misma habitación.

## 2. Diferencias de lógica ya informadas

| N.º | Diferencia | Importancia |
|---|---|---|
| 1 | El original asegura un mínimo de 2 clientes; en el mod pueden ser 0 | Alta |
| 2 | Llegan en grupos de 1 a 3; en el mod, de uno en uno cada 10 minutos | Alta |
| 3 | Crítico: 18 % al día; en el mod, 18 % por cliente | Alta |
| 4 | La reseña no caduca en el mod (error) | Alta |
| 5 | Dar órdenes no cambia la relación con el empleado | Media |
| 6 | Un solo tipo de despido, sin consecuencias | Media |
| 7 | Los empleados descontentos nunca faltan | Media |
| 8 | Los clientes no se quejan | Media |
| 9 | Falta «No puedo permitírmelo» | Baja |
| 10 | Falta «Practicar» en las tres mesas | Media |
| 12 | Falta «Poner a punto» al Servo | Baja |
| 19 | Un adolescente puede tener negocio; en el mod, de joven adulto en adelante | Media |
| 20 | No se puede traspasar ni vender el negocio | Media |

## 3. Reglas que coinciden

- **Servo:** gasto y recarga de energía, agua, umbrales, 70 pasos de descontrol, 3 % de parada, 10 % de descarga y tareas cada hora.
- **Robots:** desgaste, avería, día protegido, activación y reparación.
- **Fabricación:** fallos, duración, calidad por insignia y cambios de diversión, energía e higiene en las tres mesas.
- **Juguetes:** tiovivo completo (ritmo, mareo y −25) y avance de 17 en 17 del truco del ladrillo.
- **Limonada:** precio, vasos, suministros, tabla de compra, caducidad y relación al destrozar el puesto.
- **Salón:** fallos (35/25/10/5), ciclos, espera, fidelidad (+50/−80) y condiciones de la propina.
- **Boletos:** cobro por hora, renovación y fidelidad (+10 y −50).
- **Ventas:** decisión, barra de compra, fidelidad, relación y puntos de insignia de las técnicas revisadas.
- **Fidelidad:** efecto del entorno y pérdida de 2 puntos cada 20 minutos.
- **Insignias:** puntos por nivel y velocidad según la habilidad.
- **Empleados:** probabilidad de renuncia, límites de necesidades y sueldo por niveles.
- **Ventajas:** dinero, reputación, bonificación de venta del 30 %, descuentos de mayorista y coste de la arenga.
- **Restaurante:** esperas y penalizaciones al pedir y al servir, servicio rápido, comida buena, quemada o cara, y fallos de cocina.

Las adaptaciones que ya aprobaste no cuentan como diferencias.

## 4. Lo que no pude confirmar

- **«Practicar»:** está en el menú original, pero no comprobé su coste ni a qué ritmo sube la insignia.
- **Salón:** el mod suma o resta 2 de relación tras el cambio de imagen; no encontré la cifra original.
- **Ventajas sociales** (animar, discurso, manipulación, red social): no releí sus costes; me apoyo en la verificación de la 0.33.0.
- **Restaurante:** no releí la espera para sentarse ni las conversaciones en la mesa.
- **Lectura estática:** los efectos descritos se deducen del código; no los he visto en una partida.

## 5. Orden propuesto

1. **Errores claros:** 27, 4, 34, 35, 30 y 3.
2. **Llegada de clientes:** 1 y 2.
3. **Juguetes:** 28, 29 con 13, 31 y 32.
4. **Empleados:** 5, 6 y 7.
5. **Lo que falta:** 10, 8, 19, 20, 12, 9 y 33.
