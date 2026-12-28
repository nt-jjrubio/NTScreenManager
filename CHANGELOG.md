# Registro de cambios

## 0.1.0 - 2026-12-28

### Añadido
- Esqueleto de la solución: Core, CLI, aplicación WPF y tests.
- Lectura de los monitores conectados, activos y apagados, con la API CCD de Windows.
- CLI: `status`, con las opciones `--json`, `--raw` y `--anonymize`.
- Perfiles: guardar la configuración actual, renombrar, duplicar, reordenar, sobrescribir y borrar. Se rechazan las pantallas duplicadas.
- Almacén de perfiles en `%APPDATA%\NTScreenManager\profiles.json`. Si el archivo está dañado, se conserva como `.bak` y se avisa.
- CLI: `list`, `save` y `delete`.
- Aplicar perfiles con validación previa, comparación posterior y vuelta a la configuración anterior si no se confirma o algo falla.
- CLI: `apply`, con confirmación de 15 segundos y la opción `--dry-run`.
- Mensajes claros cuando falta un monitor, la gráfica no admite la configuración o la sesión es de escritorio remoto.
- «Extender» y «Solo un monitor», con la última disposición conocida, y sus comandos `extend` y `single` en la CLI.
- `status` indica si la configuración actual es un perfil, extendida, de un solo monitor o personalizada.
- Aplicación de bandeja: ventana con los perfiles, «Extender» y «Solo un monitor», menú para guardar y gestionar perfiles, opciones y tema claro u oscuro según el sistema.
- La confirmación de 15 segundos solo se pide la primera vez que se usa cada perfil. Hay una opción para pedirla siempre.
- Botón «Nuevo perfil…» en la ventana «Gestionar perfiles».
- Opción «Iniciar con Windows», desactivada por defecto.
- Registro de errores en `%LOCALAPPDATA%\NTScreenManager\logs`, con un máximo de 1 MB.
- Ejecutables únicos para Windows x64 que incluyen .NET, con instrucciones para generarlos e instalarlos.
- Los cambios confirmados se guardan en Windows y se mantienen al reiniciar.
