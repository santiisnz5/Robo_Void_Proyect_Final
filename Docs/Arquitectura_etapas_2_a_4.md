> Documento historico de las etapas 1 a 4. La entrega actual se describe en LEEME_PRIMERO.md.

# Organización del prototipo

La escena mantiene la geometría estática y un GameSession con referencias asignadas. Al comenzar cada intento se instancia un robot y se crean enemigos, proyectiles y experiencia bajo Run Objects. Al reiniciar se desactiva y elimina ese conjunto y se generan nuevas estadísticas y progreso. Los ajustes del proyecto y los assets no se modifican durante la partida.

| Archivo | Responsabilidad |
| --- | --- |
| PrototypeSettings | Valores iniciales y máscaras de capas editables |
| PrototypeInput | Copia privada del mapa de acciones del Input System |
| GameSession | Estado de partida, pausa, muerte, reinicio y elecciones |
| Damageable | Salud, daño, reparación y evento de muerte |
| ThirdPersonMotor | Movimiento, gravedad, salto y esquiva |
| OrbitFollowCamera | Órbita, seguimiento y prevención de atravesar obstáculos |
| ChaseGrid | Campo de rutas compartido para rodear obstáculos en la arena |
| EnemyController | Movimiento enemigo, ataque de contacto y muerte |
| EnemySpawner | Aparición de enemigos en posiciones válidas y presión progresiva |
| AutoWeapon | Búsqueda en 360 grados, alcance, trayectoria despejada y reparto de disparos |
| Projectile | Avance y comprobación barrida de impactos para evitar saltarse paredes |
| ExperiencePickup | Atracción y recogida de experiencia una sola vez |
| ExperienceProgression | Reglas de nivel, sobrante de experiencia y elecciones pendientes |
| RunStats | Estadísticas temporales y mejoras de prueba |
| PrototypeHUD | Indicadores, tarjetas, pausa, derrota y herramientas de prueba |
| PrototypeValidation | Revisión de assets y pruebas de reglas dentro del editor |

El daño se aplica una sola vez cuando un proyectil encuentra el primer collider de su recorrido. La búsqueda de objetivos usa la misma anchura básica del proyectil y considera muros y suelo; su dirección no depende del frente del robot. El robo de vida utiliza el daño efectivo, sin contar daño sobrante por encima de la vida del enemigo.

Los disparos no se destruyen por pausas ni selecciones. Se quedan en su posición y continúan cuando vuelve el estado de juego. Las elecciones pendientes consumen una mejora por pantalla; la partida solo continúa al terminar todas.

Las futuras armas y fortalezas pueden ampliar las opciones generadas por GameSession. El sistema de estadísticas de esta entrega sirve para probar las elecciones, y todavía no representa el inventario final de cuatro fortalezas.

Referencias de las API principales:

- https://docs.unity3d.com/6000.5/Documentation/ScriptReference/CharacterController.Move.html
- https://docs.unity3d.com/6000.5/Documentation/ScriptReference/Physics.SphereCast.html
- https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/Actions.html

La licencia de los assets base de la plantilla URP se conserva en UnityTemplate_LICENSE.md.
