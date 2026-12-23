# Reparación de Servo — 0.35.30

La sesión 96B0CB6E sí completa una reparación en el minuto 21387.521: Broken y PoweredDown pasan a false, Boot se admite y PowerOn termina en 21390.934. En 21391.787, con ánimo −25 y sin agua, comienza un episodio nuevo. No es una avería que haya sobrevivido a la reparación.

Se conserva el gatillo original por ánimo bajo. No se añade inmunidad artificial, se eliminan estados de ánimo ni se curan otros Servos. Se restauran efectos omitidos del original EP3, Social-ServoRepair 7FD47F19:100B/1005: Diversión y Social recuperan 100 puntos por hora hasta su máximo. 100C añade cinco de carga por ciclo de reparación. Los aumentos se aplican al Servo reparado, contabilizando tiempo simulado y respetando cancelación, cambio de mundo y estado.

El reparador ahora busca el punto posterior a Servo y mira hacia él, con ambos actores orientados en la misma dirección. Los tres clips del reparador usan ese marco en sus contactos con el otro actor; anteriormente el conversor imponía un giro de 180 grados. Se conservan los TGIs, el grafo, los clips del receptor, el destornillador, los modelos y el vestuario.

Las trazas REPAIR_START, REPAIR_PROGRESS y REPAIR_INTERRUPTED distinguen las posiciones, avance y finalización de un intento. SERVO_REPAIRED y MALFUNCTION_QUEUED permiten separar reparación terminada y nueva recaída. Un intento cancelado conserva avance válido, no enciende a Servo ni concede un ciclo no terminado.

Pruebas: controlador GAME real con frontera simulada de TS3, controles negativos y rechazo del código 029; lectura independiente de los 580 fotogramas de contactos; regresiones de escena, agua, descarga, recarga, pose y servicio; nueve gates de robots/talleres y 59 suites generales. Estas comprobaciones no ejecutan el render ni las rutas en TS3. La candidata necesita validación visual en el juego.

Entrega en un único package, sustitución con TS3 cerrado y respaldo completo 0.35.29. No se modifican partidas. Se conservan 7042 recursos anteriores y se sustituyen solo DLL y tres CLIPs. Para revertir, cerrar TS3, restaurar el package de 0.35.29 y regenerar scriptCache.
