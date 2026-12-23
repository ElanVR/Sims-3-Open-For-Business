# Saludo del recepcionista — corrección 0.36.5

Actualización sobre la 0.36.4 exacta. Corrige el apretón de manos con el que el recepcionista recibe al grupo (social original Show To Table, `7F264EB3`), que también usa el social «Red» de los negocios.

## Revisión

Renders de diagnóstico desde los CLIP/JAZZ instalados, con los rigs de TS3 y ambos Sims enfrentados a la separación de ruta del juego: `tools/preview_host_greeting_0365.py`. No son capturas del juego.

Defectos en los clips de 0.34.0 (los instalados coincidían byte a byte con aquella compilación):

1. **Quien recibe el saludo daba la espalda.** Dos ANIM originales del apretón vienen giradas 180° sobre el eje vertical (`a2a-soc-shakeHands-shakee` y `a2c-soc-shakeHands-shaker`, `root_rot` [0,180,0]). Las otras 195 fuentes de 0.34.0 no tienen ese giro. La conversión las trató como si miraran al frente. En TS3 el social nativo coloca a los dos Sims cara a cara, así que ese papel se giraba de espaldas.
2. **Las manos no se tocaban.** El papel activo resuelve su mano sobre la del compañero (IK tipo 2). El compañero se colocaba a 1 m y girado 180°, sumando su propio giro: quedaba de espaldas y con la mano a 1,31 m. El brazo se estiraba al máximo a 1,44 m de altura. La separación mínima entre palmas era 0,66 m en adulto y 0,83 m en niño.
3. **Niño:** con el giro corregido, a 1,0 m el brazo infantil de TS3 queda al 96 % de su extensión y no alcanza la mano del adulto (palmas a 16 cm).

## Corrección

- `tools/fix_handshake_orientation_0365.py` reconstruye solo esos 4 CLIP con la conversión aceptada de 0.34.0. El papel girado se expresa en su propio marco frontal, rotando rígidamente la raíz 180° con el resultado del IK incluido. Como compañero, ese ANIM ya mira al actor, así que no recibe un segundo giro. Los nombres e instancias son los mismos: los grafos no cambian.
- `OriginalBusinessSocial.OriginalSeparation` (1 m por defecto, igual que antes para todas las sociales). `RestaurantGreeting` usa `RestaurantRules.GreetSeparation`: 1 m con adultos y 0,85 m cuando el saludado es un niño. El camino antiguo de pareja usa la misma regla.

Resultado medido (centros de palma, a la separación del juego):

| Saludo | Antes | Después |
| --- | --- | --- |
| Adulto (1,0 m) | Receptor de espaldas; palmas a ≥ 0,66 m | Cara a cara; palmas a 7 cm durante 1,07 s; misma altura (1,21 m) |
| Niño (0,85 m) | Recepcionista de espaldas; palmas a ≥ 0,68 m | Cara a cara; palmas a 6–7 cm durante 1,2 s; diferencia de altura mediana 1,3 cm |

## Comparación con TS2

El original elige el saludo según la relación (`7F264EB3:1005`, BCON 1002). El apretón corresponde a una relación diaria y de por vida entre −20 y 20, como la de un desconocido. Con amigos (≥ 70/70) es un abrazo; con pareja, un beso, y con otras relaciones, un saludo asíncrono (frío, asentir o saludar con la mano). El mod sigue usando siempre el apretón. Esa diferencia no se cambia en esta versión.

## Pruebas

- `tools/verify_host_greeting_0365.py`: orientación de ambos papeles, contacto mantenido ≥ 0,9 s a ≤ 8 cm y altura común. Tres controles negativos rechazados: los clips 0.36.4 de adulto y de niño, y el niño corregido a 1,0 m. También comprueba que la separación está conectada en el código.
- Regresión completa: 59 suites.

## Entrega

Paquete completo único sobre la 0.36.4 exacta: DLL y 4 CLIP reemplazados; los demás recursos (grafos, STBL, modelos) quedan idénticos byte a byte. Respaldo: 0.36.4. Instalar solo con TS3 cerrado.

**Pendiente en el juego:** la tolerancia real de la ruta nativa y el contacto visual de las manos.
