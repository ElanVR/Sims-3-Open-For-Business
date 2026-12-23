# Compra de mascotas 0.32.3

El usuario confirmó la venta por parte del hogar con 0.32.2. Esta revisión conserva ese recorrido y corrige la compra dirigida en un negocio ajeno: ventana de compra y posición de llegada de la nueva mascota.

## Ventana original y controlador

Se sustituye el LAYO privado Select por el port del original EP9 FEEDBAA5,774×548. Conserva su bitmap principal, iconos de especie/sexo/edad, cuatro pestañas, controles de cámara, panel izquierdo grande y cuadrícula de razas2×2 con nombres/miniaturas nativas. El selector privado de raza del vendedor0.32.1 permanece idéntico. Las cifras de miniaturas/páginas se calculan sin crear animales al cambiar de página.

Las cuatro páginas permiten elegir raza o crear una mascota, colorear y añadir/reordenar/borrar capas con opacidad, modificar formas nativas con controles paginados y fijar personalidad/signo. Las cinco opciones del borde de pelaje son Liso,Revuelto,Pelo largo,Espeso,Rizado: NO categorías de marcas. Gatos mantienen las tres originales. Se reutiliza el arte TS2 y se aplican recursos de TS3; las razas, máscaras, modificadores y perfiles de pelo corresponden a TS3, no a una conversión de sus mallas/máscaras originales. Ver [PELAJE_NATIVO_0_32_3.md](PELAJE_NATIVO_0_32_3.md).

Los cinco ejes de personalidad se traducen a pares de rasgos nativos y el signo se guarda como Zodiac de TS3. Esto es una adaptación al sistema de TS3; no reproduce la simulación de puntos de personalidad de TS2. Las miniaturas de las marcas usan CASP nativo sin inventar nombres localizados para recursos que no los tienen; cada capa se identifica por número.

El modelo utiliza el visor GameSim confirmado por el usuario. El código humano no cambia; solo se añade AdjustPetView con guardia de especie para el control de cámara importado. Los cambios privados se componen con SimBuilder y GeneticsPet, sin abrir CAS ni modificar su singleton. Template conserva la apariencia inicial al modificar un animal aleatorio. Cada nueva generación invalida la selección anterior y se verifica su época. La limpieza espera conjuntamente el retorno del constructor privado y el cierre del visor, evitando liberar un atuendo todavía usado. Se libera cada UIImage propio y se captura Selected antes de destruir el modal.

## Llegada

Finish deja de llamar a Instantiate(actor.Position). Busca primero a los lados del comprador, orientado según este, con FindGoodLocation, solar/habitación/altura/ruta y separación de otros Sims. Reserva el punto durante la llamada que puede ceder ejecución. Si no existe espacio válido, pospone la entrega; no vuelve a la posición solapada ni duplica la mascota. Una mascota ya instanciada no se recoloca. Ver [PET_ARRIVAL_0_32_3.md](PET_ARRIVAL_0_32_3.md).

## Idiomas, verificación y entrega

Se añaden74mensajes a23STBL manteniendo todos los valores anteriores y el prefijo numérico seguro0.30.3. Los nuevos textos usan las22traducciones originales de TS2; griego y «Pelaje base» están documentados como traducciones propias. No se usa un hash textual en tiempo de ejecución.

Los verificadores versionados ejecutan el controlador y los cuerpos de personalización/entrega con límites nativos explícitos, comprueban el LAYO/bitmap original y sus IDs reales, y reintroducen fallos mediante controles negativos. El contrato de pelo lee los recursos reales instalados. La compilación se hace con las referencias reales y la batería general conserva59suites. Todo ello sigue siendo evidencia local: render,input,rutas y serialización requieren probar en TS3.

El empaquetador compara cada recurso contra0.32.2: solo reemplaza S3SA,SelectLAYO y23STBL; conserva4825recursos anteriores. Añade únicamente imágenes privadas de este UI. La instalación exige TS3 cerrado, conserva el paquete anterior fuera de Mods y no modifica partidas.
