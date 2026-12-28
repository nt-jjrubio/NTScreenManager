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
dotnet run --project src/NTScreenManager.Cli
dotnet run --project src/NTScreenManager.App
```

La compilación debe terminar sin avisos. Una compilación incremental puede ocultarlos: para comprobarlo, usar `dotnet build --no-incremental`.

## Notas técnicas

- **CsWin32**: las funciones y tipos de Win32 se piden en `src/NTScreenManager.Core/NativeMethods.txt`. El código generado es `internal`; los tests lo ven por `InternalsVisibleTo`.
- **Tests**: xUnit v3 sobre Microsoft Testing Platform, activado en `global.json`. Sin ese archivo, `dotnet test` falla con el SDK de .NET 10.
- **DPI**: PerMonitorV2 se declara en `app.manifest` porque App es WPF. Por eso se silencia el aviso WFO0003, pensado para WinForms.
- **WPF y WinForms**: App activa ambos (WinForms solo por `NotifyIcon`), así que nombres como `Application` o `MessageBox` son ambiguos y hay que calificarlos.
