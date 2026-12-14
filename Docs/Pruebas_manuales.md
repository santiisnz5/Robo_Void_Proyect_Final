# Pruebas que requieren Unity y Windows

Ejecuta primero Robot Survivor → Verificar proyecto y los grupos EditMode y PlayMode del Test Runner. Conserva los resultados XML. Después recorre estos casos en Game y repítelos en el ejecutable.

| Caso | Acción | Resultado esperado |
| --- | --- | --- |
| Inicio normal | Jugar desde el menú | Fase 1, 100 salud, nivel 1, lanzatuercas 1, cero fortalezas e ítems |
| Movimiento | WASD, salto, esquiva y rotación del ratón junto a una pared | Colisiones y cámara sin atravesar paredes; recarga de esquiva |
| Cobertura | F1 → Prueba de paredes y 360 grados | Cuatro enemigos despejados y uno oculto; el oculto no recibe disparos a través de la pared |
| Proyectiles | Obtener cantidad adicional y rodearse de enemigos | Reparto entre objetivos válidos antes de repetir uno |
| Experiencia | F1 → +100 EXP | Cuatro elecciones consecutivas, una recompensa por pantalla, cuatro puntos sobrantes desde el nivel 1 |
| Fortalezas | Obtener cuatro tipos y seguir subiendo | No aparece un quinto tipo; repetir aumenta el nivel sin usar otra ranura |
| Armas máximas | Mejorar las cuatro armas al máximo | Dejan de ofrecerse; siguen existiendo tres recompensas válidas |
| Computadora | Abrir, cancelar y abrir de nuevo | Mismas opciones; ninguna recompensa antes de escoger |
| Uso de computadora | Escoger un ítem e intentar abrir otra vez | Solo una entrega; la pantalla utilizada cambia de color |
| Balizas | Activar tres, repetir E sobre una ya activada | Un 10% de ataque, sin recompensa duplicada ni ranura nueva |
| Generador | Entrar, salir y volver al círculo | El contador avanza dentro, se detiene fuera y concede salud una vez |
| Pausas | Abrir inventario, pausa y elecciones | Tiempo, enemigos, balas y daño detenidos; cursor disponible |
| Cambio de fase | Completar el tiempo y usar el portal | Inventario y salud conservados; reloj, objetivos y computadoras reiniciados |
| Sobrecarga | Permanecer un tiempo después del límite | Aviso, música y presión creciente dentro del presupuesto de objetos |
| Peligros | Observar las placas sin pisarlas y después cruzarlas | Advertencia amarilla de dos segundos antes del daño rojo |
| Jefe | Llegar al tiempo de la cuarta fase | Aparece lejos del robot en un lugar despejado; salida bloqueada hasta derrotarlo |
| Victoria | Derrotar al jefe y usar la salida | Resumen, mundo detenido y opción de nuevo intento |
| Derrota | Recibir daño hasta morir con mejoras | Resumen de derrota; el reinicio elimina todo el progreso de poder |
| Menú | Abandonar con mejoras y comenzar otra vez | Comienzo limpio en fase 1 |
| Ajustes | Cambiar volumen, sensibilidad y gráficos | Cambios aplicados; Escape regresa desde Ajustes; las preferencias sobreviven al cerrar |
| Récords | Terminar un intento normal y otro con ayudas | Solo el normal actualiza resultados permanentes |
| Resoluciones | 1280×720, 1920×1080 y una ventana de otra proporción | Tarjetas, textos, radar y botones visibles; inventario desplazable |
| Ejecutable | Iniciar sin el editor abierto | Menú, audio, controles, pausa, muerte, reinicio y victoria disponibles |

Para verificar los diez minutos reales, haz al menos una partida normal completa después del recorrido rápido. Comprueba que el reloj se detiene al elegir y al pausar. El modo rápido comprueba el recorrido, pero no sustituye las pruebas de balance de cuarenta minutos.

Compara perfiles con la misma resolución, equipamiento y cantidad de enemigos. Mide una partida del ejecutable además del editor. Usa Profiler para distinguir trabajo de CPU, renderizado, física y recolección de memoria. Registra CPU, GPU, memoria, resolución, perfil y el momento en que aparecen los tirones antes de atribuirles una causa.
