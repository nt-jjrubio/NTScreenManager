# NTScreenManager

Aplicación de bandeja para Windows que cambia entre configuraciones de pantalla. Cada perfil guarda qué monitores están activos y su posición, resolución, frecuencia y rotación.

Inspirada en [KDEScreenManager](https://github.com/nt-jjrubio/KDEScreenManager).

> **En desarrollo.** Ya funcionan la aplicación de bandeja y la consola. Faltan el inicio automático y el instalable. Las fases previstas están en [PLAN.md](PLAN.md).

## Requisitos

- Windows 10 22H2 o Windows 11
- SDK de .NET 10, para compilar

## Uso

```
dotnet run --project src/NTScreenManager.App
```

- **Clic izquierdo** en el icono de la bandeja: elegir perfil, «Extender» o «Solo un monitor».
- **Clic derecho**: guardar la configuración actual como perfil, gestionar perfiles, opciones y salir.

En **Opciones** se puede activar el inicio con Windows y pedir confirmación en todos los cambios. Los errores se anotan en `%LOCALAPPDATA%\NTScreenManager\logs`.

## Compilar y probar

```
dotnet build
dotnet test
```

## Licencia

[GPL-3.0-or-later](LICENSE)
