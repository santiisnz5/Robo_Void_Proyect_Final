> Documento historico de las etapas 1 a 4. La entrega actual se describe en LEEME_PRIMERO.md.

# Robot Survivor etapas 1 a 4

Esta entrega continúa el proyecto de la etapa 1 con un prototipo de movimiento, combate y experiencia. La versión objetivo sigue siendo **Unity 6000.5.10f1**, Universal 3D con URP e Input System.

## Abrir y jugar

1. Extrae el ZIP completo en una carpeta nueva. Puedes conservar la entrega anterior como respaldo.
2. En Unity Hub usa **Add project from disk** y selecciona **RobotSurvivor**, donde se encuentran Assets, Packages y ProjectSettings.
3. Abre con **6000.5.10f1** y espera a que Unity importe y resuelva los paquetes. La primera apertura necesita internet para las dependencias que no estén disponibles en tu instalación.
4. Abre **Assets/_Project/Scenes/01_PlayablePrototype.unity**. También existe el menú **Robot Survivor → Etapas 2 3 4 → Abrir prototipo**.
5. Pulsa Play y haz clic en Game. El robot y los primeros enemigos aparecen al iniciar la partida.
6. Si Unity pregunta por activar el sistema de entrada, acepta el reinicio. La configuración utiliza **Input System Package (New)**.

No es necesario ejecutar scripts de creación de escenas: la escena, los materiales, los prefabs y sus referencias ya están incluidos. El robot y los enemigos se instancian desde prefabs cuando comienza cada intento. Las paredes y el suelo están colocados en la escena y se pueden editar.

## Controles

| Entrada | Acción |
| --- | --- |
| W A S D | Mover al robot respecto a la orientación de la cámara |
| Ratón | Girar la cámara alrededor del robot |
| Espacio | Saltar al estar en el suelo |
| Shift izquierdo | Esquivar en la dirección de movimiento; dos segundos de recarga |
| Escape | Pausar o continuar |
| F1 | Abrir o cerrar las herramientas de prueba; se detiene el combate |
| Ratón sobre las tarjetas | Escoger una de las tres mejoras al subir de nivel |

Los ataques son automáticos. No se apunta ni se dispara con un botón. La acción E sigue definida para futuras interacciones, pero estas etapas todavía no contienen computadoras ni portales.

## Qué se incorporó

**Etapa 2:** arena con límites, paredes, rampa y plataforma; robot de cápsula con Character Controller; movimiento, gravedad, salto, esquiva y cámara en tercera persona con comprobación de obstáculos. El marcador oscuro de la cápsula indica hacia dónde mira el robot.

**Etapa 3:** prefab reutilizable de enemigo básico, persecución alrededor de obstáculos, salud y daño, separación entre golpes, disparo automático en 360 grados, selección de enemigos cercanos dentro del alcance y con trayectoria libre, reparto de proyectiles entre distintos objetivos, colisión del proyectil contra enemigos y paredes, muerte y reinicio. La esquiva da una breve protección durante su desplazamiento.

**Etapa 4:** experiencia verde que sueltan los enemigos, recogida por cercanía y atracción, nivel del personaje, tres opciones distintas por subida, una elección por pantalla y pausa completa durante la selección. La experiencia sobrante se conserva y las subidas múltiples generan elecciones pendientes consecutivas.

Las siete mejoras de estadísticas son ejemplos funcionales para probar la pantalla de elección. Cada una tiene hasta cinco grados y deja de ofrecerse cuando llega al máximo. Cuando quedan pocas mejoras disponibles se añaden alternativas de reparación o refuerzo. El catálogo de cuatro armas, sus niveles y el límite de cuatro tipos de fortaleza corresponden a la **etapa 5** y aún no están implementados. Las rarezas, computadoras, objetivos y fases con portales corresponden a las etapas siguientes.

## Pruebas rápidas

**Movimiento:** recorre la arena, salta sobre los escalones del sur y sube por la rampa del oeste. Acércate a una pared y gira la cámara. La cámara debe acercarse para evitar atravesarla.

**Ataque y paredes:** pulsa F1 y elige **Prueba de 360 grados y pared**. Esto inicia un intento de prueba con cuatro enemigos inmóviles alrededor del origen, uno oculto detrás de la pared naranja del norte y tres proyectiles por ataque. Los blancos tienen mucha más salud para que puedas observarlos. El robot debe repartir los disparos entre los objetivos despejados, incluso si están detrás de la cámara. El enemigo tras la pared queda excluido hasta que cambies de posición y exista una trayectoria despejada. Puedes girar solo la cámara para comprobar que su orientación no determina los objetivos. Pulsa F1 otra vez para reiniciar la prueba si destruyes los blancos visibles.

**Varios proyectiles:** el menú F1 permite añadir proyectiles hasta seis. Si hay menos enemigos válidos que disparos, el arma vuelve a repartir los disparos restantes entre esos enemigos. Si no hay objetivos válidos, espera sin disparar. Una bala ya lanzada también choca con las paredes que encuentra en su recorrido.

**Experiencia y elecciones:** elimina enemigos y recoge las esferas verdes. Al subir aparece una pantalla de tres tarjetas. Escoge una y comprueba que solo se aplica esa mejora. El combate y el reloj se detienen durante la selección.

**Subidas consecutivas:** desde un intento nuevo, pulsa F1 y elige **+100 EXP**. Debes llegar al nivel 5 con cuatro elecciones pendientes y 4 EXP sobrantes. Tras cada elección se presenta la siguiente, hasta que no quede ninguna. Solo entonces se reanuda el combate. Esta opción es una herramienta de prueba, no una recompensa normal.

**Muerte y reinicio:** deja que los enemigos reduzcan la vida a cero. Pulsa Volver a intentarlo. La vida, experiencia, nivel y mejoras deben volver a sus valores iniciales. No hay progreso permanente.

**Pausa:** pulsa Escape o abre F1. Los enemigos, los proyectiles, la experiencia y el tiempo deben permanecer detenidos hasta continuar. Si el juego pierde el foco, pasa a pausa.

## Ajustar valores

Selecciona **Assets/_Project/Data/PrototypeSettings.asset** para cambiar movimiento, salto, vida, daño, alcance, frecuencia de disparo, velocidad y duración de proyectiles, enemigos y experiencia. No necesitas editar el código para modificar esos valores iniciales.

| Recurso | Ubicación |
| --- | --- |
| Escena jugable | Assets/_Project/Scenes/01_PlayablePrototype.unity |
| Comprobación de etapa 1 | Assets/_Project/Scenes/00_ProjectSetup.unity |
| Prefab del robot | Assets/_Project/Prefabs/Characters/Robot.prefab |
| Prefab del enemigo | Assets/_Project/Prefabs/Characters/EnemyBasic.prefab |
| Prefab del proyectil | Assets/_Project/Prefabs/Combat/Projectile.prefab |
| Prefab de experiencia | Assets/_Project/Prefabs/Progression/Experience.prefab |
| Configuración inicial | Assets/_Project/Data/PrototypeSettings.asset |
| Controles | Assets/_Project/Input/GameControls.inputactions |

Las capas 8 a 12 están reservadas como WorldObstacle, Ground, Enemy, Player y Pickup. Los muros deben usar WorldObstacle para bloquear disparos, cámara y rutas. El suelo usa Ground y los personajes sus respectivas capas. No cambies sus índices sin actualizar las máscaras del archivo de ajustes.

## Herramientas de revisión dentro de Unity

- **Robot Survivor → Etapas 2 3 4 → Verificar escena** revisa que existan las referencias, prefabs, capas y dependencias principales de la escena activa.
- **Robot Survivor → Etapas 2 3 4 → Probar reglas de experiencia y mejoras** comprueba el sobrante de experiencia, varias subidas a la vez, el consumo de elecciones, el reinicio, la salud y los límites de mejoras. Esta revisión se ejecuta en tu editor y no necesita instalar otro paquete de pruebas.

Si aparece un error, conserva el primer mensaje rojo de Console. Antes de pulsar Play espera a que Unity termine de compilar.

## Respaldo y siguientes etapas

El ZIP es una copia completa del proyecto. La carpeta Respaldo incluye el historial Git de la base y la ampliación hasta estas etapas. Para recuperar el historial en una carpeta nueva:

```sh
git clone Respaldo/RobotSurvivor_Etapas_1_a_4.bundle RobotSurvivor_Trabajo
```

La herramienta **Tools/Guardar_Respaldo.ps1** permite crear copias ZIP locales con fecha. Cierra Unity antes de ejecutarla. Conserva al menos una copia estable antes de introducir las cuatro armas y las fortalezas de la etapa 5.

## Límites y estado de verificación

Este es un prototipo con cápsulas, geometría sencilla, un tipo de enemigo y una interfaz de prueba. La navegación utiliza una cuadrícula compartida para rodear los obstáculos de esta arena; no resuelve niveles con pisos superpuestos. La rampa y la plataforma permiten probar el movimiento, pero el recorrido enemigo se calcula principalmente sobre el plano del suelo. El balance y la optimización con grandes cantidades de enemigos se completarán después.

Se revisaron la sintaxis C#, el formato YAML/JSON, los identificadores de objetos, las referencias locales de escenas y prefabs, las capas y la integridad del paquete. **No hay un editor de Unity instalado en el entorno de creación: la compilación, la importación y las pruebas reales de juego todavía deben ejecutarse en Unity 6000.5.10f1.** Las comprobaciones del menú se incluyen para realizar esa revisión en tu equipo; no se presentan como pruebas ya ejecutadas.
