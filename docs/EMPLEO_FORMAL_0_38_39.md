# Abren Negocios TS3 0.38.39 — Empleo formal

Sustituye a la 0.38.38. Es un único `.package` completo: cambian la DLL y las 23 tablas de textos (11 textos nuevos en cada idioma); el resto de recursos son idénticos byte a byte. No se añade ninguna DLL en Overrides.

## Qué cambia

- **Los empleados tienen un empleo formal.** Mientras trabajan para un negocio, su panel de trabajo muestra:
  - el nombre del negocio;
  - el puesto: «Empleado» o «Gerente»;
  - el sueldo por hora;
  - lo que están haciendo si están de turno, o «Fuera de turno» si no lo están.
- **Story Progression (NRaas) los deja tranquilos.** Para NRaas, estos empleados ya tienen trabajo, así que deja de asignarles profesiones por habilidad. Antes el mod se las quitaba una y otra vez y salía el aviso nativo cada vez.
- **El empleo desaparece cuando dejan de trabajar ahí**:
  - si los despides;
  - si renuncian;
  - si el negocio cierra o se elimina;
  - si se quita el mod con la opción de retirada.

  Nunca queda como «trabajo anterior» ni como pensión.
- **Renunciar desde la interfaz nativa equivale a dejar el negocio** cuando el empleado es un Sim que controlas. Se le paga lo que se le debe.
- **Jubilación:** si un empleado se jubila (NRaas o MasterController), deja el negocio. Cobra lo que se le debe y el dueño recibe un aviso. El empleo formal no da pensión.

## Propuesta de su trabajo de ensueño

Si NRaas le ofrece a un empleado el trabajo de su deseo de toda la vida, el empleado presenta su renuncia. Si el negocio es de tu familia activa, aparece un aviso con tres opciones:

| Opción | Qué pasa |
| --- | --- |
| Convencer | Sin aumento. 50 % de que se quede. |
| Ofrecer aumento | Sube un nivel de sueldo (o §5/h si ya está en el máximo). 70 % de que se quede, y solo cobra el aumento si se queda. |
| Dejar que se vaya | Deja el negocio y se queda con su nuevo trabajo. |

- Si se queda, recupera su empleo formal y durante 7 días de juego no se le vuelve a tentar: si NRaas insiste, el mod se lo quita sin preguntar.
- Si se va, se le paga lo que se le debe y conserva su trabajo de ensueño.
- Si el negocio es de otra familia, su dueño intenta convencerle sin aumento (50 %) sin que aparezca el aviso.
- Cualquier otro trabajo que llegue a un empleado (no el de ensueño) se le sigue quitando sin preguntar, como antes.

## Otro arreglo

- **Panel del negocio:** al hacer clic en la pastilla del panel plegado se vuelve a pasar por Nivel → Valor → Ganancia. Antes la pastilla nunca recibía el clic del ratón.

## Límites

- Solo adolescentes, adultos jóvenes, adultos y ancianos reciben el empleo formal. Los niños siguen con el colegio.
- Un empleado que ya tenía otro trabajo nativo antes de que lo contrataras lo deja al empezar, como hasta ahora. Desde ese momento el empleo formal lo sustituye.
- Los negocios comunitarios del pueblo (los que no son de ninguna familia) no dan empleo formal; sus empleados siguen como antes.
- Cerrar el aviso sin elegir (Esc) cuenta como «Dejar que se vaya».

## Instalación

Con TS3 cerrado, sustituye el `.package` de la 0.38.38 por este. Las cachés del juego se apartan, no se borran. Las partidas no se tocan.
