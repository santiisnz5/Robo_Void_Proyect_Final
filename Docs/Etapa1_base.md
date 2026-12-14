# Robot Survivor etapa 1

Este es el proyecto base para desarrollar nuestro juego paso a paso. Está orientado a Unity **6000.5.10f1**, con Universal Render Pipeline y el nuevo Input System. Incluye una escena de configuración y una prueba de controles.

## Abrir el proyecto

1. Extrae todo el ZIP en una carpeta normal del disco. No abras archivos desde el ZIP.
2. Abre Unity Hub. Si ya tienes 6000.5.10f1 instalado, no necesitas instalarlo otra vez. En caso contrario, instálalo desde la sección Installs. Para desarrollar en Windows utiliza el editor para Windows; el soporte para generar el ejecutable se revisará al llegar a la etapa de compilación.
3. En Projects, pulsa Add / Add project from disk y selecciona **RobotSurvivor_Etapa1**: debe ser la carpeta que contiene Assets, Packages y ProjectSettings. No selecciones Assets ni Respaldo.
4. Selecciona el editor **6000.5.10f1** y abre el proyecto. Mantén conexión a internet durante la primera importación para que Unity resuelva las dependencias.
5. Espera a que finalicen la importación y la compilación. Unity puede actualizar los archivos de configuración y de renderizado al formato de tu instalación.
6. En Project, abre **Assets/_Project/Scenes/00_ProjectSetup.unity** con doble clic. También puedes usar el menú **Robot Survivor → Etapa 1 → Abrir escena de configuracion**.
7. Abre **Robot Survivor → Etapa 1 → Verificar configuracion** para revisar que se encuentran el pipeline, la escena y las seis acciones.
8. Pulsa Play y haz clic en la pestaña Game. Prueba los controles de la tabla siguiente. Se marcarán como OK cuando se detecten.
9. Detén Play al terminar. La escena ya está guardada; puedes continuar trabajando en este mismo proyecto durante las siguientes etapas.

## Controles definidos

| Acción | Entrada | Nombre en Input System |
| --- | --- | --- |
| Movimiento | W A S D | Gameplay/Move |
| Cámara | Movimiento del ratón | Gameplay/Look |
| Salto | Espacio | Gameplay/Jump |
| Esquiva | Shift izquierdo | Gameplay/Dodge |
| Interacción | E | Gameplay/Interact |
| Pausa | Escape | Gameplay/Pause |

El archivo editable está en **Assets/_Project/Input/GameControls.inputactions**. Solo se utiliza Input System Package (New). Las armas atacarán automáticamente, por lo que no se ha creado una acción de disparo manual.

En esta etapa las teclas registran entradas y la pantalla confirma que funcionan. Todavía no mueven un personaje: el suelo de prueba, la cápsula, el salto real y la cámara que sigue al robot se construyen en la etapa 2. La prueba de Escape confirma su detección; el menú de pausa se añadirá más adelante.

## Carpetas preparadas

| Carpeta dentro de Assets/_Project | Uso |
| --- | --- |
| Scenes | Escenas del juego |
| Scripts | Código por sistemas: Core, Player, Combat, Enemies, Progression, World y UI |
| Prefabs | Objetos reutilizables |
| Materials | Materiales de personajes y escenarios |
| Models | Modelos y cápsulas de trabajo |
| UI | Elementos de la interfaz |
| Audio | Música y efectos |
| Data | Datos configurables de armas, fortalezas e ítems |
| Input | Acciones y asignación de controles |
| Settings/Rendering | Pipeline URP y perfiles visuales |
| Editor | Herramientas del editor para revisar el proyecto |

Las carpetas reservadas están vacías intencionalmente. Sus metadatos se incluyen para conservar su identidad al abrir el proyecto y al crear respaldos.

## Respaldo y punto de inicio

Conserva el ZIP recibido como copia del inicio de la etapa. Dentro de **Respaldo**, al lado de la carpeta del proyecto, se incluye un archivo Git bundle con el commit inicial y la etiqueta `etapa-1-base`. El bundle contiene el código, los ajustes y los metadatos, no las cachés que Unity reconstruye.

Si utilizas Git, puedes recuperar el historial en una carpeta nueva ejecutando, desde la carpeta que contiene el proyecto y Respaldo:

```sh
git clone Respaldo/RobotSurvivor_Etapa1.bundle RobotSurvivor_Trabajo
```

Abre RobotSurvivor_Trabajo en Hub si eliges esa opción. Antes de hacer commits propios, configura tu nombre y correo en Git. Para continuar sin Git basta con usar la carpeta RobotSurvivor_Etapa1 y conservar copias ZIP.

También incluí **Tools/Guardar_Respaldo.ps1**. Con Unity cerrado, ejecútalo desde PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\Tools\Guardar_Respaldo.ps1
```

Creará un ZIP con fecha en la carpeta superior, con Assets, Packages, ProjectSettings, documentación y herramientas. No requiere permisos de administrador ni conexiones externas. Si tu equipo tiene una política que impide ejecutar scripts, puedes comprimir esas carpetas manualmente.

## Si aparece un problema

- Si no se detectan controles, haz clic en Game mientras Play está activo. Revisa **Edit → Project Settings → Player → Other Settings → Active Input Handling**: debe estar en **Input System Package (New)**. Reinicia el editor si Unity lo solicita.
- Si no ves la pantalla de comprobación, abre la escena indicada y asegúrate de que el objeto **Stage 1 Input Check** esté activo.
- Si hay un error de paquete, conserva la primera línea exacta del mensaje y revisa la versión del editor seleccionada en Hub. Este proyecto no incluye `com.unity.modules.inputlegacy`.
- Si Console muestra un error de compilación, revisa primero el primer mensaje rojo antes de pulsar Play.

## Alcance de la comprobación

Se revisaron fuera de Unity el JSON de paquetes, las acciones y sus identificadores, los enlaces locales de la escena, los ajustes de entrada, la estructura y la integridad del ZIP y del respaldo Git. Aquí no está instalado Unity, por lo que **no se ha verificado la importación, compilación ni ejecución real en 6000.5.10f1**. La etapa se confirma en tu instalación cuando el menú de verificación y las seis pruebas en Play funcionan.

Las referencias de configuración y la licencia de los assets de la plantilla oficial se encuentran en Docs.
