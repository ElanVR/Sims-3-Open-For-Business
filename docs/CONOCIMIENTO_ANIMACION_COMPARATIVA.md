# Paquete "Sims Animation Creator Knowledge" frente a nuestro conversor

Fuente: `Sims-Animation-Creator-Knowledge.zip`. Son 10 notas de otro proyecto (TS2, TS3, TSM y TS4) y no incluye herramientas. Abajo, cada punto aplicable cruzado con nuestro código y con mediciones propias. No se ha cambiado ningún archivo de producción.

## Lo que ya hacíamos igual (confirmado)

| Tema | Paquete | Nuestro código |
|---|---|---|
| Desfase BOND del slot de la mano | El slot de la mano queda 4,3–4,6 cm hacia la palma desde `b__R_Hand__` | `tools/build_business_animations.py` lee un BOND normal y calibra con `b__R_Hand_slot` |
| Flags de Play en Jazz | La numeración de s3pi es la más probable (0x80 = Interruptible, 0x2000 = BaseClipIsObjectOnly), aunque la wiki tiene un bit desplazado | `tools/build_trade_animations.py` usa 0x87 en bucles y 0x2000 en objetos, copiados de EA (LitterBox) |
| Cadenas IK de `auRig` | 5 cadenas: 0 brazo izquierdo, 1 brazo derecho, 2–3 piernas, 4 raíz; Info1..10, slotInfo, slotOffset y armExportPole | El rig que leemos tiene 5 cadenas y esos huesos. La pose de carga y el servo ya usan `R_slotOffset` y `R_Info1` |
| Escena sentada | Una escena interrumpida debe cerrarse con limpieza | 0.36.10: `End` y luego `Exit` en las escenas sentadas |
| Emparentar props | `ParentToSlot` a mitad de clip deja el objeto "en los dedos" | Emparentamos antes de la escena (vaso, carta, bandeja) |
| Escritor de CLIP | El escritor de S3PE corrompe escalas; mejor sin paleta de floats | Usamos s3py (otro escritor), sin paleta |

## Mediciones nuevas

### Escritor de CLIP (s3py)
- Ida y vuelta con datos sintéticos: rotación de 0,04° como máximo; posición de 0,56 mm como máximo, con un sesgo de 0,28 mm porque trunca en vez de redondear.
- Escribe la escala negativa en todas las curvas, mientras que EA la escribe positiva. Se decodifica igual y lleva muchas versiones funcionando en el juego.
- Conclusión: no causa vibración ni saltos, así que no se cambia.

### Unidad de tiempo de los ANIM de TS2 (punto abierto)
- Las claves de los 859 ANIM están cada 33,33 unidades.
- Nosotros leemos esas unidades como milisegundos, es decir, 30 fps, una clave por cuadro de TS3.
- El paquete afirma, como "probado en juego", que son ticks de 1/800 s con claves a 24 fps.
- Los dos casos dan exactamente la misma separación de claves, así que los datos no lo resuelven. La wiki de ANIM tampoco: dice "probably in Milliseconds or Frames".
- Probé con la caída de la bandeja en `dropTray`, pero no es una parábola física, porque el animador la movió a mano.
- Si el paquete tuviera razón, todas las animaciones convertidas irían un 25 % más rápido que en TS2.
- Prueba decisiva: cronometrar la misma acción en TS2 y en TS3, por ejemplo servir la comida o cocinar. Si en TS3 dura 0,8 veces lo que dura en TS2, hay que reescalar el reloj. Es un cambio de una línea en el conversor, pero obliga a regenerar todos los clips.

### Costuras de bucle y pies que patinan
Auditoría de los 64 clips del restaurante del paquete 0.36.10 instalado, con los objetivos del paquete: costura de bucle menor de 5 mm y pie apoyado que se mueve menos de 2 cm.

**Bucles:**
- 18 de 20 bucles tienen la costura por debajo de 3,6 mm.
- Los dos que pasan de 5 mm (48 y 7,8 mm) son la reprimenda (`talkLectureStrong-loop1x` / `talkLectureMild-loop2x`). Esa escena tiene un único estado y se reproduce una vez, así que la costura no se ve.

**Pies.** La auditoría marcó cocinar v1 y v2 y el final de remover la olla. Comparados cuadro a cuadro con el original de TS2, aplicando el IK de pies de TS2:
- Final de remover la olla: el pie derecho se desplaza 16,7 cm, igual que en TS2. Es del original.
- Cocinar v1, v2 y v3:
  - Con el pie apoyado, nuestros pies coinciden con TS2.
  - Solo difieren en los cuadros en que el pie está en el aire (hasta 23 cm). Ahí nuestro clip va suave y la curva de TS2 da tirones al muestrearla.
  - El chef de TS2 da pasos levantando el pie apenas 1 cm, por eso el umbral automático los confundía con deslizamiento.
- Conclusión: la conversión no introduce patinazos.

## Lo que el paquete aporta y aún no usamos

### IK nativo para los contactos con objetos
- Hoy los contactos (sartén, campana, bandeja) se resuelven en FK con referencias a los objetos de TS2: la mano queda bien si el objeto de TS3 está donde estaba en TS2.
- El motor de TS3 resuelve el IK una vez por cuadro sobre la pose final:
  - lleva la mano a `slot ∘ rotación de Info ∘ slotOffset`, con el codo en el plano del polo;
  - basta con que el peso (Z local de `Info<N+1>`) supere 2⁻¹⁶ para tener IK al 100 %, sin mezcla con FK;
  - las tablas IK del CLIP nombran actor y slot o hueso del objeto.
- Con eso, la mano seguiría al objeto real de TS3 (fogón, olla, campana) aunque su geometría difiera de la de TS2, que es justo el problema de la campana al tapar el plato.
- Requiere una tabla IK por clip, pistas Info/slotOffset y conocer los slots de los objetos de TS3. Es una adaptación nueva y está pendiente de aprobación.
- **Actualización (0.36.11):** la campana "escudo" no venía de la mano. El OBJK de la bandeja no tenía los componentes Animation/Sacs (otro aviso del paquete), así que la bandeja no reproducía sus CLIPs. Se corrigió sin IK; ver `docs/RESTAURANTE_BANDEJA_0_36_11.md`. El IK nativo queda como mejora opcional.
