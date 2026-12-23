# Elanvr — Abren Negocios TS3 0.39.5

Paquete único y completo. Reemplaza al 0.39.4 con el mismo nombre de archivo y sin DLL en Overrides.
Solo cambia el ensamblado de script; los demás recursos son idénticos byte a byte a los del 0.39.4.

## Qué se corrigió: el lag

Para encontrar la causa se midió el propio mod con un medidor, `OFBPerf`, en compilaciones de laboratorio.
El medidor registró el mantenimiento, los manejadores de interfaz por fotograma, las tareas diferidas y las alarmas.
En el paquete publicado, `OFBPerf` está incluido pero nadie lo llama: no cuesta nada.

- **Causa:** la tarea automática del empleado de **limpieza** (`Crafting.RequestClean`).
  - Cada ciclo de mantenimiento, cada 2 minutos de juego, recorría todos los objetos del solar sin nada que limpiar.
  - Por cada objeto generaba todas sus interacciones posibles.
  - Los Sims presentes también contaban como «objetos». Cada Sim costaba unos 0,5 s de interacciones sociales.
  - Con clientes en el solar, el juego quedaba congelado unos 6 s en cada ciclo (máximo medido: 11 s).
- **Corrección:**
  - Los Sims ya no se tratan como objetos a limpiar.
  - Se recuerdan los tipos de objeto que no ofrecen una acción nativa de limpiar.
  - Comprobar si un objeto es producto en venta ahora es una búsqueda directa.
  - El limpiador sigue limpiando los mismos objetos que antes.
- **Ajuste menor:** la búsqueda de mesas del restaurante ya no fabrica textos de diagnóstico por silla cuando OFBDEBUG está apagado.

## Medido y sin problema

- Todo lo que corre con cada fotograma tarda menos de 0,1 ms por llamada: HUD, barras, marcadores, toldos y titulares.
- Las alarmas de talentos y las tareas diferidas tardan unos pocos ms por minuto.

## Validación

- Banco del mercado de productos con clientes, restaurante y empleados, antes y después del cambio.
- 59 suites de regresión.
- Pendiente: que confirmes en tu partida que el lag desapareció.
