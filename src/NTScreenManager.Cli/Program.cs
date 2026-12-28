using System.Text;
using NTScreenManager.Cli;
using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;

Console.OutputEncoding = Encoding.UTF8;

var api = new CcdDisplayApi();
var store = new ProfileStore(ProfileStore.DefaultPath, backup => Console.Error.WriteLine(
    $"Aviso: el archivo de perfiles estaba dañado y se empieza con una lista vacía. Se ha conservado en {backup}"));

try
{
    switch (args)
    {
        case ["status", .. var options]:
            return StatusCommand.Run(api, options);

        case ["list"]:
            return ProfileCommands.List(store);

        case ["save", var name]:
            return ProfileCommands.Save(store, api, name, overwrite: false);

        case ["save", var name, "--overwrite"]:
            return ProfileCommands.Save(store, api, name, overwrite: true);

        case ["apply", var name]:
            return ApplyCommand.Run(store, api, name, dryRun: false);

        case ["apply", var name, "--dry-run"]:
            return ApplyCommand.Run(store, api, name, dryRun: true);

        case ["delete", var name]:
            return ProfileCommands.Delete(store, name);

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
                  apply <nombre>              aplica un perfil y pide confirmarlo en 15 segundos
                  apply <nombre> --dry-run    comprueba si se puede aplicar, sin cambiar nada

                Los nombres con espacios van entre comillas.
                """);
            return 0;

        case ["list" or "save" or "delete" or "apply", ..]:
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
