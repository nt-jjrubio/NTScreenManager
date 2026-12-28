using System.Text;
using NTScreenManager.Cli;
using NTScreenManager.Core.Displays;

Console.OutputEncoding = Encoding.UTF8;

try
{
    switch (args)
    {
        case ["status", .. var options]:
            return StatusCommand.Run(new CcdDisplayApi(), options);

        case [] or ["--help" or "-h"]:
            Console.WriteLine(
                """
                Uso: ntscreenmanager-cli <comando>

                  status                     monitores conectados y su configuración
                  status --json              lo mismo, en JSON
                  status --raw               volcado completo de rutas y modos de Windows, en JSON
                  status --raw --anonymize   volcado sin datos que identifiquen al equipo
                """);
            return 0;

        default:
            Console.Error.WriteLine($"Comando desconocido: {args[0]}. Usa --help para ver los disponibles.");
            return 2;
    }
}
catch (DisplayApiException ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}
