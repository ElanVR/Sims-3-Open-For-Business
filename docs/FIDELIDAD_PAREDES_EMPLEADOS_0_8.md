# Fidelidad, letreros de pared y empleados — 0.8.0

## Correcciones

**Fidelidad.** El índice de la página sí cambiaba, pero sustituir la imagen no invalidaba el control nativo. Ahora se solicita su repintado después de reemplazarla. Una miniatura que falla vuelve a intentarse; los registros repetidos del mismo Sim no generan páginas adicionales. El mismo ajuste de repintado se aplica a los retratos de contratación.

**Letreros murales.** La revisión anterior ajustó la malla y las flags OBJD, pero VPXY todavía apuntaba al FTPT del objeto de suelo utilizado como base. El FTPT es la huella de colocación; RSLT es otro recurso distinto y retirarlo no corregía esa huella. Ahora las dos variantes murales apuntan al FTPT nativo del objeto `SculptureWallMountedFish`, `03B4C61D:00000000:F62D0778A37A8E13`. Se conservan sus flags de borde de pared `0xCC02` y la colocación `None = 1`.

El cartel mural «Agotado» también se gira 180° alrededor del eje vertical, conservando caras, normales y UV. Su reverso queda en Z = −0.495, a 5 mm del plano de pared, con su cara visible hacia la estancia. El producto mantiene la posición y orientación guardadas. Las variantes de suelo, encimera, estante y techo conservan su conversión anterior.

**Después de instalar, vende y vuelve a colocar el letrero de abierto/cerrado antiguo**, para que TS3 vuelva a calcular su colocación con la huella corregida. Prueba un producto mural colocado correctamente, vendido y repuesto; no borres manualmente su cartel de agotado.

## Gestión de empleados

Haz clic en un empleado desde un Sim del hogar propietario:

**Abren Negocios… → Gestionar empleado…**

| Acción | Funcionamiento |
|---|---|
| Asignar tarea | Ventas, caja, reposición, limpieza, fabricación, cocina, estilismo o camarero; conserva las implementaciones existentes de esos puestos. |
| Dejar de asignar tareas | Mantiene el contrato y salario, pero suspende los encargos automáticos. |
| Volver al trabajo | Reactiva la tarea. Una necesidad urgente debe atenderse antes de reanudar. |
| Cambiar salario | Liquida primero los minutos trabajados al salario anterior y aplica la nueva tarifa. |
| Tomarse un descanso | Libera el puesto durante 30 minutos simulados. |
| Enviar a casa | Liquida salario y termina el turno del empleado; conserva el contrato. |
| Ascender a gerente | Requiere cinco niveles de insignia acumulados y un negocio comunitario. |
| Degradar a empleado | Vuelve a ventas; si era el último gerente, desactiva la gestión remota. |
| Despedir | Pide confirmación, paga lo pendiente y retira el contrato. |
| Elegir / quitar uniforme | Selecciona un atuendo existente del empleado (diario, formal, deportivo o trabajo). Recupera su atuendo anterior al enviarlo a casa. No abre un editor CAS de uniformes personalizados. |

Un gerente cualificado también puede gestionar otros empleados, pero no a otro gerente. Las opciones no están disponibles para niños, visitantes o empleados despedidos. Funcionan con el local cerrado, para preparar el negocio.

Cambiar de tarea o despedir a un cajero durante un cobro enlazado muestra un aviso para esperar a que termine; evita cortar la transacción. Cambiar su salario sigue disponible. Estas órdenes administrativas no inician una conversación ordinaria ni quedan eliminadas por la protección contra distracciones del empleado.

Se corrigió también el filtro raíz de las interacciones sociales comerciales: ahora evalúa las opciones disponibles antes de ocultar el menú. Enseñar insignias y las acciones de motivación conservan sus requisitos de insignias o ventajas.

## Esfera del empleado

Durante el turno aparece una esfera sobre los empleados presentes en el mismo solar y nivel del Sim activo, dentro de la pantalla. Desaparece al terminar el turno, enviar a casa, despedir, cambiar de solar, entrar al mapa o abandonar el mundo.

| Satisfacción del mod | Color |
|---|---|
| 70–100 | Verde |
| 45–69 | Amarillo |
| 20–44 | Naranja |
| 0–19 | Rojo |

La esfera es una imagen propia con volumen aparente, proyectada desde la posición del Sim mediante la API de TS3; no sustituye el plumbob. El recurso que utilizaba la implementación anterior no estaba incluido ni se resolvía en el juego. Ahora está empaquetado y su existencia se comprueba explícitamente.

Estos umbrales representan la satisfacción laboral que ya utiliza el mod. No se afirma equivalencia exacta con el cálculo interno del indicador de TS2 ni oclusión tridimensional de esta imagen de interfaz.

## Investigación y comprobaciones

Se consultaron los BHAV de las instalaciones locales EP3 y EP9: `Business - Employee Bob - Update`, `Greet Employees And Set Plumb Bob` y las acciones `Social - Business - Manage` de salario, asignación, descanso, envío a casa, uniforme, ascenso, degradación y despido. El BHAV de actualización del indicador no contiene el cálculo visual completo; no basta para reconstruir el código nativo del motor de TS2. Los extractos quedan en la carpeta de investigación local.

Para la colocación se contrastaron VPXY, OBJD y malla con la decoración mural nativa de TS3. La documentación del autor de las herramientas confirma que el footprint depende de FTPT y VPXY: [Footprint tutorial](https://modthesims.info/showthread.php?t=382724).

La revisión compila contra las bibliotecas locales de TS3. Sus pruebas externas ejecutan los métodos de dibujo de retratos, gestión de empleados y los flujos existentes mediante dobles del simulador. Además se decodifican los recursos del paquete y los buffers de geometría, y se comprueba la referencia real al FTPT mural y la existencia del recurso de la esfera. **Estas comprobaciones no ejecutan TS3 ni certifican su aspecto dentro del juego.**

### Prueba dentro del juego

1. Con al menos nueve clientes registrados, recorre tres páginas de fidelidad y vuelve a la primera.
2. Vuelve a colocar el letrero de abierto/cerrado y mira su soporte lateralmente con paredes levantadas.
3. Vende y repón un cuadro u otro producto mural; comprueba lado visible y distancia a la pared.
4. Convoca empleados: debe aparecer la esfera. Selecciona al propietario y pulsa al empleado para acceder a su gestión.
5. Cambia de tarea, da un descanso, reanuda y envía a casa. Comprueba que el indicador desaparece al acabar el turno.
6. Guarda y carga para comprobar los contratos, tareas y uniformes persistentes.
