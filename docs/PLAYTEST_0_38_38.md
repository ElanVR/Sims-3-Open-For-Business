# Abren Negocios 0.38.38: correcciones del playtest completo

Paquete único completo que reemplaza a 0.38.37. Solo cambia la DLL; los otros 8082 recursos son idénticos byte a byte. No se escribe ninguna DLL en Overrides.

## Correcciones

- **Gerente y puesto de limonada.** Cuando el gerente mandaba a un empleado al puesto de limonada, la orden se liberaba al instante. El empleado entraba y salía, y el gerente repetía la orden en cada revisión (26 veces en una prueba), así que nunca llegaba a otras tareas como fabricar. Ahora el empleado se queda vendiendo y el gerente pasa a la siguiente tarea. El fallo existía desde 0.38.27.
- **Masajista y cambio de puesto.** Si el dueño asignaba la camilla a otra persona, o quitaba la asignación, mientras la masajista estaba dando un masaje, ella recuperaba la camilla al terminar y anulaba la decisión del dueño. Ahora se respeta el cambio. El caso de alguien sin puesto que da un masaje y se queda como masajista sigue igual.
- **Empleado sin hogar.** Un empleado cuya unidad doméstica pierde la casa, por ejemplo al ser desalojada, deja el trabajo con el sueldo saldado, en lugar de quedarse en la plantilla sin poder venir.
- **Familia del nuevo dueño.** En una sucesión, los empleados que pertenecen a la unidad doméstica del nuevo dueño dejan la plantilla, porque ahora son familia del dueño.
- **Inventario retirado.** Las entradas de mercancía ya retiradas se eliminan de la partida. Antes quedaban guardadas para siempre, apuntando a expositores y carteles destruidos, y NRaas ErrorTrap informaba de cientos de referencias obsoletas en partidas largas.

## Validación

- Compilación, sincronización y comprobación de estructura (301 fuentes) correctas, y 59 suites de regresión superadas.
- Banco de pruebas en el juego con la DLL de laboratorio (mismo código):
  - gerente, negocio de masajes, limonada, cambio de puestos (45/45), negocios comunitarios y bar de Editar Ciudad;
  - patrimonio y compra de solares adicionales, clientes de otra unidad doméstica, venta y desalojo;
  - y el resto de escenarios del playtest.
- Pendiente de validación nativa por el usuario: las pantallas que el banco solo puede pulsar con el ratón real (bench_mouse.py).
