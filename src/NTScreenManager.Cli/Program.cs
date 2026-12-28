using System.Text;
using NTScreenManager.Cli;
using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;

Console.OutputEncoding = Encoding.UTF8;

var data = new AppData();

try
{
    switch (args)
    {
        case ["status", .. var options]:
            return StatusCommand.Run(data, options);

        case ["list"]:
            return ProfileCommands.List(data);

        case ["save", var name]:
            return ProfileCommands.Save(data, name, overwrite: false);

        case ["save", var name, "--overwrite"]:
            return ProfileCommands.Save(data, name, overwrite: true);

        case ["apply", var name]:
            return ApplyCommand.Profile(data, name, dryRun: false);

        case ["apply", var name, "--dry-run"]:
            return ApplyCommand.Profile(data, name, dryRun: true);

        case ["delete", var name]:
            return ProfileCommands.Delete(data, name);

        case ["extend"]:
            return ApplyCommand.Extend(data, dryRun: false);

        case ["extend", "--dry-run"]:
            return ApplyCommand.Extend(data, dryRun: true);

        case ["single", var monitor]:
            return ApplyCommand.Single(data, monitor, dryRun: false);

        case ["single", var monitor, "--dry-run"]:
            return ApplyCommand.Single(data, monitor, dryRun: true);

        case [] or ["--help" or "-h"]:
            Console.WriteLine(
                """
                Uso: ntscreenmanager-cli <comando>

                  status                      monitores conectados y su configuración
                  status --json               lo mismo, en JSON
                  status --raw                volcado completo de rutas y modos de Windows, en JSON
                  status --raw --anonymize    volcado sin datos que identifiquen al equipo

                  list                        perfiles guardados
                  save <nombre>               guarda la configuración actual como perfil nuevo
                  save <nombre> --overwrite   lo mismo, y si el perfil ya existe lo sustituye
                  delete <nombre>             borra un perfil

                  apply <nombre>              aplica un perfil
                  extend                      enciende todos los monitores, con su última disposición
                  single <monitor>            usa solo ese monitor. Vale una parte del nombre

                Los tres piden confirmación y, si no llega en 15 segundos, vuelven a la configuración
                anterior. Con --dry-run comprueban si Windows acepta el cambio, sin aplicarlo.

                Los nombres con espacios van entre comillas.
                """);
            return 0;

        case ["list" or "save" or "delete" or "apply" or "extend" or "single", ..]:
            Console.Error.WriteLine($"Argumentos no válidos para {args[0]}. Los nombres con espacios van entre comillas.");
            return 2;

        default:
            Console.Error.WriteLine($"Comando desconocido: {args[0]}. Usa --help para ver los disponibles.");
            return 2;
    }
}
catch (Exception ex) when (ex is DisplayApiException or ProfileException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}
