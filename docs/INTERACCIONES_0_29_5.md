# Interacciones y menús — 0.29.5

## Causa de las entradas repetidas

La API nativa `GameObject.RemoveInteractionByType` retira únicamente la primera coincidencia. Empleados, restaurantes, expositores, armarios del probador y acciones románticas añadían varias definiciones de ese mismo tipo tras retirar solo una. Las reinicializaciones acumulaban acciones. Los dobles antiguos de empleados retiraban todas las coincidencias y ocultaban el defecto.

Ahora cada registrador limpia todas sus definiciones anteriores mediante la API nativa antes de reconstruir su conjunto. Esto también elimina copias heredadas al cargar una partida. Se preservan las definiciones ajenas y el mantenimiento nativo del mapa de autonomía. La revisión incluye percheros, teléfono, carteles, objetos comerciales, estaciones de fabricación y arranque de registradora, bolsa y premio.

## Árboles originales

Se extrajeron las tablas TTAs y STR# originales de `EP3` y `EP9`, conservando TGI, índice, hash de recurso y hash/ruta del paquete. El idioma español es el registro **6**; el registro 7 corresponde al neerlandés. Evidencia: `D:/TS3_Modding_Build/OFB/interactions_0_29_5/research/original_menu_tables.json` y `original_menu_paths.txt`.

| Acciones | Ruta corregida |
| --- | --- |
| Asignar ventas, caja, reposición, limpieza, cocina, estilismo, camarero y recepción | Dirección… → Asignar… |
| Salario, descanso, regreso, despido, uniforme, ascenso y degradación | Dirección… |
| Venta básica, agresiva, deslumbrar, ayuda, descuentos y manipular | Ventas… |
| Humor y deseo | Evaluar… |
| Animar, discurso motivacional y red | Hablar… |
| ¡Somos una piña!, Buscar marca, Atención, tienda | Raíz del Sim |
| Caja, mercancía, reposición, fabricación y restaurante | Raíz del objeto |
| Teléfono | Negocio…; conserva la entrada Smartphone de TS3 |

Se retiran los contenedores generales añadidos «Abren Negocios…», «Gestionar empleado…» y «Restaurante…». El menú `OFBDEBUG` conserva el árbol solicitado por el usuario.

Las categorías de ropa y las ramas de peluquería que ya tenían árboles propios permanecen. La equivalencia aquí corresponde a la ubicación de las acciones existentes: no añade todas las interacciones todavía ausentes de TS2 ni sustituye los selectores de este port. Fabricación genérica, selección de insignia, consulta conjunta de presupuesto/fidelidad, interrupción de gestión remota y administración general conservan funciones propias de la adaptación; no se presentan como acciones originales exactas. La oferta de descuento mantiene su selector en lugar del precio dinámico del menú original.

## Verificación y entrega

- Compilación contra las bibliotecas reales de TS3.
- Prueba de los cuerpos de registro de producción con retirada nativa de una sola coincidencia, duplicados heredados intercalados y doce reinscripciones por objeto; conserva identidad/orden de la entrada ajena.
- Controles negativos: se sustituyen seis registros por los de 0.29.4 y deben reproducir el fallo.
- Las rutas españolas originales se comprueban contra las tablas extraídas; las adaptaciones se identifican explícitamente.
- Pruebas de permisos/servicios reservados de empleados y gerente, debug, despacho y las 59 suites generales.
- Paquete con cambio exclusivo de DLL: 4161 recursos, 4160 idénticos. Modelos, texturas, animaciones, UI 3D, toldos y datos guardados conservados.

Los dobles no ejecutan el menú radial, las rutas ni las animaciones del motor. La comprobación visual en TS3 queda pendiente de la prueba del usuario.
