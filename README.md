# NTScreenManager

Aplicación de bandeja para Windows que cambia entre configuraciones de pantalla. Cada perfil guarda qué monitores están activos y su posición, resolución, frecuencia y rotación.

Inspirada en [KDEScreenManager](https://github.com/nt-jjrubio/KDEScreenManager).

> **Versión preliminar.** Los ejecutables están en [Releases](https://github.com/nt-jjrubio/NTScreenManager/releases). Las fases previstas están en [PLAN.md](PLAN.md).

## Requisitos

- Windows 10 22H2 o Windows 11, de 64 bits (x64). No hace falta instalar .NET ni ser administrador.
- Solo para compilar: [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0).

## Generar el ejecutable

En un equipo con el SDK, desde la carpeta del proyecto:

```
dotnet publish src/NTScreenManager.App -r win-x64 -o publish
dotnet publish src/NTScreenManager.Cli -r win-x64 -o publish
```

La carpeta `publish` queda con dos archivos independientes, que ya incluyen .NET:

| Archivo | Qué es | Tamaño aproximado |
|---|---|---|
| `ntscreenmanager.exe` | Aplicación de bandeja | 70 MB |
| `ntscreenmanager-cli.exe` | Versión de consola, opcional | 38 MB |

Si falla porque el archivo está en uso, cierra la aplicación (clic derecho en el icono, «Salir») y repite.

## Instalar

1. Descarga `ntscreenmanager.exe` de [Releases](https://github.com/nt-jjrubio/NTScreenManager/releases), o [genéralo](#generar-el-ejecutable), y cópialo a una carpeta fija del equipo, por ejemplo `%LOCALAPPDATA%\Programs\NTScreenManager`.
2. Ábrelo. No sale ninguna ventana: aparece un icono de dos monitores junto al reloj.
3. Windows 11 puede ocultarlo. Pulsa la flecha **^** de la bandeja y arrastra el icono a la barra de tareas, o actívalo en Configuración > Personalización > Barra de tareas > Otros iconos de la bandeja del sistema.
4. Si quieres que arranque solo, clic derecho en el icono, «Opciones…» e «Iniciar con Windows». Si después mueves el archivo, vuelve a activarlo.

Los ejecutables no están firmados, así que Windows puede desconfiar de ellos:

- **SmartScreen** puede mostrar «Windows protegió su PC». Para abrirlo: «Más información» y «Ejecutar de todas formas».
- **Smart App Control**, si está activado, puede bloquearlo y no admite excepciones por aplicación.

Para actualizar, cierra la aplicación y sustituye el archivo. Para desinstalar, desactiva «Iniciar con Windows», cierra la aplicación y borra el archivo. Los datos están en `%APPDATA%\NTScreenManager` y `%LOCALAPPDATA%\NTScreenManager`.

## Uso

- **Clic izquierdo** en el icono de la bandeja: elegir perfil, «Extender» o «Solo un monitor».
- **Clic derecho**: guardar la configuración actual como perfil, gestionar perfiles, opciones y salir.

En **Opciones** se puede activar el inicio con Windows y pedir confirmación en todos los cambios. Los errores se anotan en `%LOCALAPPDATA%\NTScreenManager\logs`.

La primera vez que se usa un perfil hay que confirmarlo. Si no se confirma en 15 segundos, vuelve la configuración anterior. Si una pantalla se queda sin imagen, basta con esperar.

La consola usa los mismos perfiles. `ntscreenmanager-cli --help` muestra los comandos.

## Límites

- No cambia la escala, el HDR, el color, el brillo ni el audio.
- No admite pantallas duplicadas (modo espejo).
- No hay atajos de teclado ni cambio automático al conectar monitores.
- No funciona desde una sesión de escritorio remoto.
- Si falta un monitor del perfil, no cambia nada e indica cuál. Windows puede tratar un monitor como distinto al cambiarlo de conector: en ese caso, sobrescribe el perfil.

## Desarrollo

```
dotnet build
dotnet test
dotnet run --project src/NTScreenManager.App
```

## Licencia

[GPL-3.0-or-later](LICENSE)
