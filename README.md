# NTScreenManager

Aplicación de bandeja para Windows que cambia entre configuraciones de pantalla. Cada perfil guarda qué monitores están activos y su posición, resolución, frecuencia y rotación.

Inspirada en [KDEScreenManager](https://github.com/nt-jjrubio/KDEScreenManager).

> **En desarrollo.** De momento lee la configuración de pantallas y guarda perfiles desde la consola, pero todavía no los aplica. Las fases previstas están en [PLAN.md](PLAN.md).

## Requisitos

- Windows 10 22H2 o Windows 11
- SDK de .NET 10, para compilar

## Compilar y probar

```
dotnet build
dotnet test
```

## Licencia

[GPL-3.0-or-later](LICENSE)
