# Verificación de esta entrega

Fecha de preparación: 30 de octubre de 2026. Motor de destino: Unity 6000.5.10f1, revisión 3bd4f66ad299.

La implementación reúne las etapas 1 a 12. La verificación del código administrado y de las reglas descritas abajo pasó. La aceptación del juego dentro del motor, su balance, el rendimiento en hardware real y la compilación de Windows están pendientes. No se entrega un ejecutable presentado como verificado.

| Comprobación | Resultado | Qué demuestra |
| --- | --- | --- |
| Compilación C# del juego | Aprobada | Código de Runtime aceptado por Roslyn con referencias de Unity 6000.5.10f1 y .NET Standard 2.1 |
| Compilación C# de herramientas | Aprobada | Herramientas del editor sin errores de compilación administrada |
| Compilación C# de pruebas | Aprobada | Ensamblados EditMode y PlayMode aceptados; esto no ejecuta los tests nativos |
| Reglas independientes | 18 escenarios, 32.703 aserciones aprobadas | Cuatro fases, tiempos, jefe, puertas, sobrecarga, objetivos, XP y reinicio |
| Inventario | 53 aserciones aprobadas | Cuatro ranuras, niveles máximos, acumulación, bonificaciones sin ranuras, reinicio y límites |
| Archivos y rutas | Aprobada | YAML, JSON, metadatos, referencias, entradas, versiones de paquetes y rutas de las cuatro arenas |
| Posiciones interactivas | 288 destinos comprobados | Rutas en cuadrícula para las rotaciones de computadoras, balizas, generador, portal y lugar base del jefe |
| Audio | 14 WAV comprobados | Archivos PCM válidos: doce efectos y dos bucles; no verifica la reproducción nativa |
| Apertura del editor | No completada | El proceso encontró errores de inicialización de licencia/IPC y terminó con código 1 |
| EditMode y PlayMode dentro de Unity | Pendiente | Necesita una instalación que pueda iniciar el editor |
| Partida completa y revisión visual | Pendiente | Debe recorrerse en Game y en el ejecutable |
| FPS y hardware | Pendiente | No se afirma una tasa de FPS ni una mejora porcentual |
| Ejecutable Windows | Pendiente | Incluye menú y script de construcción; no hay un .exe generado aquí |

Los 36 scripts de Assets se compilaron distribuidos entre los ensamblados de juego, editor y pruebas. Se usó el compilador de la instalación exacta del editor y sus bibliotecas. Las comprobaciones del inventario ejecutaron RunStats y sus operaciones administradas de Mathf/Color; para preparar datos se omitió la creación nativa de ScriptableObject. No se simularon como aprobadas escenas, física, cámara o sonido. El código de ese comprobador se conserva en Tools/InventoryHarness.cs; necesita el ensamblado Runtime y las bibliotecas administradas para ejecutarse.

Las pruebas de reglas ejecutan directamente CampaignProgress, ObjectiveTracker y ExperienceProgression. Incluyen 100 campañas con pasos variables y 10.000 recompensas aleatorias para comprobar conservación de experiencia. Su fuente reproducible está en Tools/RulesChecks; necesita un SDK .NET 8 para ejecutarse con `dotnet run --project Tools/RulesChecks/RulesChecks.csproj`.

La comprobación estática resuelve GUID locales y referencias de paquetes contra URP/Core 17.5.0 e Input System 1.20.1 oficiales. Se eliminaron componentes de volumen de prueba sin scripts disponibles y campos antiguos de recursos de sondas/2D que ya no existen en las clases actuales. Se conservaron los perfiles de renderizado ligeros y los componentes válidos.

Las rutas se evaluaron en una cuadrícula conservadora con paredes y cuerpos de computadoras. Esto demuestra conectividad de los datos de diseño; el contacto preciso del Character Controller y la cobertura por rayos/esferas requieren el motor. También se incluyeron plataformas bajas de salto en el primer sector.

Los registros de esta revisión están en Docs/Resultados. Las pruebas nativas preparadas se encuentran en Assets/_Project/Tests: quince casos de EditMode y siete de PlayMode. El script Tools/Verificar_y_compilar.ps1 no presenta estas pruebas como aprobadas: las ejecuta, lee sus XML y detiene la compilación si fallan.

Antes de distribuir una versión jugable, ejecuta las pruebas nativas, completa el recorrido rápido y una partida normal, revisa resoluciones y sonido, genera Windows y repite el recorrido fuera del editor. Docs/Pruebas_manuales.md contiene los criterios concretos.
