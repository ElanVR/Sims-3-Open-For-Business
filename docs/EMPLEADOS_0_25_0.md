# Uniformes y necesidades de empleados — candidata 0.25.0

## Uniformes

En el empleado: **Abren Negocios… → Gestionar empleado… → Elegir uniforme**.

La ventana usa el marco, botones, pestañas y paneles del diálogo original
**Plan Business Outfit**, recurso EP3 `ABBA6500`. Sus imágenes son privadas:
no se sustituye ningún diálogo del juego ni los selectores de ropa anteriores.

- Ropa por categoría, prendas superiores, inferiores, conjuntos y calzado.
- Peinados y sombreros; el catálogo de uniformes incluye prendas de trabajo de TS3.
- Selección persistente en verde, nueve miniaturas por página, flechas y deslizador.
- Vista previa del empleado, con vistas de cuerpo, detalle y lateral.
- Crear conjuntos y guardarlos en la biblioteca del negocio para otros empleados compatibles.
- Los conjuntos asignados no se pueden borrar desde la biblioteca.
- Cancelar descarta la edición y los cambios pendientes de biblioteca.
- Al aceptar se conserva la prenda y el diseño exactos, incluidos sus colores.

El uniforme se guarda como una receta de piezas, no como el cuerpo de otro Sim.
Se compone sobre el empleado conservando rostro, cuerpo y demás componentes
personales. Se utiliza un atuendo `Special` identificado por su clave completa;
el armario diario, el empleo nativo y los conjuntos de otros mods no se reemplazan.
Las entradas privadas se retiran al enviar a casa, quitar uniforme o retirar el negocio.
La asignación permanece para la siguiente jornada. Se evita aplicarla durante sueño
o embarazo con ropa premamá y a Plumbots.

Este editor funciona también con **Ropa adquirida** activada: los uniformes no
se cobran, no se añaden al inventario de ropa y no habilitan prendas para uso personal.
El selector antiguo de atuendos existentes se conserva como compatibilidad de las
asignaciones ya guardadas; las asignaciones nuevas usan el editor.

### Adaptación al motor de TS3

El arte y la disposición proceden de TS2. Se utilizan prendas, peinados y
miniaturas compuestas de TS3, no se han convertido las prendas CAS de TS2.
La vista previa es una miniatura nativa con vistas alternativas; no es el visor
3D animado de TS2 y no admite giro libre continuo. El calzado tiene una selección
propia de TS3, accesible pulsando de nuevo la pestaña inferior.
La biblioteca de esta implementación se conserva por negocio en la partida.

## Necesidades, descansos y condiciones laborales

La comparación principal se hizo con `global 04E6`, `BCON 015D`, el controlador
de empleados `7FC67B8C`, los sociales `7F2B78E5` y `7FE9F9C4`, y el Lua
**Employee - Quit Chance** de EP3; también se extrajo EP9 para contrastarlo.

Los empleados contratados atienden sus necesidades mediante autonomía local,
usando los objetos del solar. No se rellenan sus barras en cada actualización.
Los NPC generados para atender comercios comunitarios sin dueño conservan su
política previa de servicio continuo; no se convierten en empleados contratados
con descansos y condiciones salariales. Se conserva ese flujo de las entregas anteriores.

| Motivo de abandonar una tarea | Umbral base TS2 |
| --- | ---: |
| Hambre | −75 |
| Energía | −80 |
| Vejiga | −70 |
| Higiene | −60 |
| Social | −60 |
| Diversión | −80 |
| Ánimo | −60 |

A esos umbrales se aplica el modificador original del nivel salarial:
`65, 40, 20, 10, −10, −20, −30`. Un sueldo mayor permite tolerar necesidades
más bajas. La insignia de la tarea utiliza los valores originales:
`0, −10, −20, −10`; no se sustituyó el valor de oro por una progresión inventada.
Ventas, caja, reposición y estilismo usan la insignia correspondiente; las tareas
sin insignia equivalente no reciben un bono artificial.

También se conserva la tolerancia adicional cuando no hay un dueño controlable
en el solar y el período de gracia de **Volver al trabajo**: 180 minutos por
petición aceptada, hasta 540. La petición se rechaza si las necesidades siguen
impidiendo trabajar incluso con esa tolerancia. Hambre ≤ −95 o energía ≤ −98
siguen siendo límites de emergencia.

- **Tomarse un descanso** libera el control laboral y concede 60 minutos.
- Un empleado con necesidades bajas puede detenerse por su cuenta.
- Al acabar el descanso se comprueba si puede volver; no se le fuerza con barras bajas.
- Se permiten las conversaciones durante el descanso para recuperar Social.
- La autonomía local permanece disponible y el empleado conserva su presencia en el negocio.
- Los descansos son remunerados mientras esté presente en el solar.
- Los cobros enlazados y las entregas de restaurante terminan antes de cambiar la tarea.
- El indicador sobre la cabeza refleja el ánimo actual, no un contador de salario.
- La renuncia se comprueba cada hora mediante el cálculo original de ánimo,
  relaciones, salario y pago incompleto, en lugar del desgaste fijo por actualización.
- Se conserva el descanso en casa y la comprobación de disponibilidad al convocar empleados.

TS3 no tiene la necesidad independiente **Comodidad** de TS2. Se usa su ánimo
nativo, su inicialización de motivos y su autonomía. TS3 tampoco tiene dos
puntuaciones de relación diaria/vital equivalentes: se adapta su relación duradera
y el contexto negativo de conversación. Por eso esta candidata no se presenta
como equivalencia completa de los dos motores.

## Organización

- `modules/shared/employees/EmployeeUniforms.cs`: composición, biblioteca y recuperación.
- `modules/shared/employees/EmployeeNeeds.cs`: adaptación al simulador.
- `modules/shared/employees/EmployeeNeedsRules.cs`: reglas numéricas del original.
- `ui/employees/uniforms/`: controlador, layout y texturas exclusivos del editor.
- `BusinessModel.cs`: asignaciones y recetas persistentes, compatibles con partidas anteriores.

## Verificación

- Compilación contra los ensamblados locales de TS3.
- 9.394 casos diferenciales generados ejecutando operandos BHAV y bytecode Lua originales.
- Pruebas de composición, diseño exacto, conservación del rostro/armario, recuperación,
  biblioteca, cancelación, cierre real del modal, selección de botones y pagos en descanso.
- Regresión completa del mod y escenario aislado de entrada de toldos, exigidos por el empaquetador.
- El empaquetado compara por hash los 3.703 recursos previos distintos del ensamblado.

Las pruebas de interfaz y simulador usan dobles de las fronteras nativas.
**Pendiente de validación dentro del juego**: no se inició ni controló TS3 para estas pruebas.
La instalación solo procede con TS3 cerrado y conserva respaldo del paquete anterior.
No modifica partidas.

## Referencias

Recursos originales instalados en `The Sims 2 Legacy Collection/EP3` y `EP9`;
extracciones y oráculos en `D:/TS3_Modding_Build/OFB/employees_0_25_0/original/`.
Se consultó además el [Readme original de Open for Business, copia del documento de EA](https://oldgamesdownload.com/wp-content/uploads/The_Sims-2_Open_for_Business_ReadMe_Win_EN.pdf).
