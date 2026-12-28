# PLAN: gestor de perfiles de pantalla para Windows

Nombre: **NTScreenManager** (repositorio y ejecutable: `ntscreenmanager`).
Referencia funcional: https://github.com/nt-jjrubio/KDEScreenManager

## Cómo usar este plan con Claude Code

1. Crea un repositorio vacío en un **Windows real con los monitores conectados** y copia dentro este archivo.
2. Haz **una fase por sesión**, con este mensaje:
   > Lee PLAN.md y ejecuta solo la fase N. Al terminar, comprueba los criterios de aceptación, marca las casillas y para.
3. No pases de fase hasta que se cumplan sus criterios. **La fase 1 es la decisiva**: valida la API con tus monitores antes de construir nada encima.

Requisitos: Windows 10 22H2 o Windows 11, SDK de .NET 10 y Git.

---

## 1. Objetivo

Aplicación de bandeja que cambia entre configuraciones de pantalla desde un icono en la barra de tareas (área de notificación).

El usuario crea **los perfiles que quiera**, sin límite de número. Cada uno es una combinación cualquiera de los monitores conectados, con su propia disposición:
- Puede activar uno, varios o todos los monitores.
- Un mismo monitor puede estar en varios perfiles, con distinta posición, resolución, frecuencia o rotación en cada uno.
- Dos perfiles pueden usar los mismos monitores y cambiar solo la disposición, la frecuencia o el principal.

Ejemplos: "Trabajo" (tres monitores), "Ultrawide" (uno solo), "Juegos" (uno a la máxima frecuencia), "Lectura" (dos, uno en vertical).

**Ningún número de monitores ni nombre de perfil va fijado en el código.** Los ejemplos de este plan son solo eso.

### Incluido en la v1
- Guardar la configuración actual como perfil; aplicar, renombrar, duplicar, reordenar, sobrescribir y borrar perfiles.
- "Extender" (todos los monitores) y "Solo \<monitor\>", como en la aplicación original.
- Conservar monitores activos, posición, resolución, frecuencia, rotación y monitor principal.
- Reversión automática si no se confirma el cambio.
- Inicio automático opcional. Sin permisos de administrador.

### Fuera de la v1
- **Escala (DPI)**: no se lee, no se guarda y no se modifica. La gestiona Windows.
- Atajos de teclado: los cambios se hacen solo desde la barra de tareas.
- HDR, perfiles de color, brillo, audio y fondos de pantalla.
- Pantallas duplicadas (modo espejo): se detectan y se rechaza guardar el perfil con un mensaje claro.
- Cambio automático de perfil al conectar o desconectar monitores.

## 2. Decisiones técnicas

| Tema | Decisión |
|---|---|
| Lenguaje e interfaz | C#, .NET 10, WPF |
| API de pantallas | CCD: `QueryDisplayConfig`, `SetDisplayConfig`, `DisplayConfigGetDeviceInfo` |
| Interop | `Microsoft.Windows.CsWin32`, que genera las firmas. No escribir las estructuras a mano |
| Icono de bandeja | `System.Windows.Forms.NotifyIcon` (`UseWindowsForms`), sin dependencias externas |
| Datos | JSON con `System.Text.Json` en `%APPDATA%\NTScreenManager\` |
| Tests | xUnit, con una API de pantallas falsa |
| Licencia | GPL-3.0-or-later, como el original |

No usar `ChangeDisplaySettingsEx`: trabaja monitor a monitor y puede dejar estados intermedios.

### Estructura
```
src/NTScreenManager.Core/    lógica, modelos y almacenamiento (sin interfaz)
src/NTScreenManager.Cli/     ejecutable de consola: status, save, apply, extend, single
src/NTScreenManager.App/     WPF: bandeja, ventana y confirmación
tests/NTScreenManager.Tests/ xUnit y fixtures
CLAUDE.md  CHANGELOG.md  README.md  LICENSE
```
La CLI existe para probar y depurar la lógica sin interfaz. App y CLI usan el mismo Core.

## 3. Reglas obligatorias

Copiarlas a `CLAUDE.md` en la fase 0.

1. **Nunca aplicar un cambio real de pantallas sin permiso explícito del usuario.** Usar `--dry-run` o tests. Ningún test automático llama a la API real para escribir.
2. **Nunca dejar 0 monitores activos.** Comprobarlo antes de cada aplicación.
3. **Una sola llamada** a `SetDisplayConfig` por cambio, precedida de una con `SDC_VALIDATE`.
4. **Guardar en memoria la configuración anterior** antes de aplicar, para poder revertir.
5. **Identificar monitores por `monitorDevicePath`.** `adapterId` (LUID) y los ids de source y target pueden cambiar entre arranques: se guardan solo como diagnóstico y se resuelven de nuevo al aplicar.
6. **Si falta un monitor del perfil, no cambiar nada** e indicar cuál falta.
7. No tocar la escala.
8. Escritura atómica de los JSON (archivo temporal y reemplazo). Campo `version` en el formato.
9. Interfaz, mensajes y commits en español.
10. Hacer commit, push, etiquetas o releases solo cuando el usuario lo pida.
11. No incluir en archivos versionados rutas de dispositivo reales, números de serie ni datos personales. Anonimizar los fixtures.

## 4. Formato de perfil

`%APPDATA%\NTScreenManager\profiles.json`

```json
{
  "version": 1,
  "profiles": [
    {
      "id": "guid",
      "name": "Trabajo",
      "confirmed": false,
      "monitors": [
        {
          "devicePath": "\\\\?\\DISPLAY#...",
          "friendlyName": "Modelo del monitor",
          "position": { "x": 0, "y": 0 },
          "resolution": { "width": 2560, "height": 1440 },
          "refresh": { "numerator": 143998, "denominator": 1000 },
          "rotation": "none",
          "pixelFormat": "32bpp",
          "scaling": "identity",
          "targetMode": { "...": "DISPLAYCONFIG_VIDEO_SIGNAL_INFO completo" }
        }
      ]
    }
  ]
}
```

- `monitors` admite de 1 a N monitores. El orden de `profiles` es el del menú.
- El principal es el monitor en (0,0). No se guarda un campo aparte que pueda contradecirlo.
- La frecuencia se guarda como fracción, no como número redondeado.
- `scaling` es el ajuste de imagen de la GPU, no la escala DPI de Windows.
- `confirmed` indica si el usuario ya confirmó ese perfil alguna vez (ver fase 5).

---

## 5. Fases

### Fase 0: esqueleto
- [x] Crear la solución y los cuatro proyectos. Core, Cli y App con `net10.0-windows`.
- [x] Configurar CsWin32 en Core.
- [x] Crear `CLAUDE.md` (reglas, estructura y comandos), `README.md`, `CHANGELOG.md`, `LICENSE` y `.gitignore`.
- [x] Manifiesto de App: `asInvoker` y PerMonitorV2.

**Aceptación:** `dotnet build` sin avisos y `dotnet test` en verde con un test trivial.

**Estado:** cumplida. `dotnet build` sin avisos y `dotnet test` en verde (1 test).

### Fase 1: lectura y prueba de concepto
- [x] Definir `IDisplayApi` (consultar, validar, aplicar) e implementarla con CCD.
- [x] Leer con `QDC_ALL_PATHS`, filtrar por `targetAvailable` y agrupar por target, porque devuelve muchas combinaciones de source y target para un mismo monitor.
- [x] Reintentar si devuelve `ERROR_INSUFFICIENT_BUFFER`: la configuración puede cambiar entre las dos llamadas.
- [x] Obtener `monitorFriendlyDeviceName` y `monitorDevicePath`. Si el nombre viene vacío, mostrar uno genérico con el conector.
- [x] CLI `status` (texto y `--json`) y `status --raw` para volcar rutas y modos.
- [x] Guardar volcados anonimizados como fixtures: un solo monitor activo, varios (no todos) y todos. Añadir fixtures sintéticos con 1, 2 y 6 monitores.
- [x] Comprobar en un monitor girado si `sourceMode` da ancho y alto antes o después de girar. Anotar el resultado en `CLAUDE.md`.
- [x] **Con permiso del usuario:** prueba manual mínima que pasa de una configuración a otra con distintos monitores activos y vuelve.
- [x] Comprobar en esa prueba que Windows conserva la escala de cada monitor.

**Aceptación:** `status` coincide con Configuración de Windows en los tres estados, muestra también los monitores apagados y el cambio de ida y vuelta funciona.

**Estado:** cumplida, con tres monitores en una gráfica Intel. Cambio real de 3 a 2, a 1, a 1 girado y vuelta a 3: configuración final idéntica a la original. `status` se ha contrastado con lo que informan otras API de Windows (GDI). La escala se conserva: el panel integrado mantuvo su 100 %, distinto del recomendado, tras apagarse y volver a encenderse. Los dos externos usan la escala recomendada, así que no se ha probado con una personalizada en ellos.

**Si la prueba falla, parar y revisar el diseño antes de seguir.**

### Fase 2: perfiles y almacenamiento
- [x] Modelos, serialización y almacén con escritura atómica.
- [x] Capturar la configuración actual como perfil. Rechazar las pantallas duplicadas (dos targets con el mismo source).
- [x] Renombrar, duplicar, reordenar, sobrescribir y borrar. Nombres únicos, sin distinguir mayúsculas.
- [x] Si el JSON está corrupto, conservarlo como `.bak` y avisar. No sobrescribirlo en silencio.
- [x] CLI `list`, `save <nombre>` y `delete <nombre>`.

**Aceptación:** guardar y volver a cargar un perfil da exactamente los mismos datos. Tests con todos los fixtures y con 0, 1 y 20 perfiles.

**Estado:** cumplida. 66 tests en verde, incluidos guardar y cargar con todos los fixtures y con 0, 1 y 20 perfiles. La CLI se ha probado con los monitores reales.

### Fase 3: aplicar perfiles
- [x] Construir la configuración: localizar cada monitor por `devicePath`, resolver `adapterId` y target actuales, y asignar un source distinto a cada monitor de un mismo adaptador.
- [x] Incluir solo las rutas del perfil; las omitidas se apagan.
- [x] Validar con `SDC_VALIDATE | SDC_USE_SUPPLIED_DISPLAY_CONFIG`.
- [x] Aplicar con `SDC_APPLY | SDC_USE_SUPPLIED_DISPLAY_CONFIG`, **sin** `SDC_SAVE_TO_DATABASE` hasta que se confirme.
- [x] Si la validación exacta falla, probar con `SDC_ALLOW_CHANGES` y avisar de lo que haya cambiado.
- [x] Releer después de aplicar y comparar con el perfil.
- [x] Traducir los errores habituales a mensajes claros: monitor ausente, configuración no admitida por la gráfica y sesión de escritorio remoto.
- [x] CLI `apply <nombre> [--dry-run]`. En la CLI, el cambio real también pide confirmación y revierte a los 15 segundos.

**Tests mínimos:** perfiles con conjuntos de monitores iguales, solapados y sin ninguno en común, ids cambiados tras reiniciar, monitor ausente, perfil vacío, dos monitores del mismo modelo, dos adaptadores, coordenadas negativas, rotación y fallo de validación sin llegar a aplicar.

**Aceptación:** tests en verde y, con permiso del usuario, cinco cambios seguidos entre al menos tres perfiles distintos sin diferencias. Repetir tras reiniciar el PC.

**Estado:** cumplida. 100 tests en verde y, con tres monitores reales, cinco cambios seguidos entre cuatro perfiles sin diferencias, repetidos tras reiniciar el PC con el `adapterId` cambiado. La reversión sin confirmar también funciona.

### Fase 4: Extender y Solo un monitor
- [x] Guardar automáticamente la disposición cuando todos los monitores conectados estén activos, una por combinación de monitores.
- [x] `extend`: restaurar esa disposición. Si no existe, usar `SDC_APPLY | SDC_TOPOLOGY_EXTEND`.
- [x] `single <monitor>`: activar solo ese en (0,0), con su último modo conocido (disposición guardada o, en su defecto, un perfil). Si no hay ninguno, dejar que Windows elija el modo.
- [x] Detectar el estado actual: perfil X, extendido, solo X o personalizado. Si coincide con un perfil, tiene prioridad el nombre del perfil. Comparar la disposición completa, no solo qué monitores están activos.

**Aceptación:** mismo comportamiento que la aplicación original. Si la gráfica no admite todas las pantallas a la vez, "Extender" muestra un error y no cambia nada.

**Estado:** cumplida. 121 tests en verde. Con tres monitores reales: solo cada uno de ellos, extender con la disposición guardada y con la que elige Windows, y solo un monitor con el modo que elige Windows, con vuelta exacta a la configuración inicial. El caso de una gráfica que no admite todas las pantallas a la vez está cubierto solo con tests, porque esta las admite.

### Fase 5: aplicación de bandeja
- [x] Instancia única con `Mutex`. Sin ventana principal al arrancar.
- [x] Clic izquierdo: ventana emergente junto a la bandeja con los perfiles arriba, después "Extender" y "Solo \<monitor\>". Marcar la opción activa. Lista con desplazamiento si hay muchos perfiles, y un texto que invite a crear el primero si no hay ninguno.
- [x] Clic derecho: menú con guardar perfil, gestionar perfiles, opciones y salir.
- [x] Perfiles con monitores ausentes: desactivados, indicando cuál falta.
- [x] Refrescar al recibir `SystemEvents.DisplaySettingsChanged` y cancelar la suscripción al salir. No consultar periódicamente.
- [x] Llamadas a la API fuera del hilo de interfaz y bloqueo de cambios simultáneos.
- [x] Confirmación de 15 segundos en una pantalla activa del nuevo perfil. Si no se confirma, revertir.
- [x] **Pedirla solo la primera vez que se usa cada perfil**, o si se ha sobrescrito, para que después sea de verdad un solo clic. Opción para pedirla siempre.
- [x] Al confirmar, guardar en la base de datos de Windows con `SDC_SAVE_TO_DATABASE`. Comprobar que no provoca un segundo parpadeo.
- [x] Tema claro y oscuro según el sistema.

**Aceptación:** cambiar a cualquier perfil cuesta un clic para abrir y otro para elegir, y la reversión funciona sin tocar nada.

**Estado:** cumplida. 131 tests en verde. Probado con tres monitores reales manejando la aplicación con un guion: pregunta solo la primera vez, revierte sola a los 15 segundos y también al salir sin confirmar. Guardar en Windows al confirmar no genera otro aviso de cambio de pantalla (`WM_DISPLAYCHANGE`), así que no hay segundo cambio de modo. Sin probar: que el cambio guardado se mantiene al reiniciar y el paso de tema claro a oscuro con la aplicación abierta.

### Fase 6: opciones
- [x] Inicio automático con `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, desactivado por defecto.
- [x] Registro de errores en `%LOCALAPPDATA%\NTScreenManager\logs`, con límite de tamaño.

**Aceptación:** con el inicio automático activado, el icono aparece al iniciar sesión sin abrir ninguna ventana. Al desactivarlo, se elimina la entrada del registro.

**Estado:** cumplida, a falta de cerrar sesión y volver a entrar. 142 tests en verde. Con la aplicación real, activar la opción crea la entrada, el comando de esa entrada muestra el icono sin abrir ventanas y desactivarla la elimina sin tocar las demás.

### Fase 7: ejecutable para copiar a mano
- [x] `dotnet publish` para `win-x64`: archivo único autocontenido, `ntscreenmanager.exe` (`AssemblyName` de App). La CLI es `ntscreenmanager-cli.exe`. No activar *trimming*, WPF no lo admite.
- [x] README con el comando para generarlo, instalación copiando el archivo, uso, cómo fijar el icono (Windows 11 puede ocultarlo en el desplegable de la bandeja), límites y aviso de que, al no ir firmado, SmartScreen puede avisar y Smart App Control puede bloquearlo.

**Aceptación:** los dos `.exe`, copiados a mano, funcionan en un Windows sin .NET instalado y sin permisos de administrador.

**Estado:** en comprobación. Se generan los dos archivos únicos y ambos funcionan sin usar el .NET instalado: la CLI lee monitores y perfiles, y la aplicación de bandeja muestra el icono, los perfiles y las opciones. Falta probarlos en un Windows sin .NET.

### Fase 8: CI/CD y releases
- [x] Versión en un único sitio (`Directory.Build.props`). Primera: 0.1.0.
- [ ] GitHub Actions en `windows-latest`: compilar y ejecutar tests. Publicar releases solo de forma manual.
- [ ] Opcional: firmar los ejecutables de cada release con un certificado de una entidad reconocida (SignPath Foundation, Azure Artifact Signing o uno comercial). Uno autofirmado no sirve para Smart App Control. Si se firma, actualizar el aviso del README.

**Aceptación:** cada push compila y pasa los tests en GitHub. Una release lanzada a mano incluye los dos ejecutables con su versión.

---

## 6. Prueba manual final

- [ ] Crear al menos tres perfiles, incluidos dos con los mismos monitores y distinta disposición. Recorrerlos todos y volver al primero: misma posición, modo, rotación y principal.
- [ ] Lo mismo tras reiniciar y tras suspender.
- [ ] La escala de cada monitor se mantiene.
- [ ] No confirmar un perfil nuevo: vuelve al anterior a los 15 segundos.
- [ ] Con un monitor del perfil desconectado: avisa y no cambia nada.
- [ ] Apagar con el botón un monitor DisplayPort y anotar si Windows deja de verlo.
- [ ] Sesión de escritorio remoto: error claro, sin cierre inesperado.

## 7. Riesgos

| Riesgo | Mitigación |
|---|---|
| Windows no recupera bien la escala | Se comprueba en la fase 1. Si falla, decidir si se aborda en una v2 con la llamada no documentada |
| Cambia `devicePath` al mover cables o actualizar el controlador | Avisar del monitor ausente y permitir sobrescribir el perfil |
| El controlador rechaza el modo exacto | Reintento con `SDC_ALLOW_CHANGES` y aviso |
| Usuario sin imagen | Validación previa y reversión a los 15 segundos. Opción para pedir confirmación siempre |
| Smart App Control bloquea los ejecutables sin firmar y no admite excepciones por aplicación | En desarrollo, el usuario decide si lo desactiva en su equipo. En las releases, firma opcional (fase 8) o aviso en el README |
| Las ventanas se recolocan al cambiar | Lo gestiona Windows. Fuera de la v1 |
