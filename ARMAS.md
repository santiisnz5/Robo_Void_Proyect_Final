# Arsenal modular

El catálogo contiene 17 armas, con ocho niveles cada una. En cada partida empiezas con el arma principal de tu chasis al nivel 1 y puedes conseguir tres armas adicionales. Elegir un arma que ya tienes sube su nivel en la misma ranura. Cuando las cuatro ranuras están ocupadas, las tarjetas de armas ofrecen mejoras del equipo que todavía puede subir de nivel.

| Chasis | Arma inicial |
| --- | --- |
| Centinela, Espectro y Bastión | Lanzatuercas |
| Aero-X | Agujas de Viento |
| Tesla-V | Red de Inducción |
| Pyros | Cañón de Escoria |
| Azel | Aguijón Cobalto |
| Bio-Core | Emisor Isotópico |

## Configuración y prueba

- `Assets/_Project/Voxel/Data/GameCatalog.asset`: daño, crecimiento, alcance, cadencia, cantidad, velocidad y vida de proyectiles, área, duración, ticks, rebotes, cadenas, ángulo, empuje y textos de sinergia. Cada definición tiene su propio ID estable.
- El menú `Tools > Update Voxel Arsenal` registra las 17 armas, crea sus mallas y actualiza el prefab del jugador.
- `Tools > Setup Complete Voxel Roguelike`: también genera el arsenal al preparar una escena completa.
- Durante Play, selecciona el objeto con `GameSession`. En **Prueba de armas** elige arma y nivel y pulsa **Probar arma seleccionada**. El juego equipa el arma elegida en un intento de prueba con blancos estacionarios.
- El Inventario del menú inicial permite consultar las 17 armas. Las tarjetas de mejora tienen desplazamiento para leer todas las sinergias.

## Interacción con estadísticas

| Arma | Emisión | Cantidad de proyectiles | Velocidad de ataque |
| --- | --- | --- | --- |
| Lanzatuercas | `#FFD166` | Más tuercas, repartidas entre blancos | Más ráfagas |
| Sierra Orbital | `#00BBF9` | Más hojas equidistantes | Más giro y ticks de contacto |
| Bobina Eléctrica | `#72EFDD` | Más rayos iniciales y saltos | Más descargas |
| Lanzamisiles | `#FF5400` | Más misiles guiados | Más lanzamientos |
| Discos de Rebote | `#FF007F` | Más discos | Más disparos; el nivel aumenta velocidad y rebotes |
| Clavadora Neumática | `#FFBE0B` | Más barras en distintas direcciones | Más disparos |
| Mortero de Ácido | `#38B000` | Más botes y charcos | Más lanzamientos y ticks de ácido |
| Pulso Gravitacional | `#8338EC` | Más conos hasta cubrir 360° | Más pulsos |
| Láser Industrial | `#FF1654` | Más haces independientes | Más ticks y menor espera |
| Radiador de Plasma | `#FB5607` | Más boquillas | Más ticks de plasma |
| Bahía de Micro-Drones | `#3A86FF` | Más drones por ciclo | Reconstrucción y ráfagas más rápidas |
| Minas Magnéticas | `#FF0055` | Más minas en abanico | Más despliegues |
| Agujas de Viento | `#FFD46A` | Más agujas por ráfaga | Más ráfagas. El parpadeo de Aero-X recarga esta arma |
| Red de Inducción | `#45F5DB` | Más descargas que ralentizan grupos | Menor espera entre descargas |
| Cañón de Escoria | `#FF7624` | Más cargas explosivas | Menor intervalo de disparo |
| Aguijón Cobalto | `#529BFF` | Más rayos instantáneos que ignoran el 35 % de la armadura | Menor espera entre disparos |
| Emisor Isotópico | `#9AFF35` | Tres objetivos adicionales por pulso | Menor intervalo entre pulsos |

Todas usan Ataque global y daño efectivo para Robo de Vida. El robo cura como máximo el porcentaje de salud por segundo configurado en `PrototypeSettings.lifestealHealthPerSecond` (10% de base), con una fracción de daño robado limitada al 25%. La armadura se calcula antes de robar vida; el plasma ignora la mitad de la armadura. El exceso de curación no consume ese presupuesto.

La selección inicial ordena enemigos por distancia y comprueba un raycast desde el socket del arma. No usa la cámara ni la orientación de movimiento. Cada salto eléctrico y cada ataque de área comprueban su propia trayectoria. Las barras atraviesan enemigos y se detienen en cobertura. Los discos reflejan su trayectoria contra cobertura y buscan otros enemigos no golpeados. Los drones disparan desde su propia posición y comprueban colisiones durante el vuelo. El movimiento por empuje usa `CharacterController.Move` y respeta paredes.

## Recursos y ciclo de vida

`WeaponBase` centraliza la recarga y la selección de objetivos. `AutoWeapon` gestiona las 17 implementaciones y los cuatro puntos de montaje. `Projectile` procesa impactos cinéticos, guiado, penetración, rebotes y explosiones. `WeaponActor` gestiona botes, charcos, drones, minas y fragmentos. Los proyectiles, haces, unidades tácticas y efectos tienen depósitos precalentados independientes. Los blancos almacenan su generación para detectar si una instancia se ha reutilizado.

Los timers se congelan durante pausa o elecciones. Al morir, reiniciar o cambiar de sector se devuelven las unidades a sus depósitos y se limpian estados y referencias. Las ralentizaciones y el empuje se reinician al reutilizar un enemigo.
