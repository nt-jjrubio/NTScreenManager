using System.Text.Json;
using NTScreenManager.Core.Displays;

namespace NTScreenManager.Cli;

internal static class StatusCommand
{
    public static int Run(IDisplayApi api, string[] options)
    {
        switch (options)
        {
            case []:
                WriteText(MonitorInfo.FromSnapshot(api.Query()));
                return 0;

            case ["--json"]:
                WriteJson(MonitorInfo.FromSnapshot(api.Query()));
                return 0;

            case ["--raw"]:
                WriteJson(api.Query());
                return 0;

            case ["--raw", "--anonymize"]:
                WriteJson(SnapshotAnonymizer.Anonymize(api.Query()));
                return 0;

            default:
                Console.Error.WriteLine($"Opciones no válidas para status: {string.Join(' ', options)}");
                return 2;
        }
    }

    private static void WriteJson<T>(T value) =>
        Console.WriteLine(JsonSerializer.Serialize(value, DisplayJson.Options));

    private static void WriteText(IReadOnlyList<MonitorInfo> monitors)
    {
        Console.WriteLine($"Monitores conectados: {monitors.Count}. Activos: {monitors.Count(m => m.IsActive)}.");

        foreach (var monitor in monitors)
        {
            var state = monitor switch
            {
                { IsPrimary: true } => "activo, principal",
                { IsActive: true } => "activo",
                _ => "apagado",
            };

            Console.WriteLine();
            Console.WriteLine($"{monitor.Name} [{state}]");
            Console.WriteLine($"  Conector:   {monitor.Connector.ToDisplayName()}");

            if (monitor.IsActive)
            {
                Console.WriteLine($"  Resolución: {monitor.DesktopSize?.Width} x {monitor.DesktopSize?.Height}");
                Console.WriteLine($"  Frecuencia: {monitor.Refresh?.ToDouble():0.00} Hz");
                Console.WriteLine($"  Posición:   {monitor.Position?.X}, {monitor.Position?.Y}");
                Console.WriteLine($"  Rotación:   {RotationText(monitor.Rotation)}");
                Console.WriteLine($"  Windows:    {monitor.GdiDeviceName}");
            }

            Console.WriteLine($"  Ruta:       {monitor.DevicePath}");
        }
    }

    private static string RotationText(DisplayRotation? rotation) => rotation switch
    {
        DisplayRotation.None => "ninguna",
        DisplayRotation.Rotate90 => "90°",
        DisplayRotation.Rotate180 => "180°",
        DisplayRotation.Rotate270 => "270°",
        _ => "desconocida",
    };
}
