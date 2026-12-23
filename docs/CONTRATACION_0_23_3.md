# Contratación · candidata 0.23.3

## Candidatos

- Se permiten candidatos con empleo, profesión o trabajo autónomo.
- Se excluyen los Sims ocultos: descripción inválida, no contactables, sin interacciones sociales, de servicio o pertenecientes a hogares especiales nativos. No se excluye a un residente normal por sus rasgos sobrenaturales.
- Se exige un solar residencial real asignado en `SimDescription.LotHome`, con identificador distinto de cero. Un solar visitado o una vivienda virtual no cumplen el requisito.
- Se mantienen los filtros de edad, especie, familia propietaria, roles asignados y empleados ya contratados.
- Cada apertura sortea hasta cinco candidatos únicos, conservando el orden aleatorio. Sus insignias y formación no se vuelven a generar.

## Contratación y empleo anterior

El diálogo muestra el empleo actual y explica que el Sim lo dejará al confirmar la contratación. Consultar el menú, seleccionar o cancelar no cambia su empleo.

Al confirmar, `Market.Hire` vuelve a comprobar los requisitos y reserva la plaza. Después llama al método virtual nativo `Occupation.LeaveJob(false, Career.LeaveJobReason.kQuit)`. TS3 realiza la limpieza correspondiente de la carrera, profesión o trabajo autónomo: horarios, alarmas, tareas, compañeros y estado profesional. No se borran directamente campos del gestor de carreras ni se usa `LeaveAllJobs`, que también afectaría a escuela y jubilación.

Si el Sim está trabajando dentro de un edificio, la carrera nativa solicita cancelar ese trabajo y termina la renuncia al salir. El despacho existente de empleados espera mientras siga trabajando. No se fuerza la eliminación de la carrera antes de esa salida.

Si el método no deja el empleo ni solicita la salida nativa aplazada, se retira la plaza reservada y se registra el fallo. Las excepciones de reinicio de TS3 se propagan con retirada de la plaza. Una excepción tardía después de haberse eliminado la ocupación se registra y conserva la contratación.

## Evidencia

Se compilan las 150 fuentes contra las referencias de TS3. Las pruebas ejecutan los métodos de producción de selección, contratación y diálogo con límites nativos simulados. Los cuerpos de `LeaveJob` de carrera, profesión y trabajo autónomo, y de `LeaveJobOnExitCheck`, proceden de las bibliotecas nativas descompiladas en la etapa versionada.

Se verifican renuncia inmediata y aplazada, cancelación del diálogo, cupo completo, callbacks durante la renuncia, errores antes y después de eliminar la ocupación, reinicios, vivienda real, Sims ocultos, sorteo por apertura y los 2.126 casos originales de insignias. Se conserva el layout de contratación 0.23.1 y sus siete filas de habilidades.

La etapa `D:/TS3_Modding_Build/OFB/hiring_0_23_3/` conserva pruebas, APIs examinadas y hashes. La entrega registra además las 59 suites de regresión y la comparación de captura de toldos. Solo cambia la DLL: los otros 3.688 recursos se conservan byte por byte. No se ha ejecutado el juego para validar esta candidata.

## Prueba pendiente en TS3

Abre contratación varias veces y comprueba que se ofrecen residentes visibles tanto desempleados como con empleo. Cancela una selección y verifica que conserva su empleo. Contrata a un Sim con carrera y a otro con profesión: deben quedar como empleados del negocio y dejar su ocupación anterior. Si están trabajando dentro de un edificio, deja que salgan para que TS3 complete la renuncia. Verifica que no se ofrecen Sims ocultos ni sin vivienda residencial.
