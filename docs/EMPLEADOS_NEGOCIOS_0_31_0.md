# Empleados, autonomía y apertura — candidata 0.31.0

Esta candidata aplica los ocho cambios solicitados. Las pruebas locales pasan; uniformes, esferas, autonomía y carga de partidas siguen pendientes de comprobación en TS3 por el usuario. No se han modificado partidas ni se inicia el juego automáticamente.

## NPC de servicio en negocios públicos sin dueño

`CommunityStaff` prepara únicamente empleados humanos generados en el hogar NPC, en un negocio público del mundo actual cuyo solar siga sin propietario pleno. No modifica los Sims contratados de hogares del barrio ni a Sims seleccionables.

La preparación inicial asigna 666 puntos a cada una de las siete insignias: plata. Las habilidades ordinarias compatibles con edad y especie suben al 80 % de su máximo —8 en las de diez niveles— e incluyen Estilismo. No se añaden habilidades ocultas ajenas al servicio. La preparación se guarda y no vuelve a rebajar la experiencia adquirida durante el juego.

Los atuendos proceden de plantillas nativas: Cocina para el chef, camareros de cafetería o restauración para los camareros, recepción del spa para el recepcionista, tienda de alimentación para caja y reposición, servicio de limpieza para limpieza, Estilista para el salón y Empresa para ventas y gerencia. Se utilizan alternativas del juego base cuando falta una plantilla de expansión. El sistema de uniformes existente compone e instala la ropa conservando los datos personales del Sim; no le asigna una carrera real. Al cambiar de tarea se actualiza su uniforme.

Los empleados existentes también se preparan mediante tareas del simulador. Se revalida generación, identidad, propiedad y pertenencia al negocio tras construir el atuendo, y se libera la ropa temporal al terminar o cancelar.

## Indicador 3D

El indicador de empleados privados utiliza la malla original `plumbobEmployee_tslocator_gmdc` de TS2, con 180 triángulos. Cuatro modelos conservan los colores y umbrales de ánimo existentes. Hay ocho LOD visibles verificados, con desviación de cuantización inferior a 0,03 mm respecto a la malla convertida. El recurso procede del paquete original indicado en `sphere_manifest.json`.

La fábrica es `Sims3.Gameplay.Objects.ElanvrBusiness.EmployeeStatusSphere`, sin nombre de assembly. El modelo se enlaza al hueso de la cabeza por `ISlots.AttachToBone`, con `occupySlot=false` y `forceBindPose=false`. La sobrecarga pública de conveniencia de `Slots.AttachToBone` fuerza la pose de enlace y no se utiliza. El controlador de transformación pertenece al indicador; no se modifica el del Sim.

El Tick de UI solo encola trabajo para el simulador. Se retiran los indicadores al dejar el puesto, despedir al empleado, cambiar de negocio, entrar en Construir o mapa, abrir un modal y cerrar el mundo. Los NPC de negocios públicos no reciben indicador. Los modelos privados quedan fuera del catálogo y no tienen sombra plana ni huella activa. El antiguo sprite ya no se utiliza.

## Restricciones de uso

En solares con un negocio abierto, tocar guitarra, usar computadoras, leer libros y hacer tareas no está permitido a visitantes ni NPC. El hogar activo conserva sus órdenes dirigidas; esas actividades se retiran de su autonomía.

`BusinessUseRules` conserva nombres, árboles, selectores y creación de interacciones nativas. Sustituye las definiciones tanto en el objeto como en el mapa de autonomía; observa además los cambios de cola para acciones ya encoladas o enviadas sin ejecutar `Test`. Al retirarse restaura las definiciones y libera las suscripciones. La integración restaura primero este envoltorio y después el de mercancía a la venta. Examinar y comprar productos y los servicios del mod permanecen disponibles.

El regreso autónomo a casa se cancela para el último miembro operativo del hogar activo que mantiene abierto un negocio comunitario de ese hogar sin gerente asignado. No cuenta como presente un segundo miembro que ya esté regresando. Las órdenes dirigidas, los negocios en casa, los solares ajenos y los negocios con gerente conservan su comportamiento.

## Apertura y propiedad

Teléfono y Electrón-Ticket comparten la confirmación de `BusinessUI.StartBusiness`. También se confirma el registro mediante el podio y la gestión general. Cancelar no registra ni abre un negocio. La confirmación de casa recupera la pregunta original de TS2, con el nombre del propietario, y explica el acceso inmobiliario desde una computadora.

Todas las computadoras incluyen **Bienes Inmuebles → Abrir Negocio en solar comunitario propio**. Se ofrecen únicamente solares comunitarios del mundo actual de los que el hogar sea propietario pleno y que no tengan ya un negocio privado registrado. No compra solares ni cobra dinero. Se comprueba de nuevo la propiedad después de seleccionar y confirmar. Un solar registrado a distancia queda cerrado mientras no haya un propietario presente o gerente, respetando la regla de supervisión existente.

Se añaden cuatro textos en los 23 idiomas. La pregunta de casa procede de EP9 `STR# 53545223:7FB06133:12D`, índice 0, en 22 idiomas; la instrucción sobre la computadora está adaptada al flujo solicitado. Griego tiene traducción propia. Se conserva idéntico el formateador numérico seguro de 0.30.3; solo se amplía su árbol de claves.

## Validación y entrega

- Compilación real con las referencias de TS3: 186 fuentes y enlaces duros verificados.
- 59 suites de regresión completas, sin cambios de fuentes durante la ejecución.
- 196 comprobaciones dirigidas: preparación de NPC, restricciones y colas, propiedad y confirmaciones, ciclo de vida del indicador.
- 50 514 comprobaciones numéricas de localización sobre las 23 tablas reales.
- Cuatro controles negativos detectan restricciones ausentes, bronce en lugar de plata, pose de enlace forzada y confirmación omitida.
- Lectura de los ocho LOD y replay acotado de la rama nativa de nombres de fábrica con el nombre exacto del nuevo indicador.

El paquete contiene 4735 recursos: 24 existentes cambian —S3SA y 23 STBL—, se añaden 19 del indicador y 4692 quedan idénticos a 0.30.16. Esto incluye los modelos y sombras solares anteriores, el panel de precio y los recursos aceptados de ropa, salón y toldos.

Las llamadas a rutas, CAS, colas y render de las pruebas dirigidas utilizan dobles. Ni esas pruebas ni el replay de instrucciones demuestran el resultado visual o la autonomía del motor real. Los informes y la copia de respaldo de instalación se guardan en `D:/TS3_Modding_Build/OFB/service_staff_0_31_0`.
