# Referencias de la configuración

Se reutilizan ajustes y assets serializados de la plantilla vacía oficial de Unity, com.unity.template.urp-blank 17.1.0. El archivo UnityTemplate_LICENSE.md conserva su licencia. Se retiran los tutoriales y las muestras ajenas al proyecto. La configuración se orienta a Unity 6000.5.10f1 y se actualizan las dependencias a URP 17.5.0 e Input System 1.20.1. Unity puede actualizar la serialización al importar por primera vez.

- Versión solicitada: https://unity.com/releases/editor/whats-new/6000.5.10f1
- Compatibilidad URP: https://docs.unity.com/en-us/engine/6000.5/manual/render-pipelines/universal-render-pipeline/requirements
- Input System para 6000.5: https://docs.unity.com/en-us/engine/6000.5/manual/packages-list/packages-all/pack-safe/com-unity-inputsystem
- Acciones de entrada: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/Actions.html

URP es un paquete del editor. Las versiones recientes se distribuyen con la instalación de Unity; no se debe forzar una versión antigua ni añadir com.unity.modules.inputlegacy.

## Actualización de etapas 7 a 12

Se contrastaron la versión, APIs y recursos con el editor oficial 6000.5.10f1, revisión 3bd4f66ad299. URP y Core 17.5.0 y Test Framework 1.7.0 están incluidos en esa instalación; Input System 1.20.1 se contrastó con el paquete oficial.

[Build Profiles, Unity 6000.5](https://docs.unity.com/en-us/engine/6000.5/manual/building-and-publishing/build-settings)

[Unity Test Framework](https://docs.unity3d.com/Packages/com.unity.test-framework@1.7/manual/index.html)

[Unity 6000.5.10f1](https://unity.com/releases/editor/whats-new/6000.5.10f1)

Los audios de esta ampliación se sintetizaron para el prototipo. No se usan pistas comerciales ni modelos descargados de terceros.
