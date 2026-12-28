# Registro de cambios

## Sin publicar

### Añadido
- Esqueleto de la solución: Core, CLI, aplicación WPF y tests.
- Lectura de los monitores conectados, activos y apagados, con la API CCD de Windows.
- CLI: `status`, con las opciones `--json`, `--raw` y `--anonymize`.
- Perfiles: guardar la configuración actual, renombrar, duplicar, reordenar, sobrescribir y borrar. Se rechazan las pantallas duplicadas.
- Almacén de perfiles en `%APPDATA%\NTScreenManager\profiles.json`. Si el archivo está dañado, se conserva como `.bak` y se avisa.
- CLI: `list`, `save` y `delete`.
