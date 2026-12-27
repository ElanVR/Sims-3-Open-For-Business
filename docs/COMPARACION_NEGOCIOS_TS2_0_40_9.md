# Comparación del sistema de negocios: mod 0.40.9 frente a Los Sims 2

Fecha: 25/12/2026. **Solo análisis: no se ha cambiado nada del mod.**

**Método.** Lectura del código original de Los Sims 2 (objetos de EP9, que incluyen Abren Negocios) y de los fuentes del mod 0.40.9. Es una comparación estática: ninguna diferencia se ha medido jugando a los dos juegos. Los identificadores `grupo:rutina` son de Los Sims 2.

## 1. Diferencias que se notan al jugar

### 1. Un negocio con mala fama se queda sin clientes
- **Los Sims 2:** el objetivo de población de un negocio abierto nunca baja de 2 clientes, sea cual sea su rango o la hora (`7F028F29:105C`, nodos 25–26).
- **Mod:** con rango negativo y sin reseña favorable, el objetivo es 0; algunas horas de la noche también dan 0 (`src/CustomerRules.cs:109` y `:123`).
- **Efecto:** un negocio que cae a rango negativo deja de recibir clientes automáticos y apenas puede recuperar fidelidad.
- **Recomendación:** mínimo de 2. Es la más importante.

### 2. Los clientes llegan de uno en uno y siempre al mismo ritmo
- **Los Sims 2:** espera 10–19 minutos entre llegadas, menos el rango (con rango negativo no se alarga: si falta una estrella para subir de nivel, se acorta el doble del rango); una reseña buena resta 5 y una mala suma 5; mínimo 3 (`7F028F29:1056`). Cada vez vienen de 1 a 3 Sims, y cada acompañante tiene un 75 % de probabilidad de buscarse en la misma familia (`105C`, `100E`).
- **Mod:** un cliente cada 10 minutos como máximo, con cualquier rango o reseña (`src/BusinessSession.cs`, `Tick` y `Recruit`).
- **Efecto:** no llegan familias juntas, y la reseña y el rango no aceleran las llegadas.
- **Recomendación:** portar el ritmo y los grupos.

### 3. El crítico aparece demasiado
- **Los Sims 2:** una sola tirada del 18 % al día, y ninguna mientras haya una reseña activa (`7F028F29:105F`, BCON `100B`).
- **Mod:** tirada del 18 % por **cada cliente** que llega, con un máximo de un crítico por apertura (`BusinessSession.cs`, `Recruit`). Con 10 clientes, la probabilidad es de un 86 %.
- **Efecto:** hay crítico casi todos los días.
- **Recomendación:** una tirada diaria y ninguna con reseña activa.

### 4. La reseña no caduca de verdad
- **Los Sims 2:** al vencer el temporizador se borran la reseña y su efecto (`7F028F29:1054`; el ajuste del crítico es de 3 días).
- **Mod:** el panel la oculta a los 3 días (`src/BusinessHud.cs:143`), pero `ReviewScore` sigue sumando o restando 2 clientes hasta la siguiente reseña (`BusinessSession.cs`, `Recruit`; `src/CustomerReview.cs:29`).
- **Efecto:** una mala reseña penaliza sin límite y sin que se vea.
- **Recomendación:** corregir; es un error, no una adaptación.

### 5. Dar órdenes a los empleados no cambia la relación
- **Los Sims 2:** las conversaciones de gestión tienen valores propios de relación al aceptarse o rechazarse. Ejemplos: despedir mal (`7F1B6F78`), despedir bien (`7F8C0B98`), cambiar el sueldo (`7FC66A2C`) y asignar tarea (`7F0716AB`).
- **Mod:** se reproduce la animación, pero la relación no cambia. Solo contratar la modifica (`src/EmployeeHire.cs:61`).
- **Efecto:** subir el sueldo no mejora la relación y despedir no la empeora. La relación influye en si el empleado renuncia.
- **Recomendación:** portar los valores.

### 6. Solo existe un tipo de despido
- **Los Sims 2:** hay dos opciones. «Lay Off» es un despido amable. «You're Fired» deja al Sim furioso y quita 300 o 500 puntos de fidelidad como cliente (`7F1B6F78:1001`, BCON `1000` y `1004`).
- **Mod:** solo «Despedir», con la animación de enfado y sin pérdida de fidelidad, furia ni relación (`src/EmployeeOrder.cs:106`, `src/EmployeeManagement.cs:69`).
- **Recomendación:** añadir el despido amable y las consecuencias del otro.

### 7. Los empleados descontentos nunca faltan
- **Los Sims 2:** si la relación con el dueño es baja para el sueldo que cobra, hay un 50 % de probabilidad de que no venga ese día (`7F028F29:104A` y `1058`, BCON `100D`). Cuanto mejor es el sueldo, menos relación hace falta: 75 con el peor nivel y −50 con el mejor.
- **Mod:** solo faltan si necesitan descansar o están en otro trabajo (`src/Market.cs:150`).
- **Recomendación:** portar la tirada con un aviso que explique la causa.

### 8. Los clientes no se quejan
- **Los Sims 2:** tras una venta fallida o una mala experiencia, un cliente de cada diez se queja al dueño, si está en el local, sobre el empleado que le atendió (`7FBCBEED`, lanzada por `7FD46CD0:0530`). La queja resta fidelidad: −25 si el dueño la atiende (insignia de Ventas de plata o más) y −100 si no. (Corregido el 25/12/2026.)
- **Mod:** no existe.
- **Efecto:** falta el «boca a boca» negativo.
- **Recomendación:** portarla. Es la más costosa, porque necesita animaciones.

### 9. «No puedo permitírmelo»
- **Los Sims 2:** si la venta convence al cliente pero no tiene dinero, se lo dice al vendedor y cambia la fidelidad (`7FE986F2`, ajustes +25 y −50; la lanzan las seis conversaciones de venta).
- **Mod:** compara el precio con los fondos, sin esa conversación ni su efecto (`src/CustomerBehaviour.cs:35`).
- **Recomendación:** prioridad baja.

## 2. Diferencias menores

| Tema | Los Sims 2 | Mod |
|---|---|---|
| Quién es el crítico | Un personaje propio que toma notas (`7FED29A2`) | Un cliente normal que puntúa sin tomar notas |
| Cobro de sueldos | Hora completa, al dar la hora | Por minutos; si falta dinero, paga una parte y guarda la deuda |
| Fidelidad sin el dueño | Solo cambia con un familiar del dueño presente (`7FD46CD0:04CF`) | También cambia si solo está el encargado |
| Mascotas de clientes | Un cliente puede traer la suya (`7F028F29:1071` y `1072`) | El reclutamiento solo elige humanos |

La fidelidad sin el dueño es consecuencia de que los encargados lleven el negocio de verdad, algo ya aprobado. No propongo cambiarla.

## 3. Lo que coincide

- **Clientes:** interés de compra, motivo de compras, decisión 20/35/60, regreso según fidelidad, espera de ayuda y penalizaciones de cola.
- **Rango:** estrellas, umbrales, tope de clientes por rango, límites por hora (salvo el mínimo de 2), ventajas y premios en dinero.
- **Ventas:** bonificación de insignias, barra de compra y fidelidad de las cinco técnicas; velocidad de caja y de reposición (4/3/2/1 ciclos).
- **Empleados:** salario justo, niveles de sueldo, probabilidad de renuncia, límites de necesidades, descanso y prioridades del encargado.
- **Salón y entradas:** fallos, propinas, fidelidad, renovación de entradas y compra para la cita.
- **Restaurante:** esperas y penalizaciones, fallos de cocina (20…1 %), ciclos del chef (10/7/3/1), propina y comida rápida o quemada. Las diferencias A1–D1 de la 0.36.2 constan como resueltas en la 0.36.3; aquí solo he vuelto a comprobar los valores numéricos.
- **Limonada y masajes:** precio de 13, 8 vasos y tabla de compra de la limonada; precio de 100, clase de 500 y 12 ciclos del masaje.

## 4. Adaptaciones ya aprobadas (no se vuelven a consultar)

Tope de 3 productos y 2 horas; horarios semanales; solares comunitarios 24 h; encargados con funcionamiento real; sin tope de empleados; relación única; estado de ánimo en lugar de comodidad y aspiración; interfaz y fuente nativas; herencia del negocio; limpiador; masajes y limonada adaptados; sin compra ni traspaso de solares.

## 5. Límites

- No he repasado uno a uno los tiempos y riesgos de cada receta de los talleres de juguetes, flores y robots.
- Costura y alfarería son de expansiones posteriores a Abren Negocios y quedan fuera.
- El orden de importancia es criterio mío, por efecto en la partida.
