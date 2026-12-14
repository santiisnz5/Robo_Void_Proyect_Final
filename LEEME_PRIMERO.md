# Robot Survivor · Edición voxel

Roguelike 3D para un jugador, con cámara en tercera persona, combate automático y cuatro sectores industriales. El proyecto usa Unity **6000.5.10f1**, URP 17.5.0 e Input System 1.20.1.

## Abrir y jugar

1. Abre la carpeta del proyecto en Unity Hub con **6000.5.10f1**.
2. Abre **Assets/_Project/Scenes/02_VoxelRoguelike.unity** o usa **Robot Survivor → Abrir juego completo**.
3. Pulsa **Play**. Los tres primeros sectores duran diez minutos cada uno, o sesenta segundos en la prueba rápida. El cuarto sector es el combate final con pilares de escudo.

La partida empieza con **3 enemigos regulares** al aterrizar. Los refuerzos llegan de uno en uno cada **0,45 segundos** hasta llenar el cupo. A los **0, 2, 4, 6, 8 y 10 minutos del reloj de cada fase**, los cupos son **9 / 14 / 22 / 26 / 30 / 35** en la fase 1, **14 / 19 / 25 / 29 / 33 / 38** en la fase 2 y **18 / 23 / 28 / 33 / 37 / 42** en la fase 3. Los élites, jefes y enjambres tienen su propio calendario.

Las primeras tres subidas de nivel cuestan **10, 17 y 24 EXP**. Las orbes se recogen desde **4,5 metros** antes de aplicar fortalezas e ítems.

Puedes equipar hasta **4 tipos de fortalezas** por partida. Las fortalezas equipadas siguen disponibles como mejoras a cualquier nivel.

El **francotirador** aparece a partir de la fase 2 o tras 65 bajas. Mantiene la distancia y busca un ángulo despejado. Su láser rojo en el suelo avisa de un disparo de **60 m/s** tras dos segundos de fijación. Interponer una pared interrumpe la carga.

El **kamikaze monorrueda** aparece a partir de la fase 2 o tras 30 bajas. Al acercarse, se detiene y marca el radio de explosión durante **0,5 s**. La detonación alcanza al jugador y a los enemigos expuestos dentro del anillo.

Cada uno de los tres primeros sectores tiene **12 computadoras y 24 montones de chatarra**. La arena final tiene **4 computadoras y 8 montones**. La ubicación cambia en cada intento. El radar muestra la chatarra con cruces lima en zonas exploradas. Pulsa **E** cerca de un montón para soltar cristales de EXP o un potenciador recogible. El cartucho aumenta un **50 %** la salud máxima, el daño, la armadura, la velocidad y la cadencia durante **20 s**. El imán atrae las orbes presentes en todo el sector. El duplicador concede **EXP ×2** durante **20 s**.

Pulsa **Jugar** para entrar al hangar. Elige **Centinela**, **Espectro**, **Bastión**, **Aero-X**, **Tesla-V**, **Pyros**, **Azel** o **Bio-Core**, gira su vista 3D y pulsa **Confirmar y jugar**. Todos comienzan con el Lanzatuercas. Aero-X se mueve un **25 % más rápido** y tiene un **20 % menos de salud base** (7,5 m/s y 80 PS con los ajustes predeterminados).

La pasiva **Inducción de campo** de Tesla-V da **+20 % de daño** a Bobina Eléctrica, Láser Industrial, Radiador de Plasma y Pulso Gravitacional; añade **un salto por rayo** de la Bobina y aumenta **un 20 % el radio** de las explosiones de misiles, minas y microdrones, y de los charcos de ácido.

**Pyros** tiene **+25 % de salud base**. Su **Sobrecarga Térmica** acumula calor con los golpes y la cercanía. Al golpear o sufrir daño, Pyros gana **+25 % de cadencia durante 3 s** y quema a los enemigos con línea despejada a **3,5 m**. La quemadura hace **12 PS/s durante 3 s** antes de armadura. El pulso puede dispararse una vez por segundo; las quemaduras se renuevan sin acumular daño.

**Filo de Cobalto** da a **Azel** un **20 % de probabilidad de crítico** (doble daño). Cada baja activa **+35 % de velocidad de movimiento durante 1,8 s** y bloquea **un proyectil enemigo** dentro de esa ventana. Otra baja renueva el impulso y repone el bloqueo, sin acumular cargas.

**Bio-Core** empieza con **35 de armadura**. Su **Pulso Radioactivo** sale cada **6 s** y ralentiza un **65 % durante 2,5 s** a los enemigos con línea despejada en un radio de **6 m**. El daño evitado por armadura y escudos se convierte al **30 % en EXP**; las fracciones se guardan para el siguiente impacto.

El inicio incluye **Desafíos** (objetivos y recompensas), **Inventario** (catálogo de armas, fortalezas e ítems) y **Progreso** (historial de partidas normales). Puedes cambiar de sección con sus botones y volver al inicio con Escape.

**Tools → Setup Complete Voxel Roguelike** regenera la escena jugable, las mallas, los materiales y los prefabs. Configura las capas, el HDR y el Bloom. Los catálogos editables de **Assets/_Project/Voxel/Data** se crean en la primera ejecución y se conservan en las siguientes.

## Controles

| Control | Acción |
| --- | --- |
| WASD | Desplazarse respecto a la cámara |
| Ratón | Girar la cámara |
| Espacio | Saltar |
| Shift izquierdo | Esquivar |
| E | Abrir computadora, activar baliza, elegir recompensa de un pilar o cruzar un portal |
| Mantener TAB | Mapa completo; puedes seguir moviéndote |
| I | Abrir inventario y pausar |
| Escape | Pausar, continuar o cerrar una computadora |
| F3 | Alternar entre los perfiles Ligero y Equilibrado |

El catálogo tiene **17 armas con nivel máximo 8**. Empiezas con el arma principal de tu chasis y puedes conseguir tres adicionales. El hangar muestra el arma inicial antes de jugar. **Tools → Update Voxel Arsenal** actualiza sus datos, mallas y puntos de montaje. Durante Play, el Inspector de GameSession permite probar cada arma y nivel. Consulta **ARMAS.md** para las mecánicas y sinergias.

Las armas disparan automáticamente en cualquier dirección. Al subir de nivel, elige un arma nueva, una mejora de un arma equipada o una fortaleza. Las computadoras ofrecen una elección independiente de ítems acumulables. Puedes consultar las copias y el aporte total de cada ítem desde el inventario.

Los tres primeros sectores miden **300 × 300**, **350 × 350** y **400 × 400 metros**, respectivamente. Sus colinas, puntos de inicio y conjuntos industriales cambian en cada intento. La arena final mide 120 × 120 metros y tiene cuatro cimas rodeadas de montículos de chatarra. El generador, las tres balizas, el élite, las computadoras y el portal cambian de sitio en cada intento. El mapa y el radar revelan el relieve y los objetivos al recorrer el sector, en un radio de 30 metros. Las zonas descubiertas permanecen visibles durante el intento y cada partida nueva reinicia la exploración. Mantén **TAB** para ver el sector completo. El combate continúa con el mapa abierto. Al entrar en sobrecarga, acércate al arco violeta y presiona **E** para avanzar con un fundido a negro. En el cuarto sector debes derrotar primero al guardián colosal.

Los minijefes de **3:00 y 6:00** tienen **968 / 3.240** de vida en la fase 1, **1.200 / 4.000** en la fase 2 y **1.500 / 5.000** en la fase 3. Los minijefes llevan una calavera roja flotante y una barra de vida.

De **4:30 a 5:30** entran **15 enemigos a la vez** y se reponen las bajas cada dos segundos. La fase 1 usa unidades de enjambre, la fase 2 combina **10 corredores y 5 artilleros**, y la fase 3 **12 unidades de infantería y 3 kamikazes**.

El guardián de la fase 1 tiene **35.900** de vida. El de la fase 2 tiene **45.000** y alterna disparos marcados con descargas en abanico. El de la fase 3 tiene **55.000**, alterna embestidas anunciadas con ráfagas cortas y pierde la armadura durante **2,2 segundos** después de cada embestida.

En las fases 1, 2 y 3, a las **10:00** empieza el enjambre final, con hasta **tres apariciones por segundo** hasta llenar el cupo. Las unidades llevan el chasis blanco al inicio (hasta 10), naranja a las **11:00** (hasta 20) y celeste a las **13:00** (hasta 30). Los supervivientes cambian de nivel y conservan la proporción de vida restante. La vida por dificultad es **40 / 80 / 120** en la fase 1, **120 / 240 / 360** en la fase 2 y **240 / 160 / 720** en la fase 3. El daño, la velocidad y la cadencia de cada dificultad son iguales en las tres fases.

Los enemigos rezagados a más de **45 metros** se teletransportan a zonas despejadas dentro de la vista del jugador. Pueden llegar hasta **10 por tanda**.

El nivel, el equipamiento y las bonificaciones se conservan entre sectores. Al morir se descartan las mejoras y el próximo intento empieza con el lanzatuercas en nivel 1. El historial de partidas normales guarda intentos, victorias, fase máxima y mejor tiempo.

Los sectores industriales combinan talleres con cintas de ensamblaje, depósitos de contenedores apilados y pórticos con pilares y vigas. Cada sector genera su distribución al entrar. La fase 1 usa acero y luces verdes, la fase 2 usa tonos morados y la fase 3 usa tonos rojos. Los obstáculos de fábrica bloquean desplazamiento y disparos, aparecen en el radar y se excluyen de las ubicaciones de misión.

El mapa marca en dorado los pilares de recompensa. Hay cuatro, cinco y seis en los tres primeros sectores y tres en la arena final. Permanece 10 segundos seguidos dentro del círculo hasta que se ponga verde. Si sales antes, la cuenta vuelve a empezar. Pulsa **E** dentro del área para elegir una mejora de equipo, un ítem o suministros de reparación o experiencia. Puedes cerrar la selección con **Esc** y volver más tarde.

Las balizas son torres industriales numeradas en el mapa. Elimina **8 enemigos dentro del círculo de cada baliza** para prepararla. La torre cambia de ámbar a cian. Acércate a su base y pulsa **E** para activarla. El HUD y el mapa muestran el contador. Activar las tres balizas de una fase aumenta el ataque un **10%** durante el intento.

## Implementación y balance

- Los artilleros son drones voxel flotantes: ojo rojo emisor, blindaje oscuro, dos ventiladores con hélices animadas, antenas y escape iónico. Disparan desde el ojo con línea de visión, persiguen directamente al jugador y se mantienen sobre el relieve; sus animaciones se detienen al pausar. **Tools → Update Voxel Enemies** regenera también sus mallas.
- En la fase 4, el jefe tanque aparece desde el inicio protegido por cuatro pilares de 12 metros. Cada pilar cambia de posición dentro de la cima de una de las cuatro colinas. Permanece 20 segundos seguidos dentro del círculo de 8 metros de cada pilar; puedes moverte dentro de él. Salir reinicia esa cuenta, pausar la congela y los pilares desactivados permanecen apagados. El HUD y TAB indican sus posiciones y progreso. Al apagar los cuatro cae el escudo y puedes dañar al jefe; derrotarlo abre el portal final sin esperar al reloj. **Tools → Update Final Shield Arena** actualiza la fase 4. **Tools → Update Voxel Enemies** actualiza las mallas del jefe y los enemigos.
- Los pilares de escudo desactivados se marcan en dorado mientras tengan una recompensa pendiente. Pulsa **E** dentro de su círculo para elegirla.
- El robot tiene casco, peto, brazos y piernas voxel articulados. La marcha usa el desplazamiento real del personaje para alternar brazos y piernas y volver a reposo al detenerse. **Tools → Update Voxel Player** actualiza sus mallas y prefab.
- Los enemigos llevan blindaje oscuro y visor y reactor rojos. Sus extremidades se animan al perseguir al jugador. Todos los arquetipos avanzan directamente hacia su posición en cada fotograma, sin rodeos, retirada de artilleros ni límite de distancia para el élite. Las paredes conservan sus colisiones y pueden bloquear el avance directo. **Tools → Update Voxel Enemies** regenera sus modelos y prefab, incluidas las variantes de corredor, tanque, artillero, élite, enjambre y jefe.
- Las computadoras tienen gabinete azul, pantalla verde, teclado y conductos laterales. La pantalla y sus indicadores se apagan al elegir un ítem y se reactivan al comenzar otro intento. **Tools → Update Voxel Computers** regenera sus mallas, material y prefab.
- **VoxelEngine** genera mallas a escala de dieciséis vóxeles por unidad, elimina caras interiores y combina caras coplanares del mismo color y emisión. Usa materiales compartidos, iluminación Simple Lit de URP y Bloom.
- **Weapons** lee los puntos de disparo del robot. Los disparos seleccionan primero los enemigos visibles más cercanos y repiten objetivos de forma cíclica cuando sobran proyectiles. Las paredes detienen los proyectiles.
- La sierra agrega una hoja por proyectil adicional. La velocidad de ataque aumenta tanto la velocidad angular como la frecuencia de daño por contacto. La bobina usa la cantidad de proyectiles para encadenar más objetivos. El misil guiado inflige daño directo y daño de área con línea de visión.
- Edita **GameCatalog** para balancear armas, fortalezas, ítems y pesos de rareza, **PrototypeSettings** para límites y controles y **StageCatalog** para las coberturas, el punto inicial y el número de placas eléctricas de cada sector. Los límites iniciales son 112 enemigos activos y 128 preparados.
- En **Ajustes** puedes habilitar **F1** para probar el arsenal, acelerar el reloj o llenar el sector de enemigos. El modo rápido y las ayudas quedan fuera de los récords de fase, tiempo y victorias.

## Pruebas y ejecutable

Ejecuta las suites **EditMode** y **PlayMode** desde **Window → General → Test Runner**. Con el editor cerrado, puedes validar y generar la compilación Windows con:

```powershell
.\Tools\Verificar_y_compilar.ps1 -Build
```

La compilación se guarda en **Builds/Windows**. Conserva el ejecutable y los archivos de datos juntos.

