# Contratación · candidata 0.23.1

## Correcciones

- Oferta de **hasta cinco candidatos por día**, compartida entre los negocios de la misma familia en el mundo actual y guardada en la partida. Reabrir el menú conserva la oferta. Al contratar a alguien se retira de los disponibles; no se rellena su puesto hasta el día siguiente. Una oferta nueva puede repetir algún nombre.
- Se excluyen animales, fallecidos, la familia propietaria, Sims con una ocupación, personal de servicio, turistas, viajeros anteriores, roles asignados y empleados de otros negocios del mod. Se conserva el límite de edad adulto que ya usaba el port. Si hay menos candidatos válidos, se muestran menos.
- La contratación comprueba de nuevo la elegibilidad y el máximo de ocho empleados antes de añadir al trabajador.
- Insignias iniciales asignadas **una sola vez** y guardadas en TalentData. Se conservan puntos ganados y práctica parcial. Al abrir contratación también se inicializan los empleados antiguos sin formación; sus contratos y salarios actuales no se cambian.
- Las siete etiquetas de habilidades tienen **165 píxeles** de ancho y no saltan de línea. Se conservan siete filas y diez segmentos por medidor. «Destreza manual» no invade «Atletismo».
- La oferta vacía desactiva contratar/confirmar y elimina insignias o puntos de una selección anterior.

## Generación original de insignias

Se estudió la copia local de EP3: controlador `7F544EEA`, funciones `1004` y `1003`, BCON `1001`, constantes globales `0153/0154` y los GUID de sus siete tokens.

El presupuesto aleatorio va de 0 a 5. Bronce/plata/oro cuestan 1/2/3 y sus límites son 5/2/1. Se sortea uno de los siete tipos y se escriben 333/666/1000 puntos. Se conserva el orden de sorteos, sus alternativas y la escritura de un tipo repetido. **Puede haber candidatos sin insignias**: cero es un resultado original válido.

Un oráculo de compilación ejecuta las instrucciones originales con límites explícitos de números aleatorios e inventario; sus 2.126 casos se comparan con el código de producción. La evidencia está en `D:/TS3_Modding_Build/OFB/hiring_0_23_1/`.

La oferta diaria de cinco Sims es el adaptador del port para TS3. No se afirma haber trasladado el selector interno del ejecutable de TS2 ni todas sus excepciones para adolescentes y grupos especiales.

## Código y recursos

- `modules/shared/employees/EmployeeRecruitment.cs`: filtros, oferta e inicialización de insignias.
- `modules/core/business/BusinessModel.cs`: oferta persistente y marca de inicialización del talento.
- `ui/employees/hiring/layouts/revisions/0.23.1/`: layout corregido. Las copias históricas se conservan.
- `ui/business_management/scripts/BusinessDialog.cs`: usa la oferta preparada antes del diálogo.
- `tools/build_hiring_ui_0231.py`: genera el layout sin modificar recursos históricos.
- Traza `HIRE_POOL`: mundo, familia, día y cantidad ofrecida.

## Verificación y prueba en TS3

Se prueban el controlador original, filtros, revalidación, oferta entre solares, conservación de formación, inicialización única, selección/confirmación y oferta vacía. La vista previa utiliza el arte y la fuente del paquete; **no es una captura de TS3**. El manifiesto registra la regresión y los recursos conservados.

**Falta validar esta candidata en el juego**, especialmente guardado/carga nativo y apariencia final.

1. Abre contratación: deben aparecer como máximo cinco humanos sin empleo, con insignias variables.
2. Comprueba las siete filas de habilidades y los salarios.
3. Cierra y vuelve a abrir: se debe conservar la oferta del día. Un contratado debe desaparecer sin que otro nombre ocupe su lugar ese día.
4. Guarda y carga para comprobar que se mantienen la oferta y las insignias.
