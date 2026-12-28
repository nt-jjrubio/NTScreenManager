# CLAUDE.md

NTScreenManager: aplicación de bandeja para Windows que cambia entre perfiles de pantalla. El diseño, el formato de perfil y las fases están en `PLAN.md`. Se trabaja una fase por sesión.

## Reglas obligatorias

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

## Estructura

```
src/NTScreenManager.Core/    lógica, modelos y almacenamiento (sin interfaz)
src/NTScreenManager.Cli/     ejecutable de consola (ntscreenmanager-cli)
src/NTScreenManager.App/     WPF: bandeja, ventana y confirmación (ntscreenmanager)
tests/NTScreenManager.Tests/ xUnit y fixtures
```

App y CLI usan el mismo Core. Las propiedades comunes de los proyectos están en `Directory.Build.props`.

## Comandos

```
dotnet build
dotnet test
dotnet run --project src/NTScreenManager.Cli -- status
dotnet run --project src/NTScreenManager.App
dotnet publish src/NTScreenManager.App -r win-x64 -o publish
dotnet publish src/NTScreenManager.Cli -r win-x64 -o publish
```

La compilación debe terminar sin avisos. Una compilación incremental puede ocultarlos: para comprobarlo, usar `dotnet build --no-incremental`.

## Notas técnicas

- **CsWin32**: las funciones y tipos de Win32 se piden en `src/NTScreenManager.Core/NativeMethods.txt`. El código generado es `internal`; los tests lo ven por `InternalsVisibleTo`.
- **Tests**: xUnit v3 sobre Microsoft Testing Platform, activado en `global.json`. Sin ese archivo, `dotnet test` falla con el SDK de .NET 10.
- **DPI**: PerMonitorV2 se declara en `app.manifest` porque App es WPF. Por eso se silencia el aviso WFO0003, pensado para WinForms.
- **WPF y WinForms**: App activa ambos (WinForms solo por `NotifyIcon`), así que nombres como `Application` o `MessageBox` son ambiguos y hay que calificarlos.
- **Rotación**: `sourceMode` da ancho y alto **antes** de girar. Comprobado con un monitor de 2560 x 1440 a 90°: `sourceMode` sigue en 2560 x 1440 y el escritorio mide 1440 x 2560. Si se intercambian al aplicar, `SetDisplayConfig` falla con el error 31. Para colocar monitores hay que usar el tamaño girado (`MonitorInfo.DesktopSize`).
- **Volcados**: `status --raw` contiene rutas de dispositivo reales. Para crear fixtures, usar siempre `status --raw --anonymize`.
- **Perfiles**: `resolution` guarda la resolución de antes de girar, como `sourceMode`. Para mostrarla, usar `PixelSize.Rotated`.
- **Almacén**: modificar siempre con `ProfileStore.Update`, que lee, cambia y guarda bajo un bloqueo entre procesos. App y CLI comparten el archivo, así que no hay que guardar una lista cargada antes. Un archivo de una versión posterior no se toca.
- **Tests**: `AllFixtures` reúne todos los volcados, reales y sintéticos. Los tests del almacén usan carpetas temporales, nunca `%APPDATA%`.
- **Aplicar**: App y CLI usan siempre `DisplaySwitcher.Switch`, nunca `IDisplayApi.Apply`. Bloquea los cambios simultáneos, también entre procesos, y decide si hay que preguntar. Por debajo está `ProfileApplier`, que revierte si no se confirma, si falla la lectura posterior o si hay una excepción. Si tampoco puede revertir, recurre a la configuración guardada por Windows.
- **Persistencia**: tras confirmar, `DisplaySwitcher` guarda la configuración en la base de datos de Windows (`SDC_SAVE_TO_DATABASE`). Antes de confirmar no, así que al reiniciar se recupera la anterior.
- **Nombres `\\.\DISPLAYn`**: dependen del source asignado y pueden intercambiarse entre monitores al cambiar de perfil. No usarlos para identificar un monitor.
- **`apply` sin teclado**: la confirmación lee la entrada estándar. Si está vacía o cerrada, se revierte al momento.
- **Disposiciones**: `layouts.json` guarda la última disposición con todos los monitores activos, una por combinación conectada, igual que la aplicación original. Se guarda con `DisplaySwitcher.RememberLayout`, que no hace nada si hay un cambio pendiente de confirmar.
- **«Extender»**: es la última disposición con todos los monitores activos, aunque venga de aplicar un perfil. Con `SDC_TOPOLOGY_EXTEND`, Windows puede dejar un monitor apagado sin dar error: `ProfileApplier` lo detecta y revierte.
- **«Solo un monitor»**: el orden de búsqueda del modo está en `SingleMonitor.Resolve`. Si no se conoce ninguno, se entrega la ruta sin modos y con `SDC_ALLOW_CHANGES`.
- **Estado actual**: usar `DisplayState.Detect`. Una opción está activa si elegirla no cambiaría nada.
- **Archivos JSON nuevos**: usar `VersionedJsonFile`, que ya resuelve la escritura atómica, la versión, los archivos dañados y el bloqueo.
- **Interfaz**: `TrayController` lleva el icono y lanza los cambios fuera del hilo de la interfaz. Las ventanas están en `src/NTScreenManager.App/Views` (no `Windows`, que choca con `Windows.Win32`).
- **Inicio automático**: `AutoStart` guarda la ruta del ejecutable en ejecución. También tiene en cuenta si el usuario lo ha desactivado en el Administrador de tareas (`StartupApproved`). Los tests usan una clave propia de HKCU, nunca la de Windows.
- **Errores**: en App, mostrarlos con `Messages.ShowError(ex)`, que además los anota en `App.Log`. Los errores de validación de un nombre no se anotan.
- **Publicación**: las propiedades del archivo único están en `Directory.Build.props`. `IncludeNativeLibrariesForSelfExtract` es necesario para que las DLL nativas de WPF vayan dentro. `PathMap` evita que los símbolos incluyan la ruta de quien compila.
- **Temas**: `ThemeMode="System"` en `App.xaml` para WPF y `SetColorMode` para el menú de WinForms. Usar los pinceles de Fluent con `DynamicResource`, no colores fijos.
- **Posición de ventanas**: usar `WindowPlacement`, que trabaja en píxeles físicos. `Left` y `Top` de WPF fallan con monitores de distinta escala.
