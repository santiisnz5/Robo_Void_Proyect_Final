# Etapas 7 a 12 · Implementación del prototipo

Esta entrega incorpora el ciclo completo del diseño en código y datos. Los valores siguientes son un balance inicial ajustable. Las comprobaciones ejecutadas y las pendientes se registran por separado en Verificacion_de_entrega.md.

## Etapa 7 · Objetivos

Cada fase presenta tres objetivos opcionales. El objetivo de eliminación pide 40, 55, 70 y 85 bajas en el modo normal; en el rápido pide 10, 13, 16 y 19. Entrega 40, 60, 80 y 100 puntos de experiencia respectivamente.

Activar las tres balizas concede un 10% adicional del daño base durante el intento. Repetir la interacción con una baliza no aumenta el progreso ni entrega otra recompensa.

Permanecer en el círculo del generador acumula 25 segundos de defensa; en el modo rápido son ocho segundos. Salir detiene el progreso y volver lo reanuda. Completarlo aumenta la salud máxima y actual en 20 puntos.

Las bonificaciones se suman a las del intento, conservan las cuatro ranuras de fortaleza y desaparecen al reiniciar. La recompensa se marca como reclamada antes de aplicarse para evitar duplicados al cambiar de estado durante una subida de nivel.

## Etapa 8 · Reloj, sobrecarga y portales

CampaignProgress cuenta exclusivamente el tiempo activo. Menús, pausa, inventario y elecciones detienen el reloj, los enemigos, los proyectiles y los efectos.

La duración normal es de 600 segundos por fase y de 60 en el modo rápido. Al alcanzar el límite comienza la sobrecarga, cambia la música y aparece un aviso.

El portal de las primeras tres fases se habilita al cumplirse el tiempo. Requiere acercarse y pulsar E. La transición conserva los mismos objetos de estadísticas y progresión y limpia los objetos propios del escenario. No recarga la escena ni reconstruye el personaje.

La cuarta fase añade una condición de cierre: al cumplirse el tiempo aparece el guardián. El portal de salida requiere derrotarlo. Si un lugar de aparición está ocupado, se busca otro punto despejado lejos del jugador y se reintenta de forma espaciada si ninguno es válido.

## Etapa 9 · Cuatro arenas y amenazas

| Fase | Arena | Contenido |
| --- | --- | --- |
| 1 | Depósito de chatarra | Coberturas separadas, persecución básica y enemigos rápidos |
| 2 | Planta de ensamblaje | Pasillos abiertos y combinaciones con artilleros y resistentes |
| 3 | Central energética | Pilares, élites y tres placas eléctricas anunciadas |
| 4 | Núcleo de control | Combinación de amenazas, placas eléctricas y guardián final |

Las arenas están diseñadas a mano mediante datos editables. Cada una tiene seis ubicaciones válidas para computadoras y seis para balizas; se usan tres por categoría. La selección cambia entre activaciones del sector. Las rutas se comprobaron en una cuadrícula con el volumen de las computadoras incluido.

Los enemigos básicos son rojos; los rápidos son naranjas, los resistentes morados, los artilleros amarillos y los élites rosados. El guardián tiene mayor tamaño. Los artilleros preparan el disparo hacia una posición marcada; los élites preparan una embestida. El guardián alterna embestidas y descargas circulares. Los proyectiles enemigos chocan con el escenario.

Las placas eléctricas siguen un ciclo de nueve segundos: cinco de reposo, dos de advertencia amarilla y dos de descarga roja. Las placas tienen desfases para evitar activarse todas simultáneamente. La protección de la esquiva y la armadura también se aplican a su daño.

Las estadísticas base de los enemigos dependen de su arquetipo y fase. Las bajas acumuladas y el tiempo activo del intento reducen el intervalo entre apariciones y elevan el límite de enemigos activos. El presupuesto habitual reserva espacio para el élite de objetivo, el jefe final y un minijefe que aparece cada tres minutos activos del sector.

## Etapa 10 · Intentos y menús

El menú principal ofrece jugar, modo rápido, ajustes y salida. La pausa permite continuar, ajustar, reiniciar o abandonar. La derrota y la victoria muestran fase, tiempo activo, bajas, nivel y objetivos completados.

Comenzar otro intento crea nuevas estadísticas y progresión. Vuelve a la fase 1, restablece computadoras y objetivos, limpia los grupos reutilizables y elimina armas adicionales, fortalezas, ítems y bonificaciones. Pasar de fase conserva esos datos durante el mismo intento.

PlayerPrefs guarda únicamente los volúmenes, sensibilidad, perfil gráfico, métricas y récords normales. No se guarda poder, dinero permanente ni ventajas entre intentos. Los modos rápidos y las ayudas de prueba quedan excluidos de los récords. Los récords registran fase más alta, mayor cantidad de bajas, mayor tiempo activo y victorias.

## Etapa 11 · Interfaz y presentación

El HUD presenta salud, experiencia, nivel, fase, tiempo, bajas, recarga de esquiva, armas, objetivos y radar. Tab abre el inventario con fortalezas, ítems acumulados y estadísticas. El radar distingue computadoras, balizas, generador, portal y robot; incluye leyenda.

Las elecciones muestran el nivel actual y siguiente, valores resultantes de daño, intervalo y cantidad, o el aporte de la fortaleza. Los ítems muestran rareza, efecto, copias y aporte acumulado. La interfaz se adapta conservando sus proporciones dentro de la pantalla.

Se añaden doce sonidos sintetizados propios, dos bucles musicales y efectos visuales reutilizables. La mezcla admite ocho voces de efectos y una de música. Las señales importantes tienen prioridad y los sonidos frecuentes se limitan en el tiempo. Se incluyen controles separados de volumen.

Se conservaron las cápsulas y la geometría simple. Los modelos, animaciones, música y efectos de producción final pueden sustituirse después de validar la partida en el motor.

## Etapa 12 · Comprobaciones y preparación de entrega

Se añadieron pruebas de reglas independientes, pruebas de EditMode, pruebas de PlayMode, validación de referencias y un comando de compilación para Windows. El script de PowerShell ejecuta la validación y ambos grupos de pruebas antes de compilar y empaquetar el ejecutable con sus datos.

Se compiló el código administrado con el compilador y bibliotecas de Unity 6000.5.10f1. Se ejecutaron las reglas puras y las comprobaciones del inventario fuera del motor. Se verificaron los datos, referencias, archivos de audio y rutas de las cuatro arenas. Esto no equivale a una prueba nativa de física, interfaz, sonido o rendimiento.

El editor descargado no pudo iniciar por un fallo de licencia/comunicación en el entorno. Las pruebas de Unity, la partida manual y la compilación del ejecutable siguen pendientes; el proyecto incluye las herramientas para ejecutarlas en una instalación activa. No se declaran FPS medidos ni una compilación de Windows aprobada.
