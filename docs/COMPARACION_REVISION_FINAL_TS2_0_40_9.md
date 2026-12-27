# Revisión final: ventas, empleados, encargados, ventajas y robots. Los Sims 2 frente al mod 0.40.9

Fecha: 25/12/2026. **Solo análisis: no se ha cambiado nada del mod.**

**Método.** Se leyeron las rutinas y tablas originales de Los Sims 2 y se contrastaron con los fuentes del mod. Nada se ha medido jugando. Los identificadores `grupo:rutina` son de Los Sims 2. La numeración sigue la de los cuatro informes anteriores (1–45).

## Resumen

| N.º | Área | Diferencia | Tipo | Prioridad |
| --- | --- | --- | --- | --- |
| 46 | Ventas | La relación cambia con los números de otra tabla, casi siempre el doble | Error | Alta |
| 47 | Ventajas | Manipular baja la relación cuando sale bien, y debería subirla | Error | Alta |
| 48 | Ventajas | Red, animar, discurso y transmitir no cambian la relación | Falta | Media |
| 49 | Empleados | Al cambiar el sueldo solo hay 2 reacciones, no 5 | Falta | Media |
| 50 | Empleados y clientes | Llegan con las necesidades que tuvieran, no con las de su papel | Falta | Media |
| 51 | Empleados | No hay puestos de bar, café ni DJ | Falta | Media |
| 52 | Peluquería | Un Sim controlado paga; en el código original no | Distinto | Baja |
| 53 | Casa | No se puede vender un objeto a precio de mayorista | Falta | Baja |

## 1. Diferencias

### 46. Relación al vender y al contratar (error)
- **Los Sims 2:** cada técnica guarda dos números por resultado: cuánto sube la necesidad social y cuánto cambia la relación. La rutina común `7FD46CD0:0264` recibe primero el social y después la relación.
- **Mod:** aplica a la relación el número de la necesidad social y no toca esa necesidad (`src/CustomerSalesRules.cs:32`, `Relationship`).

| Técnica | Relación en Los Sims 2 (sale bien / mal) | Relación en el mod |
| --- | --- | --- |
| Venta básica (`7F862133`) | +2 / −2 | +4 / −4 |
| Venta agresiva (`7FAFBCC0`) | +3 / −3 | +6 / −6 |
| ¿Puedo ayudarle? (`7FF1DF47`) | +5 / −3 | +8 / −5 |
| Deslumbrar (`7FC25194`) | +5 / −5 | +10 / −10 |
| Ofrecer descuento (`7F582072`) | +4 / −4 | +8 / −8 |
| Mostrar objeto (`7F53EAC7`) | +3 / −5 | +3 / −5 (igual) |
| Contratar (`7F710547`) | +5 / −8 | +10 / −4 |

- Los valores son los del vendedor o del dueño. Los del otro Sim varían en uno o pocos puntos.
- **Efecto:** vendiendo se hacen amigos, o enemigos, cerca del doble de rápido.
- **Recomendación:** corregir. Es un cambio pequeño.

### 47. Manipular (error)
- **Los Sims 2:** si sale bien, la relación sube 5. Si sale mal, baja 10 (`7F9D77CB:1003`, tablas `1000` y `1004`). El castigo está en la fidelidad: −300 o −150.
- **Mod:** baja 10 si sale bien y 5 si sale mal. La fidelidad es correcta (`src/CustomerSalesRules.cs:32`).
- **Además:** Los Sims 2 acepta con fidelidad y humor de 0 o más; el mod exige más de 0. Un cliente nuevo con fidelidad 0 siempre rechaza.
- **Recomendación:** corregir junto con la 46.

### 48. Las conversaciones de las ventajas no cambian la relación
- **Los Sims 2:** valores de quien habla, aceptada / rechazada:

| Conversación | Relación |
| --- | --- |
| Transmitir una ventaja (`7F629EAA`) | +5 / −7 |
| Red y Red de poder (`7F182A83`) | +5 / −7 |
| Levantar el ánimo (`7F182A34`) | +3 / −5 |
| Discurso motivador (`7FCECBBD`) | +3 / −5 |

- **Mod:** se aplican el efecto y el coste, pero la relación entre los dos Sims no cambia (`src/BusinessPerkRuntime.cs`, `Social`; `src/BusinessPerkLesson.cs`).
- **Recomendación:** portar junto con la 5 (órdenes a empleados).

### 49. Reacción al cambiar el sueldo
- **Los Sims 2:** compara el sueldo nuevo con el anterior y con el nivel de sueldo resultante (`7F1E557F:1005`). Hay cinco reacciones:
  - Sube y queda alto: eufórico, +10.
  - Sube y queda normal: agradecido, +8.
  - Sube, pero sigue siendo malo: decepcionado, −3.
  - Baja, pero sigue siendo aceptable: decepcionado, −5.
  - Baja y queda malo: enfadado, −10.
- **Mod:** agradecido si sube o queda igual, decepcionado si baja, y sin cambio de relación (`src/EmployeeOrder.cs:105`).
- **Recomendación:** portar. Completa la diferencia 5.

### 50. Necesidades al llegar
- **Los Sims 2:** al llegar, el juego pone las necesidades de cada visitante según su papel (`7FD46CD0:051E`, tablas `0168` y `0169`), con un pequeño ajuste por personalidad:

| Necesidad | Empleado o dueño | Cliente |
| --- | --- | --- |
| Energía | 70 a 90 | 50 a 90 |
| Hambre | 55 a 75 | −30 a 50 |
| Higiene | 55 a 75 | 30 a 70 |
| Vejiga | 55 a 75 | 0 a 80 |
| Social y diversión | 15 a 50 | −20 a 20 |

- **Mod:** solo prepara las necesidades en los comercios públicos sin dueño (`src/BusinessSession.cs:182`). En los demás, cada Sim llega como estuviera.
- **Efecto probable:** empleados que piden descanso al poco de empezar y clientes que se van antes. No está medido.
- **Recomendación:** portar al menos para los empleados. Nunca debe tocar a Sims controlados.

### 51. Puestos de bar, café y DJ
- **Los Sims 2:** los trabajos de empleado incluyen camarero de barra, barista y DJ (`7F827001`, textos `012E`).
- **Mod:** no existen (`src/BusinessModel.cs:12`, `StaffJob`). No encontré ningún documento que los excluya a propósito.
- **Límite:** vi los puestos en la lista de trabajos, pero no leí a fondo su funcionamiento.
- **Recomendación:** decidir. Es contenido nuevo, no una corrección.

### 52. Pago en la peluquería
- **Los Sims 2:** la rutina de pago termina antes de cobrar si el cliente es un Sim controlado (`7FD73C8F:1014`).
- **Mod:** le cobra.
- **Recomendación:** dejarlo así. Cobrar parece más lógico.

### 53. Vender a precio de mayorista
- **Los Sims 2:** existe «Sell at Wholesale Cost» para un solar habitable que no sea un negocio (`7FD46CD0:0511` y `0512`). No identifiqué todos los objetos que la ofrecen.
- **Mod:** no hay equivalente propio.
- **Recomendación:** opcional.

## 2. Comprobado e igual

- **Ventas:** probabilidad de aceptar, puntos de interés, fidelidad y repetición de técnicas. Las excepciones son las diferencias 46 y 47.
- **Empleados:** sueldo justo, requisitos de encargado, insignias iniciales, salida por necesidades y fórmula de renuncia. Una orden de asignar tarea se acepta siempre, como en el mod.
- **Encargados:** revisión cada 30 minutos y prioridades de tareas.
- **Ventajas:** premios en dinero, descuentos de mayorista, puntos de reputación, Red, costes de necesidades y 30 % extra de ventas.
- **Robots:** precio de fabricación, fallos, tiempos, insignias, desgaste, probabilidad de avería, umbral de hambre y precio de entrega.
- **Servo:** consumo de energía, recarga y reparación. Sigue pendiente la diferencia 27.

## 3. Dudas anteriores resueltas

- **«Practicar» (10):** usa la misma rutina que fabricar. La diferencia se mantiene: el mod no la ofrece.
- **Entrada de pago:** el cobro por tiempo del mod no se suma a la máquina de entradas. Solo actúa cuando no hay máquina.
- **Peluquería:** era una duda y ahora es la diferencia 52.

## 4. Sin confirmar

- Fidelidad mínima para dar propina en el restaurante. El mod usa 250; no pude resolver la tabla original.
- Tiempo exacto sin poder pedir mesa en las diferencias 42 y 45.
- Animaciones, rutas y ritmo real. Solo se ven jugando.

## 5. Alcance

Con este informe quedan revisadas las áreas que faltaban. Leer código no garantiza encontrar el 100 % de las diferencias: parte de la lógica original está en scripts que solo se consultaron por su nombre y resultado. Las adaptaciones ya aprobadas no se cuentan.
