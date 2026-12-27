# Restaurante, peluquería, ropa y máquina de entradas: Los Sims 2 frente al mod 0.40.9

Fecha: 25/12/2026. **Solo análisis: no se ha cambiado nada del mod.**

**Método.** Se leyeron las rutinas y tablas originales de Los Sims 2 (versión final del juego) y se contrastaron con los fuentes del mod. Nada se ha medido jugando. Los identificadores `grupo:rutina` son de Los Sims 2. La numeración sigue la de los tres informes anteriores (1–35).

## Resumen

| N.º | Área | Diferencia | Tipo | Prioridad |
| --- | --- | --- | --- | --- |
| 36 | Ropa | Deportiva e interior tienen las reglas intercambiadas | Error | Alta |
| 37 | Ropa | El Sim pasa 4 minutos en el probador, no unos 12 | Ajuste | Baja |
| 38 | Ropa | Un rechazo en el probador no baja la relación | Falta | Media |
| 39 | Peluquería | La relación cambia por el resultado y no por la propina | Distinto | Baja |
| 40 | Restaurante | El reloj de la comida no se reinicia al pedir y falta el premio por pedido rápido | Error | Alta |
| 41 | Restaurante | Esperar mesa no afecta a la fidelidad | Falta | Alta |
| 42 | Restaurante | Sin mesa libre, el grupo se queda bloqueando el podio | Distinto | Alta |
| 43 | Restaurante | Los clientes no se juntan para comer | Falta | Media |
| 44 | Restaurante | El recepcionista no vende la carta ni se distrae | Falta | Media |
| 45 | Restaurante | Quien rechaza la carta siempre se va | Distinto | Baja |

La máquina de entradas no tiene ninguna diferencia de reglas.

## 1. Máquina de entradas (`7FFA8BDF`)

**Igual:** cobro por adelantado de 60 minutos y renovación cada 60; precio aceptado que se conserva aunque cambie la tarifa; fidelidad +20 al comprar, +10 al renovar y −50 al rechazar o no poder pagar; el dueño, su familia y los empleados entran gratis; la cita del Sim controlado paga con su propio dinero; apagar o encender la máquina no cuesta nada.

**Diferencias:** ninguna.

## 2. Ropa y probadores (`7FE10572`, `7F48AF7A`)

**Igual:** precio base de 200 por prenda; 10 prendas en los percheros sencillos y 15 en los caros; tarifas de diario 200, formal 400, pijama 75, baño 150 y exterior 300; la sugerencia de ropa se decide antes de elegir la prenda; condiciones para aceptar compañía en el probador; reacción de los que miran; cambios de necesidades al terminar.

### 36. Ropa deportiva e interior intercambiadas (error)
- **Los Sims 2:** la categoría 3 es **deportiva** y cuesta 100; la 11 es **interior** y cuesta 50 (`7FE10572:2001`). Lo confirman los textos del menú (`2060`). Un niño puede probarse ropa interior, pero no deportiva; una embarazada, deportiva pero no interior (`2012`).
- **Mod:** lo tiene al revés en los dos sitios (`src/ClothingRules.cs`, `CommunityCategoryPrice` y `CanTryCategory`).
- **Efecto:** en las tiendas públicas la deportiva cuesta 50 y la interior 100, y los menús de niños y embarazadas ofrecen la categoría equivocada. En las tiendas con dueño el precio no cambia, porque es uno por perchero.
- **Recomendación:** corregir.

### 37. Tiempo dentro del probador
- **Los Sims 2:** 350 ciclos, unos 12 minutos de juego (`7F48AF7A:2001`).
- **Mod:** 4 minutos (`src/ClothingFittingJourney.cs`).
- **Efecto:** hay menos tiempo para que otro Sim pida entrar.
- **Recomendación:** opcional. Alargarlo también ocupa más el probador.

### 38. Rechazo en el probador
- **Los Sims 2:** el rechazo resta 5 de relación, además de bajar la vida social (`7F48AF7A:2001`; tabla 1002).
- **Mod:** guarda el recuerdo y muestra la reacción, pero no toca la relación (`src/ClothingBoothSocials.cs`).
- **Recomendación:** portar.

## 3. Peluquería (`7FD73C8F`)

**Igual:** probabilidad de fallo según la insignia; número de repeticiones; puntos de práctica 30, 10 y 5; fidelidad +50 si sale bien y −80 si sale mal; espera máxima de 90 minutos con −50; propina desde 500 de fidelidad, al 50 %, de 10 a 49; se cobra aunque salga mal; edad mínima del estilista.

### 39. Relación con el estilista
- **Los Sims 2:** las rutinas del sillón no cambian la relación. La cambia la **propina**: +3 para los dos (`7F46B637:1005`).
- **Mod:** suma 2 si sale bien y resta 2 si sale mal, siempre; la propina no la cambia (`src/SalonService.cs:202`, `src/SalonTips.cs`).
- **Recomendación:** opcional. El efecto es pequeño.

## 4. Restaurante (`7FDFFE55`, `7F57A034`, `7F1F9E13`)

**Igual:** hambre necesaria para sentarse; límites de espera en el podio (150 minutos con dueño y 45 en públicos); prioridad en la cola; penalizaciones por esperar al camarero (−30) y la comida (−20); comida buena, quemada y cara; fallos de cocina y bandejas caídas; pedir otra ronda; irse sin pagar; cierre del negocio.

### 40. Reloj de la comida y premio por pedido rápido (error)
- **Los Sims 2:** hay dos premios de +50: si se toma el pedido en 10 minutos y si la comida llega en 10 minutos. El reloj **vuelve a cero al pedir** (`7FDFFE55:207C`, tabla 2002).
- **Mod:** solo existe el premio de la comida, y su reloj cuenta desde que el grupo se sienta (`src/RestaurantFlow.cs:117`, `214` y `292`).
- **Efecto:** se pierde un premio, el otro es casi imposible de ganar y la penalización por comida lenta llega antes. La fidelidad sube menos de lo debido.
- **Nota:** ya figuraba en la auditoría 0.13.0 y sigue sin corregir.
- **Recomendación:** corregir.

### 41. Espera hasta sentarse
- **Los Sims 2:** en negocios con dueño, +30 si se sientan en 10 minutos; −20 a los 90 minutos y otro −20 cada 20 más (`7FDFFE55:2004`).
- **Mod:** esa espera no cambia la fidelidad.
- **Nota:** también figuraba en la auditoría 0.13.0.
- **Recomendación:** portar junto con la 40.

### 42. No hay mesa para el grupo
- **Los Sims 2:** el recepcionista se lo dice, la fidelidad baja 50, el grupo sale de la cola y no puede volver a pedir mesa durante un tiempo (`7F57A034:100B` y `1016`).
- **Mod:** si es el grupo de un Sim controlado, avisa y lo libera, sin penalización. Si son clientes, siguen en el podio hasta que se libere una mesa: el límite de espera se detiene y nadie más de la cola es atendido (`src/RestaurantReception.cs`, `Tick`, `QueueHead` y `AdvanceWait`).
- **Efecto:** con el local lleno, un grupo grande puede frenar a otros más pequeños que sí cabrían.
- **Recomendación:** corregir. Puede causar atascos.

### 43. Grupos de clientes
- **Los Sims 2:** al pedir mesa, un cliente puede juntarse con hasta 3 personas del solar con las que se lleve mínimamente bien: 5 o más de relación diaria en ambos sentidos (`7FDFFE55:205D` y `2094`).
- **Mod:** solo une a quienes ya forman un grupo propio del juego, con un máximo de 3 personas en total (`src/RestaurantFlow.cs`, `JoinAutomatic`).
- **Efecto:** casi todos los clientes comen solos. Se relaciona con la diferencia 2.
- **Recomendación:** portar junto con la 2.

### 44. Recepcionista sin nadie que atender
- **Los Sims 2:** intenta vender la carta a los clientes que la miran, con técnicas de venta y según su insignia (`7F57A034:100C` y `100D`). Además, con poca insignia pasa más ratos distraído o hablando por teléfono (`7F1F9E13:100C`).
- **Mod:** espera de pie. Solo vende el empleado de ventas (`src/RestaurantHostDuty.cs`, `src/BusinessSession.cs`).
- **Recomendación:** portar las ventas. Los ratos distraído son opcionales, porque pueden retrasar el servicio.

### 45. Cliente que rechaza la carta
- **Los Sims 2:** el 65 % se va; el resto sigue en el negocio y no puede volver a pedir mesa durante un tiempo (`7FDFFE55:2067`).
- **Mod:** se va siempre (`src/RestaurantCustomers.cs`, `Reject`).
- **Efecto:** se nota sobre todo en negocios mixtos.
- **Recomendación:** portar.

## 5. Detalles menores

- Tras la peluquería se va el 80 % de los clientes; en el mod, cerca del 75 %, como después de cualquier compra.
- Los Sims 2 permite fijar el precio de todos los artículos de un tipo; en el mod solo lo encontré en las mascotas.

## 6. Sin confirmar

- **Peluquería:** el código original parece no cobrar a un Sim controlado cuando es el cliente (`7FD73C8F:1014`), aunque el menú muestre el precio. El mod sí le cobra. Conviene verlo en Los Sims 2 antes de decidir.
- **Restaurante:** los mínimos de fidelidad para dar propina dependen de una tabla que no pude resolver; el mod usa 250.
- **Restaurante:** no pude traducir a minutos el tiempo sin poder pedir mesa de las diferencias 42 y 45.
- **Probador:** no comprobé cuánto sube la relación cuando se acepta, porque el mod usa el efecto propio de Los Sims 3.
- La animación, las rutas y los tiempos reales exigen verlos en el juego.

No se cuentan como diferencias las adaptaciones ya aprobadas.
