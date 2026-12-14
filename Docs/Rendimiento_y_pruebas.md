# Revisión de rendimiento

Esta revisión parte del código y los ajustes de la entrega anterior. No identifica una causa medida de la lentitud en el equipo del usuario ni proporciona una cifra de mejora de FPS.

## Cargas encontradas y cambios

| Área | Antes | Ahora |
| --- | --- | --- |
| Disparos y bajas | Instantiate y Destroy por proyectil, enemigo y esfera | Reutilización de objetos preparados durante la carga |
| Enemigos | SphereCast de dirección por enemigo en cada fotograma | Campo de rutas compartido y decisiones espaciadas |
| Rutas | Reconstrucción periódica aun con el jugador quieto | Se reconstruye cuando cambia la celda del objetivo |
| Multitudes | Colisión física entre todas las cápsulas enemigas | Se ignora solo la colisión enemigo contra enemigo |
| Textos | Cadenas formadas repetidamente durante OnGUI | Caché actualizada a 4 Hz y en transiciones |
| Perfil gráfico | Sombras de 2048, cuatro cascadas y SSAO de la plantilla | Sombras de 1024, una cascada y SSAO desactivado |
| Cámara URP | Texturas auxiliares de profundidad y color habilitadas | Se desactivan las que no usa el prototipo |
| Primera aparición de objetos | Creación al disparar o eliminar | Preparación repartida entre fotogramas antes del intento |

La reutilización de objetos reduce la necesidad de crearlos y eliminarlos repetidamente. La guía oficial de Unity describe esta técnica y la relación con la carga de memoria administrada:

- https://docs.unity.com/en-us/engine/6000.0/manual/analysis/performance-memory/managed-memory/optimizing-code-managed-memory/reusable-code
- https://unity.com/how-to/enhanced-physics-performance-smooth-gameplay

## Comparación en tu instalación

1. Abre el prototipo y espera a que termine la carga. Deja transcurrir unos segundos para separar la importación inicial y preparación de la medición del combate.
2. Maximiza Game si es posible y evita tener Scene y Game renderizando simultáneamente. Desactiva Gizmos para la comparación.
3. Comprueba que no haya errores que se repitan continuamente en Console.
4. Juega con el perfil Equilibrado. Anota resolución de Game, enemigos activos, equipamiento, FPS aproximados y pico de fotograma.
5. Pausa, cambia con F3 al perfil Ligero y continúa con el mismo equipamiento y cantidad de enemigos. La escala de imagen y sombras cambian; la cantidad máxima de enemigos no.
6. Para revisar una carga mayor utiliza F1 → Preparar +25 enemigos y continúa. Las incorporaciones se reparten entre fotogramas y respetan el límite configurado.
7. Si persisten tirones, abre **Window → Analysis → Profiler**, activa CPU Usage y registra el momento. Al principio mantén Deep Profile desactivado, porque añade costo a la medición.
8. Revisa si el pico coincide con CPU, GPU, GC.Alloc/colección de basura, consola o cambios de perfil. Una media de FPS aceptable no descarta picos aislados.

El editor también consume recursos. Una comparación definitiva debe realizarse con un ejecutable de prueba en la misma máquina y resolución. El empaquetado final del juego sigue correspondiendo a la etapa de compilación.

## Marcas para el Profiler

El código incorpora estas marcas en la vista de CPU:

- RobotSurvivor.Weapons
- RobotSurvivor.TargetSelection
- RobotSurvivor.EnemyDecision
- RobotSurvivor.Navigation

Los grupos de objetos tienen presupuestos fijos. Las creaciones iniciales se observan durante la carga; el combate normal no llama a Instantiate o Destroy para cada proyectil o baja. Aumentar presupuestos consume más memoria y puede aumentar el costo de la preparación, por lo que deben ajustarse con mediciones.

## Comprobaciones funcionales incluidas

Con Play detenido, el menú **Robot Survivor → Etapas 5 6 → Probar reglas y reutilización** revisa:

- 100 EXP desde cero: nivel 5, cuatro elecciones pendientes y cuatro puntos sobrantes.
- Inventario inicial: arma principal nivel 1, sin fortalezas ni ítems.
- Cuatro fortalezas diferentes como máximo; repetir una no ocupa un quinto espacio.
- Ítems repetidos acumulados sin gastar ranuras de fortaleza.
- Armas al máximo excluidas de nuevas mejoras y recompensas de reemplazo disponibles.
- Quinientas ofertas de tres ítems sin duplicados ni casillas vacías.
- Grupo de dos objetos que no crea un tercero al agotarse; devolución doble segura, reutilización y reinicio.

Estas comprobaciones se entregan para ejecutarlas dentro de Unity. No se han ejecutado en el entorno de creación, que no cuenta con el editor.

## Ampliación de cuatro fases

La versión de etapas 1 a 12 conserva esos presupuestos y comienza en perfil Ligero. Añade 64 proyectiles enemigos y 20 anillos visuales reutilizables. El límite total de enemigos incluye la reserva del jefe. Los ocho canales de efectos y el canal musical se crean una vez durante la preparación.

Los mapas se construyen al cargar. Los cambios de sector activan una raíz existente y reconstruyen el campo de navegación mientras el combate está detenido. El HUD principal almacena textos y los actualiza cinco veces por segundo. Las placas eléctricas solo cambian su color al cambiar de estado.

No se pudieron ejecutar Profiler ni el juego en este entorno por el fallo de inicialización del editor. Los presupuestos y la compilación no demuestran por sí mismos una tasa de FPS. Si persisten tirones, registra el momento, la resolución, el perfil y las características del equipo, y compara un ejecutable con el editor cerrado antes de cambiar límites de objetos.
